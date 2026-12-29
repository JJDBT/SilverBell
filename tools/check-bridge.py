"""Smoke-test the extracted stdio entry. Use on clean CI runners with no Codex UI."""
import json
import os
from pathlib import Path
import subprocess
import sys
import tempfile

plugin = Path(sys.argv[1]).resolve()
entry = json.loads((plugin / ".mcp.json").read_text(encoding="utf-8-sig"))["mcpServers"]["silverbell"]
assert entry["cwd"] == "." and entry["args"] == ["--mcp"]
binary = (plugin / entry["command"]).resolve()
assert plugin in binary.parents and binary.is_file()
assert not list(plugin.rglob("SilverBellWindow.exe"))
events = [
    (1, "initialize", {"protocolVersion": "2025-06-18", "capabilities": {}, "clientInfo": {"name": "test", "version": "1"}}),
    (None, "notifications/initialized", {}),
    (2, "ping", {}),
    (3, "tools/list", {}),
    (4, "tools/call", {"name": "silverbell_status", "arguments": {}}),
    (5, "tools/call", {"name": "unknown"}),
]
payload = ""
for key, name, params in events:
    request = dict(jsonrpc="2.0", method=name, params=params)
    if key is not None:
        request["id"] = key
    payload += json.dumps(request) + "\n"
with tempfile.TemporaryDirectory() as home:
    result = subprocess.run([str(binary), *entry["args"]], input=payload, cwd=plugin,
                            env=dict(os.environ, CODEX_HOME=home), capture_output=True,
                            timeout=15, check=True, encoding="utf-8")
    messages = [json.loads(line) for line in result.stdout.splitlines()]
    assert [m["id"] for m in messages] == [1, 2, 3, 4, 5], messages
    assert messages[0]["result"]["protocolVersion"] == "2025-06-18"
    assert messages[2]["result"]["tools"][0]["name"] == "silverbell_status"
    assert json.loads(messages[3]["result"]["content"][0]["text"]) == {"pet": False, "window": False}
    assert messages[4]["error"]["code"] == -32602
print("PASS extracted MCP endpoint, no desktop, no pet, status only, closed on EOF")
