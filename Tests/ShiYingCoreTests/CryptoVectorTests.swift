import Foundation
import Testing
@testable import ShiYingCore

struct CryptoVectorTests {
    private func hex(_ bytes: [UInt8]) -> String {
        bytes.map { String(format: "%02x", $0) }.joined()
    }

    @Test func testSM3StandardVectors() {
        #expect(hex(SM3.hash(Array("abc".utf8))) == "66c7f0f462eeedd9d1f2d46bdc10e4e24167c4875cf2f7a2297da02b8f4ba8e0")
        #expect(hex(SM3.hash(Array(String(repeating: "abcd", count: 16).utf8))) == "debe9ff92275b8a138604889c18e5a4d6fdb70e5387e5765293dcba39c0c5732")
    }

    @Test func testABogusMatchesKnownVector() {
        let bogus = ABogus(
            userAgent: "Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/122.0.0.0 Safari/537.36",
            browserFP: "1512|982|1540|1064|0|0|0|0|1512|982|1512|982|1512|982|24|24|MacIntel")
        let signature = bogus.sign(
            params: "device_platform=webapp&aid=6383&aweme_id=7663731398989204762",
            timestamp: 1790179478000,
            randomOverride: [1, 2, 5, 40, 1, 2, 5, 40, 1, 2, 5, 40])
        #expect(signature == "DfmhQDgdkVEkDE6Y56KLfY3q6lB3Y20j0SVkMD2fUxfeey39HMPj9exoIhiv0H8jFs/jIeSjy4hbT3KkrQCb0Hwf9Wvx/2CZsLU0t-P2so0j53inCLRQE0wP-wsAtFemsvH1E/i8ow5GSY8sAVAJ5kIlO62kFobyifELtA8=")
    }

    @Test func testSecSdkEncodingMatchesURLSearchParams() {
        #expect(SecSdkWebSign.encode("Mac OS") == "Mac%20OS")
        #expect(SecSdkWebSign.encode("a*b-_.~!'()") == "a*b-_.~%21%27%28%29")
        #expect(SecSdkWebSign.encode("a b*c-d.e_f~g!h'i(j)k") == "a%20b*c-d.e_f~g%21h%27i%28j%29k")
    }

    @Test func testSecSdkSignatureMatchesKnownVector() {
        let signed = SecSdkWebSign.sign(
            params: "aweme_id=7719467160490555456&device_platform=webapp&aid=6383",
            uifid: "uifid_test_123",
            timestamp: 1790179478)
        #expect(signed.query == "aweme_id=7719467160490555456&device_platform=webapp&aid=6383&uifid=uifid_test_123&timestamp=1790179478")
        #expect(signed.signature == "a0fe5c0188428175ab611da3039b2576")
    }

    @Test func testSecSdkSignatureAppendsUifidOnlyWhenMissing() {
        let signed = SecSdkWebSign.sign(
            params: "aweme_id=123&os_name=Mac+OS", uifid: "uifid-test", timestamp: 1700000000)
        #expect(signed.query == "aweme_id=123&os_name=Mac%2BOS&uifid=uifid-test&timestamp=1700000000")
        let expected = SecSdkWebSign.md5Hex(
            "uifid-test_1700000000_A96D855A08C0A9707F8BEF0D9A527E4E_" + signed.query)
        #expect(signed.signature == expected)
        #expect(signed.signature.count == 32)
        #expect(signed.signature.allSatisfy { $0.isHexDigit })
    }
}
