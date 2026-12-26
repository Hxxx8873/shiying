import Foundation

/// 一条哔哩哔哩视频指向某个分 P 的引用。
public struct BilibiliReference: Equatable, Sendable {
    public let bvid: String?
    public let aid: Int?
    public let page: Int

    public init(bvid: String? = nil, aid: Int? = nil, page: Int = 1) {
        self.bvid = bvid
        self.aid = aid
        self.page = max(page, 1)
    }
}

public enum BilibiliTarget: Equatable, Sendable {
    case video(BilibiliReference)
    /// b23.tv 之类的短链，需要联网跟随跳转才能得到 BV 号。
    case shortLink(URL)
}

public enum BilibiliLink {
    private static let urlRegex = try! NSRegularExpression(
        pattern: "https?://[A-Za-z0-9._~:/?#@!$&'*+,;=%-]+")
    private static let trailing = CharacterSet(charactersIn: ".,;:!?、。，）)】]}>\"'`")
    private static let hosts = ["bilibili.com", "b23.tv", "bili2233.cn"]
    private static let bvidRegex = try! NSRegularExpression(pattern: "BV[0-9A-Za-z]{10}")
    private static let avRegex = try! NSRegularExpression(pattern: "\\bav(\\d{1,12})\\b")
    private static let pageRegex = try! NSRegularExpression(pattern: "[?&]p=(\\d+)")

    public static func extractLinks(from text: String) -> [String] {
        let range = NSRange(text.startIndex..<text.endIndex, in: text)
        var links: [String] = []
        for match in urlRegex.matches(in: text, range: range) {
            guard let r = Range(match.range, in: text) else { continue }
            var link = String(text[r])
            while let last = link.unicodeScalars.last, trailing.contains(last) {
                link.removeLast()
            }
            if !link.isEmpty, !links.contains(link) { links.append(link) }
        }
        return links
    }

    public static func isBilibili(_ link: String) -> Bool {
        guard let host = URLComponents(string: link)?.host?.lowercased() else { return false }
        return hosts.contains { host == $0 || host.hasSuffix("." + $0) }
    }

    /// 不联网解析：从文本里取出视频引用（短链返回 .shortLink，由客户端跟随跳转）。
    public static func target(from text: String) -> BilibiliTarget? {
        let trimmed = text.trimmingCharacters(in: .whitespacesAndNewlines)
        let links = extractLinks(from: trimmed)
        if let link = links.first(where: isBilibili), let url = URL(string: link) {
            return target(fromURL: url, in: trimmed)
        }
        if !links.isEmpty { return nil }
        if let ref = offlineReference(in: trimmed) {
            return .video(ref)
        }
        return nil
    }

    static func target(fromURL url: URL, in text: String? = nil) -> BilibiliTarget? {
        guard let host = url.host?.lowercased() else { return nil }
        if host == "b23.tv" || host.hasSuffix(".b23.tv") || host == "bili2233.cn" {
            return .shortLink(url)
        }
        let haystack = text ?? url.absoluteString
        let page = pageNumber(in: haystack)
        if let bvid = firstMatch(bvidRegex, in: url.path) ?? firstMatch(bvidRegex, in: haystack) {
            return .video(BilibiliReference(bvid: bvid, page: page))
        }
        if let aid = avID(in: url.path) ?? avID(in: haystack) {
            return .video(BilibiliReference(aid: aid, page: page))
        }
        return nil
    }

    public static func extractInputs(from text: String) -> [String] {
        let allLinks = extractLinks(from: text)
        let links = allLinks.filter(isBilibili)
        if !links.isEmpty { return links }
        if !allLinks.isEmpty { return [] }
        let trimmed = text.trimmingCharacters(in: .whitespacesAndNewlines)
        if offlineReference(in: trimmed) != nil { return [trimmed] }
        return []
    }

    private static func offlineReference(in text: String) -> BilibiliReference? {
        let trimmed = text.trimmingCharacters(in: .whitespacesAndNewlines)
        if let bvid = firstMatch(bvidRegex, in: trimmed) {
            return BilibiliReference(bvid: bvid, page: pageNumber(in: trimmed))
        }
        if let aid = avID(in: trimmed) {
            return BilibiliReference(aid: aid, page: pageNumber(in: trimmed))
        }
        return nil
    }

    private static func pageNumber(in text: String) -> Int {
        let range = NSRange(text.startIndex..<text.endIndex, in: text)
        if let match = pageRegex.firstMatch(in: text, range: range),
           match.numberOfRanges > 1, let r = Range(match.range(at: 1), in: text),
           let value = Int(text[r]), value > 0 {
            return value
        }
        return 1
    }

    private static func avID(in text: String) -> Int? {
        let range = NSRange(text.startIndex..<text.endIndex, in: text)
        guard let match = avRegex.firstMatch(in: text, range: range),
              let r = Range(match.range(at: 1), in: text) else { return nil }
        return Int(text[r])
    }

    private static func firstMatch(_ regex: NSRegularExpression, in text: String) -> String? {
        let range = NSRange(text.startIndex..<text.endIndex, in: text)
        guard let match = regex.firstMatch(in: text, range: range),
              let r = Range(match.range, in: text) else { return nil }
        return String(text[r])
    }
}
