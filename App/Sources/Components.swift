import SwiftUI

struct PrimaryButtonStyle: ButtonStyle {
    var compact = false

    func makeBody(configuration: Configuration) -> some View {
        PrimaryButtonBody(configuration: configuration, compact: compact)
    }

    struct PrimaryButtonBody: View {
        let configuration: PrimaryButtonStyle.Configuration
        let compact: Bool
        @Environment(\.isEnabled) private var enabled
        @State private var hovering = false

        var body: some View {
            let shape = RoundedRectangle(cornerRadius: 7, style: .continuous)
            configuration.label
                .font(.system(size: compact ? 13 : 13.5, weight: .semibold))
                .foregroundStyle(Theme.onAccent)
                .padding(.horizontal, compact ? 14 : 16)
                .frame(height: compact ? 32 : 36)
                .background(shape.fill(hovering && enabled ? Theme.accentHover : Theme.accent))
                .opacity(enabled ? (configuration.isPressed ? 0.8 : 1) : 0.36)
                .animation(.easeOut(duration: 0.12), value: hovering)
                .onHover { hovering = $0 }
        }
    }
}

struct SecondaryButtonStyle: ButtonStyle {
    var compact = false

    func makeBody(configuration: Configuration) -> some View {
        SecondaryButtonBody(configuration: configuration, compact: compact)
    }

    struct SecondaryButtonBody: View {
        let configuration: SecondaryButtonStyle.Configuration
        let compact: Bool
        @Environment(\.isEnabled) private var enabled
        @State private var hovering = false

        var body: some View {
            let shape = RoundedRectangle(cornerRadius: 7, style: .continuous)
            configuration.label
                .font(.system(size: compact ? 13 : 13.5, weight: .medium))
                .foregroundStyle(hovering && enabled ? Theme.ink : Theme.ink.opacity(0.9))
                .padding(.horizontal, compact ? 13 : 15)
                .frame(height: compact ? 32 : 36)
                .background(shape.fill(Color.white.opacity(hovering && enabled ? 0.09 : 0.055)))
                .overlay(shape.stroke(Color.white.opacity(hovering && enabled ? 0.14 : 0.085), lineWidth: 1))
                .opacity(enabled ? (configuration.isPressed ? 0.75 : 1) : 0.4)
                .animation(.easeOut(duration: 0.12), value: hovering)
                .onHover { hovering = $0 }
        }
    }
}

struct TextButtonStyle: ButtonStyle {
    var tint: Color = Theme.inkSecondary
    var size: CGFloat = 12.5

    func makeBody(configuration: Configuration) -> some View {
        TextButtonBody(configuration: configuration, tint: tint, size: size)
    }

    struct TextButtonBody: View {
        let configuration: TextButtonStyle.Configuration
        let tint: Color
        let size: CGFloat
        @Environment(\.isEnabled) private var enabled
        @State private var hovering = false

        var body: some View {
            configuration.label
                .font(.system(size: size, weight: .medium))
                .foregroundStyle(hovering && enabled ? Theme.ink : tint)
                .padding(.horizontal, 7)
                .frame(height: 24)
                .background(
                    RoundedRectangle(cornerRadius: 6, style: .continuous)
                        .fill(Color.white.opacity(hovering && enabled ? 0.07 : 0)))
                .opacity(enabled ? (configuration.isPressed ? 0.7 : 1) : 0.4)
                .animation(.easeOut(duration: 0.12), value: hovering)
                .onHover { hovering = $0 }
        }
    }
}

struct IconButton: View {
    let systemName: String
    let help: String
    var tint: Color = Theme.inkSecondary
    let action: () -> Void
    @State private var hovering = false

    var body: some View {
        Button(action: action) {
            Image(systemName: systemName)
                .font(.system(size: 12.5, weight: .medium))
                .foregroundStyle(hovering ? Theme.ink : tint)
                .frame(width: 28, height: 28)
                .background(
                    RoundedRectangle(cornerRadius: 6, style: .continuous)
                        .fill(Color.white.opacity(hovering ? 0.07 : 0)))
        }
        .buttonStyle(.plain)
        .onHover { hovering = $0 }
        .help(help)
    }
}

extension String {
    var abbreviatingWithTilde: String {
        (self as NSString).abbreviatingWithTildeInPath
    }
}
