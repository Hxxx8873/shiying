import Foundation

public enum FileNaming {
    public static let maxBaseNameBytes = 180

    /// 保留开头那句标题，去掉 #话题 与 @提及。
    public static func cleanTitle(_ description: String) -> String {
        var text = description
            .replacingOccurrences(of: #"\s+"#, with: " ", options: .regularExpression)
            .replacingOccurrences(of: #"@[^\s@]+"#, with: "", options: .regularExpression)
            .trimmingCharacters(in: .whitespacesAndNewlines)
        if text.hasPrefix("#") { text.removeFirst() }
        if let hash = text.firstIndex(of: "#") { text = String(text[..<hash]) }
        return text
            .replacingOccurrences(of: #"\s+"#, with: " ", options: .regularExpression)
            .trimmingCharacters(in: .whitespacesAndNewlines)
    }

    public static func sanitize(_ text: String) -> String {
        let invalid = CharacterSet(charactersIn: "/\\:*?\"<>|")
            .union(.controlCharacters)
            .union(.newlines)
        let replaced = text.unicodeScalars.map { invalid.contains($0) ? " " : String($0) }.joined()
        return replaced
            .replacingOccurrences(of: #"\s+"#, with: " ", options: .regularExpression)
            .trimmingCharacters(in: .whitespacesAndNewlines)
    }

    public static func truncateUTF8(_ text: String, maxBytes: Int) -> String {
        var result = ""
        var used = 0
        for character in text {
            let size = String(character).utf8.count
            if used + size > maxBytes { break }
            result.append(character)
            used += size
        }
        return result.trimmingCharacters(in: .whitespacesAndNewlines)
    }

    public static func baseName(author: String, description: String, awemeID: String,
                                source: VideoSource = .douyin) -> String {
        let authorName = sanitize(author)
        let title = sanitize(cleanTitle(description))
        let authorPart = authorName.isEmpty ? source.fallbackAuthor : authorName
        let titlePart = title.isEmpty ? "\(source.fallbackTitlePrefix)-\(awemeID)" : title
        return truncateUTF8(sanitize("\(authorPart) - \(titlePart)"), maxBytes: maxBaseNameBytes)
    }

    public static func uniqueDestination(in directory: URL, baseName: String, fileExtension: String = "mp4") -> URL {
        let manager = FileManager.default
        var candidate = directory.appendingPathComponent("\(baseName).\(fileExtension)")
        var index = 2
        while manager.fileExists(atPath: candidate.path) {
            candidate = directory.appendingPathComponent("\(baseName) (\(index)).\(fileExtension)")
            index += 1
        }
        return candidate
    }
}
