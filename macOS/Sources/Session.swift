import Foundation
import SQLite3

typealias Object = [String: Any]

enum Phase: String {
    case idle = "待机", thinking = "思考中", tool = "执行中", done = "已完成", stopped = "已中止"
    var active: Bool { self == .thinking || self == .tool }
    var ended: Bool { self == .done || self == .stopped }
}

struct Allowance {
    let remaining: Double
    let reset: Date?
    var valid: Bool { reset.map { $0 > Date() } ?? true }
    var text: String {
        guard valid else { return "—" }
        let suffix = reset.map { " · " + $0.formatted(date: .abbreviated, time: .shortened) + " 重置" } ?? ""
        return String(format: "%.0f%%", remaining) + suffix
    }
}

struct Snapshot {
    var id = ""
    var connection = "正在连接 Codex"
    var phase = Phase.idle
    var changed = Date.distantPast
    var activity = Date.distantPast
    var lastTool = Date.distantPast
    var used: Int?
    var capacity: Int?
    var limits = [Int: Allowance]()
    var speed: Double?
    var sampledAt = Date.distantPast
    var percent: String {
        guard let used, let capacity, capacity > 0 else { return "—" }
        return String(format: "%.1f%%", Double(used) * 100 / Double(capacity))
    }
    var low: Bool { limits.values.contains { $0.valid && $0.remaining <= 15 } }
    var rate: String {
        guard let speed, (0...60).contains(Date().timeIntervalSince(sampledAt)), phase != .stopped else { return "—" }
        return String(format: "≈ %.1f t/s", speed)
    }
}

final class EventReader {
    private let fractional = ISO8601DateFormatter()
    private let plain = ISO8601DateFormatter()
    private var calls = Set<String>()
    private var since: Date?
    private var samples = [(end: Date, count: Int, duration: TimeInterval)]()
    private(set) var state = Snapshot()

    init() { fractional.formatOptions.insert(.withFractionalSeconds) }

    func consume(_ data: Data) {
        guard let e = try? JSONSerialization.jsonObject(with: data) as? Object,
              let stamp = e["timestamp"] as? String,
              let time = fractional.date(from: stamp) ?? plain.date(from: stamp),
              let a = e["payload"] as? Object, let kind = e["type"] as? String else { return }
        let type = a["type"] as? String ?? ""
        if kind == "token_usage_record" {
            guard let usage = a["usage"] as? Object else { return }
            state.used = usage["total_tokens"] as? Int ?? state.used
            // Approximate elapsed request time, excluding the gap waiting for tool output.
            if let start = since, let count = usage["output_tokens"] as? Int,
               count >= 8, (0.25...1800).contains(time.timeIntervalSince(start)) {
                samples.removeAll { time.timeIntervalSince($0.end) > 60 }
                samples.append((time, count, time.timeIntervalSince(start)))
                samples = Array(samples.suffix(5))
                state.sampledAt = time
                state.speed = samples.reduce(0.0) { $0 + Double($1.count) } / samples.reduce(0) { $0 + $1.duration }
            }
            since = nil
        } else if kind == "event_msg" {
            switch type {
            case "task_started", "turn_started":
                calls.removeAll()
                samples.removeAll()
                state.speed = nil
                state.lastTool = .distantPast
                state.capacity = a["model_context_window"] as? Int ?? state.capacity
                state.phase = .thinking
                state.changed = time
                since = time
            case "task_complete", "turn_complete", "turn_aborted", "task_aborted":
                state.phase = type.hasSuffix("aborted") ? .stopped : .done
                state.changed = time
                calls.removeAll()
                since = nil
            case "token_count":
                if let info = a["info"] as? Object {
                    state.capacity = info["model_context_window"] as? Int ?? state.capacity
                    state.used = (info["last_token_usage"] as? Object)?["total_tokens"] as? Int ?? state.used
                }
                if let limits = a["rate_limits"] as? Object, (limits["limit_id"] as? String ?? "codex") == "codex" {
                    // A plan change can replace either window. Do not retain old low-quota flags.
                    var current = [Int: Allowance]()
                    for key in ["primary", "secondary"] {
                        guard let item = limits[key] as? Object, let minutes = item["window_minutes"] as? Int,
                              let pct = item["used_percent"] as? Double, (0...100).contains(pct) else { continue }
                        let reset = (item["resets_at"] as? Double).flatMap { $0 > 0 ? Date(timeIntervalSince1970: $0) : nil }
                        current[minutes] = Allowance(remaining: 100 - pct, reset: reset)
                    }
                    if !current.isEmpty { state.limits = current }
                }
                if state.phase == .thinking && since == nil { since = time }
                return
            default: return
            }
        } else if kind == "response_item", !state.phase.ended {
            let key = a["call_id"] as? String ?? "tool"
            switch type {
            case "custom_tool_call", "function_call", "local_shell_call": calls.insert(key)
            case "custom_tool_call_output", "function_call_output", "local_shell_call_output":
                state.lastTool = time
                calls.remove(key)
                if calls.isEmpty { since = time }
            case "reasoning": break
            case "message" where a["role"] as? String == "assistant": break
            default: return
            }
            state.phase = calls.isEmpty ? .thinking : .tool
        } else { return }
        state.activity = time
    }
}

