import Foundation

/// 拾影支持的视频来源。
public enum VideoSource: String, Codable, Sendable, CaseIterable {
    case douyin
    case bilibili

    public var displayName: String {
        switch self {
        case .douyin: return "抖音"
        case .bilibili: return "哔哩哔哩"
        }
    }

    /// 下载媒体文件时需要携带的 Referer。
    public var referer: String {
        switch self {
        case .douyin: return "https://www.douyin.com/"
        case .bilibili: return "https://www.bilibili.com/"
        }
    }

    var fallbackAuthor: String {
        switch self {
        case .douyin: return "抖音用户"
        case .bilibili: return "哔哩哔哩用户"
        }
    }

    var fallbackTitlePrefix: String {
        switch self {
        case .douyin: return "抖音视频"
        case .bilibili: return "哔哩哔哩视频"
        }
    }

    /// 从粘贴的文字里判断平台。同时含两种链接时按先出现的平台处理。
    public static func detect(in text: String) -> VideoSource? {
        let bilibiliInputs = BilibiliLink.extractInputs(from: text)
        let douyinInputs = DouyinLink.extractInputs(from: text)
        if bilibiliInputs.isEmpty && douyinInputs.isEmpty { return nil }
        if bilibiliInputs.isEmpty { return .douyin }
        if douyinInputs.isEmpty { return .bilibili }
        let bilibiliAt = text.range(of: bilibiliInputs[0])?.lowerBound ?? text.endIndex
        let douyinAt = text.range(of: douyinInputs[0])?.lowerBound ?? text.endIndex
        return bilibiliAt < douyinAt ? .bilibili : .douyin
    }
}
