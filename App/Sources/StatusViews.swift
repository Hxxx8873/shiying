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
            DownloadingPanel(
                video: video, stream: stream, progress: progress,
                onCancel: { model.cancel() })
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

struct RecentPanel: View {
    @ObservedObject var model: AppModel

    var body: some View {
        VStack(alignment: .leading, spacing: 10) {
            HStack(alignment: .firstTextBaseline, spacing: 8) {
                Text("最近下载")
                    .font(.system(size: 13, weight: .semibold))
                    .foregroundStyle(Theme.ink)
                if !model.recent.isEmpty {
                    Text(String(format: "%02d", model.recent.count))
                        .font(.monoLabel(10.5))
                        .foregroundStyle(Theme.inkTertiary)
                }
                Spacer()
                if !model.recent.isEmpty {
                    Button("清空记录") {
                        model.clearRecent()
                    }
                    .buttonStyle(TextButtonStyle(tint: Theme.inkTertiary, size: 11.5))
                }
            }
            .padding(.horizontal, 4)

            if model.recent.isEmpty {
                EmptyRecent()
            } else {
                VStack(spacing: 0) {
                    ForEach(Array(model.recent.enumerated()), id: \.element.id) { index, record in
                        RecentRow(
                            index: index + 1,
                            record: record,
                            onReveal: { model.reveal(record) },
                            onOpen: { model.open(record) })
                        if index < model.recent.count - 1 {
                            Rectangle()
                                .fill(Theme.hairline)
                                .frame(height: 1)
                                .padding(.leading, 48)
                        }
                    }
                }
                .background(Theme.sheet)
                .clipShape(RoundedRectangle(cornerRadius: 12, style: .continuous))
                .overlay(
                    RoundedRectangle(cornerRadius: 12, style: .continuous)
                        .stroke(Theme.hairline, lineWidth: 1))
                .shadow(color: Color.black.opacity(0.025), radius: 2, y: 1)
            }
        }
    }
}

private struct EmptyRecent: View {
    var body: some View {
        HStack(alignment: .top, spacing: 14) {
            Text("00")
                .font(.monoLabel(11))
                .foregroundStyle(Theme.inkTertiary)
                .padding(.top, 6)
            VStack(alignment: .leading, spacing: 6) {
                Text("还没有下载记录")
                    .font(.songti(20))
                    .foregroundStyle(Theme.ink)
                Text("复制抖音或哔哩哔哩的分享链接，贴到上面就能开始。")
                    .font(.system(size: 12.5))
                    .foregroundStyle(Theme.inkSecondary)
                    .fixedSize(horizontal: false, vertical: true)
            }
            Spacer(minLength: 0)
        }
        .padding(.horizontal, 16)
        .padding(.vertical, 22)
        .sheet()
    }
}

struct RecentRow: View {
    let index: Int
    let record: DownloadRecord
    let onReveal: () -> Void
    let onOpen: () -> Void

    @State private var hovering = false