// Only read the desktop route and the corresponding session file. Never run a migration.
func query(_ url: URL, _ sql: String, parameter: String? = nil) -> [String]? {
    var db: OpaquePointer?
    var stmt: OpaquePointer?
    defer { sqlite3_finalize(stmt); sqlite3_close(db) }
    guard sqlite3_open_v2(url.path, &db, SQLITE_OPEN_READONLY, nil) == SQLITE_OK,
          sqlite3_prepare_v2(db, sql, -1, &stmt, nil) == SQLITE_OK else { return nil }
    if let parameter {
        guard sqlite3_bind_text(stmt, 1, parameter, -1, unsafeBitCast(-1, to: sqlite3_destructor_type.self)) == SQLITE_OK else { return nil }
    }
    var rows = [String]()
    while true {
        switch sqlite3_step(stmt) {
        case SQLITE_ROW:
            if let field = sqlite3_column_text(stmt, 0) { rows.append(String(cString: field)) }
        case SQLITE_DONE: return rows
        default: return nil
        }
    }
}

func routeID(_ raw: String) -> String? {
    let json = try? JSONSerialization.jsonObject(with: Data(raw.utf8), options: .fragmentsAllowed)
    let path = (json as? Object)?["route"] as? String ?? json as? String ?? raw
    guard path.hasPrefix("/local/") else { return nil }
    let id = String(path.dropFirst(7).prefix { !"/?#".contains($0) })
    return UUID(uuidString: id)?.uuidString.lowercased()
}

final class LogTail {
    private var inode: UInt64?
    private var offset: UInt64 = 0
    private var reader = EventReader()

    func read(_ url: URL) throws -> Snapshot {
        let props = try FileManager.default.attributesOfItem(atPath: url.path)
        let size = props[.size] as? UInt64 ?? 0
        let file = props[.systemFileNumber] as? UInt64
        if file != inode || size < offset {
            reader = EventReader()
            inode = file
            offset = 0
        }
        if size == offset { return reader.state }
        let handle = try FileHandle(forReadingFrom: url)
        defer { try? handle.close() }
        let maxBytes: UInt64 = 4 * 1024 * 1024
        let skip = size - offset > maxBytes
        if skip { offset = size - maxBytes; reader = EventReader() }
        try handle.seek(toOffset: offset)
        let data = try handle.read(upToCount: Int(size - offset)) ?? Data()
        var start = data.startIndex
        var partial = skip
        while let end = data[start...].firstIndex(of: 10) {
            if !partial && end > start { reader.consume(data[start..<end]) }
            partial = false
            start = end + 1
        }
        // Retry a split line on the next poll, including split UTF-8 characters.
        offset += UInt64(start)
        return reader.state
    }
}

