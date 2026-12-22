import Foundation
import SQLite3

@main
struct SessionTest {
    static func main() throws {
        let a = UUID().uuidString.lowercased(), b = UUID().uuidString.lowercased()
        precondition(routeID("/local/\(a)?q=1") == a)
        precondition(routeID("{\"route\":\"/local/\(a)\"}") == a)
        precondition(routeID("/local/../../tmp") == nil && routeID("/remote/\(a)") == nil)

        let fm = FileManager.default
        let root = fm.temporaryDirectory.appendingPathComponent(UUID().uuidString)
        let sessions = root.appendingPathComponent("sessions")
        try fm.createDirectory(at: sessions, withIntermediateDirectories: true)
        defer { try? fm.removeItem(at: root) }
        let one = sessions.appendingPathComponent("rollout-test-\(a).jsonl")
        let two = sessions.appendingPathComponent("rollout-test-\(b).jsonl")
        let settings = root.appendingPathComponent(".codex-global-state.sqlite")
        let db = root.appendingPathComponent("state_5.sqlite")
        func sql(_ url: URL, _ text: String) {
            var handle: OpaquePointer?
            precondition(sqlite3_open(url.path, &handle) == SQLITE_OK)
            defer { sqlite3_close(handle) }
            precondition(sqlite3_exec(handle, text, nil, nil, nil) == SQLITE_OK)
        }
        sql(db, "CREATE TABLE threads(id TEXT,rollout_path TEXT); INSERT INTO threads VALUES('\(a)','\(one.path)'),('\(b)','\(two.path)')")
        sql(settings, """
            CREATE TABLE settings(scope TEXT, key TEXT, value TEXT);
            INSERT INTO settings VALUES('old','desktop-last-route-v1','"/local/\(b)"'),('current','desktop-last-route-v1','"/local/\(a)"')
            """)
        let now = Date().addingTimeInterval(-120)
        let f = ISO8601DateFormatter()
        f.formatOptions.insert(.withFractionalSeconds)
        func event(_ second: Double, _ type: String, _ values: Object = [:], _ kind: String = "event_msg") -> Data {
            var p = values
            if !type.isEmpty { p["type"] = type }
            let row: Object = ["timestamp": f.string(from: now.addingTimeInterval(second)), "type": kind, "payload": p]
            return try! JSONSerialization.data(withJSONObject: row) + Data([10])
        }
        try event(0, "turn_aborted").write(to: two)
        try fm.setAttributes([.modificationDate: now], ofItemAtPath: two.path)
        try event(1, "task_started").write(to: one)
        let handle = try FileHandle(forWritingTo: one)
        try handle.seekToEnd()
        let monitor = Monitor(home: root)
        let initial = monitor.poll()
        precondition(initial.id == a && initial.phase == .thinking)
        let tool = event(2, "function_call", ["call_id":"tool1", "input":"银铃"], "response_item")
        let cut = tool.range(of: Data("银".utf8))!.lowerBound + 1
        try handle.write(contentsOf: tool[..<cut])
        precondition(monitor.poll().phase == .thinking)
        try handle.write(contentsOf: tool[cut...])
        precondition(monitor.poll().phase == .tool)
        try handle.write(contentsOf: event(3, "", ["usage":["output_tokens":80]], "token_usage_record"))
        try handle.write(contentsOf: event(4, "custom_tool_call", ["call_id":"tool2"], "response_item"))
        try handle.write(contentsOf: event(5, "function_call_output", ["call_id":"tool1"], "response_item"))
        precondition(monitor.poll().phase == .tool)
        try handle.write(contentsOf: event(6, "custom_tool_call_output", ["call_id":"tool2"], "response_item"))
        try handle.write(contentsOf: Data("not json\n".utf8))
        try handle.write(contentsOf: event(7, "token_count", [
            "info":["last_token_usage":["total_tokens":100], "model_context_window":400] as Object,
            "rate_limits":["primary":["window_minutes":300, "used_percent":90], "secondary":["window_minutes":10080, "used_percent":10, "resets_at":1]]
        ]))
        let snapshot = monitor.poll()
        precondition(snapshot.phase == .thinking && snapshot.percent == "25.0%" && snapshot.speed == 40)
        precondition(snapshot.low && snapshot.limits[10080]?.valid == false)
        precondition(snapshot.rate == "—") // fixture is over 60 seconds old
        var fresh = snapshot
        fresh.sampledAt = Date()
        precondition(fresh.rate.contains("t/s"))
        fresh.phase = .stopped
        precondition(fresh.rate == "—")
        try handle.write(contentsOf: event(7.5, "token_count", [
            "rate_limits":["primary":["window_minutes":60, "used_percent":10]]
        ]))
        let changedPlan = monitor.poll()
        precondition(!changedPlan.low && changedPlan.limits[300] == nil && changedPlan.limits[60]?.remaining == 90)
        try handle.write(contentsOf: event(8, "task_complete"))
        try handle.write(contentsOf: event(9, "token_count"))
        precondition(monitor.poll().phase == .done)
        try handle.write(contentsOf: event(10, "task_started"))
        precondition(monitor.poll().speed == nil && monitor.poll().phase == .thinking)
        try handle.close()
        try event(11, "turn_aborted").write(to: one)
        precondition(monitor.poll().phase == .stopped)
        sql(settings, "UPDATE settings SET value='/local/\(b)' WHERE scope='current'")
        let switched = monitor.poll()
        precondition(switched.id == b && switched.phase == .stopped && switched.used == nil)
        sql(settings, "DELETE FROM settings")
        precondition(monitor.poll().id.isEmpty)
        print("OK · routes, scopes, split UTF-8, parallel tools, limits, rate, finish, restart, abort, switch, disconnect")
    }
}
