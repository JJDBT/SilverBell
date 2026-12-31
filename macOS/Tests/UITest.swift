import AppKit

private extension FramePlayer {
    func readySample(_ action: String, trigger: Int, ms: Int, fallback: Int) -> (NSImage?, Int) {
        _ = sample(action, trigger: trigger, ms: ms, fallback: fallback)
        waitForLoader()
        return sample(action, trigger: trigger, ms: ms, fallback: fallback)
    }
}

@main
struct UITest {
    static func main() throws {
        var lifetime = HostLifetime()
        precondition(lifetime.step(window: false) == .wait)
        precondition(lifetime.step(window: false, expired: true) == .quit)
        precondition(lifetime.step(window: true) == .show)
        precondition(lifetime.step(window: false) == .stay)
        precondition(lifetime.step(window: true) == .stay)
        for _ in 0..<5 { precondition(lifetime.step(window: false) == .stay) }
        precondition(lifetime.step(window: false) == .quit)
        print("OK · cold launch, transient absence, last window closed and startup timeout")
        let app = NSApplication.shared
        app.setActivationPolicy(.accessory)
        let out = URL(fileURLWithPath: CommandLine.arguments[1], isDirectory: true)
        let root = out.appendingPathComponent(UUID().uuidString).resolvingSymlinksInPath()
        try FileManager.default.createDirectory(at: root, withIntermediateDirectories: true)
        defer { try? FileManager.default.removeItem(at: root) }
        let fixture = try Data(contentsOf: URL(fileURLWithPath: "../fixtures/frames.json"))
        let pack = try JSONSerialization.jsonObject(with: fixture) as! Object
        for (name, raw) in pack["files"] as! [String:String] {
            try Data(base64Encoded: raw)!.write(to: root.appendingPathComponent(name))
        }
        try JSONSerialization.data(withJSONObject: pack["manifest"]!).write(to: root.appendingPathComponent("manifest.json"))
        let player = FramePlayer(root: root)
        precondition(player.animated && player.hasOnce("done"), "manifest did not register clips")
        precondition(player.sample("done", trigger: 1, ms: 0, fallback: 0).0 == nil)
        player.cancel()
        precondition(player.sample("work", trigger: 0, ms: 0, fallback: 0).0 == nil)
        let a = player.readySample("work", trigger: 0, ms: 0, fallback: 0).0
        let b = player.readySample("work", trigger: 0, ms: 30, fallback: 0).0
        precondition(a != nil && b != nil && a !== b)
        precondition(player.readySample("work", trigger: 0, ms: 100, fallback: 0).0 === a)
        precondition(player.readySample("done", trigger: 0, ms: 120, fallback: 0).0 != nil)
        precondition(player.playingOnce("done", trigger: 0, ms: 219))
        precondition(player.readySample("done", trigger: 0, ms: 220, fallback: 0).0 == nil)
        precondition(player.endedOnce("done", trigger: 0, ms: 220))
        precondition(!player.endedOnce("done", trigger: 1, ms: 220))
        precondition(player.readySample("done", trigger: 1, ms: 225, fallback: 0).0 != nil)
        let timeline = FramePlayer(root: root)
        for row in pack["timeline"] as! [[Any]] {
            let (image, pose) = timeline.readySample(row[0] as! String, trigger: row[1] as! Int, ms: row[2] as! Int, fallback: 0)
            let name = row[3] as! String
            let expected = name == "a" ? a : b
            precondition(pose == 1 && (name == "fallback" ? image == nil : image?.tiffRepresentation == expected?.tiffRepresentation))
        }
        let manifest = root.appendingPathComponent("manifest.json")
        let valid = (pack["manifest"] as! Object)["clips"] as! Object
        func load(_ rows: [Object]) throws -> FramePlayer {
            var clips = valid
            clips["work"] = ["fallback":"work", "loop":true, "frames":rows] as Object
            try JSONSerialization.data(withJSONObject: ["version":1, "clips":clips] as Object).write(to: manifest)
            return FramePlayer(root: root)
        }
        let firstRow: Object = ["file":"a.png","ms":30]
        for invalid in pack["invalidFrames"] as! [Object] {
            let test = try load([firstRow, invalid])
            let sample = test.readySample("work", trigger: 0, ms: 0, fallback: 0)
            precondition(sample.0 == nil && sample.1 == 1)
            precondition(test.readySample("done", trigger: 0, ms: 1, fallback: 0).0 != nil)
        }
        weak var released: NSImage?
        try autoreleasepool {
            let repeated = try load(Array(repeating: firstRow, count: 600))
            let frame = repeated.readySample("work", trigger: 0, ms: 0, fallback: 0).0
            precondition(frame != nil && repeated.readySample("work", trigger: 0, ms: 17999, fallback: 0).0 === frame)
            released = frame
        }
        precondition(released == nil)
        let groups = pack["poses"] as! [[Any]]
        var allClips = Object()
        for group in groups {
            for name in group.dropFirst(2) {
                allClips[name as! String] = ["fallback":group[0], "loop":false, "frames":[firstRow]] as Object
            }
        }
        try JSONSerialization.data(withJSONObject: ["version":1,"clips":allClips] as Object).write(to: manifest)
        let allActions = FramePlayer(root: root)
        for group in groups {
            for name in group.dropFirst(2) {
                let action = name as! String
                precondition(allActions.readySample(action, trigger: 0, ms: 0, fallback: -1).0 != nil)
                let end = allActions.readySample(action, trigger: 0, ms: 30, fallback: -1)
                precondition(end.0 == nil && end.1 == (group[1] as! Int))
            }
        }
        // 24 x 12 MiB logical canvases. The first and last clips must both remain accessible.
        // Require RGBA8 even on hosts that palette-optimize NSBitmapImageRep exports.
        let large = try Data(contentsOf: out.appendingPathComponent("rgba-512.png"))
        precondition(large[24] == 8 && large[25] == 6)
        try large.write(to: root.appendingPathComponent("large.png"))
        let rows: [Object] = Array(repeating: ["file":"large.png", "ms":42], count: 12)
        let many = allClips.mapValues { _ in ["fallback":"idle", "loop":false, "frames":rows] as Object }
        try JSONSerialization.data(withJSONObject: ["version":1,"clips":many] as Object).write(to: manifest)
        let bounded = FramePlayer(root: root)
        for name in many.keys {
            let sample = bounded.readySample(name, trigger: 1, ms: 9000, fallback: -1)
            precondition(sample.0?.size == NSSize(width: 512, height: 512), "512px load failed: \(name), cell \(sample.1)")
            precondition(bounded.readySample(name, trigger: 1, ms: 9504, fallback: -1).0 == nil)
        }
        bounded.cancel()
        let gesture: Object = ["fallback":"happy", "loop":false, "frames":Array(repeating:firstRow, count:100)]
        try JSONSerialization.data(withJSONObject: ["version":1, "clips":["tap_head":gesture, "done":gesture]] as Object).write(to: manifest)
        let short = FramePlayer(root: root)
        for (action, duration) in [("tap_head", 1000), ("done", 2000)] {
            _ = short.sample(action, trigger: 1, ms: 10, fallback: 0)
            precondition(short.readySample(action, trigger: 1, ms: duration + 9, fallback: 0).0 != nil)
            precondition(short.endedOnce(action, trigger: 1, ms: duration + 10))
        }
        try JSONSerialization.data(withJSONObject: pack["manifest"]!).write(to: manifest)
        try Data([0]).write(to: root.appendingPathComponent("b.png"))
        let bad = FramePlayer(root: root).readySample("work", trigger: 0, ms: 0, fallback: 0)
        precondition(bad.0 == nil && bad.1 == 1)
        let first = NSImage(size: NSSize(width: 2, height: 2))
        let last = NSImage(size: first.size)
        let loop = FramePlayer.Clip(pictures: [first, last], ends: [30, 100], loop: true)
        precondition(loop.at(0) === first && loop.at(29) === first && loop.at(30) === last)
        precondition(loop.at(99) === last && loop.at(100) === first)
        precondition(FramePlayer.Clip(pictures: [first], ends: [100], loop: false).at(100) == nil)
        if ProcessInfo.processInfo.environment["SILVERBELL_PACK"] != nil {
            let folder = FramePlayer.location!
            let data = try Data(contentsOf: folder.appendingPathComponent("manifest.json"))
            let manifest = try JSONSerialization.jsonObject(with: data) as! Object
            let clips = manifest["clips"] as! [String:Object]
            let runtime = FramePlayer(root: folder)
            precondition(runtime.animated && clips.count == 23)
            var frameCount = 0
            for name in clips.keys.sorted() {
                autoreleasepool {
                    let clip = clips[name]!
                    let rows = clip["frames"] as! [Object]
                    var ms = 0
                    var ids = Set<ObjectIdentifier>()
                    let first = runtime.readySample(name, trigger: 1, ms: 0, fallback: -1).0
                    precondition(first != nil, "Runtime decode failed for \(name)")
                    for row in rows {
                        let picture = runtime.sample(name, trigger: 1, ms: ms, fallback: -1).0
                        precondition(picture != nil && picture?.size == first?.size, "Unexpected fallback \(name) \(ms)")
                        ids.insert(ObjectIdentifier(picture!))
                        ms += row["ms"] as! Int
                        frameCount += 1
                    }
                    let end = runtime.sample(name, trigger: 1, ms: ms, fallback: -1).0
                    precondition(ids.count > 1 && ((clip["loop"] as! Bool) ? end === first : end == nil), "Bad boundary \(name)")
                    precondition(runtime.sample(name, trigger: 2, ms: ms + 1, fallback: -1).0 === first)
                }
            }
            let work = clips["work"]!["frames"] as! [Object]
            let tap = clips["tap_laptop"]!["frames"] as! [Object]
            precondition(frameCount == 1313 && work.count == 136 && tap.count == 23)
            precondition(work.enumerated().allSatisfy { i, f in
                (f["file"] as? String) == String(format: "typing/%04d.png", i)
            })
            precondition(tap.enumerated().allSatisfy { i, f in
                (f["file"] as? String) == String(format: "typing/%04d.png", i + 85)
            })
            precondition(work.reduce(0) { $0 + ($1["ms"] as! Int) } == 4533)
            precondition(tap.reduce(0) { $0 + ($1["ms"] as! Int) } == 750)
            runtime.cancel()
            print("OK · all 23 bundled actions, 1313 frames, two-hand typing and laptop tap, loop, stop and retrigger")
        }
        let companion = Companion(home: root)
        companion.applicationDidFinishLaunching(Notification(name: NSApplication.didFinishLaunchingNotification))
        let window = companion.window
        let pet = companion.pet
        print("Codex:", codexFrame() as Any, "Pet:", window.frame, pet.bounds, window.isVisible,window.canBecomeKey); fflush(stdout)
        precondition(window.isVisible && pet.bounds.width == 180 && pet.bounds.height == 198)
        precondition(!window.canBecomeKey && !window.isOpaque)
        if !NSRunningApplication.runningApplications(withBundleIdentifier: "com.openai.codex").isEmpty, codexFrame() == nil {
            print("Codex has no detectable on-screen window")
        }
        companion.tap(80, 40, held: false, count: 1)
        precondition(companion.bubble.isVisible && pet.pose == .happy)
        print("Bubble:", companion.bubble.frame)
        let tapped = pet.trigger
        companion.tap(80, 40, held: false, count: 3)
        precondition(pet.trigger != tapped && pet.testAction == "tap_rapid")
        companion.tap(80, 40, held: true, count: 1)
        precondition(pet.testAction == "tap_hold")
        companion.toggleFold()
        precondition(pet.folded && window.frame.width == 36 && !companion.bubble.isVisible)
        companion.toggleFold()
        precondition(!pet.folded && window.frame.height == 198)
        let menu = companion.makeMenu()
        let version = Bundle.main.object(forInfoDictionaryKey: "CFBundleShortVersionString") as! String
        precondition(menu.items.first!.title.contains(version + " · 联合启动"))
        let index = menu.items.firstIndex(where: { $0.tag == 8 })!
        if ProcessInfo.processInfo.environment["SILVERBELL_PACK"] != nil {
            let label = pet.label
            let phase = pet.phase
            menu.performActionForItem(at: index)
            precondition(pet.testAction == "work" && pet.previewingTyping)
            pet.preparePreview()
            pet.testPreviewTick(0)
            pet.testPreviewTick(4532)
            precondition(pet.previewingTyping)
            pet.testPreviewTick(4533)
            precondition(!pet.previewingTyping && pet.label == label && pet.phase == phase)
            menu.performActionForItem(at: index)
            companion.toggleFold()
            precondition(!pet.previewingTyping && pet.folded)
            companion.toggleFold()
            menu.performActionForItem(at: index)
            precondition(pet.previewingTyping)
            print("OK · menu version, entry, one typing loop, no task change, fold and replay")
        } else {
            precondition(!menu.items[index].isEnabled)
        }
        let started = Date()
        companion.update(Snapshot(id: "A", phase: .thinking, changed: started))
        precondition(!pet.previewingTyping)
        let generation = pet.trigger
        companion.update(Snapshot(id: "A", phase: .thinking, changed: started))
        precondition(pet.trigger == generation)
        companion.update(Snapshot(id: "A", phase: .thinking, changed: started.addingTimeInterval(1)))
        precondition(pet.trigger != generation)
        companion.toggleFold()
        companion.update(Snapshot(id: "A", phase: .done, changed: started.addingTimeInterval(2)))
        precondition(pet.folded && pet.phase == .done && !companion.bubble.isVisible)
        companion.finishAnimation()
        precondition(pet.phase == .done && pet.pose == .waiting && pet.label == "已完成")
        companion.update(Snapshot(id: "B", phase: .thinking, changed: started))
        precondition(pet.phase == .thinking)
        companion.update(Snapshot(id: "A", phase: .done, changed: started.addingTimeInterval(2)))
        precondition(pet.phase == .idle && !companion.bubble.isVisible)
        companion.update(Snapshot(id: "A", phase: .thinking, changed: started.addingTimeInterval(3)))
        companion.update(Snapshot(id: "A", phase: .stopped, changed: started.addingTimeInterval(4)))
        precondition(pet.phase == .stopped)
        companion.toggleFold()
        let states: [(Phase, Pose, String)] = [(.idle, .waiting, "待机"), (.thinking, .waiting, "思考中"),
            (.tool, .computer, "执行中"), (.done, .cheering, "已完成"), (.stopped, .sad, "已中止"),
            (.idle, .happy, "待机"), (.idle, .sleepy, "待机"), (.done, .medal, "已完成")]
        for factor in [1.0, 1.5] {
            let w = Int(180 * factor), h = Int(198 * factor)
            let bitmap = NSBitmapImageRep(bitmapDataPlanes: nil, pixelsWide: 4*w, pixelsHigh: 4*h, bitsPerSample: 8,
                samplesPerPixel: 4, hasAlpha: true, isPlanar: false, colorSpaceName: .deviceRGB, bytesPerRow: 0, bitsPerPixel: 0)!
            NSGraphicsContext.saveGraphicsState()
            NSGraphicsContext.current = NSGraphicsContext(bitmapImageRep: bitmap)
            for (index, state) in (states + states).enumerated() {
                pet.phase = state.0; pet.pose = state.1; pet.label = state.2; pet.percent = "23.6%"
                pet.preparePreview()
                NSGraphicsContext.saveGraphicsState()
                let transform = NSAffineTransform()
                transform.translateX(by: CGFloat(index % 4 * w), yBy: CGFloat((3 - index / 4) * h))
                transform.scale(by: factor)
                transform.concat()
                pet.draw(pet.bounds)
                (index < 8 ? NSColor.white : NSColor(white: 0.1, alpha: 1)).setFill()
                pet.bounds.fill(using: .destinationOver)
                NSGraphicsContext.restoreGraphicsState()
            }
            NSGraphicsContext.restoreGraphicsState()
            try bitmap.representation(using: .png, properties: [:])!.write(to: out.appendingPathComponent("preview-\(w).png"))
        }
        print("OK · panel, tap, bubble, fold/restore, 8 displays at two scales")
    }
}
