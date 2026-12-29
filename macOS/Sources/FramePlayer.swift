import AppKit
import ImageIO

// Same monotonic clock and whole-canvas contract as the Windows v1 manifest.
final class FramePlayer {
    struct Clip {
        let pictures: [NSImage]
        let ends: [Int]
        let loop: Bool
        func at(_ ms: Int) -> NSImage? {
            guard let total = ends.last, loop || ms < total else { return nil }
            let offset = max(ms, 0) % total
            guard let i = ends.firstIndex(where: { $0 > offset }) else { return nil }
            return pictures[i]
        }
    }
    private struct Entry: Decodable {
        struct Row: Decodable { let file: String; let ms: Int }
        let startMs: Int?
        let playMs: Int?
        let frames: [Row]
        let loop: Bool
    }
    // UI owns the event clock. A single serial worker owns in-flight pixels.
    private let root: URL?
    private var entries = [String: Entry]()
    private let worker = DispatchQueue(label: "SilverBell.frames", qos: .userInitiated)
    private let lock = NSLock()
    private var failed = Set<String>()
    private var active: Clip?
    private var poster: NSImage?
    private var windows = [String:Int]()
    private static func limit(_ action: String) -> Int? {
        switch action {
        case "done": return 2000
        case "entry", "tap_rapid", "tap_wake": return 1200
        case "land": return 667
        default: return action.hasPrefix("tap_") ? 1000 : nil
        }
    }
    private var generation = 0
    private var started = false
    private var poses = [String: Int]()
    private var key = ""
    private var start = 0
    private var serial = -1
    private static let actions = Set("idle work low stopped done happy night medal thinking entry sleep drag land tap_head tap_horn tap_curl tap_hold tap_ear tap_left_cheek tap_right_cheek tap_hand tap_rapid tap_wake tap_laptop".split(separator: " ").map(String.init))
    private static let cells = ["idle":0,"work":1,"low":2,"done":3,"happy":4,"sleep":5,"medal":7]
    var animated: Bool { !entries.isEmpty }
    static var location: URL? {
        #if !SILVER_TEST
        let env = ProcessInfo.processInfo.environment
        if let path = env["SILVERBELL_ANIMATIONS"], !path.isEmpty {
            return path.hasPrefix("/") ? URL(fileURLWithPath: path) : nil
        }
        // A full build owns its animation set. Retain local assets for development builds.
        if let bundle = Bundle.main.resourceURL?.appendingPathComponent("animations"),
           FileManager.default.fileExists(atPath: bundle.appendingPathComponent("manifest.json").path) { return bundle }
        let base = FileManager.default.urls(for: .applicationSupportDirectory, in: .userDomainMask).first
        if let folder = base?.appendingPathComponent("SilverBell/animations/v1"),
           FileManager.default.fileExists(atPath: folder.appendingPathComponent("manifest.json").path) { return folder }
        #endif
        return Bundle.main.resourceURL?.appendingPathComponent("animations")
    }

