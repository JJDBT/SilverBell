import AppKit

private func makePanel() -> NSPanel {
    let window = NSPanel(contentRect: .zero, styleMask: [.borderless, .nonactivatingPanel], backing: .buffered, defer: false)
    window.backgroundColor = .clear
    window.isOpaque = false
    window.hidesOnDeactivate = false
    window.hasShadow = false
    window.isReleasedWhenClosed = false
    window.level = .floating
    window.collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary, .ignoresCycle]
    return window
}

final class Companion: NSObject, NSApplicationDelegate {
    let pet = PetView(frame: .zero)
    let window = makePanel()
    let bubble = makePanel()
    private let prefs = UserDefaults.standard
    private let queue = DispatchQueue(label: "SilverBell.sessions", qos: .utility)
    private let monitor: Monitor
    private var timer: Timer?
    private var polling = false
    private var state = Snapshot()
    private var host: CGRect?
    private var replyUntil = Date.distantPast
    private var acknowledged = false
    private var playedFinish = false
    private var line = ""
    private var lines = [String: [String]]()
    private var lastTap = Date.distantPast
    private var lastAwake = Date()
    private var inDialog = false
    private let launched = Date()
    private var lifetime = HostLifetime()
    private var position: CGPoint?
    private var follow: Bool { !prefs.bool(forKey: "free") }
    private var left: Bool { prefs.bool(forKey: "left") }
    private var scale: CGFloat { pet.folded ? 1 : CGFloat(prefs.integer(forKey: "size")) / 100 }
    private var day: String {
        let f = DateFormatter()
        f.locale = Locale(identifier: "en_US_POSIX")
        f.dateFormat = "yyyy-MM-dd"
        return f.string(from: Date())
    }

    init(home: URL) { monitor = Monitor(home: home) }

    func applicationDidFinishLaunching(_ notification: Notification) {
        prefs.register(defaults: ["size": 100, "height": 0.32, "greet": true])
        if let x = prefs.object(forKey: "x") as? Double, let y = prefs.object(forKey: "y") as? Double {
            position = CGPoint(x: x, y: y)
        }
        pet.owner = self
        pet.toolTip = "拖动调整位置 · 点底栏查看用量 · 右键菜单"
        window.title = "银铃 · SilverBell"
        window.contentView = pet
        bubble.ignoresMouseEvents = true
        if let url = Bundle.main.url(forResource: "lines", withExtension: "json"), let data = try? Data(contentsOf: url) {
            lines = (try? JSONDecoder().decode([String: [String]].self, from: data)) ?? [:]
        }
        #if !SILVER_TEST
        if !CommandLine.arguments.contains("--session") && !LocalBridge.openHost() {
            let alert = NSAlert()
            alert.messageText = "找不到 Codex 桌面应用"
            alert.informativeText = "请先安装 Codex 桌面应用，再打开银铃。"
            alert.runModal()
            NSApp.terminate(nil)
            return
        }
        #endif
        tick()
        timer = Timer.scheduledTimer(withTimeInterval: 0.55, repeats: true) { [weak self] _ in self?.tick() }
        timer?.tolerance = 0.12
    }

    func applicationShouldHandleReopen(_ sender: NSApplication, hasVisibleWindows flag: Bool) -> Bool {
        if pet.folded { toggleFold() }
        window.orderFrontRegardless()
        return true
    }

    private func tick() {
        let desktop = codexWindows()
        #if SILVER_TEST
        let available = true
        #else
        let available = !desktop.frames.isEmpty
        #endif
        switch lifetime.step(window: available, expired: Date().timeIntervalSince(launched) >= 30) {
        case .wait: return
        case .show:
            pet.transitionTo("entry")
            window.orderFrontRegardless()
            #if SILVER_HOST_TEST
            precondition(window.isVisible)
            try! String(getpid()).write(to: LocalBridge.lab("shown-\(getpid())"), atomically: true, encoding: .utf8)
            try! String(getpid()).write(to: LocalBridge.lab("shown"), atomically: true, encoding: .utf8)
            #endif
        case .stay: break
        case .quit:
            if inDialog { NSApp.abortModal() }
            NSApp.terminate(nil)
            return
        }
        if follow || pet.folded { host = desktop.host }
        place()
        if Date() > replyUntil && !pet.playingReaction { hideBubble() }
        if polling { return }
        polling = true
        queue.async { [self] in
            let latest = monitor.poll(windows: desktop.frames.count)
            DispatchQueue.main.async { [self] in
                polling = false
                update(codexWindows().identifiers == desktop.identifiers ? latest : Snapshot(connection: "窗口变化 · 会话未知"))
            }
        }
    }

