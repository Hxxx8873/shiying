import Foundation

/// 面向 App 与 CLI 的统一入口：自动识别抖音 / 哔哩哔哩链接并分派。
public actor MediaClient {
    private let douyin = DouyinClient()
    private let bilibili = BilibiliClient()

    public init() {}

    public func fetchVideo(link: String, onStatus: ((String) -> Void)? = nil) async throws -> VideoItem {
        let trimmed = link.trimmingCharacters(in: .whitespacesAndNewlines)
        guard let source = VideoSource.detect(in: trimmed) else {
            throw ShiYingError.invalidLink
        }
        switch source {
        case .douyin:
            return try await douyin.fetchVideo(link: trimmed, onStatus: onStatus)
        case .bilibili:
            return try await bilibili.fetchVideo(link: trimmed, onStatus: onStatus)
        }
    }

    @discardableResult
    public func download(video: VideoItem, quality: VideoQuality = .best, to directory: URL,
                         onProgress: @escaping (Double) -> Void) async throws -> URL {
        switch video.source {
        case .douyin:
            return try await douyin.download(video: video, quality: quality, to: directory, onProgress: onProgress)
        case .bilibili:
            return try await bilibili.download(video: video, quality: quality, to: directory, onProgress: onProgress)
        }
    }
}
