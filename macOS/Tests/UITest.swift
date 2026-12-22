import AppKit

@main
struct UITest {
    static func main() throws {
        let app = NSApplication.shared
        app.setActivationPolicy(.accessory)
        let out = URL(fileURLWithPath: CommandLine.arguments[1], isDirectory: true)
        let companion = Companion(home: out)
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
        companion.toggleFold()
        precondition(pet.folded && window.frame.width == 36 && !companion.bubble.isVisible)
        companion.toggleFold()
        precondition(!pet.folded && window.frame.height == 198)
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
