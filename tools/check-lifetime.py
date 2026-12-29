"""Run only against the isolated SILVER_HOST_TEST build. Never start the user's Codex."""
import os
import subprocess as sp
import sys
import tempfile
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
            if app.poll() is None:
                app.terminate()
    print("PASS joint entry, delayed window, transient absence and final close", flush=True)
    shown.unlink()
    requested.unlink()
    # The MCP process should not require a user prompt or a tools/call request.
    visible.touch()
    with sp.Popen([str(exe), "--mcp"], cwd=root, env=env, stdin=sp.PIPE, stdout=sp.PIPE, text=True) as bridge:
        try:
            for event in [
                dict(id=1, method="initialize", params={"protocolVersion":"2025-06-18"}),
                dict(method="notifications/initialized"),
                dict(method="notifications/initialized"),
            ]:
                print(json.dumps(dict(jsonrpc="2.0", **event)), file=bridge.stdin, flush=True)
            pid = wait_for(shown)
            assert pid != bridge.pid and not requested.exists()
            assert bridge.poll() is None
            time.sleep(1)
            assert int(shown.read_text()) == pid
            visible.unlink()
            assert bridge.wait(15) == 0, "MCP remained after host closure"
            if sys.platform == "darwin":
                assert sp.run(["/bin/ps", "-p", str(pid)], stdout=sp.DEVNULL).returncode != 0
            else:
                import ctypes
                kernel = ctypes.WinDLL("kernel32", use_last_error=True)
                process = kernel.OpenProcess(0x100000, False, pid)
                if process:
                    assert kernel.WaitForSingleObject(process, 4000) == 0, "pet still running"
                    kernel.CloseHandle(process)
            print("PASS plugin start without prompt and no residual process with stdio still open")
        finally:
            visible.unlink(missing_ok=True)
            if bridge.poll() is None:
                bridge.terminate()