    func update(_ next: Snapshot) {
        let changed = state.id != next.id || state.changed != next.changed || state.phase.ended != next.phase.ended
        let finished = next.phase.ended && changed && state.id == next.id && next.changed >= launched
        state = next
        if changed || next.phase.active { lastAwake = Date() }
        if changed {
            pet.transitionTo(nil)
            pet.trigger &+= 1
            acknowledged = next.phase.ended && !finished
            playedFinish = false
            hideBubble()
        }
        if finished {
            if next.phase == .done { record("tasks", increment: 1) }
            if prefs.bool(forKey: "sound") { NSSound(named: "Glass")?.play() }
            if !pet.folded {
                if next.phase == .done { say("finish") }
                else { speak("这一轮已中止。") }
            }
        }
        greet()
        refresh()
    }

    private func greet() {
        guard prefs.bool(forKey: "greet"), !pet.folded, !inDialog, !state.phase.active, line.isEmpty,
              !state.phase.ended || acknowledged,
              NSWorkspace.shared.frontmostApplication?.bundleIdentifier == "com.openai.codex",
              [CGEventType.mouseMoved, .keyDown, .leftMouseDown, .scrollWheel].contains(where: {
                  CGEventSource.secondsSinceLastEventType(.combinedSessionState, eventType: $0) < 90
              }) else { return }
        let hour = Calendar.current.component(.hour, from: Date())
        let key = "\(day)-\(hour)"
        if let greeting = [9: "早安，今天从哪件事开始？", 12: "中午好，记得留点时间吃饭。", 21: "夜深啦，记得让眼睛休息一下。"][hour],
           prefs.string(forKey: "greeting") != key {
            prefs.set(key, forKey: "greeting")
            speak(greeting)
        }
    }

    func finishAnimation() {
        guard state.phase == .done && !acknowledged && !playedFinish else { return }
        playedFinish = true
        hideBubble()
        refresh()
    }

    private func refresh() {
        let phase = state.phase.ended && acknowledged ? Phase.idle : state.phase
        let pose: Pose
        switch phase {
        case .tool: pose = .computer
        case .thinking: pose = Date().timeIntervalSince(state.lastTool) < 1.2 ? .computer : .waiting
        case .done: pose = playedFinish ? .waiting : (line.isEmpty || pet.hasDone ? .cheering : .medal)
        case .stopped: pose = .sad
        case .idle:
            let hour = Calendar.current.component(.hour, from: Date())
            pet.night = hour >= 23 || hour < 6
            pose = state.low ? .sad : (pet.night || Date().timeIntervalSince(lastAwake) >= 360 ? .sleepy : .waiting)
        }
        let label = state.id.isEmpty ? "未知" : phase.rawValue
        if line.isEmpty { pet.reaction = nil }
        let display: Pose = !line.isEmpty && !phase.ended ? .happy : pose
        if pet.pose != display || pet.phase != phase || pet.label != label || pet.percent != state.percent || pet.low != state.low {
            pet.pose = display
            pet.phase = phase
            pet.label = label
            pet.percent = state.percent
            pet.low = state.low
            pet.needsDisplay = true
        }
    }

    private func place() {
        guard !pet.dragging else { return }
        let size = pet.folded ? CGSize(width: 36, height: 36) : CGSize(width: 180 * scale, height: 198 * scale)
        let main = NSScreen.main!.visibleFrame
        let fallback = CGPoint(x: main.maxX - size.width - 16, y: main.minY + 90)
        let point: CGPoint
        if let host, follow || pet.folded {
            point = dockPoint(host, size: size, area: screenArea(host), left: left, height: prefs.double(forKey: "height"), folded: pet.folded)
        } else {
            let base = position ?? fallback
            let rect = CGRect(origin: base, size: size)
            let visible = NSScreen.screens.contains { $0.visibleFrame.intersects(rect) }
            point = clamp(visible ? base : fallback, size: size, area: visible ? screenArea(rect) : main)
        }
        let frame = CGRect(x: point.x.rounded(), y: point.y.rounded(), width: ceil(size.width), height: ceil(size.height))
        pet.scale = scale
        if frame != window.frame {
            window.setFrame(frame, display: true)
            pet.needsDisplay = true
            if bubble.isVisible { placeBubble() }
        }
    }

