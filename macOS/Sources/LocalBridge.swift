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
    private static func pet() -> NSRunningApplication? {
        NSRunningApplication.runningApplications(withBundleIdentifier: petID).first {
            $0.processIdentifier != getpid() && $0.activationPolicy == .accessory
        }
    }
    private static var termination: DispatchSourceProcess?
    private static func observe(_ app: NSRunningApplication) {
        let source = DispatchSource.makeProcessSource(identifier: app.processIdentifier, eventMask: .exit, queue: .main)
        source.setEventHandler { exit(0) }
        termination = source
        source.resume()
        if app.isTerminated { exit(0) }
    }
    private static func attach() {
        guard !codexWindows().frames.isEmpty else { return }
        if let current = pet() { observe(current); return }
        if paused() { return }
        let cfg = NSWorkspace.OpenConfiguration()
        cfg.activates = false
        cfg.createsNewApplicationInstance = true
        cfg.arguments = ["--session"]
        if let home = ProcessInfo.processInfo.environment["CODEX_HOME"] { cfg.environment = ["CODEX_HOME":home] }
        NSWorkspace.shared.openApplication(at: Bundle.main.bundleURL, configuration: cfg) { app, _ in
            if let app, app.processIdentifier != getpid() { observe(app) }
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
                        DispatchQueue.main.sync { attach() }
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
