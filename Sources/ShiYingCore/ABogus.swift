import Foundation

/// 抖音 Web 端 a_bogus 签名算法（依据 Apache-2.0 许可的开源算法实现移植）
/// 参数与结果与官方 web 端保持一致，用于通过 douyin.com 接口的风控校验。
public final class ABogus {
    private static let salt = "cus"
    private static let uaKey: [UInt8] = [0x00, 0x01, 0x0E]

    private static let character = Array(
        "Dkdpgh2ZmsQB80/MfvV36XI1R45-WUAlEixNLwoqYTOPuzKFjJnry79HbGcaStCe".utf8).map { Int($0) }
    private static let character2 = Array(
        "ckdp1h4ZKsUB80/Mfvw36XIgR25+WQAlEi7NLboqYTOPuzmFjJnryx9HVGDaStCe".utf8).map { Int($0) }

    private static let sortIndex = [
        18, 20, 52, 26, 30, 34, 58, 38, 40, 53, 42, 21, 27, 54, 55, 31, 35, 57, 39, 41, 43, 22, 28,
        32, 60, 36, 23, 29, 33, 37, 44, 45, 59, 46, 47, 48, 49, 50, 24, 25, 65, 66, 70, 71,
    ]

    private static let sortIndex2 = [
        18, 20, 26, 30, 34, 38, 40, 42, 21, 27, 31, 35, 39, 41, 43, 22, 28, 32, 36, 23, 29, 33, 37,
        44, 45, 46, 47, 48, 49, 50, 24, 25, 52, 53, 54, 55, 57, 58, 59, 60, 65, 66, 70, 71,
    ]

    private static let pristineBigArray: [Int] = [
        121, 243, 55, 234, 103, 36, 47, 228, 30, 231, 106, 6, 115, 95, 78, 101, 250, 207, 198, 50,
        139, 227, 220, 105, 97, 143, 34, 28, 194, 215, 18, 100, 159, 160, 43, 8, 169, 217, 180, 120,
        247, 45, 90, 11, 27, 197, 46, 3, 84, 72, 5, 68, 62, 56, 221, 75, 144, 79, 73, 161,
        178, 81, 64, 187, 134, 117, 186, 118, 16, 241, 130, 71, 89, 147, 122, 129, 65, 40, 88, 150,
        110, 219, 199, 255, 181, 254, 48, 4, 195, 248, 208, 32, 116, 167, 69, 201, 17, 124, 125, 104,
        96, 83, 80, 127, 236, 108, 154, 126, 204, 15, 20, 135, 112, 158, 13, 1, 188, 164, 210, 237,
        222, 98, 212, 77, 253, 42, 170, 202, 26, 22, 29, 182, 251, 10, 173, 152, 58, 138, 54, 141,
        185, 33, 157, 31, 252, 132, 233, 235, 102, 196, 191, 223, 240, 148, 39, 123, 92, 82, 128, 109,
        57, 24, 38, 113, 209, 245, 2, 119, 153, 229, 189, 214, 230, 174, 232, 63, 52, 205, 86, 140,
        66, 175, 111, 171, 246, 133, 238, 193, 99, 60, 74, 91, 225, 51, 76, 37, 145, 211, 166, 151,
        213, 206, 0, 200, 244, 176, 218, 44, 184, 172, 49, 216, 93, 168, 53, 21, 183, 41, 67, 85,
        224, 155, 226, 242, 87, 177, 146, 70, 190, 12, 162, 19, 137, 114, 25, 165, 163, 192, 23, 59,
        9, 94, 179, 107, 35, 7, 142, 131, 239, 203, 149, 136, 61, 249, 14, 156,
    ]

    public let userAgent: String
    public let browserFP: String

    public init(userAgent: String, browserFP: String? = nil) {
        self.userAgent = userAgent
        self.browserFP = browserFP ?? ABogus.generateFingerprint()
    }

    // MARK: - 浏览器指纹

    public static func generateFingerprint(platform: String = "Win32") -> String {
        func rnd(_ a: Int, _ b: Int) -> Int { Int.random(in: a...b) }
        let innerWidth = rnd(1024, 1920)
        let innerHeight = rnd(768, 1080)
        let outerWidth = innerWidth + rnd(24, 32)
        let outerHeight = innerHeight + rnd(75, 90)
        let screenY = [0, 30].randomElement()!
        let sizeWidth = rnd(1024, 1920)
        let sizeHeight = rnd(768, 1080)
        let availWidth = rnd(1280, 1920)
        let availHeight = rnd(800, 1080)
        return "\(innerWidth)|\(innerHeight)|\(outerWidth)|\(outerHeight)|0|\(screenY)|0|0|"
            + "\(sizeWidth)|\(sizeHeight)|\(availWidth)|\(availHeight)|"
            + "\(innerWidth)|\(innerHeight)|24|24|\(platform)"
    }

