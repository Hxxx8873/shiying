import Foundation

public enum ShiYingError: Error, LocalizedError, Equatable, Sendable {
    case invalidLink
    case blocked
    case videoUnavailable
    case notAVideo
    case noVideoStream
    case http(Int)
    case badResponse(String)
    case network(String)
    case downloadFailed(String)
    case emptyFile

    public var errorDescription: String? {
        switch self {
        case .invalidLink:
            return "没找到有效的视频链接，请粘贴抖音或哔哩哔哩的分享链接"
        case .blocked:
            return "请求被平台风控拦截，自动重试 3 次仍未通过，等 1–2 分钟再试一次"
        case .videoUnavailable:
            return "未取到视频数据，可能视频已删除、设为私密或需要登录"
        case .notAVideo:
            return "这是图文作品，拾影目前只下载视频"
        case .noVideoStream:
            return "该作品没有可用的视频流"
        case .http(let status):
            return "接口返回异常（HTTP \(status)）"
        case .badResponse(let message):
            return message
        case .network(let message):
            return "网络请求失败：\(message)"
        case .downloadFailed(let message):
            return "下载失败：\(message)"
        case .emptyFile:
            return "下载文件异常（体积过小，可能被风控拦截）"
        }
    }
}
