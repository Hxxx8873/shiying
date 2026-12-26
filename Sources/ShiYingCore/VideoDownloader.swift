import Foundation

public struct VideoDownloader: Sendable {
    public let userAgent: String
    public let referer: String

    public init(userAgent: String = DouyinClient.userAgent, referer: String = "https://www.douyin.com/") {
        self.userAgent = userAgent
        self.referer = referer
    }

    @discardableResult
    public func download(_ stream: VideoStream, to destination: URL,
                         onProgress: @escaping (Double) -> Void) async throws -> URL {
        do {
            try FileManager.default.createDirectory(
                at: destination.deletingLastPathComponent(), withIntermediateDirectories: true)
        } catch {
            throw ShiYingError.downloadFailed("无法创建保存目录：\(error.localizedDescription)")
        }
        var lastError: Error = ShiYingError.downloadFailed("没有可用的下载地址")
        for url in stream.urls {
            if Task.isCancelled { throw CancellationError() }
            let attempt = DownloadAttempt(
                userAgent: userAgent, referer: referer, destination: destination, progress: onProgress)
            do {
                return try await attempt.start(url: url)
            } catch is CancellationError {
                throw CancellationError()
            } catch {
                lastError = error
            }
        }
        throw lastError
    }
}

private final class DownloadAttempt: NSObject, URLSessionDownloadDelegate {
    private let userAgent: String
    private let referer: String
    private let destination: URL
    private let progress: (Double) -> Void
    private var session: URLSession!
    private var continuation: CheckedContinuation<URL, Error>?
    private var lastPercent = -1

    init(userAgent: String, referer: String, destination: URL, progress: @escaping (Double) -> Void) {
        self.userAgent = userAgent
        self.referer = referer
        self.destination = destination
        self.progress = progress
        super.init()
        let config = URLSessionConfiguration.ephemeral
        config.timeoutIntervalForRequest = 60
        config.timeoutIntervalForResource = 900
        session = URLSession(configuration: config, delegate: self, delegateQueue: nil)
    }

    func start(url: URL) async throws -> URL {
        var request = URLRequest(url: url)
        request.setValue(userAgent, forHTTPHeaderField: "User-Agent")
        request.setValue(referer, forHTTPHeaderField: "Referer")
        progress(0)
        return try await withCheckedThrowingContinuation { continuation in
            self.continuation = continuation
            session.downloadTask(with: request).resume()
        }
    }

    func urlSession(_ session: URLSession, downloadTask: URLSessionDownloadTask,
                    didWriteData bytesWritten: Int64, totalBytesWritten: Int64,
                    totalBytesExpectedToWrite: Int64) {
        guard totalBytesExpectedToWrite > 0 else { return }
        let percent = min(99, Int(Double(totalBytesWritten) / Double(totalBytesExpectedToWrite) * 100))
        guard percent != lastPercent else { return }
        lastPercent = percent
        progress(Double(percent) / 100)
    }

    func urlSession(_ session: URLSession, downloadTask: URLSessionDownloadTask,
                    didFinishDownloadingTo location: URL) {
        guard let continuation else { return }
        self.continuation = nil
        if let http = downloadTask.response as? HTTPURLResponse, !(200..<300).contains(http.statusCode) {
            continuation.resume(throwing: ShiYingError.downloadFailed("服务器返回 HTTP \(http.statusCode)"))
            return
        }
        do {
            let manager = FileManager.default
            let attributes = try manager.attributesOfItem(atPath: location.path)
            let size = (attributes[.size] as? NSNumber)?.int64Value ?? 0
            guard size >= 2048 else { throw ShiYingError.emptyFile }
            if manager.fileExists(atPath: destination.path) {
                throw ShiYingError.downloadFailed("同名文件已存在")
            }
            try manager.moveItem(at: location, to: destination)
            try? manager.setAttributes([.posixPermissions: 0o644], ofItemAtPath: destination.path)
            progress(1)
            continuation.resume(returning: destination)
        } catch let error as ShiYingError {
            continuation.resume(throwing: error)
        } catch {
            continuation.resume(throwing: ShiYingError.downloadFailed(error.localizedDescription))
        }
    }

    func urlSession(_ session: URLSession, task: URLSessionTask, didCompleteWithError error: Error?) {
        if let error, let continuation {
            self.continuation = nil
            if (error as? URLError)?.code == .cancelled {
                continuation.resume(throwing: CancellationError())
            } else {
                continuation.resume(throwing: ShiYingError.downloadFailed(error.localizedDescription))
            }
        } else if let continuation {
            self.continuation = nil
            continuation.resume(throwing: ShiYingError.downloadFailed("下载中断"))
        }
        session.finishTasksAndInvalidate()
    }
}
