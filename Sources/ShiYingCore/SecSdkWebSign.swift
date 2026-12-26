import CryptoKit
import Foundation

/// 抖音 2026 年 9 月起给详情接口加的网页签名 `x-secsdk-web-signature`。
/// 算法：md5("{uifid}_{时间戳}_{盐}_{按 URLSearchParams 规则编码的整条查询串}")
enum SecSdkWebSign {
    static let salt = "A96D855A08C0A9707F8BEF0D9A527E4E"
    static let signatureParam = "x-secsdk-web-signature"
    static let expireHeader = "x-secsdk-web-expire"

    static func encode(_ value: String) -> String {
        let allowed = CharacterSet(
            charactersIn: "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789*-._~")
        return value.addingPercentEncoding(withAllowedCharacters: allowed) ?? value
    }

    static func md5Hex(_ text: String) -> String {
        Insecure.MD5.hash(data: Data(text.utf8))
            .map { String(format: "%02x", $0) }
            .joined()
    }

    static func sign(params: String, uifid: String, timestamp: Int) -> (query: String, signature: String) {
        var pairs: [(String, String)] = params
            .split(separator: "&", omittingEmptySubsequences: false)
            .map { pair in
                let parts = pair.split(separator: "=", maxSplits: 1, omittingEmptySubsequences: false)
                let key = parts.first.map(String.init) ?? ""
                let value = parts.count > 1 ? String(parts[1]) : ""
                return (key, value)
            }
        if !pairs.contains(where: { $0.0 == "uifid" }) {
            pairs.append(("uifid", uifid))
        }
        let stamp = String(timestamp)
        pairs.append(("timestamp", stamp))
        let query = pairs
            .map { "\(encode($0.0))=\(encode($0.1))" }
            .joined(separator: "&")
        let signature = md5Hex("\(uifid)_\(stamp)_\(salt)_\(query)")
        return (query, signature)
    }
}
