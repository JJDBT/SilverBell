import AppKit
import Foundation

// The app may keep running in the Dock with zero document windows.
struct HostLifetime {
    enum Action { case wait, show, stay, quit }
    private(set) var connected = false
    private var absent = 0
    mutating func step(window: Bool, expired: Bool = false) -> Action {
        if window {
            absent = 0
            if connected { return .stay }
            connected = true
            return .show
        }
        if !connected { return expired ? .quit : .wait }
        absent += 1
        return absent >= 6 ? .quit : .stay
    }
}

enum LocalBridge {
    static let hostID = "com.openai.codex"
    private static let petID = Bundle.main.bundleIdentifier ?? "local.silverbell.companion"
    #if SILVER_HOST_TEST
    static func lab(_ item: String) -> URL {
        URL(fileURLWithPath: ProcessInfo.processInfo.environment["CODEX_HOME"]!).appendingPathComponent(item)
    }
    #endif
    static func openHost() -> Bool {
        if !codexWindows().frames.isEmpty { return true }
        #if SILVER_HOST_TEST
        return FileManager.default.createFile(atPath: lab("requested").path, contents: nil)
        #else
        guard let url = NSWorkspace.shared.urlForApplication(withBundleIdentifier: hostID) else { return false }
        NSWorkspace.shared.openApplication(at: url, configuration: .init()) { _, error in
            if error != nil { NSApp.terminate(nil) }
        }
        return true
        #endif
    }
    // Distinguish the UI from other --mcp processes with the same bundle id.
    static let uiLock = FileManager.default.temporaryDirectory.appendingPathComponent(petID + ".lock")
    static func claimUI() -> Int32 {
        let fd = open(uiLock.path, O_RDWR | O_CREAT | O_NOFOLLOW | O_CLOEXEC, 0o600)
        guard fd >= 0 else { return -1 }
        guard flock(fd, LOCK_EX | LOCK_NB) == 0 else { close(fd); return -1 }
        var pid = getpid()
        let size = MemoryLayout<pid_t>.size
        guard pwrite(fd, &pid, size, 0) == size else { close(fd); return -1 }
        return fd
    }
    private static func pet() -> NSRunningApplication? {
        let fd = open(uiLock.path, O_RDONLY | O_NOFOLLOW | O_CLOEXEC)
        guard fd >= 0 else { return nil }
        defer { close(fd) }
        guard flock(fd, LOCK_SH | LOCK_NB) != 0, errno == EWOULDBLOCK else { return nil }
        var pid: pid_t = 0
        let size = MemoryLayout<pid_t>.size
        guard pread(fd, &pid, size, 0) == size, pid > 0, pid != getpid(),
              let app = NSRunningApplication(processIdentifier: pid), app.bundleIdentifier == petID,
              !app.isTerminated else { return nil }
        return app
    }
    private static var termination: DispatchSourceProcess?
    private static func observe(_ app: NSRunningApplication) {
        let source = DispatchSource.makeProcessSource(identifier: app.processIdentifier, eventMask: .exit, queue: .main)
        source.setEventHandler { exit(0) }
        termination = source
        source.resume()
        if app.isTerminated { exit(0) }
    }
    private static var launchFD: Int32 = -1
    private static func attach(until deadline: TimeInterval) {
        // Wait without blocking the main run loop or the stdio reader.
        if let current = pet() {
            if launchFD >= 0 { close(launchFD); launchFD = -1 }
            observe(current)
            return
        }
        if ProcessInfo.processInfo.systemUptime >= deadline { exit(0) }
        if launchFD < 0 && !codexWindows().frames.isEmpty {
            if paused() { exit(0) }
            // Reserve the launch while Launch Services is still starting the app.
            let fd = open(uiLock.path + ".launch", O_RDWR | O_CREAT | O_NOFOLLOW | O_CLOEXEC, 0o600)
            if fd >= 0 {
                if flock(fd, LOCK_EX | LOCK_NB) == 0 {
                    launchFD = fd
                    if pet() == nil { launchSession() }
                } else { close(fd) }
            }
        }
        DispatchQueue.main.asyncAfter(deadline: .now() + 0.25) { attach(until: deadline) }
    }
    private static func launchSession() {
        let cfg = NSWorkspace.OpenConfiguration()
        cfg.activates = false
        cfg.createsNewApplicationInstance = true
        cfg.arguments = ["--session"]
        if let home = ProcessInfo.processInfo.environment["CODEX_HOME"] { cfg.environment = ["CODEX_HOME":home] }
        NSWorkspace.shared.openApplication(at: Bundle.main.bundleURL, configuration: cfg) { app, error in
            if error != nil || app == nil { exit(0) }
        }
    }
    static func hostKey() -> String? {
        guard let host = NSRunningApplication.runningApplications(withBundleIdentifier: hostID).first,
              let start = host.launchDate else { return nil }
        return "\(host.processIdentifier)-\(Int(start.timeIntervalSince1970))"
    }
    static func paused() -> Bool {
        guard let key = hostKey() else { return false }
        return UserDefaults.standard.string(forKey: "pausedHost") == key
    }
    static func serve() -> Never {
        // No AppKit panel or session read in the stdio process.
        DispatchQueue.global().async {
            var ready = false, attached = false
            while let line = readLine() {
                guard let request = try? JSONSerialization.jsonObject(with: Data(line.utf8)) as? Object,
                      let method = request["method"] as? String else { continue }
                let args = request["params"] as? Object ?? [:]
                guard let id = request["id"] else {
                    if ready && !attached && method == "notifications/initialized" {
                        attached = true
                        var budget: TimeInterval = 30
                        #if SILVER_HOST_TEST
                        if FileManager.default.fileExists(atPath: lab("short-timeout").path) { budget = 1.2 }
                        #endif
                        let until = ProcessInfo.processInfo.systemUptime + budget
                        DispatchQueue.main.async { attach(until: until) }
                    }
                    continue
                }
                var reply: Object = ["jsonrpc":"2.0", "id":id]
                switch method {
                case "initialize":
                    ready = true
                    let requested = args["protocolVersion"] as? String ?? ""
                    let version = ["2024-11-05","2025-03-26","2025-06-18"].contains(requested) ? requested : "2025-11-25"
                    reply["result"] = ["protocolVersion":version, "capabilities":["tools":Object()],
                        "serverInfo":["name":"silverbell","version":Bundle.main.object(forInfoDictionaryKey: "CFBundleShortVersionString") as? String ?? "dev"]] as Object
                case "ping": reply["result"] = Object()
                case "resources/list": reply["result"] = ["resources":[Object]()]
                case "resources/templates/list": reply["result"] = ["resourceTemplates":[Object]()]
                case "tools/list" where ready:
                    let tool: Object = ["name":"silverbell_status","description":"Check whether the local SilverBell pet and Codex window are running. Does not read conversations.",
                        "inputSchema":["type":"object","properties":Object(),"additionalProperties":false] as Object]
                    reply["result"] = ["tools":[tool]]
                case "tools/call" where ready:
                    if args["name"] as? String == "silverbell_status" {
                        let status = DispatchQueue.main.sync { ["window":!codexWindows().frames.isEmpty, "pet":pet() != nil] }
                        let raw = (try? JSONSerialization.data(withJSONObject: status)) ?? Data()
                        reply["result"] = ["content":[["type":"text","text":String(decoding: raw, as: UTF8.self)]]]
                    } else { reply["error"] = ["code":-32602,"message":"Unknown tool"] as Object }
                default: reply["error"] = ["code":-32601,"message":"Method not found"] as Object
                }
                if var data = try? JSONSerialization.data(withJSONObject: reply) {
                    data.append(10)
                    FileHandle.standardOutput.write(data)
                }
            }
            exit(0)
        }
        RunLoop.main.run()
        exit(0)
    }
}
