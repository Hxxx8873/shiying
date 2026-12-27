import Foundation

public struct BilibiliParsedView: Equatable, Sendable {
    public let bvid: String
    public let aid: Int
    public let cid: Int
    public let title: String
    public let author: String
    public let durationMS: Double
    public let coverURL: URL?
    public let width: Int
    public let height: Int
    public let page: Int
    public let pageCount: Int
}

public struct BilibiliPlayInfo: Equatable, Sendable {
    /// 本次请求实际返回的画质（可能被服务端降档）。
    public let quality: Int
    /// 服务端说当前账号能取得的全部画质。
    public let acceptedQualities: [Int]
    public let stream: VideoStream?
    /// durl 有多段（老视频常见），需要合并，目前不直接支持。
    public let hasMultipleSegments: Bool
}

public enum BilibiliVideoParser {
    /// 解析 /x/web-interface/view 的 data。
    public static func parseView(_ data: [String: Any], page: Int = 1) throws -> BilibiliParsedView {
        guard let bvid = data["bvid"] as? String, !bvid.isEmpty else {
            throw ShiYingError.badResponse("哔哩哔哩返回的数据不完整")
        }
        let baseTitle = (data["title"] as? String ?? "").trimmingCharacters(in: .whitespacesAndNewlines)
        let author = (data["owner"] as? [String: Any])?["name"] as? String ?? ""
        let pages = data["pages"] as? [[String: Any]] ?? []
        let pageCount = max(pages.count, 1)
        guard page >= 1, page <= pageCount else {
            throw ShiYingError.badResponse("这个视频只有 \(pageCount) 个分P，没有第 \(page) P")
        }

        let selected = pages.isEmpty ? nil : pages[page - 1]
        let cid = BilibiliVideoParser.integer(selected?["cid"]) > 0
            ? BilibiliVideoParser.integer(selected?["cid"])
            : BilibiliVideoParser.integer(data["cid"])
        guard cid > 0 else {
            throw ShiYingError.badResponse("没取到哔哩哔哩视频的 cid")
        }

        let detail = (selected?["dimension"] as? [String: Any]) ?? (data["dimension"] as? [String: Any])
        var width = BilibiliVideoParser.integer(detail?["width"])
        var height = BilibiliVideoParser.integer(detail?["height"])
        let rotate = BilibiliVideoParser.integer(detail?["rotate"])
        if rotate == 90 || rotate == 270 { swap(&width, &height) }

        var durationMS = BilibiliVideoParser.number(selected?["duration"]) * 1000
        if durationMS <= 0 { durationMS = BilibiliVideoParser.number(data["duration"]) * 1000 }

        var title = baseTitle
        if page > 1, let part = (selected?["part"] as? String)?.trimmingCharacters(in: .whitespacesAndNewlines),
           !part.isEmpty, part != baseTitle {
            title = "\(baseTitle) · P\(page) \(part)"
        }

        return BilibiliParsedView(
            bvid: bvid,
            aid: BilibiliVideoParser.integer(data["aid"]),
            cid: cid,
            title: title,
            author: author,
            durationMS: durationMS,
            coverURL: httpsURL(data["pic"] as? String),
            width: width,
            height: height,
            page: page,
            pageCount: pageCount)
    }

