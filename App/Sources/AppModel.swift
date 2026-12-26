import AppKit
import Foundation
import ShiYingCore

struct DownloadRecord: Codable, Identifiable, Equatable {
    let id: UUID
    let title: String
    let author: String
    let path: String
    let sizeBytes: Int
    let durationText: String
    let resolution: String
    let codec: String
    let date: Date

    var url: URL { URL(fileURLWithPath: path) }
    var fileName: String { url.lastPathComponent }
}

@MainActor
final class AppModel: ObservableObject {
    enum Phase: Equatable {
        case idle
        case resolving(message: String)
        case downloading(video: DouyinVideo, stream: VideoStream, progress: Double)
        case success(DownloadRecord)
        case failure(message: String)
    }

    @Published var inputText = ""
    @Published var phase: Phase = .idle
    @Published var inputError: String?
    @Published var recent: [DownloadRecord] = []
    @Published var quality: VideoQuality {
        didSet { UserDefaults.standard.set(quality.rawValue, forKey: Self.qualityKey) }
    }
    @Published private(set) var destinationDirectory: URL

    private let client = DouyinClient()
    private var task: Task<Void, Never>?
    private var lastSubmitted = ""

    private static let destinationKey = "shiying.destination.v1"
    private static let recentKey = "shiying.recent.v1"
    private static let qualityKey = "shiying.quality.v1"
    private static let maxRecent = 8

    init() {
        let defaults = UserDefaults.standard
        if let path = defaults.string(forKey: Self.destinationKey) {
            let url = URL(fileURLWithPath: path, isDirectory: true)
            var isDirectory: ObjCBool = false
            if FileManager.default.fileExists(atPath: url.path, isDirectory: &isDirectory), isDirectory.boolValue {
                destinationDirectory = url
            } else {
                destinationDirectory = Self.desktopDirectory
            }
        } else {
            destinationDirectory = Self.desktopDirectory
        }
        if let data = defaults.data(forKey: Self.recentKey),
           let items = try? JSONDecoder().decode([DownloadRecord].self, from: data) {
            recent = items
        }
        quality = defaults.string(forKey: Self.qualityKey).flatMap(VideoQuality.init(rawValue:)) ?? .best
    }

    static var desktopDirectory: URL {
        FileManager.default.urls(for: .desktopDirectory, in: .userDomainMask).first
            ?? URL(fileURLWithPath: NSHomeDirectory()).appendingPathComponent("Desktop", isDirectory: true)
    }

    var isBusy: Bool {
        switch phase {
        case .resolving, .downloading: return true
        default: return false
        }
    }

    var canSubmit: Bool {
        !isBusy && !DouyinLink.extractInputs(from: inputText).isEmpty
    }

    var destinationLabel: String {
        destinationDirectory.lastPathComponent
    }

    func inputChanged() {
        if inputError != nil { inputError = nil }
    }

    func pasteFromClipboard() {
        guard !isBusy else { return }
        guard let raw = NSPasteboard.general.string(forType: .string),
              !raw.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty else {
            inputError = "剪贴板里没有文字，先在抖音复制分享链接"
            return
        }
        inputText = raw.trimmingCharacters(in: .whitespacesAndNewlines)
        inputError = nil
        submit()
    }

    func submit(rawText: String? = nil) {
        guard !isBusy else { return }
        let text = (rawText ?? inputText).trimmingCharacters(in: .whitespacesAndNewlines)
        guard !text.isEmpty else {
            inputError = "先粘贴抖音分享链接或整段分享文案"
            return
        }
        guard let link = DouyinLink.extractInputs(from: text).first else {
            inputError = "没有识别到抖音链接。支持 v.douyin.com 短链、www.douyin.com/video/… 链接或作品 ID"
            phase = .idle
            return
        }
        inputText = text
        lastSubmitted = text
        inputError = nil
        task?.cancel()
        let chosenQuality = quality
        task = Task { [weak self] in
            await self?.run(link: link, quality: chosenQuality)
        }
    }