final class Monitor {
    private let home: URL
    private let fm = FileManager.default
    private var urls = [String: URL]()
    private var previous = Set<String>()
    private var selected = ""
    private var tail = LogTail()
    private var last = Snapshot()
    private var failures = 0

    init(home: URL) { self.home = home }
    private func locate(_ id: String) -> URL? {
        if let known = urls[id], fm.fileExists(atPath: known.path) { return known }
        let root = home.appendingPathComponent("sessions").resolvingSymlinksInPath()
        let files = (try? fm.contentsOfDirectory(atPath: home.path)) ?? []
        let databases = files.filter { $0.hasPrefix("state_") && $0.hasSuffix(".sqlite") }
            .sorted { $0.localizedStandardCompare($1) == .orderedDescending }
        for db in databases {
            let paths = query(home.appendingPathComponent(db), "SELECT rollout_path FROM threads WHERE id=?1 LIMIT 1", parameter: id)
            if let path = paths?.first {
                let u = URL(fileURLWithPath: path).standardizedFileURL.resolvingSymlinksInPath()
                if u.path.hasPrefix(root.path + "/"), u.lastPathComponent.hasSuffix("-\(id).jsonl"), fm.fileExists(atPath: u.path) {
                    urls[id] = u
                    return u
                }
            }
        }
        // UUIDv7 contains the session creation time. Check nearby days for timezone changes.
        if let milliseconds = UInt64(id.replacingOccurrences(of: "-", with: "").prefix(12), radix: 16) {
            let date = Date(timeIntervalSince1970: Double(milliseconds) / 1000)
            let format = DateFormatter()
            format.locale = Locale(identifier: "en_US_POSIX")
            format.dateFormat = "yyyy/MM/dd"
            for delta in [0, -86400, 86400] {
                let dir = root.appendingPathComponent(format.string(from: date.addingTimeInterval(Double(delta))))
                let logs = (try? fm.contentsOfDirectory(at: dir, includingPropertiesForKeys: nil)) ?? []
                if let file = logs.first(where: { $0.lastPathComponent.hasSuffix("-\(id).jsonl") }),
                   file.resolvingSymlinksInPath().path.hasPrefix(root.path + "/") {
                    urls[id] = file
                    return file
                }
            }
        }
        return nil
    }

    func poll() -> Snapshot {
        let db = home.appendingPathComponent(".codex-global-state.sqlite")
        guard let routes = query(db, "SELECT value FROM settings WHERE key='desktop-last-route-v1'") else {
            failures += 1
            if failures < 4 && !last.id.isEmpty { return last }
            return Snapshot(connection: "未读取到 Codex 桌面状态")
        }
        failures = 0
        let ids = Set(routes.compactMap(routeID))
        let added = ids.subtracting(previous)
        previous = ids
        urls = urls.filter { ids.contains($0.key) }
        // Several account scopes may have a route. A newly selected route takes priority.
        if added.count == 1 { selected = added.first! }
        else if !ids.contains(selected) || !added.isEmpty {
            selected = ids.compactMap { id -> (String, Date)? in
                guard let url = locate(id) else { return nil }
                let date = try? url.resourceValues(forKeys: [.contentModificationDateKey]).contentModificationDate
                return (id, date ?? .distantPast)
            }.max { $0.1 < $1.1 }?.0 ?? ""
        }
        if selected != last.id { tail = LogTail() }
        guard !selected.isEmpty, let file = locate(selected), var value = try? tail.read(file) else {
            last = Snapshot(connection: ids.isEmpty ? "请打开本地 Codex 对话" : "等待本地会话记录")
            return last
        }
        value.id = selected
        value.connection = ids.count > 1 ? "已连接 · 多条本地会话记录" : "已连接 · 本地对话"
        if value.phase.active && Date().timeIntervalSince(value.activity) > 3600 { value.phase = .idle }
        last = value
        return value
    }
}
