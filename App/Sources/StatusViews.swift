import ShiYingCore
import SwiftUI

struct PhaseView: View {
    @ObservedObject var model: AppModel

    var body: some View {
        switch model.phase {
        case .idle:
            RecentPanel(model: model)
        case .resolving(let message):
            ResolvingPanel(message: message)
        case .downloading(let video, let stream, let progress):
            DownloadingPanel(video: video, stream: stream, progress: progress, onCancel: { model.cancel() })
        case .success(let record):
            SuccessPanel(
                record: record,
                onReveal: { model.reveal(record) },
                onOpen: { model.open(record) },
                onAnother: { model.reset() })
        case .failure(let message):
            FailurePanel(message: message, onRetry: { model.retry() }, onReset: { model.reset() })
        }
    }
}

extension AppModel.Phase {
    var stage: Int {
        switch self {
        case .idle: return 0
        case .resolving: return 1
        case .downloading: return 2
        case .success: return 3
        case .failure: return 4
        }
    }
}

private struct PanelBackground: ViewModifier {
    var fill: Color = Theme.surface
    var stroke: Color = Theme.hairline

    func body(content: Content) -> some View {
        content
            .background(RoundedRectangle(cornerRadius: 12, style: .continuous).fill(fill))
            .overlay(RoundedRectangle(cornerRadius: 12, style: .continuous).stroke(stroke, lineWidth: 1))
    }
}

extension View {
    fileprivate func panel(fill: Color = Theme.surface, stroke: Color = Theme.hairline) -> some View {
        modifier(PanelBackground(fill: fill, stroke: stroke))
    }
}

struct RecentPanel: View {
    @ObservedObject var model: AppModel

    var body: some View {
        VStack(alignment: .leading, spacing: 8) {
            HStack(spacing: 6) {
                Text("最近下载")
                    .font(.system(size: 12.5, weight: .semibold))
                    .foregroundStyle(Theme.inkSecondary)
                if !model.recent.isEmpty {
                    Text("\(model.recent.count)")
                        .font(.system(size: 11))
                        .monospacedDigit()
                        .foregroundStyle(Theme.inkTertiary)
                }
                Spacer()
                if !model.recent.isEmpty {
                    Button("清空记录") {
                        model.clearRecent()
                    }
                    .buttonStyle(TextButtonStyle(tint: Theme.inkTertiary, size: 12))
                }
            }
            .padding(.horizontal, 2)

            if model.recent.isEmpty {
                HStack(alignment: .top, spacing: 12) {
                    Image(systemName: "arrow.down.to.line")
                        .font(.system(size: 14, weight: .medium))
                        .foregroundStyle(Theme.inkTertiary)
                        .frame(width: 20, height: 20)
                    VStack(alignment: .leading, spacing: 4) {
                        Text("还没有下载记录")
                            .font(.system(size: 13, weight: .medium))
                            .foregroundStyle(Theme.ink)
                        Text("在抖音点「分享」→「复制链接」，回到这里粘贴即可开始。")
                            .font(.system(size: 12))
                            .foregroundStyle(Theme.inkTertiary)
                            .fixedSize(horizontal: false, vertical: true)
                    }
                    Spacer(minLength: 0)
                }
                .padding(18)
                .frame(maxWidth: .infinity, alignment: .leading)
                .panel()
            } else {
                VStack(spacing: 0) {
                    ForEach(Array(model.recent.enumerated()), id: \.element.id) { index, record in
                        RecentRow(
                            record: record,
                            onReveal: { model.reveal(record) },
                            onOpen: { model.open(record) })
                        if index < model.recent.count - 1 {
                            Rectangle()
                                .fill(Theme.hairline)
                                .frame(height: 1)
                                .padding(.leading, 50)
                        }
                    }
                }
                .panel()
            }
        }
    }
}

struct RecentRow: View {
    let record: DownloadRecord
    let onReveal: () -> Void
    let onOpen: () -> Void

    @State private var hovering = false