    /// 解析 /x/player/playurl 的 data（fnval=1，返回带音轨的单文件 MP4）。
    public static func parsePlayInfo(_ data: [String: Any], width: Int, height: Int) -> BilibiliPlayInfo {
        let quality = integer(data["quality"])
        let accepted = (data["accept_quality"] as? [Any] ?? []).map { integer($0) }.filter { $0 > 0 }
        let durl = (data["durl"] as? [[String: Any]] ?? []).sorted {
            integer($0["order"]) < integer($1["order"])
        }
        guard let first = durl.first else {
            return BilibiliPlayInfo(quality: quality, acceptedQualities: accepted,
                                    stream: nil, hasMultipleSegments: false)
        }
        guard durl.count == 1 else {
            return BilibiliPlayInfo(quality: quality, acceptedQualities: accepted,
                                    stream: nil, hasMultipleSegments: true)
        }

        var urls: [URL] = []
        if let main = first["url"] as? String, let url = URL(string: main) { urls.append(url) }
        for raw in first["backup_url"] as? [String] ?? [] {
            if let url = URL(string: raw), !urls.contains(url) { urls.append(url) }
        }
        urls = urls.filter {
            guard let scheme = $0.scheme?.lowercased() else { return false }
            return (scheme == "http" || scheme == "https") && $0.host != nil
        }
        guard !urls.isEmpty else {
            return BilibiliPlayInfo(quality: quality, acceptedQualities: accepted,
                                    stream: nil, hasMultipleSegments: false)
        }

        let size = integer(first["size"])
        let lengthMS = number(first["length"])
        let bitrate = lengthMS > 0 ? Int(Double(size) * 8 / (lengthMS / 1000)) : 0
        let dimensions = scaledDimensions(width: width, height: height, quality: quality)
        let codec = codecName(integer(data["video_codecid"]))
        let gear = displayName(for: quality, in: data["support_formats"] as? [[String: Any]] ?? [])

        let stream = VideoStream(
            urls: urls,
            width: dimensions.width,
            height: dimensions.height,
            bitrate: bitrate,
            sizeBytes: size,
            codec: codec,
            gearName: gear)
        return BilibiliPlayInfo(quality: quality, acceptedQualities: accepted,
                                stream: stream, hasMultipleSegments: false)
    }

    /// 常见 qn 对应的短边像素；未知档位返回 nil。
    public static func nominalShortSide(for quality: Int) -> Int? {
        switch quality {
        case 16: return 360
        case 32: return 480
        case 64: return 720
        case 74: return 720
        case 80, 112, 116, 125, 126: return 1080
        case 120: return 2160
        case 127: return 4320
        default: return nil
        }
    }

    static func scaledDimensions(width: Int, height: Int, quality: Int) -> (width: Int, height: Int) {
        let fallbackShort = nominalShortSide(for: quality) ?? 720
        guard width > 0, height > 0 else {
            return (fallbackShort == 360 ? 640 : fallbackShort * 16 / 9, fallbackShort)
        }
        let short = nominalShortSide(for: quality) ?? min(width, height)
        if width >= height {
            let w = Int((Double(short) * Double(width) / Double(height) / 2).rounded()) * 2
            return (max(w, short), short)
        } else {
            let h = Int((Double(short) * Double(height) / Double(width) / 2).rounded()) * 2
            return (short, max(h, short))
        }
    }

    private static func codecName(_ codecid: Int) -> String {
        switch codecid {
        case 12: return "h265"
        case 13: return "av1"
        default: return "h264"
        }
    }

    private static func displayName(for quality: Int, in formats: [[String: Any]]) -> String {
        if let format = formats.first(where: { integer($0["quality"]) == quality }),
           let text = (format["display_desc"] as? String) ?? (format["new_description"] as? String),
           !text.isEmpty {
            return text
        }
        if let short = nominalShortSide(for: quality) { return "\(short)P" }
        return "qn\(quality)"
    }

    private static func httpsURL(_ raw: String?) -> URL? {
        guard let raw, var components = URLComponents(string: raw) else { return nil }
        if components.scheme?.lowercased() == "http" { components.scheme = "https" }
        guard let url = components.url, url.host != nil else { return nil }
        return url
    }

    private static func number(_ value: Any?) -> Double {
        (value as? NSNumber)?.doubleValue ?? Double(value as? String ?? "") ?? 0
    }

    private static func integer(_ value: Any?) -> Int {
        (value as? NSNumber)?.intValue ?? Int(value as? String ?? "") ?? 0
    }
}