    var body: some View {
        HStack(spacing: 12) {
            Text(String(format: "%02d", index))
                .font(.monoLabel(11))
                .foregroundStyle(hovering ? Theme.accent : Theme.inkTertiary)
                .frame(width: 22, alignment: .leading)

            VStack(alignment: .leading, spacing: 2) {
                Text(record.title)
                    .font(.system(size: 13.5, weight: .medium))
                    .foregroundStyle(Theme.ink)
                    .lineLimit(1)
                    .truncationMode(.middle)
                Text("\(record.author) · \(record.durationText) · \(record.resolution) · \(Formatting.bytes(record.sizeBytes)) · \(Self.relative(record.date))")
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
        .padding(.horizontal, 14)
        .padding(.vertical, 9)
        .frame(minHeight: 46)
        .background(hovering ? Theme.tint.opacity(0.55) : Color.clear)
        .contentShape(Rectangle())
        .onHover { hovering = $0 }
        .contextMenu {
            Button("打开视频", action: onOpen)
            Button("在访达中显示", action: onReveal)
        }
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
        HStack(spacing: 14) {
            ProgressView()
                .controlSize(.small)
                .tint(Theme.accent)
            VStack(alignment: .leading, spacing: 2) {
                Text(message)
                    .font(.system(size: 14, weight: .medium))
                    .foregroundStyle(Theme.ink)
                Text("正在读取视频信息与可选画质")
                    .font(.system(size: 12))
                    .foregroundStyle(Theme.inkTertiary)
            }
            Spacer(minLength: 0)
            Text("读取中")
                .font(.monoLabel(10.5))
                .tracking(1.2)
                .foregroundStyle(Theme.inkTertiary)
        }
        .padding(.horizontal, 18)
        .frame(minHeight: 64)
        .frame(maxWidth: .infinity, alignment: .leading)
        .sheet()
    }
}

struct CoverThumb: View {
    let url: URL?
    let durationText: String

    private var securedURL: URL? {
        guard let url, var parts = URLComponents(url: url, resolvingAgainstBaseURL: false) else { return url }
        if parts.scheme == "http" { parts.scheme = "https" }
        return parts.url
    }

    var body: some View {
        ZStack {
            Theme.tint
            if let url = securedURL {
                AsyncImage(url: url) { phase in
                    if let image = phase.image {
                        image.resizable().scaledToFill()
                    } else if phase.error != nil {
                        placeholder
                    } else {
                        ProgressView()
                            .controlSize(.small)
                            .tint(Theme.inkTertiary)
                    }
                }
                .id(url)
            } else {
                placeholder
            }
        }
        .frame(width: 160, height: 90)
        .clipShape(RoundedRectangle(cornerRadius: 6, style: .continuous))
        .overlay(alignment: .bottomTrailing) {
            Text(durationText)
                .font(.system(size: 10, weight: .medium, design: .monospaced))
                .foregroundStyle(Color.white)
                .padding(.horizontal, 4)
                .padding(.vertical, 1.5)
                .background(Color.black.opacity(0.65), in: RoundedRectangle(cornerRadius: 3, style: .continuous))
                .padding(5)
        }
        .overlay(
            RoundedRectangle(cornerRadius: 6, style: .continuous)
                .stroke(Theme.ink.opacity(0.08), lineWidth: 1))
    }

    private var placeholder: some View {
        Image(systemName: "film")
            .font(.system(size: 20))
            .foregroundStyle(Theme.inkTertiary)
    }
}

struct DownloadingPanel: View {
    let video: VideoItem
    let stream: VideoStream
    let progress: Double
    let onCancel: () -> Void

    var body: some View {
        HStack(alignment: .top, spacing: 16) {
            CoverThumb(url: video.coverURL, durationText: video.durationText)

            VStack(alignment: .leading, spacing: 0) {
                Text(video.displayTitle)
                    .font(.system(size: 14.5, weight: .medium))
                    .foregroundStyle(Theme.ink)
                    .lineLimit(2)
                    .multilineTextAlignment(.leading)
                    .fixedSize(horizontal: false, vertical: true)

                Text("\(video.displayAuthor) · \(stream.resolutionText) \(stream.codec.uppercased())")
                    .font(.system(size: 11.5))
                    .foregroundStyle(Theme.inkTertiary)
                    .padding(.top, 4)

                Spacer(minLength: 10)

                HStack(alignment: .firstTextBaseline, spacing: 2) {
                    Text(progress > 0 ? "下载中" : "正在连接")
                        .font(.system(size: 12))
                        .foregroundStyle(Theme.inkSecondary)
                    Spacer(minLength: 8)
                    Text("\(Int((progress * 100).rounded()))")
                        .font(.system(size: 27, weight: .medium, design: .serif))
                        .monospacedDigit()
                        .foregroundStyle(Theme.ink)
                    Text("%")
                        .font(.system(size: 12))
                        .foregroundStyle(Theme.inkTertiary)
                }

                ProgressRail(progress: progress)
                    .padding(.top, 5)

                HStack(alignment: .center) {
                    Text("\(Formatting.bytes(Int(Double(stream.sizeBytes) * progress))) / \(Formatting.bytes(stream.sizeBytes))")
                        .font(.system(size: 11, design: .monospaced))
                        .foregroundStyle(Theme.inkTertiary)
                    Spacer(minLength: 8)
                    Button("取消", action: onCancel)
                        .buttonStyle(TextButtonStyle())
                }
                .padding(.top, 4)
            }
            .frame(maxWidth: .infinity, alignment: .leading)
        }
        .padding(16)
        .sheet()
    }
}

struct StampBadge: View {
    let text: String

    var body: some View {
        Text(text)
            .font(.songti(12, black: true))
            .foregroundStyle(Theme.accent)
            .padding(.horizontal, 8)
            .padding(.vertical, 4)
            .overlay(
                RoundedRectangle(cornerRadius: 3, style: .continuous)
                    .stroke(Theme.accent, lineWidth: 1.4))
            .rotationEffect(.degrees(-5))
            .opacity(0.9)
    }
}

struct SuccessPanel: View {
    let record: DownloadRecord
    let onReveal: () -> Void
    let onOpen: () -> Void
    let onAnother: () -> Void

    var body: some View {
        HStack(alignment: .top, spacing: 16) {
            VStack(alignment: .leading, spacing: 0) {
                HStack(alignment: .center, spacing: 10) {
                    Text("存好了")
                        .font(.songti(21))
                        .foregroundStyle(Theme.ink)
                    Spacer(minLength: 8)
                    StampBadge(text: "已存")
                }

                Text(record.fileName)
                    .font(.system(size: 12.5))
                    .foregroundStyle(Theme.inkSecondary)
                    .lineLimit(2)
                    .multilineTextAlignment(.leading)
                    .textSelection(.enabled)
                    .padding(.top, 2)

                Text("\(record.author) · \(record.durationText) · \(record.resolution) \(record.codec) · \(Formatting.bytes(record.sizeBytes))")
                    .font(.system(size: 11.5))
                    .foregroundStyle(Theme.inkTertiary)
                    .padding(.top, 6)

                HStack(spacing: 5) {
                    Image(systemName: "folder")
                        .font(.system(size: 10.5))
                        .foregroundStyle(Theme.inkTertiary)
                    Text(record.url.deletingLastPathComponent().path.abbreviatingWithTilde)
                        .font(.system(size: 11, design: .monospaced))
                        .foregroundStyle(Theme.inkTertiary)
                        .lineLimit(1)
                        .truncationMode(.middle)
                        .textSelection(.enabled)
                    Spacer(minLength: 0)
                }
                .padding(.top, 6)

                HStack(spacing: 8) {
                    Button("在访达中显示", action: onReveal)
                        .buttonStyle(PrimaryButtonStyle(compact: true))
                    Button("打开视频", action: onOpen)
                        .buttonStyle(SecondaryButtonStyle(compact: true))
                    Spacer(minLength: 6)
                    Button("继续下载下一个", action: onAnother)
                        .buttonStyle(TextButtonStyle())
                }
                .padding(.top, 12)
            }
            .frame(maxWidth: .infinity, alignment: .leading)

            CoverThumb(
                url: record.coverURL.flatMap(URL.init(string:)),
                durationText: record.durationText)
        }
        .padding(16)
        .sheet()
    }
}

struct FailurePanel: View {
    let message: String
    let onRetry: () -> Void
    let onReset: () -> Void

    var body: some View {
        VStack(alignment: .leading, spacing: 12) {
            VStack(alignment: .leading, spacing: 5) {
                Text("没存下来")
                    .font(.songti(21))
                    .foregroundStyle(Theme.ink)
                Text(message)
                    .font(.system(size: 12.5))
                    .lineSpacing(2)
                    .foregroundStyle(Theme.inkSecondary)
                    .fixedSize(horizontal: false, vertical: true)
                    .textSelection(.enabled)
            }

            HStack(spacing: 8) {
                Button("重试", action: onRetry)
                    .buttonStyle(PrimaryButtonStyle(compact: true))
                Button("换个链接", action: onReset)
                    .buttonStyle(SecondaryButtonStyle(compact: true))
                Spacer(minLength: 0)
            }
        }
        .padding(.horizontal, 18)
        .padding(.vertical, 16)
        .frame(maxWidth: .infinity, alignment: .leading)
        .background(RoundedRectangle(cornerRadius: 12, style: .continuous).fill(Theme.sheet))
        .overlay(alignment: .leading) {
            Rectangle()
                .fill(Theme.accent)
                .frame(width: 3)
                .padding(.vertical, 1)
        }
        .clipShape(RoundedRectangle(cornerRadius: 12, style: .continuous))
        .overlay(
            RoundedRectangle(cornerRadius: 12, style: .continuous)
                .stroke(Theme.hairline, lineWidth: 1))
        .shadow(color: Color.black.opacity(0.025), radius: 2, y: 1)
    }
}
