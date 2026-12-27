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

/// 同一套色板跟着系统外观走：白天是纸面，夜里是暗房。
/// 颜色用 NSColor 的动态 provider 生成，SwiftUI 会在 appearance 改变时自动重算。
private func adaptive(light: UInt32, dark: UInt32) -> Color {
    Color(nsColor: NSColor(name: nil) { appearance in
        let isDark = appearance.bestMatch(from: [.darkAqua, .aqua]) == .darkAqua
        return NSColor(hex: isDark ? dark : light)
    })
}

enum Theme {
    // 纸面 / 暗房
    static let canvas = adaptive(light: 0xF2EEE4, dark: 0x151310)
    static let sheet = adaptive(light: 0xFCFAF4, dark: 0x1D1A16)
    static let tint = adaptive(light: 0xEFE7D6, dark: 0x27231C)

    // 墨色
    static let ink = adaptive(light: 0x1F1C17, dark: 0xEDE6D8)
    static let inkSecondary = adaptive(light: 0x6B6558, dark: 0xA69D8B)
    static let inkTertiary = adaptive(light: 0x817967, dark: 0x8C8372)

    // 线
    static let hairline = adaptive(light: 0xE1DACA, dark: 0x2C2822)
    static let lineStrong = adaptive(light: 0xCFC5B1, dark: 0x3B352C)

    // 朱砂
    static let accent = adaptive(light: 0xC0452A, dark: 0xE2603C)
    static let accentHover = adaptive(light: 0xAB371F, dark: 0xEF7752)
    static let onAccent = adaptive(light: 0xFFF9F0, dark: 0x1B100B)
    static let danger = adaptive(light: 0xB23A22, dark: 0xF08D72)

    /// 印章上的字始终用米白，不受深色主题的 onAccent 影响。
    static let sealInk = Color(hex: 0xFFF6EC)
}

extension Font {
    /// 宋体标题：只用于少量强调，界面其余部分仍然用系统字体。
    static func songti(_ size: CGFloat, black: Bool = false) -> Font {
        .custom(black ? "STSongti-SC-Black" : "STSongti-SC-Bold", size: size)
    }

    static func monoLabel(_ size: CGFloat = 10.5, weight: Font.Weight = .medium) -> Font {
        .system(size: size, weight: weight, design: .monospaced)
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
            window.backgroundColor = NSColor(name: nil) { appearance in
                let isDark = appearance.bestMatch(from: [.darkAqua, .aqua]) == .darkAqua
                return NSColor(hex: isDark ? 0x151310 : 0xF2EEE4)
            }
            window.minSize = NSSize(width: 800, height: 560)
            let layoutKey = "shiying.windowLayout.v3"
            if !UserDefaults.standard.bool(forKey: layoutKey) {
                UserDefaults.standard.set(true, forKey: layoutKey)
                window.setFrame(NSRect(x: 0, y: 0, width: 1000, height: 660), display: false)
                window.center()
            }
        }
        return view
    }

    func updateNSView(_ nsView: NSView, context: Context) {}
}

extension NSColor {
    convenience init(hex: UInt32) {
        self.init(
            srgbRed: CGFloat((hex >> 16) & 0xFF) / 255,
            green: CGFloat((hex >> 8) & 0xFF) / 255,
            blue: CGFloat(hex & 0xFF) / 255,
            alpha: 1)
    }
}
