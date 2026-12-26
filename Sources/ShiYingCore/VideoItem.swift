import Foundation

public struct VideoStream: Equatable, Sendable {
    public let urls: [URL]
    public let width: Int
    public let height: Int
    public let bitrate: Int
    public let sizeBytes: Int
    public let codec: String
    public let gearName: String

    public var url: URL { urls[0] }
    public var pixelCount: Int { width * height }
    /// 抖音竖屏 1080×1920 记作 1080p，按短边对齐常用档位。
    public var shortSide: Int { min(width, height) }
    public var isHEVC: Bool { codec == "h265" }
    public var resolutionText: String { "\(width)×\(height)" }
}

/// 一次解析得到的视频：抖音与哔哩哔哩共用同一套元数据和候选流。
public struct VideoItem: Equatable, Sendable {
    public let source: VideoSource
    public let id: String
    public let description: String
    public let author: String
    public let durationMS: Double
    public let streams: [VideoStream]
    public let coverURL: URL?

    public init(source: VideoSource = .douyin, id: String, description: String, author: String,
                durationMS: Double, streams: [VideoStream], coverURL: URL? = nil) {
        self.source = source
        self.id = id
        self.description = description
        self.author = author
        self.durationMS = durationMS
        self.streams = streams
        self.coverURL = coverURL
    }

    /// 抖音作品沿用 awemeID 的叫法，保留旧字段兼容。
    public var awemeID: String { id }
    public var bestStream: VideoStream { streams[0] }
    public var durationText: String { Formatting.duration(milliseconds: durationMS) }

    /// 按用户选择取流：优先不高于目标档位的最高画质；作品没有更低档位时退回最低档。
    public func stream(for quality: VideoQuality) -> VideoStream {
        guard let target = quality.shortSide else { return bestStream }
        return streams.first { $0.shortSide <= target } ?? streams.last ?? bestStream
    }
    public var baseName: String {
        FileNaming.baseName(author: author, description: description, awemeID: id, source: source)
    }
    public var displayTitle: String {
        let title = FileNaming.cleanTitle(description)
        return title.isEmpty ? "\(source.fallbackTitlePrefix)-\(id)" : title
    }
    public var displayAuthor: String {
        author.isEmpty ? source.fallbackAuthor : author
    }
}

/// 旧名字保留给既有调用方与测试。
public typealias DouyinVideo = VideoItem

public enum DouyinVideoParser {
    public static func parse(detail: [String: Any], awemeID: String) throws -> VideoItem {
        let images = (detail["images"] as? [Any])?.isEmpty == false
        guard let video = detail["video"] as? [String: Any] else {
            throw images ? ShiYingError.notAVideo : ShiYingError.noVideoStream
        }
        let streams = collectStreams(from: video)
        guard !streams.isEmpty else {
            throw images ? ShiYingError.notAVideo : ShiYingError.noVideoStream
        }
        let description = detail["desc"] as? String ?? ""
        let author = (detail["author"] as? [String: Any])?["nickname"] as? String ?? ""
        var durationMS = number(detail["duration"])
        if durationMS <= 0 { durationMS = number(video["duration"]) }
        return VideoItem(
            source: .douyin,
            id: awemeID,
            description: description,
            author: author,
            durationMS: durationMS,
            streams: streams,
            coverURL: coverURL(from: video))
    }

    static func coverURL(from video: [String: Any]) -> URL? {
        for key in ["origin_cover", "cover", "dynamic_cover"] {
            guard let entry = video[key] as? [String: Any],
                  let list = entry["url_list"] as? [String] else { continue }
            for raw in list {
                if let url = URL(string: raw), let scheme = url.scheme?.lowercased(),
                   scheme == "http" || scheme == "https", url.host != nil {
                    return url
                }
            }
        }
        return nil
    }

    static func collectStreams(from video: [String: Any]) -> [VideoStream] {
        let videoWidth = integer(video["width"])
        let videoHeight = integer(video["height"])
        var raw: [VideoStream] = []

        for entry in video["bit_rate"] as? [[String: Any]] ?? [] {
            guard (entry["format"] as? String)?.lowercased() == "mp4",
                  let play = entry["play_addr"] as? [String: Any],
                  let stream = makeStream(
                    play: play,
                    videoWidth: videoWidth,
                    videoHeight: videoHeight,
                    bitrate: integer(entry["bit_rate"]),
                    hevc: flag(entry["is_h265"]) || flag(entry["is_bytevc1"]),
                    gearName: entry["gear_name"] as? String ?? "")
            else { continue }
            raw.append(stream)
        }
        if let play = video["play_addr"] as? [String: Any],
           let stream = makeStream(
            play: play,
            videoWidth: videoWidth,
            videoHeight: videoHeight,
            bitrate: 0,
            hevc: flag(video["is_h265"]) || flag(video["is_bytevc1"]),
            gearName: "play_addr") {
            raw.append(stream)
        }

        var seen = Set<String>()
        var unique: [VideoStream] = []
        for stream in raw {
            let key = stream.sizeBytes > 0
                ? "\(stream.width)x\(stream.height)-\(stream.sizeBytes)-\(stream.codec)"
                : "\(stream.width)x\(stream.height)-\(stream.bitrate)-\(stream.codec)"
            if seen.insert(key).inserted { unique.append(stream) }
        }
        return unique.sorted { lhs, rhs in
            if lhs.pixelCount != rhs.pixelCount { return lhs.pixelCount > rhs.pixelCount }
            if lhs.isHEVC != rhs.isHEVC { return !lhs.isHEVC }
            if lhs.bitrate != rhs.bitrate { return lhs.bitrate > rhs.bitrate }
            return lhs.sizeBytes > rhs.sizeBytes
        }
    }

    private static func makeStream(play: [String: Any], videoWidth: Int, videoHeight: Int,
                                   bitrate: Int, hevc: Bool, gearName: String) -> VideoStream? {
        let urls = ((play["url_list"] as? [String]) ?? []).compactMap { URL(string: $0) }.filter {
            guard let scheme = $0.scheme?.lowercased() else { return false }
            return (scheme == "http" || scheme == "https") && $0.host != nil
        }
        guard !urls.isEmpty else { return nil }
        let width = integer(play["width"])
        let height = integer(play["height"])
        return VideoStream(
            urls: urls,
            width: width > 0 ? width : videoWidth,
            height: height > 0 ? height : videoHeight,
            bitrate: bitrate,
            sizeBytes: integer(play["data_size"]),
            codec: hevc ? "h265" : "h264",
            gearName: gearName)
    }

    private static func number(_ value: Any?) -> Double {
        (value as? NSNumber)?.doubleValue ?? Double(value as? String ?? "") ?? 0
    }

    private static func integer(_ value: Any?) -> Int {
        (value as? NSNumber)?.intValue ?? Int(value as? String ?? "") ?? 0
    }

    private static func flag(_ value: Any?) -> Bool {
        if let bool = value as? Bool { return bool }
        if let number = value as? NSNumber { return number.boolValue }
        if let text = value as? String { return text == "1" || text.lowercased() == "true" }
        return false
    }
}
