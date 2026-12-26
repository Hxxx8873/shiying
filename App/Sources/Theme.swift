import AppKit
import SwiftUI

extension Color {
    init(hex: UInt32, opacity: Double = 1) {
        self.init(
            .sRGB,
            red: Double((hex >> 16) & 0xFF) / 255,
            green: Double((hex >> 8) & 0xFF) / 255,
            blue: Double(hex & 0xFF) / 255,
            opacity: opacity)
    }
}

enum Theme {
    static let accent = Color(hex: 0x39C5BB)
    static let accentHover = Color(hex: 0x4FD3C9)
    static let ink = Color(hex: 0xECF2F0)
    static let inkSecondary = Color(hex: 0x9DAFAA)
    static let inkTertiary = Color(hex: 0x6C7E79)
    static let danger = Color(hex: 0xF0958C)
    static let onAccent = Color(hex: 0x05211E)
    static let surface = Color(hex: 0x1D2322)
    static let controlFill = Color(hex: 0x252C2A)
    static let hairline = Color.white.opacity(0.075)
    static let backgroundTop = Color(hex: 0x191E1D)
    static let backgroundBottom = Color(hex: 0x141817)
}

struct AppBackground: View {
    var body: some View {
        LinearGradient(
            colors: [Theme.backgroundTop, Theme.backgroundBottom],
            startPoint: .top,
            endPoint: .bottom)
            .ignoresSafeArea()
    }
}

struct WindowConfigurator: NSViewRepresentable {
    func makeNSView(context: Context) -> NSView {
        let view = NSView()
        DispatchQueue.main.async {
            guard let window = view.window else { return }
            window.titlebarAppearsTransparent = true
            window.titleVisibility = .hidden
            window.isMovableByWindowBackground = true
            window.backgroundColor = NSColor(hex: 0x151918)
            window.minSize = NSSize(width: 760, height: 480)
            let layoutKey = "shiying.windowLayout.v2"
            if !UserDefaults.standard.bool(forKey: layoutKey) {
                UserDefaults.standard.set(true, forKey: layoutKey)
                window.setFrame(NSRect(x: 0, y: 0, width: 1040, height: 600), display: false)
                window.center()
            }
        }
        return view
    }

    func updateNSView(_ nsView: NSView, context: Context) {}
}

private extension NSColor {
    convenience init(hex: UInt32) {
        self.init(
            srgbRed: CGFloat((hex >> 16) & 0xFF) / 255,
            green: CGFloat((hex >> 8) & 0xFF) / 255,
            blue: CGFloat(hex & 0xFF) / 255,
            alpha: 1)
    }
}
