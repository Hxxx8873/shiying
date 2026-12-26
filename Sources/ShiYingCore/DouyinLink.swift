import Foundation

public enum DouyinLink {
    private static let urlRegex = try! NSRegularExpression(
        pattern: "https?://[A-Za-z0-9._~:/?#@!$&'*+,;=%-]+")
    private static let trailing = CharacterSet(charactersIn: ".,;:!?、。，）)】]}>\"'`")
    private static let hosts = ["douyin.com", "iesdouyin.com"]

    private static let idPatterns = [
        "/video/(\\d{10,25})", "/note/(\\d{10,25})", "/share/video/(\\d{10,25})",
        "/share/note/(\\d{10,25})", "/share/forward/(\\d{10,25})",
        "modal_id=(\\d{10,25})", "item_ids=(\\d{10,25})", "aweme_id=(\\d{10,25})",
        "\"aweme_id\"\\s*:\\s*\"(\\d{10,25})\"", "\"itemId\"\\s*:\\s*\"(\\d{10,25})\"",
        "\"item_id\"\\s*:\\s*\"(\\d{10,25})\"",
    ]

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

    public static func isDouyin(_ link: String) -> Bool {
        guard let host = URLComponents(string: link)?.host?.lowercased() else { return false }
        return hosts.contains { host == $0 || host.hasSuffix("." + $0) }
    }

    public static func awemeID(from text: String) -> String? {
        let range = NSRange(text.startIndex..<text.endIndex, in: text)
        for pattern in idPatterns {
            guard let regex = try? NSRegularExpression(pattern: pattern),
                  let match = regex.firstMatch(in: text, range: range),
                  match.numberOfRanges > 1,
                  let r = Range(match.range(at: 1), in: text) else { continue }
            return String(text[r])
        }
        if text.contains("douyin.com") || text.contains("iesdouyin.com"),
           let regex = try? NSRegularExpression(pattern: "/(\\d{15,25})(?:[/?#\"']|$)"),
           let match = regex.firstMatch(in: text, range: range),
           match.numberOfRanges > 1,
           let r = Range(match.range(at: 1), in: text) {
            return String(text[r])
        }
        if (15...25).contains(text.count), text.allSatisfy({ $0.isASCII && $0.isNumber }) {
            return text
        }
        return nil
    }

    public static func extractInputs(from text: String) -> [String] {
        let links = extractLinks(from: text).filter(isDouyin)
        if !links.isEmpty { return links }
        let trimmed = text.trimmingCharacters(in: .whitespacesAndNewlines)
        if let id = awemeID(from: trimmed), id == trimmed { return [id] }
        return []
    }
}