    func land() {
        lastAwake = Date()
        host = codexFrame()
        let f = window.frame
        var attach = false
        if let host, f.maxY > host.minY, f.minY < host.maxY {
            let l = min(abs(f.maxX - host.minX), abs(f.minX - host.minX))
            let r = min(abs(f.minX - host.maxX), abs(f.maxX - host.maxX))
            attach = min(l, r) < (follow ? 75 : 22)
            if attach {
                prefs.set(l < r, forKey: "left")
                prefs.set(max(0, min(1, (f.minY - host.minY) / max(1, host.height - f.height))), forKey: "height")
            }
        }
        prefs.set(!attach, forKey: "free")
        savePosition()
        place()
        pet.transitionTo("land")
    }

    private func savePosition() {
        position = window.frame.origin
        prefs.set(position!.x, forKey: "x")
        prefs.set(position!.y, forKey: "y")
    }

    func toggleFold() {
        hideBubble()
        pet.folded.toggle()
        pet.transitionTo(pet.folded ? nil : "entry")
        host = codexFrame()
        pet.toolTip = pet.folded ? "点按展开银铃 · 右键菜单" : "拖动调整位置 · 点底栏查看用量 · 右键菜单"
        place()
        pet.needsDisplay = true
    }

    private func placeBubble() {
        let f = window.frame, size = bubble.frame.size, area = screenArea(f)
        let y = f.maxY + size.height < area.maxY ? f.maxY : f.minY - size.height - 4
        bubble.setFrameOrigin(clamp(CGPoint(x: f.midX - size.width / 2, y: y), size: size, area: area))
    }

    func hideBubble() {
        guard !line.isEmpty else { return }
        line = ""
        bubble.orderOut(nil)
        refresh()
    }

    private func say(_ key: String) { speak(lines[key]?.randomElement() ?? "我在这里。") }
    private func speak(_ text: String) {
        line = text
        replyUntil = Date().addingTimeInterval(4.2)
        let label = NSTextField(wrappingLabelWithString: text)
        label.font = .systemFont(ofSize: 13, weight: .medium)
        label.alignment = .center
        label.textColor = NSColor(srgbRed: 0.23, green: 0.16, blue: 0.35, alpha: 1)
        label.preferredMaxLayoutWidth = 202
        let width = min(202, ceil(label.intrinsicContentSize.width) + 6)
        let size = label.cell!.cellSize(forBounds: NSRect(x: 0, y: 0, width: width, height: 200))
        let frame = NSRect(x: 0, y: 0, width: width + 30, height: ceil(size.height) + 22)
        let content = NSView(frame: frame)
        content.wantsLayer = true
        content.layer?.cornerRadius = 15
        content.layer?.backgroundColor = NSColor(srgbRed: 0.98, green: 0.96, blue: 1, alpha: 1).cgColor
        content.layer?.borderColor = NSColor(srgbRed: 0.77, green: 0.69, blue: 0.92, alpha: 1).cgColor
        content.layer?.borderWidth = 1.5
        label.frame = frame.insetBy(dx: 15, dy: 10)
        content.addSubview(label)
        bubble.setContentSize(frame.size)
        bubble.contentView = content
        placeBubble()
        bubble.orderFrontRegardless()
        refresh()
    }

    func tap(_ x: CGFloat, _ y: CGFloat, held: Bool, count: Int) {
        acknowledged = true
        if Date().timeIntervalSince(lastTap) > 0.6 { record("taps", increment: 1) }
        lastTap = Date()
        lastAwake = lastTap
        func react(_ key: String, _ action: String? = nil) {
            pet.transitionTo(nil)
            pet.trigger &+= 1
            pet.reaction = "tap_" + (action ?? key)
            say(key)
        }
        if count >= 3 { react("rapid") }
        else if held { react("pat", "hold") }
        else if pet.pose == .sleepy && !pet.previewingTyping { react("wake") }
        else if (state.phase == .tool || pet.previewingTyping) && y > 109 && x < 92 { react("laptop") }
        else if y > 121 { react("hand") }
        else if y < 36 && (66...112).contains(x) { react("curl") }
        else if y < 62 && (x < 61 || x > 115) { react("horn") }
        else if y < 102 && (x < 48 || x > 128) { react("ear") }
        else if y >= 81 { react("cheek", x < 90 ? "left_cheek" : "right_cheek") }
        else { react("head") }
    }

    private func record(_ name: String, increment: Int) {
        var entries = prefs.dictionary(forKey: name) as? [String: Int] ?? [:]
        entries[day, default: 0] += increment
        prefs.set(entries, forKey: name)
    }