    var body: some View {
        HStack(spacing: 11) {
            Image(systemName: "play.fill")
                .font(.system(size: 10, weight: .semibold))
                .foregroundStyle(Theme.inkSecondary)
                .frame(width: 28, height: 28)
                .background(
                    RoundedRectangle(cornerRadius: 6, style: .continuous)
                        .fill(Theme.controlFill))

            VStack(alignment: .leading, spacing: 2) {
                Text(record.fileName)
                    .font(.system(size: 13, weight: .medium))
                    .foregroundStyle(Theme.ink)
                    .lineLimit(1)
                    .truncationMode(.middle)
                Text("\(record.author) · \(record.durationText) · \(Formatting.bytes(record.sizeBytes)) · \(Self.relative(record.date))")
                    .font(.system(size: 11.5))
                    .foregroundStyle(Theme.inkTertiary)
                    .lineLimit(1)
            }
            Spacer(minLength: 8)
            HStack(spacing: 2) {
                IconButton(systemName: "play.fill", help: "打开视频", action: onOpen)
                IconButton(systemName: "folder", help: "在访达中显示", action: onReveal)
            }
            .opacity(hovering ? 1 : 0.6)
        }
        .padding(.horizontal, 12)
        .padding(.vertical, 10)
        .background(Color.white.opacity(hovering ? 0.025 : 0))
        .onHover { hovering = $0 }
    }

    static func relative(_ date: Date) -> String {
        let formatter = RelativeDateTimeFormatter()
        formatter.locale = Locale(identifier: "zh_CN")
        formatter.unitsStyle = .short
        return formatter.localizedString(for: date, relativeTo: Date())
    }
}

struct ResolvingPanel: View {
    let message: String

    var body: some View {
        HStack(spacing: 12) {
            ProgressView()
                .controlSize(.small)
                .tint(Theme.accent)
            VStack(alignment: .leading, spacing: 2) {
                Text(message)
                    .font(.system(size: 13.5, weight: .medium))
                    .foregroundStyle(Theme.ink)
                Text("正在获取作品信息与可选画质")
                    .font(.system(size: 12))
                    .foregroundStyle(Theme.inkTertiary)
            }
            Spacer(minLength: 0)
        }
        .padding(16)
        .panel()
    }
}

struct ProgressTrack: View {
    let progress: Double

    var body: some View {
        GeometryReader { geo in
            let width = geo.size.width
            let clamped = min(max(progress, 0), 1)
            ZStack(alignment: .leading) {
                Capsule(style: .continuous)
                    .fill(Color.white.opacity(0.08))
                Capsule(style: .continuous)
                    .fill(Theme.accent)
                    .frame(width: clamped > 0 ? max(3, width * clamped) : 0)
            }
        }
        .frame(height: 4)
        .animation(.easeOut(duration: 0.2), value: progress)
    }
}

struct DownloadingPanel: View {
    let video: DouyinVideo
    let stream: VideoStream
    let progress: Double
    let onCancel: () -> Void

    var body: some View {
        VStack(alignment: .leading, spacing: 14) {
            VStack(alignment: .leading, spacing: 4) {
                Text(video.displayTitle)
                    .font(.system(size: 14, weight: .medium))
                    .foregroundStyle(Theme.ink)
                    .lineLimit(2)
                    .multilineTextAlignment(.leading)
                Text("@\(video.displayAuthor) · \(video.durationText) · \(stream.resolutionText) \(stream.codec.uppercased())")
                    .font(.system(size: 12))
                    .foregroundStyle(Theme.inkTertiary)
            }

            VStack(alignment: .leading, spacing: 8) {
                HStack(alignment: .firstTextBaseline) {
                    Text(progress > 0 ? "正在下载" : "正在连接")
                        .font(.system(size: 12))
                        .foregroundStyle(Theme.inkSecondary)
                    Spacer()
                    Text("\(Int((progress * 100).rounded()))%")
                        .font(.system(size: 12, weight: .medium))
                        .monospacedDigit()
                        .foregroundStyle(Theme.ink)
                }
                ProgressTrack(progress: progress)
                HStack {
                    Text("\(Formatting.bytes(Int(Double(stream.sizeBytes) * progress))) / \(Formatting.bytes(stream.sizeBytes))")
                        .font(.system(size: 11.5))
                        .monospacedDigit()
                        .foregroundStyle(Theme.inkTertiary)
                    Spacer()
                    Button("取消", action: onCancel)
                        .buttonStyle(SecondaryButtonStyle(compact: true))
                }
            }
        }
        .padding(16)
        .panel()
    }
}

