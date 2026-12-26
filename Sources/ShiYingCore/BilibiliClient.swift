import Foundation

/// 哔哩哔哩视频解析与下载。
/// 未登录的游客态通过 playurl 的 durl（单文件 MP4，带音轨）取流，最高 720P。
public actor BilibiliClient {
    public static let userAgent = DouyinClient.userAgent

    private let session: URLSession
    private var buvid3: String?
    private var buvid4: String?

    public init() {
        let config = URLSessionConfiguration.ephemeral
        config.timeoutIntervalForRequest = 30
        config.timeoutIntervalForResource = 300
        config.httpShouldSetCookies = false
        config.httpCookieAcceptPolicy = .never
        session = URLSession(configuration: config)
    }

    // MARK: - 基础请求

    private func load(_ request: URLRequest) async throws -> (Data, URLResponse) {
        do {
            return try await session.data(for: request)
        } catch let error as URLError where error.code == .cancelled {
            throw CancellationError()
        } catch let error as URLError {
            throw ShiYingError.network(error.localizedDescription)
        }
    }

    private func baseHeaders(referer: String) -> [String: String] {
        var headers = [
            "User-Agent": BilibiliClient.userAgent,
            "Referer": referer,
            "Origin": "https://www.bilibili.com",
            "Accept": "application/json, text/plain, */*",
            "Accept-Language": "zh-CN,zh;q=0.9",
        ]
        if let cookie = cookieHeader { headers["Cookie"] = cookie }
        return headers
    }

    private var cookieHeader: String? {
        var parts: [String] = []
        if let buvid3 { parts.append("buvid3=\(buvid3)") }
        if let buvid4 { parts.append("buvid4=\(buvid4)") }
        return parts.isEmpty ? nil : parts.joined(separator: "; ")
    }

    /// 游客态也要带 buvid，否则 view / playurl 会被 412 风控拦截。
    private func ensureSession(force: Bool = false) async throws {
        if force {
            buvid3 = nil
            buvid4 = nil
        }
        if buvid3 != nil { return }

        guard let url = URL(string: "https://api.bilibili.com/x/frontend/finger/spi") else {
            throw ShiYingError.network("请求地址无效")
        }
        var request = URLRequest(url: url)
        request.setValue(BilibiliClient.userAgent, forHTTPHeaderField: "User-Agent")
        request.setValue("https://www.bilibili.com/", forHTTPHeaderField: "Referer")
        request.setValue("application/json, text/plain, */*", forHTTPHeaderField: "Accept")
        let (data, response) = try await load(request)
        guard let http = response as? HTTPURLResponse else {
            throw ShiYingError.network("响应异常")
        }
        if http.statusCode == 412 { throw ShiYingError.blocked }
        guard http.statusCode == 200 else { throw ShiYingError.http(http.statusCode) }

        guard let json = try? JSONSerialization.jsonObject(with: data) as? [String: Any],
              let payload = json["data"] as? [String: Any],
              let b3 = payload["b_3"] as? String, !b3.isEmpty,
              let b4 = payload["b_4"] as? String, !b4.isEmpty else {
            throw ShiYingError.badResponse("获取哔哩哔哩临时凭证失败")
        }
        buvid3 = b3
        buvid4 = b4
    }

    private func apiData(path: String, query: [URLQueryItem], referer: String) async throws -> [String: Any] {
        guard var components = URLComponents(string: "https://api.bilibili.com\(path)") else {
            throw ShiYingError.network("请求地址无效")
        }
        components.queryItems = query
        guard let url = components.url else { throw ShiYingError.network("请求地址无效") }

        var request = URLRequest(url: url)
        for (key, value) in baseHeaders(referer: referer) {
            request.setValue(value, forHTTPHeaderField: key)
        }
        let (data, response) = try await load(request)
        guard let http = response as? HTTPURLResponse else {
            throw ShiYingError.network("响应异常")
        }
        if http.statusCode == 412 { throw ShiYingError.blocked }
        guard http.statusCode == 200 else { throw ShiYingError.http(http.statusCode) }
        guard let json = try? JSONSerialization.jsonObject(with: data) as? [String: Any] else {
            throw ShiYingError.badResponse("接口数据解析失败")
        }
        let code = (json["code"] as? NSNumber)?.intValue ?? 0
        if code != 0 {
            throw BilibiliClient.error(for: code, message: json["message"] as? String ?? "")
        }
        guard let payload = json["data"] as? [String: Any] else {
            throw ShiYingError.videoUnavailable
        }
        return payload
    }

    private static func error(for code: Int, message: String) -> ShiYingError {
        switch code {
        case -404, 62002, 62012:
            return .videoUnavailable
        case -412, -352, -799, -509:
            return .blocked
        case 62004:
            return .badResponse("稿件审核中，暂时无法保存")
        case -10403, -4043:
            return .badResponse("该视频有地区限制，无法保存")
        case -400:
            return .badResponse("哔哩哔哩接口参数有误，可能视频地址已失效")
        default:
            let detail = message.isEmpty ? "错误码 \(code)" : "\(message)（错误码 \(code)）"
            return .badResponse("哔哩哔哩接口返回错误：\(detail)")
        }
    }

    // MARK: - 链接与详情

    private func resolve(_ target: BilibiliTarget) async throws -> BilibiliReference {
        switch target {
        case .video(let reference):
            return reference
        case .shortLink(let url):
            var request = URLRequest(url: url)
            request.setValue(BilibiliClient.userAgent, forHTTPHeaderField: "User-Agent")
            request.setValue("text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8",
                             forHTTPHeaderField: "Accept")
            request.setValue("zh-CN,zh;q=0.9", forHTTPHeaderField: "Accept-Language")
            let (data, response) = try await load(request)
            if let final = response.url, let target = BilibiliLink.target(fromURL: final, in: final.absoluteString),
               case .video(let reference) = target {
                return reference
            }
            if let html = String(data: data, encoding: .utf8) {
                if let target = BilibiliLink.target(from: html), case .video(let reference) = target {
                    return reference
                }
            }
            throw ShiYingError.invalidLink
        }
    }

    public func fetchVideo(link: String, onStatus: ((String) -> Void)? = nil) async throws -> VideoItem {
        guard let target = BilibiliLink.target(from: link) else {
            throw ShiYingError.invalidLink
        }

        // 短链先联网还原成 BV 号。
        let reference: BilibiliReference
        do {
            onStatus?("正在解析链接…")
            reference = try await resolve(target)
        } catch let error as ShiYingError {
            throw error
        } catch is CancellationError {
            throw CancellationError()
        } catch {
            throw ShiYingError.network(error.localizedDescription)
        }

        var lastError: Error = ShiYingError.blocked
        for attempt in 1...3 {
            do {
                onStatus?(attempt == 1 ? "正在获取哔哩哔哩视频信息…" : "解析失败，正在重试（第 \(attempt) 次）…")
                if attempt > 1 {
                    try await Task.sleep(nanoseconds: UInt64(attempt - 1) * 1_200_000_000)
                    try await ensureSession(force: true)
                } else {
                    try await ensureSession()
                }
                return try await fetch(reference: reference)
            } catch let error as ShiYingError {
                lastError = error
                if attempt < 3, BilibiliClient.isRetryable(error) { continue }
                throw error
            } catch is CancellationError {
                throw CancellationError()
            } catch {
                lastError = ShiYingError.network(error.localizedDescription)
                if attempt < 3 { continue }
            }
        }
        throw lastError
    }

    private static func isRetryable(_ error: ShiYingError) -> Bool {
        switch error {
        case .blocked, .network:
            return true
        case .http(let status):
            return status >= 500
        default:
            return false
        }
    }

    private func fetch(reference: BilibiliReference) async throws -> VideoItem {
        let viewQuery: [URLQueryItem]
        let referer: String
        if let bvid = reference.bvid {
            viewQuery = [URLQueryItem(name: "bvid", value: bvid)]
            referer = "https://www.bilibili.com/video/\(bvid)"
        } else if let aid = reference.aid {
            viewQuery = [URLQueryItem(name: "aid", value: String(aid))]
            referer = "https://www.bilibili.com/video/av\(aid)"
        } else {
            throw ShiYingError.invalidLink
        }

        let viewData = try await apiData(
            path: "/x/web-interface/view", query: viewQuery, referer: referer)
        let parsed = try BilibiliVideoParser.parseView(viewData, page: reference.page)

        var byQuality: [Int: VideoStream] = [:]
        var sawMultipleSegments = false

        let first = try await playURL(parsed, qn: 127)
        if let stream = first.stream { byQuality[first.quality] = stream }
        sawMultipleSegments = first.hasMultipleSegments

        for qn in first.acceptedQualities where qn != first.quality {
            guard let info = try? await playURL(parsed, qn: qn) else { continue }
            if info.hasMultipleSegments { sawMultipleSegments = true }
            if let stream = info.stream { byQuality[info.quality] = stream }
        }

        guard !byQuality.isEmpty else {
            if sawMultipleSegments {
                throw ShiYingError.badResponse("这个视频由多个分段组成，暂时无法直接保存")
            }
            throw ShiYingError.noVideoStream
        }

        let streams = byQuality.values.sorted { lhs, rhs in
            if lhs.pixelCount != rhs.pixelCount { return lhs.pixelCount > rhs.pixelCount }
            if lhs.bitrate != rhs.bitrate { return lhs.bitrate > rhs.bitrate }
            return lhs.sizeBytes > rhs.sizeBytes
        }

        return VideoItem(
            source: .bilibili,
            id: parsed.bvid,
            description: parsed.title,
            author: parsed.author,
            durationMS: parsed.durationMS,
            streams: streams,
            coverURL: parsed.coverURL)
    }

    private func playURL(_ video: BilibiliParsedView, qn: Int) async throws -> BilibiliPlayInfo {
        let query = [
            URLQueryItem(name: "bvid", value: video.bvid),
            URLQueryItem(name: "cid", value: String(video.cid)),
            URLQueryItem(name: "qn", value: String(qn)),
            URLQueryItem(name: "fnval", value: "1"),
            URLQueryItem(name: "fnver", value: "0"),
            URLQueryItem(name: "fourk", value: "1"),
        ]
        let data = try await apiData(
            path: "/x/player/playurl",
            query: query,
            referer: "https://www.bilibili.com/video/\(video.bvid)")
        return BilibiliVideoParser.parsePlayInfo(data, width: video.width, height: video.height)
    }

    // MARK: - 下载

    @discardableResult
    public func download(video: VideoItem, quality: VideoQuality = .best, to directory: URL,
                         onProgress: @escaping (Double) -> Void) async throws -> URL {
        let destination = FileNaming.uniqueDestination(
            in: directory, baseName: video.baseName, fileExtension: "mp4")
        return try await VideoDownloader(userAgent: BilibiliClient.userAgent, referer: VideoSource.bilibili.referer)
            .download(video.stream(for: quality), to: destination, onProgress: onProgress)
    }
}
