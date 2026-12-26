import Foundation

public actor DouyinClient {
    public static let userAgent =
        "Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/537.36 "
        + "(KHTML, like Gecko) Chrome/122.0.0.0 Safari/537.36"

    private let session: URLSession
    private let abogus: ABogus
    private var cookies: [String: String] = [:]

    public init() {
        let config = URLSessionConfiguration.ephemeral
        config.timeoutIntervalForRequest = 30
        config.timeoutIntervalForResource = 300
        config.httpShouldSetCookies = false
        config.httpCookieAcceptPolicy = .never
        session = URLSession(configuration: config)
        abogus = ABogus(
            userAgent: DouyinClient.userAgent,
            browserFP: ABogus.generateFingerprint(platform: "MacIntel"))
    }

    // MARK: - 会话与 Cookie

    private var cookieHeader: String {
        cookies.map { "\($0.key)=\($0.value)" }.joined(separator: "; ")
    }

    private var visitorID: String? {
        for name in ["uifid", "uifid_temp", "uifidtemp", "UIFID", "UIFID_TEMP", "UIFIDTEMP"] {
            if let value = cookies[name], !value.isEmpty { return value }
        }
        return nil
    }

    private func absorb(response: URLResponse) {
        guard let http = response as? HTTPURLResponse else { return }
        let attributes: Set<String> = [
            "path", "domain", "max-age", "expires", "samesite",
            "secure", "httponly", "comment", "version",
        ]
        for (key, value) in http.allHeaderFields {
            guard let name = key as? String, name.lowercased() == "set-cookie",
                  let raw = value as? String else { continue }
            let segments = raw.replacingOccurrences(
                of: #",\s*(?=[A-Za-z0-9_\-\.]+\s*=)"#,
                with: "\n",
                options: [.regularExpression])
            for segment in segments.split(separator: "\n") {
                let pair = segment.split(separator: ";").first.map(String.init) ?? ""
                let parts = pair.split(separator: "=", maxSplits: 1)
                guard parts.count == 2 else { continue }
                let cookieName = parts[0].trimmingCharacters(in: .whitespaces)
                if attributes.contains(cookieName.lowercased()) { continue }
                cookies[cookieName] = parts[1].trimmingCharacters(in: .whitespaces)
            }
        }
    }

    private func baseHeaders(referer: String) -> [String: String] {
        [
            "User-Agent": DouyinClient.userAgent,
            "Referer": referer,
            "Accept": "application/json, text/plain, */*",
            "Accept-Language": "zh-CN,zh;q=0.9",
            "Cookie": cookieHeader,
        ]
    }

    private static let baseParams = [
        "device_platform=webapp", "aid=6383", "channel=channel_pc_web", "pc_client_type=1",
        "version_code=170400", "version_name=17.4.0", "cookie_enabled=true",
        "screen_width=1512", "screen_height=982", "browser_language=zh-CN",
        "browser_platform=MacIntel", "browser_name=Chrome", "browser_version=122.0.0.0",
        "browser_online=true", "engine_name=Blink", "engine_version=122.0.0.0",
        "os_name=Mac+OS", "os_version=10.15.7", "platform=PC",
    ].joined(separator: "&")

    private func load(_ request: URLRequest) async throws -> (Data, URLResponse) {
        do {
            return try await session.data(for: request)
        } catch let error as URLError where error.code == .cancelled {
            throw CancellationError()
        } catch let error as URLError {
            throw ShiYingError.network(error.localizedDescription)
        }
    }

    /// 注册 ttwid -> 首页预热 -> feed 预热，拿到详情接口要求的 UIFID_TEMP。
    private func ensureSession(force: Bool = false) async throws {
        if !force && cookies["UIFID_TEMP"] != nil { return }
        if force { cookies.removeAll() }

        if cookies["ttwid"] == nil {
            var request = URLRequest(url: URL(string: "https://ttwid.bytedance.com/ttwid/union/register/")!)
            request.httpMethod = "POST"
            request.setValue("application/json", forHTTPHeaderField: "Content-Type")
            request.setValue(DouyinClient.userAgent, forHTTPHeaderField: "User-Agent")
            let payload: [String: Any] = [
                "region": "cn", "aid": 1768, "needFid": false, "service": "www.ixigua.com",
                "migrate_info": ["ticket": "", "source": "node"],
                "cbUrlProtocol": "https", "union": true,
            ]
            request.httpBody = try JSONSerialization.data(withJSONObject: payload)
            let (data, response) = try await load(request)
            absorb(response: response)
            if cookies["ttwid"] == nil {
                let text = String(data: data, encoding: .utf8) ?? ""
                throw ShiYingError.badResponse("获取临时凭证失败：\(text.prefix(120))")
            }
        }

        await warmUpHome()
        _ = try await signedJSON(
            path: "/aweme/v1/web/tab/feed/",
            params: DouyinClient.baseParams
                + "&count=2&refresh_index=1&tag_id=&type=0&is_auto_play=0"
                + "&downlink=10&effective_type=4g&round_trip_time=50",
            referer: "https://www.douyin.com/")
    }

    private func warmUpHome() async {
        var request = URLRequest(url: URL(string: "https://www.douyin.com/?recommend=1")!)
        request.setValue(DouyinClient.userAgent, forHTTPHeaderField: "User-Agent")
        request.setValue(cookieHeader, forHTTPHeaderField: "Cookie")
        request.setValue("text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8",
                         forHTTPHeaderField: "Accept")
        request.setValue("zh-CN,zh;q=0.9", forHTTPHeaderField: "Accept-Language")
        if let (_, response) = try? await session.data(for: request) {
            absorb(response: response)
        }
    }

    private func signedJSON(path: String, params: String, referer: String) async throws -> [String: Any] {
        let signature = abogus.sign(params: params)
        let encoded = signature.addingPercentEncoding(withAllowedCharacters: .alphanumerics) ?? signature
        return try await send(
            urlString: "https://www.douyin.com\(path)?\(params)&a_bogus=\(encoded)",
            referer: referer,
            extraHeaders: [:])
    }

    private func send(urlString: String, referer: String,
                      extraHeaders: [String: String]) async throws -> [String: Any] {
        guard let url = URL(string: urlString) else {
            throw ShiYingError.network("请求地址无效")
        }
        var request = URLRequest(url: url)
        for (key, value) in baseHeaders(referer: referer) {
            request.setValue(value, forHTTPHeaderField: key)
        }
        for (key, value) in extraHeaders {
            request.setValue(value, forHTTPHeaderField: key)
        }
        let (data, response) = try await load(request)
        absorb(response: response)
        guard let http = response as? HTTPURLResponse else {
            throw ShiYingError.network("响应异常")
        }
        if http.statusCode == 403 { throw ShiYingError.blocked }
        guard http.statusCode == 200 else { throw ShiYingError.http(http.statusCode) }
        guard let json = try? JSONSerialization.jsonObject(with: data) as? [String: Any] else {
            throw ShiYingError.badResponse("接口数据解析失败")
        }
        return json
    }

    // MARK: - 链接与详情

    public func resolveAwemeID(link: String) async throws -> String {
        let trimmed = link.trimmingCharacters(in: .whitespacesAndNewlines)
        guard let normalized = DouyinLink.extractInputs(from: trimmed).first else {
            throw ShiYingError.invalidLink
        }
        if !normalized.contains("v.douyin.com"), let id = DouyinLink.awemeID(from: normalized) {
            return id
        }
        guard let url = URL(string: normalized),
              let scheme = url.scheme?.lowercased(), scheme == "http" || scheme == "https" else {
            throw ShiYingError.invalidLink
        }
        var request = URLRequest(url: url)
        request.setValue(DouyinClient.userAgent, forHTTPHeaderField: "User-Agent")
        request.setValue("zh-CN,zh;q=0.9", forHTTPHeaderField: "Accept-Language")
        let (data, response) = try await load(request)
        absorb(response: response)
        if let final = response.url?.absoluteString, let id = DouyinLink.awemeID(from: final) {
            return id
        }
        if let html = String(data: data, encoding: .utf8), let id = DouyinLink.awemeID(from: html) {
            return id
        }
        throw ShiYingError.invalidLink
    }

    /// 解析链接并返回视频信息（含按画质排序的候选流）。403 风控会换干净会话退避重试。
    public func fetchVideo(link: String, onStatus: ((String) -> Void)? = nil) async throws -> DouyinVideo {
        let awemeID: String
        do {
            awemeID = try await resolveAwemeID(link: link)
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
                onStatus?(attempt == 1 ? "正在解析链接…" : "解析失败，正在重试（第 \(attempt) 次）…")
                if attempt == 1 {
                    try await ensureSession()
                } else {
                    try await Task.sleep(nanoseconds: UInt64(attempt - 1) * 1_200_000_000)
                    try await ensureSession(force: true)
                }
                let json = try await requestDetail(awemeID: awemeID)
                guard let detail = json["aweme_detail"] as? [String: Any] else {
                    throw ShiYingError.videoUnavailable
                }
                return try DouyinVideoParser.parse(detail: detail, awemeID: awemeID)
            } catch let error as ShiYingError {
                lastError = error
                switch error {
                case .blocked, .network, .http:
                    if attempt < 3 { continue }
                default:
                    break
                }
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

    private func requestDetail(awemeID: String) async throws -> [String: Any] {
        guard let uifid = visitorID else { throw ShiYingError.blocked }
        let params = "aweme_id=\(awemeID)&" + DouyinClient.baseParams
        let stamp = Int(Date().timeIntervalSince1970)
        let signed = SecSdkWebSign.sign(params: params, uifid: uifid, timestamp: stamp)
        return try await send(
            urlString: "https://www.douyin.com/aweme/v1/web/aweme/detail/"
                + "?\(signed.query)&\(SecSdkWebSign.signatureParam)=\(signed.signature)",
            referer: "https://www.douyin.com/video/\(awemeID)",
            extraHeaders: [
                "uifid": uifid,
                SecSdkWebSign.signatureParam: signed.signature,
                SecSdkWebSign.expireHeader: String(stamp),
            ])
    }

    // MARK: - 下载

    /// 按所选分辨率取流并下载到目录，自动处理重名（" (2)" 后缀）。
    @discardableResult
    public func download(video: DouyinVideo, quality: VideoQuality = .best, to directory: URL,
                         onProgress: @escaping (Double) -> Void) async throws -> URL {
        let destination = FileNaming.uniqueDestination(
            in: directory, baseName: video.baseName, fileExtension: "mp4")
        return try await VideoDownloader().download(
            video.stream(for: quality), to: destination, onProgress: onProgress)
    }
}
