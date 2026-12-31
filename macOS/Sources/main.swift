import AppKit

let environment = ProcessInfo.processInfo.environment
let home = environment["CODEX_HOME"].map { URL(fileURLWithPath: $0, isDirectory: true) }
    ?? FileManager.default.homeDirectoryForCurrentUser.appendingPathComponent(".codex")
let args = CommandLine.arguments.dropFirst()
if args.first == "--bind-thread" {
    let binding = AccountBinding(home: home)
    guard args.count == 2, let thread = args.last,
          binding.bind(thread: thread, windows: codexWindows().frames.count) else {
        print("绑定失败。请仅打开一个 Codex 窗口，并传入可唯一匹配当前本地对话的 UUID。")
        exit(1)
    }
    print("已绑定此对话所属账号。切换账号后请重新绑定或使用 --unbind-account。")
    exit(0)
}
if args.first == "--unbind-account" {
    guard args.count == 1 else { exit(1) }
    AccountBinding(home: home).clear()
    print("已解除绑定，恢复自动识别。")
    exit(0)
}
if CommandLine.arguments.contains("--status") {
    let snapshot = Monitor(home: home).poll(windows: codexWindows().frames.count)
    print("\(snapshot.connection) · \(snapshot.phase.rawValue) · 上下文 \(snapshot.percent) · \(snapshot.rate)")
    print("5 小时剩余 \(snapshot.limits[300]?.text ?? "—")\n每周剩余 \(snapshot.limits[10080]?.text ?? "—")")
    exit(snapshot.id.isEmpty ? 1 : 0)
}

if CommandLine.arguments.contains("--mcp") { LocalBridge.serve() }
let automatic = CommandLine.arguments.contains("--session")
if automatic && LocalBridge.paused() { exit(0) }
if !automatic { UserDefaults.standard.removeObject(forKey: "pausedHost") }
// Concurrent local sessions can connect before Launch Services has registered the first panel.
let lockFD = LocalBridge.claimUI()
guard lockFD >= 0 else { exit(0) }
let app = NSApplication.shared
app.setActivationPolicy(.accessory)
let companion = Companion(home: home)
app.delegate = companion
app.run()
