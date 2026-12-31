"""Run only against the isolated SILVER_HOST_TEST build. Never start the user's Codex."""
import os
import queue
import subprocess as sp
import sys
import tempfile
import threading
import json
import time
from pathlib import Path


def wait_for(path, seconds=15):
    start = time.monotonic()
    while time.monotonic() - start < seconds:
        if path.exists() and path.stat().st_size:
            return int(path.read_text().strip())
        time.sleep(0.1)
    raise AssertionError(f"Timeout waiting for {path.name}")


def wait_until(predicate, message, seconds=15):
    start = time.monotonic()
    while time.monotonic() - start < seconds:
        if predicate():
            return
        time.sleep(0.1)
    raise AssertionError(message)


def clear_markers(root):
    for name in ("shown", "requested"):
        (root / name).unlink(missing_ok=True)
    for marker in root.iterdir():
        if marker.is_file() and marker.name.startswith("shown-"):
            marker.unlink()


def shown_markers(root):
    return sorted(p for p in root.iterdir()
                  if p.is_file() and p.name.startswith("shown-"))


def stop_process(proc):
    if proc.poll() is None:
        proc.terminate()
        try:
            proc.wait(5)
        except sp.TimeoutExpired:
            proc.kill()
            proc.wait(5)
    for stream in (proc.stdin, proc.stdout):
        try:
            if stream is not None:
                stream.close()
        except OSError:
            pass


def assert_process_gone(pid):
    if sys.platform == "darwin":
        assert sp.run(["/bin/ps", "-p", str(pid)], stdout=sp.DEVNULL).returncode != 0
    else:
        import ctypes
        kernel = ctypes.WinDLL("kernel32", use_last_error=True)
        process = kernel.OpenProcess(0x100000, False, pid)
        if process:
            assert kernel.WaitForSingleObject(process, 4000) == 0, "pet still running"
            kernel.CloseHandle(process)


def start_bridge(exe, root, env):
    bridge = sp.Popen([str(exe), "--mcp"], cwd=root, env=env,
                      stdin=sp.PIPE, stdout=sp.PIPE, text=True)
    lines = queue.Queue()

    def pump():
        try:
            for line in bridge.stdout:
                lines.put(line)
        except Exception as exc:
            lines.put(exc)
        finally:
            lines.put(None)

    threading.Thread(target=pump, daemon=True).start()
    return bridge, lines


def send_events(bridge, events):
    for event in events:
        print(json.dumps(dict(jsonrpc="2.0", **event)),
              file=bridge.stdin, flush=True)


def read_reply(lines, expected_id, seconds=10):
    deadline = time.monotonic() + seconds
    while True:
        remaining = deadline - time.monotonic()
        if remaining <= 0:
            raise AssertionError(f"Timeout waiting for reply id={expected_id}")
        try:
            item = lines.get(timeout=remaining)
        except queue.Empty:
            raise AssertionError(f"Timeout waiting for reply id={expected_id}") from None
        if item is None:
            raise AssertionError(f"Bridge closed before reply id={expected_id}")
        if isinstance(item, Exception):
            raise item
        message = json.loads(item)
        if message.get("id") == expected_id:
            return message


def initialize_bridge(bridge, lines):
    send_events(bridge, [
        dict(id=1, method="initialize",
             params={"protocolVersion": "2025-06-18"}),
        dict(method="notifications/initialized"),
        dict(method="notifications/initialized"),
        dict(id=2, method="ping", params={}),
    ])
    init = read_reply(lines, 1)
    assert init["result"]["protocolVersion"] == "2025-06-18", init
    ping = read_reply(lines, 2)
    assert ping["result"] == {}, ping