    // MARK: - 基础工具

    private static func sm3ToArray(_ bytes: [UInt8]) -> [Int] {
        SM3.hash(bytes).map { Int($0) }
    }

    private static func paramsToArray(_ text: String, addSalt: Bool = true) -> [Int] {
        let source = addSalt ? text + salt : text
        return sm3ToArray(Array(source.utf8))
    }

    private static func paramsToArray(_ bytes: [Int]) -> [Int] {
        sm3ToArray(bytes.map { UInt8($0 & 0xff) })
    }

    /// 与 Python 版 transform_bytes 等价：基于状态数组的流式异或变换
    /// 注意：中间值可能超过 255（原算法以 Unicode 字符承载），因此统一用 Int 保存
    private static func transformBytes(_ values: [Int], big: inout [Int]) -> [Int] {
        var result = [Int](repeating: 0, count: values.count)
        var indexB = big[1]
        var initialValue = 0
        var valueE = 0
        let n = big.count

        for (index, charValue) in values.enumerated() {
            var sumInitial: Int
            if index == 0 {
                initialValue = big[indexB]
                sumInitial = indexB + initialValue
                big[1] = initialValue
                big[indexB] = indexB
            } else {
                sumInitial = initialValue + valueE
            }

            sumInitial %= n
            let valueF = big[sumInitial]
            result[index] = charValue ^ valueF

            let idx = (index + 2) % n
            valueE = big[idx]
            sumInitial = (indexB + valueE) % n
            initialValue = big[sumInitial]
            big[sumInitial] = big[idx]
            big[idx] = initialValue
            indexB = sumInitial
        }
        return result
    }

    /// 与 Python 版 base64_encode 等价（输入按 8 位二进制分组，自定义字符表）
    private static func base64Encode(_ input: [UInt8], alphabetIndex: Int) -> [UInt8] {
        let alphabet = alphabetIndex == 0 ? character : character2
        var bits = ""
        for byte in input {
            bits += String(byte, radix: 2).leftPadded(to: 8, with: "0")
        }
        let paddingLength = (6 - bits.count % 6) % 6
        bits += String(repeating: "0", count: paddingLength)

        var output = [UInt8]()
        var idx = bits.startIndex
        while idx < bits.endIndex {
            let end = bits.index(idx, offsetBy: 6)
            let chunk = String(bits[idx..<end])
            output.append(UInt8(alphabet[Int(chunk, radix: 2) ?? 0]))
            idx = end
        }
        let padCount = paddingLength / 2
        for _ in 0..<padCount { output.append(0x3D) }
        return output
    }

    /// 与 Python 版 abogus_encode 等价（3 个值 -> 4 字符，带位移与填充）
    private static func abogusEncode(_ values: [Int], alphabetIndex: Int) -> String {
        let alphabet = alphabetIndex == 0 ? character : character2
        var out = [UInt8]()
        var i = 0
        let masks: [(Int, Int)] = [(18, 0xFC0000), (12, 0x03F000), (6, 0x0FC0), (0, 0x3F)]

        while i < values.count {
            var n = 0
            if i + 2 < values.count {
                n = (values[i] << 16) | (values[i + 1] << 8) | values[i + 2]
            } else if i + 1 < values.count {
                n = (values[i] << 16) | (values[i + 1] << 8)
            } else {
                n = values[i] << 16
            }

            for (j, k) in masks {
                if j == 6 && i + 1 >= values.count { break }
                if j == 0 && i + 2 >= values.count { break }
                out.append(UInt8(alphabet[(n & k) >> j]))
            }
            i += 3
        }

        let pad = (4 - out.count % 4) % 4
        var text = String(decoding: out, as: UTF8.self)
        text += String(repeating: "=", count: pad)
        return text
    }

    private static func rc4Encrypt(key: [UInt8], plaintext: [UInt8]) -> [UInt8] {
        var s = Array(0..<256)
        var j = 0
        for i in 0..<256 {
            j = (j + s[i] + Int(key[i % key.count])) % 256
            s.swapAt(i, j)
        }
        var out = [UInt8](repeating: 0, count: plaintext.count)
        var i = 0
        j = 0
        for (index, byte) in plaintext.enumerated() {
            i = (i + 1) % 256
            j = (j + s[i]) % 256
            s.swapAt(i, j)
            let k = s[(s[i] + s[j]) % 256]
            out[index] = byte ^ UInt8(k & 0xff)
        }
        return out
    }