struct SuccessPanel: View {
    let record: DownloadRecord
    let onReveal: () -> Void
    let onOpen: () -> Void
    let onAnother: () -> Void

    var body: some View {
        VStack(alignment: .leading, spacing: 12) {
            HStack(alignment: .top, spacing: 10) {
                Image(systemName: "checkmark.circle.fill")
                    .font(.system(size: 17, weight: .medium))
                    .foregroundStyle(Theme.accent)
                    .padding(.top, 1)
                VStack(alignment: .leading, spacing: 3) {
                    Text("已保存")
                        .font(.system(size: 14, weight: .semibold))
                        .foregroundStyle(Theme.ink)
                    Text(record.fileName)
                        .font(.system(size: 12.5))
                        .foregroundStyle(Theme.inkSecondary)
                        .lineLimit(2)
                        .multilineTextAlignment(.leading)
                        .textSelection(.enabled)
                }
                Spacer(minLength: 0)
            }

            Text("\(record.resolution) · \(record.codec) · \(record.durationText) · \(Formatting.bytes(record.sizeBytes))")
                .font(.system(size: 12))
                .foregroundStyle(Theme.inkSecondary)

            HStack(spacing: 5) {
                Image(systemName: "folder")
                    .font(.system(size: 11))
                    .foregroundStyle(Theme.inkTertiary)
                Text(record.url.deletingLastPathComponent().path.abbreviatingWithTilde)
                    .font(.system(size: 11.5, design: .monospaced))
                    .foregroundStyle(Theme.inkTertiary)
                    .lineLimit(1)
                    .truncationMode(.middle)
                    .textSelection(.enabled)
                Spacer(minLength: 0)
            }
            .padding(.horizontal, 10)
            .frame(height: 28)
            .background(
                RoundedRectangle(cornerRadius: 6, style: .continuous)
                    .fill(Color.black.opacity(0.18)))

            HStack(spacing: 8) {
                Button("在访达中显示", action: onReveal)
                    .buttonStyle(PrimaryButtonStyle(compact: true))
                Button("打开视频", action: onOpen)
                    .buttonStyle(SecondaryButtonStyle(compact: true))
                Spacer(minLength: 0)
                Button("继续下载下一个", action: onAnother)
                    .buttonStyle(TextButtonStyle())
            }
        }
        .padding(16)
        .panel()
    }
}

struct FailurePanel: View {
    let message: String
    let onRetry: () -> Void
    let onReset: () -> Void

    var body: some View {
        VStack(alignment: .leading, spacing: 13) {
            HStack(alignment: .top, spacing: 10) {
                Image(systemName: "exclamationmark.circle")
                    .font(.system(size: 16, weight: .medium))
                    .foregroundStyle(Theme.danger)
                    .padding(.top, 1)
                VStack(alignment: .leading, spacing: 4) {
                    Text("下载失败")
                        .font(.system(size: 14, weight: .semibold))
                        .foregroundStyle(Theme.ink)
                    Text(message)
                        .font(.system(size: 12.5))
                        .lineSpacing(2)
                        .foregroundStyle(Theme.inkSecondary)
                        .fixedSize(horizontal: false, vertical: true)
                        .textSelection(.enabled)
                }
                Spacer(minLength: 0)
            }
            HStack(spacing: 8) {
                Button("重试", action: onRetry)
                    .buttonStyle(PrimaryButtonStyle(compact: true))
                Button("换个链接", action: onReset)
                    .buttonStyle(SecondaryButtonStyle(compact: true))
                Spacer(minLength: 0)
            }
        }
        .padding(16)
        .panel(fill: Theme.surface, stroke: Theme.danger.opacity(0.22))
    }
}