exe = Path(sys.argv[1]).resolve()
assert "SilverBellHostTest" in str(exe) and exe.is_file()
with tempfile.TemporaryDirectory(prefix="SilverBell lifetime ") as d:
    root = Path(d)
    env = dict(os.environ, CODEX_HOME=str(root))
    (root / "config.toml").write_text('[plugins."silverbell@silverbell-local"]\nenabled = true\n')
    visible = root / "window"
    shown = root / "shown"
    requested = root / "requested"
    # Opening the companion on its own requests the host once, then waits.
    with sp.Popen([str(exe)], env=env, cwd=root) as app:
        try:
            for _ in range(150):
                if requested.exists() or app.poll() is not None:
                    break
                time.sleep(.1)
            assert requested.exists() and not shown.exists(), "No bounded startup request"
            visible.touch()
            assert wait_for(shown) == app.pid
            visible.unlink()
            time.sleep(.7)
            visible.touch()
            time.sleep(1)
            assert app.poll() is None, "Transient window loss closed the app"
            visible.unlink()
            assert app.wait(12) == 0
        finally:
            stop_process(app)
    print("PASS joint entry, delayed window, transient absence and final close", flush=True)
    clear_markers(root)
    # The MCP process should not require a user prompt or a tools/call request.
    visible.touch()
    bridge, lines = start_bridge(exe, root, env)
    try:
        initialize_bridge(bridge, lines)
        pid = wait_for(shown)
        assert pid != bridge.pid and not requested.exists()
        assert bridge.poll() is None
        time.sleep(1)
        assert int(shown.read_text()) == pid
        visible.unlink()
        assert bridge.wait(15) == 0, "MCP remained after host closure"
        assert_process_gone(pid)
        print("PASS plugin start without prompt and no residual process with stdio still open")
    finally:
        visible.unlink(missing_ok=True)
        stop_process(bridge)
    clear_markers(root)
    # Two bridges complete the MCP handshake before any host window exists.
    bridges = []
    try:
        for _ in range(2):
            bridges.append(start_bridge(exe, root, env))
        for bridge, lines in bridges:
            initialize_bridge(bridge, lines)
        time.sleep(1)
        assert not visible.exists() and not shown.exists() and not requested.exists(), \
            "Premature request/show before window"
        assert not shown_markers(root), "Premature UI startup before window"
        assert all(bridge.poll() is None for bridge, _ in bridges), \
            "Bridge exited before window appeared"
        visible.touch()
        pid = wait_for(shown)
        assert pid not in [bridge.pid for bridge, _ in bridges]
        marker = root / f"shown-{pid}"
        wait_until(lambda: marker.exists(), "Missing UI startup marker")
        assert all(bridge.poll() is None for bridge, _ in bridges), \
            "Bridge exited after attaching"
        time.sleep(1)
        assert int(shown.read_text().strip()) == pid
        assert shown_markers(root) == [marker], "Duplicate UI startup before close"
        assert not requested.exists(), "Unexpected host request"
        assert all(not bridge.stdin.closed for bridge, _ in bridges), \
            "Bridge stdin closed before host closure"
        visible.unlink()
        for bridge, _ in bridges:
            assert bridge.wait(15) == 0, "MCP remained after host closure"
        assert_process_gone(pid)
        print("PASS two pre-window MCP bridges attach once and exit while stdin stays open")
    finally:
        visible.unlink(missing_ok=True)
        for bridge, _ in bridges:
            stop_process(bridge)
        clear_markers(root)
    # The test executable shortens the production 30s deadline.
    (root / "short-timeout").touch()
    bridge, lines = start_bridge(exe, root, env)
    try:
        initialize_bridge(bridge, lines)
        assert bridge.wait(8) == 0
        assert not shown.exists() and not requested.exists() and not shown_markers(root)
        print("PASS pre-window deadline expires without launching or leaving a helper")
    finally:
        stop_process(bridge)
    if sys.platform == "win32":
        import ctypes
        from ctypes import wintypes
        config = root / "config.toml"
        enabled = config.read_bytes()
        short = root / "short-timeout"
        clear_markers(root)

        def activate():
            return sp.Popen([str(exe), "--codex-open"], env=env, cwd=root)

        assert activate().wait(5) == 0
        assert not shown.exists() and not requested.exists(), "recursive Codex launch"
        short.unlink()
        assert activate().wait(7) == 0 and not shown.exists() and not requested.exists()
        print("PASS cancelled startup without desktop or residual helper")
        group = [activate() for _ in range(4)]
        try:
            time.sleep(.8)
            assert not requested.exists() and not shown.exists()
            loading = root / "loading"
            loading.touch()
            visible.touch()
            time.sleep(1.5)
            assert not shown.exists(), "splash screen counted as loaded"
            loading.unlink()
            pid = wait_for(shown)
            owner = next(p for p in group if p.pid == pid)
            for p in group:
                if p.pid != pid:
                    assert p.wait(6) == 0
            assert len(shown_markers(root)) == 1
            alive = root / "alive"
            alive.touch()
            hidden = root / "shown.hidden"
            hidden.unlink(missing_ok=True)
            shown.unlink()
            before = time.monotonic()
            visible.unlink()
            assert wait_for(hidden, .7) == pid
            elapsed = time.monotonic() - before
            assert elapsed < .55, elapsed
            time.sleep(max(0, 4.9 - elapsed))
            visible.touch()
            assert wait_for(shown, 2) == pid
            print(f"PASS blocked splash, hide before grace ({elapsed:.3f}s), restored original UI")
            time.sleep(1.2)
            assert owner.poll() is None, "window recreation killed UI"
            kernel = ctypes.WinDLL("kernel32", use_last_error=True)
            kernel.CreateFileW.argtypes = (wintypes.LPCWSTR,wintypes.DWORD,wintypes.DWORD,
                                           wintypes.LPVOID,wintypes.DWORD,wintypes.DWORD,wintypes.HANDLE)
            kernel.CreateFileW.restype = wintypes.HANDLE
            kernel.CloseHandle.argtypes = (wintypes.HANDLE,)
            h = kernel.CreateFileW(str(config), 0x80000000, 0, None, 3, 0, None)
            assert h != wintypes.HANDLE(-1).value
            try:
                time.sleep(4.3)
                assert owner.poll() is None, "temporary config lock killed UI"
            finally:
                kernel.CloseHandle(h)
            config.write_bytes(b'')
            time.sleep(3.2)
            config.write_bytes(enabled)
            assert owner.poll() is None, "partial config killed UI"
            config.write_bytes(enabled.replace(b"true", b"false"))
            assert owner.wait(6) == 0
            assert activate().wait(4) == 0 and len(shown_markers(root)) == 1
            print("PASS 4 simulated activations, 1 UI, no recursive launch, delayed window, 4.9s recreation, 4.3s locked + 3.2s empty config, explicit disable")
        finally:
            for p in group:
                stop_process(p)
        config.write_bytes(enabled)
        clear_markers(root)
        app = activate()
        try:
            assert wait_for(shown) == app.pid
            visible.unlink()
            assert app.wait(11) == 0, "host stayed in tray without windows"
            print("PASS last window closed with original PID still alive")
        finally:
            stop_process(app)
        clear_markers(root)
        visible.touch()
        app = activate()
        try:
            assert wait_for(shown) == app.pid
            sp.run([str(exe), "--stop"], env=env, cwd=root, timeout=5, check=True)
            assert app.wait(5) == 0
            assert activate().wait(5) == 0 and len(shown_markers(root)) == 1
            print("PASS fresh reactivation and explicit exit respected")
        finally:
            stop_process(app)