    func retry() {
        guard !isBusy else { return }
        submit(rawText: inputText.isEmpty ? lastSubmitted : inputText)
    }

    func cancel() {
        task?.cancel()
        task = nil
    }

    func reset() {
        guard !isBusy else { return }
        inputText = ""
        inputError = nil
        phase = .idle
    }

    func chooseDestination() {
        guard !isBusy else { return }
        let panel = NSOpenPanel()
        panel.canChooseDirectories = true
        panel.canChooseFiles = false
        panel.allowsMultipleSelection = false
        panel.prompt = "保存到这里"
        panel.message = "选择下载视频的保存文件夹"
        panel.directoryURL = destinationDirectory
        if panel.runModal() == .OK, let url = panel.url {
            destinationDirectory = url
            UserDefaults.standard.set(url.path, forKey: Self.destinationKey)
        }
    }

    func reveal(_ record: DownloadRecord) {
        NSWorkspace.shared.activateFileViewerSelecting([record.url])
    }

    func open(_ record: DownloadRecord) {
        NSWorkspace.shared.open(record.url)
    }

    func openDestinationFolder() {
        try? FileManager.default.createDirectory(at: destinationDirectory, withIntermediateDirectories: true)
        NSWorkspace.shared.open(destinationDirectory)
    }

    func clearRecent() {
        recent = []
        persistRecent()
    }

    private func run(link: String, quality: VideoQuality) async {
        phase = .resolving(message: "正在解析链接…")
        do {
            let video = try await client.fetchVideo(link: link, onStatus: { [weak self] message in
                Task { @MainActor [weak self] in
                    guard let self, case .resolving = self.phase else { return }
                    self.phase = .resolving(message: message)
                }
            })
            try Task.checkCancellation()
            let stream = video.stream(for: quality)
            phase = .downloading(video: video, stream: stream, progress: 0)

            let fileURL = try await client.download(video: video, quality: quality, to: destinationDirectory, onProgress: { [weak self] fraction in
                Task { @MainActor [weak self] in
                    guard let self, case .downloading(let current, let currentStream, _) = self.phase else { return }
                    self.phase = .downloading(video: current, stream: currentStream, progress: min(max(fraction, 0), 1))
                }
            })
            try Task.checkCancellation()

            let actualSize = ((try? FileManager.default.attributesOfItem(atPath: fileURL.path)[.size]) as? NSNumber)?.intValue
                ?? stream.sizeBytes
            let record = DownloadRecord(
                id: UUID(),
                title: video.displayTitle,
                author: video.displayAuthor,
                path: fileURL.path,
                sizeBytes: actualSize,
                durationText: video.durationText,
                resolution: stream.resolutionText,
                codec: stream.codec.uppercased(),
                date: Date())
            remember(record)
            phase = .success(record)
        } catch is CancellationError {
            phase = .idle
        } catch let error as URLError where error.code == .cancelled {
            phase = .idle
        } catch {
            phase = .failure(message: (error as? LocalizedError)?.errorDescription ?? error.localizedDescription)
        }
    }

    private func remember(_ record: DownloadRecord) {
        recent.removeAll { $0.path == record.path }
        recent.insert(record, at: 0)
        if recent.count > Self.maxRecent {
            recent = Array(recent.prefix(Self.maxRecent))
        }
        persistRecent()
    }

    private func persistRecent() {
        if let data = try? JSONEncoder().encode(recent) {
            UserDefaults.standard.set(data, forKey: Self.recentKey)
        }
    }
}

extension DouyinVideo {
    var displayTitle: String {
        let title = FileNaming.cleanTitle(description)
        return title.isEmpty ? "抖音视频-\(awemeID)" : title
    }

    var displayAuthor: String {
        author.isEmpty ? "抖音用户" : author
    }
}
