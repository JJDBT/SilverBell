import AppKit

enum Pose: Int { case waiting, computer, sad, cheering, happy, sleepy, medal = 7 }

final class PetView: NSView {
    weak var owner: Companion?
    var pose = Pose.waiting
    var label = "待机"
    var percent = "—"
    var phase = Phase.idle
    var folded = false
    var scale: CGFloat = 1
    var low = false
    private var start = CGPoint.zero
    private var origin = CGPoint.zero
    private var time: TimeInterval = 0
    private(set) var dragging = false
    private let sheets: [NSImage] = ["pet", "extra"].map { name in
        let image = NSImage(contentsOf: Bundle.main.url(forResource: name, withExtension: "png")!)!
        image.size = CGSize(width: 1254, height: 1254)
        return image
    }
    override func acceptsFirstMouse(for event: NSEvent?) -> Bool { true }
    override func draw(_ dirtyRect: NSRect) {
        NSColor.clear.setFill()
        bounds.fill(using: .copy)
        let transform = NSAffineTransform()
        transform.scale(by: scale)
        transform.concat()
        let background: NSColor
        switch phase {
        case .done: background = NSColor(srgbRed: 0.11, green: 0.35, blue: 0.34, alpha: 0.98)
        case .stopped: background = NSColor(srgbRed: 0.44, green: 0.2, blue: 0.3, alpha: 0.98)
        default: background = NSColor(srgbRed: 0.20, green: 0.17, blue: 0.31, alpha: 0.97)
        }
        let lavender = NSColor(srgbRed: 0.87, green: 0.81, blue: 1, alpha: 1)
        if folded {
            let circle = NSBezierPath(ovalIn: NSRect(x: 2, y: 2, width: 32, height: 32))
            background.setFill(); circle.fill()
            lavender.setStroke(); circle.lineWidth = 1.5; circle.stroke()
            let bell = NSImage(systemSymbolName: "bell.fill", accessibilityDescription: "展开银铃")
            let config = NSImage.SymbolConfiguration(paletteColors: [lavender])
            bell?.withSymbolConfiguration(config)?.draw(in: NSRect(x: 9, y: 9, width: 18, height: 18))
            return
        }
        // The existing sheets have four complete 627 px frames, indexed from top left.
        let k = pose.rawValue
        let source = NSRect(x: (k % 2) * 627, y: (1 - k % 4 / 2) * 627, width: 627, height: 627)
        NSGraphicsContext.current?.imageInterpolation = .high
        sheets[k / 4].draw(in: NSRect(x: 8, y: 29, width: 164, height: 164), from: source, operation: .sourceOver, fraction: 1)
        let pill = NSBezierPath(roundedRect: NSRect(x: 10, y: 2, width: 160, height: 28), xRadius: 14, yRadius: 14)
        background.setFill(); pill.fill()
        lavender.setStroke(); pill.lineWidth = 1.5; pill.stroke()
        let dot = NSBezierPath(ovalIn: NSRect(x: 21, y: 13, width: 6, height: 6))
        (low ? NSColor.systemOrange : phase.active ? NSColor.systemMint : lavender).setFill()
        dot.fill()
        func drawText(_ text: String, center: CGFloat, color: NSColor) {
            let a: [NSAttributedString.Key: Any] = [.foregroundColor: color, .font: NSFont.monospacedDigitSystemFont(ofSize: 12, weight: .semibold)]
            let s = text as NSString
            let size = s.size(withAttributes: a)
            s.draw(at: CGPoint(x: center - size.width / 2, y: 16 - size.height / 2), withAttributes: a)
        }
        drawText(label, center: 62, color: .white)
        lavender.withAlphaComponent(0.45).setFill()
        NSRect(x: 98, y: 10, width: 1, height: 12).fill()
        drawText(percent, center: 133, color: lavender)
    }

    override func mouseDown(with event: NSEvent) {
        if event.modifierFlags.contains(.control) { rightMouseDown(with: event); return }
        start = NSEvent.mouseLocation
        origin = window!.frame.origin
        time = event.timestamp
        dragging = false
    }
    override func mouseDragged(with event: NSEvent) {
        guard !folded else { return }
        let p = NSEvent.mouseLocation
        let dx = p.x - start.x, dy = p.y - start.y
        guard dragging || hypot(dx, dy) > 5 else { return }
        dragging = true
        owner?.hideBubble()
        window?.setFrameOrigin(CGPoint(x: origin.x + dx, y: origin.y + dy))
    }
    override func mouseUp(with event: NSEvent) {
        if dragging {
            dragging = false
            owner?.land()
        } else if folded { owner?.toggleFold() }
        else {
            let p = convert(event.locationInWindow, from: nil)
            if p.y < 32 * scale { owner?.showUsage() }
            else { owner?.tap(p.x / scale, 198 - p.y / scale, held: event.timestamp - time >= 0.5, count: event.clickCount) }
        }
    }
    override func rightMouseDown(with event: NSEvent) { owner?.showMenu(event) }
}

func codexFrame() -> CGRect? {
    let pids = Set(NSRunningApplication.runningApplications(withBundleIdentifier: "com.openai.codex").map(\.processIdentifier))
    guard !pids.isEmpty, let top = NSScreen.screens.first?.frame.maxY,
          let info = CGWindowListCopyWindowInfo([.optionOnScreenOnly, .excludeDesktopElements], kCGNullWindowID) as? [Object] else { return nil }
    for window in info {
        guard let pid = window[kCGWindowOwnerPID as String] as? Int32, pids.contains(pid),
              window[kCGWindowLayer as String] as? Int == 0,
              let bounds = window[kCGWindowBounds as String] as? [String: CGFloat],
              let x = bounds["X"], let y = bounds["Y"], let w = bounds["Width"], let h = bounds["Height"],
              w > 340, h > 240 else { continue }
        return CGRect(x: x, y: top - y - h, width: w, height: h)
    }
    return nil
}

func screenArea(_ rect: CGRect) -> CGRect {
    let screens = NSScreen.screens
    func overlap(_ screen: NSScreen) -> CGFloat {
        let intersection = screen.frame.intersection(rect)
        return intersection.width * intersection.height
    }
    return (screens.max { overlap($0) < overlap($1) } ?? NSScreen.main!).visibleFrame.insetBy(dx: 4, dy: 4)
}

func clamp(_ point: CGPoint, size: CGSize, area: CGRect) -> CGPoint {
    CGPoint(x: max(area.minX, min(point.x, area.maxX - size.width)),
            y: max(area.minY, min(point.y, area.maxY - size.height)))
}

func dockPoint(_ host: CGRect, size: CGSize, area: CGRect, left: Bool, height: Double, folded: Bool) -> CGPoint {
    let outside = left ? host.minX - size.width : host.maxX
    let inside = left ? host.minX + 6 : host.maxX - size.width - 6
    let fits = outside >= area.minX && outside + size.width <= area.maxX
    let x = fits && !folded ? outside : inside
    let y = folded ? host.minY + 56 : host.minY + (host.height - size.height) * height
    return clamp(CGPoint(x: x, y: y), size: size, area: area)
}