    private static func bytes(_ url: URL, maxSize: Int) -> Data? {
        guard let attrs = try? url.resourceValues(forKeys: [.isRegularFileKey, .fileSizeKey]),
              let file = try? FileManager.default.attributesOfItem(atPath: url.path),
              (file[.referenceCount] as? NSNumber)?.intValue == 1,
              attrs.isRegularFile == true, let size = attrs.fileSize, size <= maxSize,
              url.resolvingSymlinksInPath().path == url.standardizedFileURL.path else { return nil }
        return try? Data(contentsOf: url)
    }
    init(root: URL?) {
        self.root = root
        guard let root, let data = Self.bytes(root.appendingPathComponent("manifest.json"), maxSize: 262144),
              let doc = try? JSONSerialization.jsonObject(with: data) as? Object,
              let version = doc["version"] as? NSNumber, CFGetTypeID(version) != CFBooleanGetTypeID(), version == 1,
              let clips = doc["clips"] as? Object, clips.count <= 64 else { return }
        for (action, value) in clips where Self.actions.contains(action) {
            guard let fields = value as? Object, let name = fields["fallback"] as? String, let cell = Self.cells[name] else { continue }
            poses[action] = cell
            guard let json = try? JSONSerialization.data(withJSONObject: fields),
                  let entry = try? JSONDecoder().decode(Entry.self, from: json),
                  (1...600).contains(entry.frames.count) else { continue }
            if entry.frames.allSatisfy({ row in
                (1...60000).contains(row.ms) && row.file.utf8.count <= 128 &&
                row.file.range(of: #"\A(?:[a-zA-Z0-9_-]+/)*[a-zA-Z0-9_-]+\.png\z"#, options: .regularExpression) != nil
            }) {
                if !entry.loop, let limit = Self.limit(action) {
                    let length = entry.frames.reduce(0) { $0 + $1.ms }
                    let offset = entry.startMs ?? 0, span = entry.playMs ?? limit
                    guard (0..<length).contains(offset), (1...limit).contains(span) else { continue }
                    windows[action] = min(span, length - offset)
                }
                entries[action] = entry
            }
        }
    }
    private func current(_ ticket: Int) -> Bool {
        lock.lock(); defer { lock.unlock() }
        return generation == ticket
    }
    private func load(_ entry: Entry, _ ticket: Int) -> Clip? {
        guard let root else { return nil }
        var images = [NSImage](), ends = [Int]()
        var decoded = [String:NSImage]()
        let maxFrame = (192 * 1024 * 1024) / entry.frames.count
        for row in entry.frames {
            guard current(ticket) else { return nil }
            if decoded[row.file] == nil {
                decoded[row.file] = autoreleasepool {
                    Self.bytes(root.appendingPathComponent(row.file), maxSize: 8388608)
                        .flatMap { Self.decode($0, remaining: maxFrame) }
                }
            }
            guard let image = decoded[row.file], images.first == nil || images.first?.size == image.size else { return nil }
            let offset = entry.loop ? 0 : (entry.startMs ?? 0)
            let begin = ends.last ?? 0
            if begin <= offset && offset < begin + row.ms {
                lock.lock()
                if generation == ticket { poster = image }
                lock.unlock()
            }
            images.append(image)
            ends.append((ends.last ?? 0) + row.ms)
        }
        return Clip(pictures: images, ends: ends, loop: entry.loop)
    }
    private func request(_ name: String, ticket: Int, previous: Clip?) {
        // Drain the previous clip on the same queue before allocating its replacement.
        if let old = previous { worker.async { withExtendedLifetime(old) {} } }
        worker.async { [weak self] in
            guard let self, self.current(ticket), let entry = self.entries[name] else { return }
            let result = autoreleasepool { self.load(entry, ticket) }
            self.lock.lock(); defer { self.lock.unlock() }
            guard self.generation == ticket else { return }
            self.poster = nil
            self.active = result
            if result == nil { self.failed.insert(name) }
        }
    }
    #if SILVER_TEST
    func waitForLoader() { worker.sync {} }
    #endif
    func cancel() {
        lock.lock(); defer { lock.unlock() }
        generation &+= 1
        key = ""
        active = nil
        poster = nil
        started = false
    }
    func pending(_ action: String) -> Bool {
        lock.lock(); defer { lock.unlock() }
        return action == key && entries[action] != nil && !failed.contains(action) && active == nil
    }
    var canPreviewTyping: Bool {
        lock.lock(); defer { lock.unlock() }
        return entries["work"] != nil && !failed.contains("work")
    }
    func previewEnded(trigger: Int, ms: Int) -> Bool {
        lock.lock(); defer { lock.unlock() }
        if failed.contains("work") { return true }
        guard key == "work", serial == trigger, started, let end = active?.ends.last else { return false }
        return ms - start >= end
    }
    func hasOnce(_ action: String) -> Bool {
        lock.lock(); defer { lock.unlock() }
        return entries[action]?.loop == false && !failed.contains(action)
    }
    func endedOnce(_ action: String, trigger: Int, ms: Int) -> Bool {
        lock.lock(); defer { lock.unlock() }
        guard key == action, trigger == serial, started, entries[action]?.loop == false,
              let end = windows[action] ?? active?.ends.last else { return false }
        return ms - start >= end
    }
    func playingOnce(_ action: String, trigger: Int, ms: Int) -> Bool {
        lock.lock(); defer { lock.unlock() }
        guard action == key, trigger == serial, entries[action]?.loop == false, !failed.contains(action) else { return false }
        return !started || ms - start < (windows[action] ?? active?.ends.last ?? 0)
    }
    private static let crcTable: [UInt32] = (0..<256).map { index in
        var word = UInt32(index)
        for _ in 0..<8 {
            word = (word >> 1) ^ ((word & 1) == 1 ? 0xedb88320 : 0)
        }
        return word
    }
    private static func decode(_ png: Data, remaining: Int) -> NSImage? {
        guard png.count >= 57, png.prefix(8).elementsEqual([137,80,78,71,13,10,26,10]),
              png[24] == 8, png[25] == 6 else { return nil }
        var i = 8
        while i <= png.count - 12 {
            let length = png[i..<(i+4)].reduce(0) { $0 * 256 + Int($1) }
            guard length <= png.count - i - 12, !png[(i+4)..<(i+8)].elementsEqual("acTL".utf8) else { return nil }
            let end = i + length + 8
            var crc = UInt32.max
            for byte in png[(i+4)..<end] {
                crc = (crc >> 8) ^ crcTable[Int((crc ^ UInt32(byte)) & 255)]
            }
            let expected = png[end..<(end+4)].reduce(UInt32(0)) { ($0 << 8) | UInt32($1) }
            guard ~crc == expected else { return nil }
            i += length + 12
        }
        guard i == png.count, png.suffix(8).elementsEqual([73,69,78,68,174,66,96,130]),
              let src = CGImageSourceCreateWithData(png as CFData, nil), CGImageSourceGetCount(src) == 1,
              let props = CGImageSourceCopyPropertiesAtIndex(src, 0, nil) as? [CFString:Any],
              let w = props[kCGImagePropertyPixelWidth] as? Int, let h = props[kCGImagePropertyPixelHeight] as? Int,
              (1...2048).contains(w), (1...2048).contains(h), 4*w*h <= remaining,
              let cg = CGImageSourceCreateImageAtIndex(src, 0, nil), CGImageSourceGetStatusAtIndex(src, 0).rawValue == 0,
              let context = CGContext(data: nil, width: w, height: h, bitsPerComponent: 8, bytesPerRow: 4*w,
                                      space: CGColorSpaceCreateDeviceRGB(), bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue | CGBitmapInfo.byteOrder32Big.rawValue),
              let pixels = context.data?.assumingMemoryBound(to: UInt8.self) else { return nil }
        context.draw(cg, in: CGRect(x: 0, y: 0, width: w, height: h))
        let alpha = stride(from: 3, to: 4*w*h, by: 4)
        guard alpha.contains(where: { pixels[$0] == 0 }), alpha.contains(where: { pixels[$0] > 0 }),
              let complete = context.makeImage() else { return nil }
        return NSImage(cgImage: complete, size: NSSize(width: w, height: h))
    }
    func sample(_ action: String, trigger: Int, ms: Int, fallback: Int) -> (NSImage?, Int) {
        lock.lock(); defer { lock.unlock() }
        if key != action {
            generation &+= 1
            key = action
            started = false
            let old = active
            active = nil
            poster = nil
            if !failed.contains(action) { request(action, ticket: generation, previous: old) }
        }
        if serial != trigger || ms < start { started = false }
        serial = trigger
        if !started && (active != nil || windows[action] != nil) { start = ms; started = true }
        let pose = poses[action] ?? fallback
        if let span = windows[action] {
            guard ms - start < span else { return (nil, pose) }
            let offset = entries[action]?.startMs ?? 0
            return (active?.at(ms - start + offset) ?? poster, pose)
        }
        return (active == nil ? poster : active?.at(ms - start), pose)
    }
}