    private func journal() {
        let taps = prefs.dictionary(forKey: "taps") as? [String: Int] ?? [:]
        let tasks = prefs.dictionary(forKey: "tasks") as? [String: Int] ?? [:]
        let days = Set(taps.keys).union(tasks.keys).sorted()
        let alert = NSAlert()
        alert.messageText = "陪伴手账 · 相伴 \(days.count) 天"
        let rows = days.suffix(7).reversed().map { "\($0)　互动 \(taps[$0] ?? 0) 次　完成 \(tasks[$0] ?? 0) 轮" }
        alert.informativeText = (rows.isEmpty ? "点一下银铃，记下第一次互动。" : rows.joined(separator: "\n")) + "\n\n留给自己的便签"
        let field = NSTextField(frame: NSRect(x: 0, y: 0, width: 318, height: 26))
        field.stringValue = prefs.string(forKey: "memo") ?? ""
        field.placeholderString = "仅保存在这台 Mac 上"
        alert.accessoryView = field
        alert.addButton(withTitle: "保存")
        alert.addButton(withTitle: "取消")
        inDialog = true
        NSApp.activate(ignoringOtherApps: true)
        if alert.runModal() == .alertFirstButtonReturn { prefs.set(String(field.stringValue.prefix(300)), forKey: "memo") }
        inDialog = false
    }

    private func usage() -> NSMenu {
        let menu = NSMenu()
        let counts = state.used.flatMap { n in state.capacity.map { "  (\(n) / \($0))" } } ?? ""
        let rows = [state.connection, "任务　\(state.phase.rawValue)", "上下文　\(state.percent)\(counts)",
                    "估算输出速度　\(state.rate)", "近 5 段请求平均，含推理和请求等待时间",
                    "5 小时剩余　\(state.limits[300]?.text ?? "—")", "每周剩余　\(state.limits[10080]?.text ?? "—")"]
        for row in rows { menu.addItem(withTitle: row, action: nil, keyEquivalent: "") }
        return menu
    }

    func showUsage() {
        acknowledged = true
        hideBubble()
        refresh()
        usage().popUp(positioning: nil, at: NSPoint(x: 0, y: 34 * scale), in: pet)
    }

    func makeMenu() -> NSMenu {
        let menu = NSMenu()
        @discardableResult func add(_ label: String, _ tag: Int, _ checked: Bool = false, to parent: NSMenu? = nil) -> NSMenuItem {
            let item = (parent ?? menu).addItem(withTitle: label, action: #selector(selectItem(_:)), keyEquivalent: "")
            item.tag = tag
            item.target = self
            item.state = checked ? .on : .off
            return item
        }
        let version = Bundle.main.object(forInfoDictionaryKey: "CFBundleShortVersionString") as? String ?? "开发版"
        let mode = CommandLine.arguments.contains("--session") ? "插件唤起" : "联合启动"
        menu.addItem(withTitle: "银铃 \(version) · \(mode)", action: nil, keyEquivalent: "")
        menu.addItem(.separator())
        add("用量与进度", 0).submenu = usage()
        add("陪伴手账…", 1)
        menu.addItem(.separator())
        if !pet.folded {
            add(follow ? "切为自由桌宠" : "跟随 Codex 窗口", 2)
            if follow { add(left ? "靠右停放" : "靠左停放", 3) }
            let sizes = NSMenu()
            for n in [75, 90, 100, 115, 130] { _ = add("\(n)%", n, prefs.integer(forKey: "size") == n, to: sizes) }
            add("桌宠大小", 0).submenu = sizes
            let preview = add("试播双手打字", 8)
            if !pet.canPreviewTyping { preview.action = nil; preview.isEnabled = false }
            _ = add("任务结束铃音", 4, prefs.bool(forKey: "sound"))
            _ = add("定时问候", 5, prefs.bool(forKey: "greet"))
        }
        _ = add(pet.folded ? "展开银铃" : "收起到窗边铃铛", 6)
        menu.addItem(.separator())
        _ = add("退出银铃", 7)
        return menu
    }
    func showMenu(_ event: NSEvent) {
        NSMenu.popUpContextMenu(makeMenu(), with: event, for: pet)
    }

    @objc private func selectItem(_ item: NSMenuItem) {
        switch item.tag {
        case 1: journal()
        case 2:
            savePosition()
            prefs.set(follow, forKey: "free")
            host = codexFrame()
        case 3: prefs.set(!left, forKey: "left")
        case 4: prefs.set(!prefs.bool(forKey: "sound"), forKey: "sound")
        case 5: prefs.set(!prefs.bool(forKey: "greet"), forKey: "greet")
        case 6: toggleFold()
        case 7:
            prefs.set(LocalBridge.hostKey(), forKey: "pausedHost")
            NSApp.terminate(nil)
        case 8: pet.previewTyping()
        case 75...130: prefs.set(item.tag, forKey: "size")
        default: break
        }
        place()
    }
}