    private static func randomBytes(_ length: Int = 3) -> [Int] {
        func jsShiftRight(_ val: Int, _ n: Int) -> Int { (val % 0x10000_0000) >> n }
        var result = [Int]()
        for _ in 0..<length {
            let rd = Int.random(in: 0..<10000)
            result.append(((rd & 255) & 170) | 1)
            result.append(((rd & 255) & 85) | 2)
            result.append((jsShiftRight(rd, 8) & 170) | 5)
            result.append((jsShiftRight(rd, 8) & 85) | 40)
        }
        return result
    }

    // MARK: - 签名

    /// 生成 a_bogus 签名值（timestamp / randomOverride 仅用于算法自检）
    public func sign(params: String, body: String = "",
                     timestamp: Int? = nil, randomOverride: [Int]? = nil) -> String {
        var big = ABogus.pristineBigArray

        let array1 = ABogus.paramsToArray(ABogus.paramsToArray(params))
        let array2 = ABogus.paramsToArray(ABogus.paramsToArray(body))

        let uaCipher = ABogus.rc4Encrypt(key: ABogus.uaKey, plaintext: Array(userAgent.utf8))
        let uaBase64 = ABogus.base64Encode(uaCipher, alphabetIndex: 1)
        let array3 = ABogus.sm3ToArray(uaBase64)

        let startEncryption = timestamp ?? Int(Date().timeIntervalSince1970 * 1000)
        let options = [0, 1, 14]
        let aid = 6383
        let pageId = 0

        var abDir = [Int: Int]()
        abDir[8] = 3
        abDir[18] = 44
        abDir[66] = 0
        abDir[69] = 0
        abDir[70] = 0
        abDir[71] = 0

        abDir[20] = (startEncryption >> 24) & 255
        abDir[21] = (startEncryption >> 16) & 255
        abDir[22] = (startEncryption >> 8) & 255
        abDir[23] = startEncryption & 255
        abDir[24] = Int(Double(startEncryption) / pow(256, 4))
        abDir[25] = Int(Double(startEncryption) / pow(256, 5))

        abDir[26] = (options[0] >> 24) & 255
        abDir[27] = (options[0] >> 16) & 255
        abDir[28] = (options[0] >> 8) & 255
        abDir[29] = options[0] & 255

        abDir[30] = Int(Double(options[1]) / 256) & 255
        abDir[31] = options[1] % 256 & 255
        abDir[32] = (options[1] >> 24) & 255
        abDir[33] = (options[1] >> 16) & 255

        abDir[34] = (options[2] >> 24) & 255
        abDir[35] = (options[2] >> 16) & 255
        abDir[36] = (options[2] >> 8) & 255
        abDir[37] = options[2] & 255

        abDir[38] = array1[21]
        abDir[39] = array1[22]
        abDir[40] = array2[21]
        abDir[41] = array2[22]
        abDir[42] = array3[23]
        abDir[43] = array3[24]

        let endEncryption = timestamp ?? Int(Date().timeIntervalSince1970 * 1000)
        abDir[44] = (endEncryption >> 24) & 255
        abDir[45] = (endEncryption >> 16) & 255
        abDir[46] = (endEncryption >> 8) & 255
        abDir[47] = endEncryption & 255
        abDir[48] = abDir[8]
        abDir[49] = Int(Double(endEncryption) / pow(256, 4))
        abDir[50] = Int(Double(endEncryption) / pow(256, 5))

        abDir[51] = (pageId >> 24) & 255
        abDir[52] = (pageId >> 16) & 255
        abDir[53] = (pageId >> 8) & 255
        abDir[54] = pageId & 255
        abDir[55] = pageId
        abDir[56] = aid
        abDir[57] = aid & 255
        abDir[58] = (aid >> 8) & 255
        abDir[59] = (aid >> 16) & 255
        abDir[60] = (aid >> 24) & 255
        abDir[64] = browserFP.count
        abDir[65] = browserFP.count

        var sortedValues = ABogus.sortIndex.map { abDir[$0] ?? 0 }
        let fpBytes = Array(browserFP.utf8).map { Int($0) }
        var abXor = (browserFP.count & 255) >> 8 & 255
        for index in 0..<(ABogus.sortIndex2.count - 1) {
            if index == 0 { abXor = abDir[ABogus.sortIndex2[index]] ?? 0 }
            abXor ^= abDir[ABogus.sortIndex2[index + 1]] ?? 0
        }
        sortedValues.append(contentsOf: fpBytes)
        sortedValues.append(abXor & 0xff)

        let transformed = ABogus.transformBytes(sortedValues, big: &big)
        let payload = (randomOverride ?? ABogus.randomBytes()) + transformed
        return ABogus.abogusEncode(payload, alphabetIndex: 0)
    }
}

private extension String {
    func leftPadded(to width: Int, with character: Character) -> String {
        if count >= width { return self }
        return String(repeating: character, count: width - count) + self
    }
}
