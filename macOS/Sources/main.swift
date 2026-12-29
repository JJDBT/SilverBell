import AppKit

let environment = ProcessInfo.processInfo.environment
let home = environment["CODEX_HOME"].map { URL(fileURLWithPath: $0, isDirectory: true) }
    ?? FileManager.default.homeDirectoryForCurrentUser.appendingPathComponent(".codex")
if CommandLine.arguments.contains("--status") {
    let snapshot = Monitor(home: home).poll(windows: codexWindows().frames.count)
    print("\(snapshot.connection) · \(snapshot.phase.rawValue) · 上下文 \(snapshot.percent) · \(snapshot.rate)")
    print("5 小时剩余 \(snapshot.limits[300]?.text ?? "—")\n每周剩余 \(snapshot.limits[10080]?.text ?? "—")")
    exit(snapshot.id.isEmpty ? 1 : 0)
}

if CommandLine.arguments.contains("--mcp") { LocalBridge.serve() }
let automatic = CommandLine.arguments.contains("--session")
if automatic && (LocalBridge.paused() || codexWindows().frames.isEmpty) { exit(0) }
if !automatic { UserDefaults.standard.removeObject(forKey: "pausedHost") }
// Concurrent local sessions can connect before Launch Services has registered the first panel.
let single = FileManager.default.temporaryDirectory.appendingPathComponent((Bundle.main.bundleIdentifier ?? "local.silverbell") + ".lock")
let lockFD = open(single.path, O_RDWR | O_CREAT | O_NOFOLLOW, 0o600)
guard lockFD >= 0, flock(lockFD, LOCK_EX | LOCK_NB) == 0 else { exit(0) }
let app = NSApplication.shared
app.setActivationPolicy(.accessory)
let companion = Companion(home: home)
app.delegate = companion
app.run()
