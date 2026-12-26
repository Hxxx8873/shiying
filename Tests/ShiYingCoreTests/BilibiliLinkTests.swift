import Foundation
import Testing
@testable import ShiYingCore

struct BilibiliLinkTests {
    @Test func testExtractsBilibiliLinkFromShareText() {
        let text = "【2027春晚小品《心病》- 烂梗篇】 https://www.bilibili.com/video/BV1ZfSszkEgj/?share_source=copy_web&vd_source=abc"
        #expect(BilibiliLink.extractInputs(from: text) == [
            "https://www.bilibili.com/video/BV1ZfSszkEgj/?share_source=copy_web&vd_source=abc",
        ])
        guard case .video(let ref) = BilibiliLink.target(from: text) else {
            Issue.record("应解析出视频引用")
            return
        }
        #expect(ref.bvid == "BV1ZfSszkEgj")
        #expect(ref.page == 1)
    }

    @Test func testPageParameterIsPreserved() {
        let link = "https://www.bilibili.com/video/BV1ZfSszkEgj/?p=3&share_source=copy_web"
        guard case .video(let ref) = BilibiliLink.target(from: link) else {
            Issue.record("应解析出视频引用")
            return
        }
        #expect(ref.page == 3)

        guard case .video(let av) = BilibiliLink.target(from: "https://www.bilibili.com/video/av170001?p=2") else {
            Issue.record("应解析出 av 引用")
            return
        }
        #expect(av.aid == 170001)
        #expect(av.bvid == nil)
        #expect(av.page == 2)
    }

    @Test func testShortLinksBecomeTargetsForNetworkResolution() {
        guard case .shortLink(let url) = BilibiliLink.target(from: "看这个 https://b23.tv/abcDEF123 哈哈") else {
            Issue.record("应识别为短链")
            return
        }
        #expect(url.absoluteString == "https://b23.tv/abcDEF123")
        #expect(BilibiliLink.extractInputs(from: "看这个 https://b23.tv/abcDEF123 哈哈") == ["https://b23.tv/abcDEF123"])
    }

    @Test func testBareBVIDAndAVID() {
        #expect(BilibiliLink.extractInputs(from: "BV1ZfSszkEgj") == ["BV1ZfSszkEgj"])
        #expect(BilibiliLink.extractInputs(from: "  av170001 ") == ["av170001"])
        guard case .video(let ref) = BilibiliLink.target(from: "BV1ZfSszkEgj") else {
            Issue.record("应识别裸 BV 号")
            return
        }
        #expect(ref.bvid == "BV1ZfSszkEgj")
        #expect(ref.page == 1)
    }

    @Test func testOnlyBilibiliHostsAreAccepted() {
        #expect(BilibiliLink.isBilibili("https://www.bilibili.com/video/BV1ZfSszkEgj"))
        #expect(BilibiliLink.isBilibili("https://m.bilibili.com/video/BV1ZfSszkEgj"))
        #expect(BilibiliLink.isBilibili("https://b23.tv/abc"))
        #expect(!BilibiliLink.isBilibili("https://notbilibili.com/video/BV1ZfSszkEgj"))
        #expect(!BilibiliLink.isBilibili("https://example.com/bilibili.com/video/BV1ZfSszkEgj"))
        #expect(BilibiliLink.isBilibili("https://evilbilibili.com/video/BV1ZfSszkEgj") == false)
        #expect(BilibiliLink.extractInputs(from: "https://example.com/video/BV1ZfSszkEgj") == [])
    }

    @Test func testUnsupportedBilibiliPagesHaveNoTarget() {
        #expect(BilibiliLink.target(from: "https://www.bilibili.com/bangumi/play/ep123") == nil)
        #expect(BilibiliLink.extractInputs(from: "https://www.bilibili.com/read/cv123") != [])
    }

    @Test func testSourceDetection() {
        #expect(VideoSource.detect(in: "https://v.douyin.com/jxER-xM398Y/") == .douyin)
        #expect(VideoSource.detect(in: "https://www.bilibili.com/video/BV1ZfSszkEgj") == .bilibili)
        #expect(VideoSource.detect(in: "BV1ZfSszkEgj") == .bilibili)
        #expect(VideoSource.detect(in: "没有链接的普通文字") == nil)
        #expect(VideoSource.detect(in: "https://example.com/x") == nil)
    }

    @Test func testBilibiliFallbackNaming() {
        #expect(FileNaming.baseName(author: "", description: "", awemeID: "BV1ZfSszkEgj", source: .bilibili)
            == "哔哩哔哩用户 - 哔哩哔哩视频-BV1ZfSszkEgj")
        #expect(FileNaming.baseName(author: "影视飓风", description: "标题", awemeID: "BV1ZfSszkEgj", source: .bilibili)
            == "影视飓风 - 标题")
    }
}
