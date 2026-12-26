import Foundation
import Testing
@testable import ShiYingCore

struct BilibiliParsingTests {
    private func data(from json: String) throws -> [String: Any] {
        let raw = Data(json.utf8)
        return try #require(try JSONSerialization.jsonObject(with: raw) as? [String: Any])
    }

    private func viewJSON(pageCount: Int = 2, rotate: Int = 0) -> String {
        let pages: [String: Any] = [
            "title": "和Links徒步三天，拍出了影视飓风最长的一期",
            "bvid": "BV1knSMzvEic",
            "aid": 117839121875959,
            "cid": 44722291897,
            "owner": ["name": "影视飓风"],
            "duration": 3857,
            "pic": "http://i0.hdslb.com/bfs/archive/0e65.jpg",
            "dimension": ["width": 3840, "height": 2160, "rotate": rotate],
            "pages": (1...pageCount).map { index in
                [
                    "cid": 44722291897 + index - 1,
                    "page": index,
                    "part": index == 1 ? "和Links徒步三天，拍出了影视飓风最长的一期" : "番外 \(index)",
                    "duration": index == 1 ? 3857 : 120,
                    "dimension": ["width": 3840, "height": 2160, "rotate": rotate],
                ] as [String: Any]
            },
        ]
        let root: [String: Any] = ["code": 0, "data": pages]
        return String(data: try! JSONSerialization.data(withJSONObject: root), encoding: .utf8)!
    }

    private func viewData(pageCount: Int = 2, rotate: Int = 0) throws -> [String: Any] {
        let root = try data(from: viewJSON(pageCount: pageCount, rotate: rotate))
        return try #require(root["data"] as? [String: Any])
    }

    @Test func testParsesViewAndSelectsFirstPage() throws {
        let parsed = try BilibiliVideoParser.parseView(try viewData())
        #expect(parsed.bvid == "BV1knSMzvEic")
        #expect(parsed.aid == 117839121875959)
        #expect(parsed.cid == 44722291897)
        #expect(parsed.title == "和Links徒步三天，拍出了影视飓风最长的一期")
        #expect(parsed.author == "影视飓风")
        #expect(parsed.durationMS == 3_857_000)
        #expect(parsed.width == 3840)
        #expect(parsed.height == 2160)
        #expect(parsed.page == 1)
        #expect(parsed.pageCount == 2)
        // http 封面升级为 https，避免 ATS 拦截
        #expect(parsed.coverURL?.absoluteString.hasPrefix("https://i0.hdslb.com") == true)
    }

    @Test func testSelectsRequestedPage() throws {
        let parsed = try BilibiliVideoParser.parseView(try viewData(), page: 2)
        #expect(parsed.cid == 44722291898)
        #expect(parsed.durationMS == 120_000)
        #expect(parsed.title == "和Links徒步三天，拍出了影视飓风最长的一期 · P2 番外 2")
        #expect(parsed.page == 2)
    }

    @Test func testPageOutOfRangeIsRejected() throws {
        do {
            _ = try BilibiliVideoParser.parseView(try viewData(pageCount: 1), page: 2)
            Issue.record("应拒绝不存在的分P")
        } catch let error as ShiYingError {
            guard case .badResponse(let message) = error else {
                Issue.record("错误类型不对：\(error)")
                return
            }
            #expect(message.contains("只有 1 个分P"))
        }
    }

    @Test func testRotatedDimensionIsSwapped() throws {
        let parsed = try BilibiliVideoParser.parseView(try viewData(pageCount: 1, rotate: 90))
        #expect(parsed.width == 2160)
        #expect(parsed.height == 3840)
    }

    @Test func testParsesProgressivePlayURL() throws {
        let raw = """
        {
          "quality": 64,
          "accept_quality": [64, 16],
          "video_codecid": 7,
          "durl": [{
            "order": 1, "length": 299515, "size": 31547719,
            "url": "https://upos-sz-mirrorcosov.bilivideo.com/upgcxcode/a.mp4?e=1",
            "backup_url": ["https://upos-hz-mirrorakam.akamaized.net/a.mp4?e=2"]
          }],
          "support_formats": [
            {"quality": 64, "new_description": "720P 准高清", "display_desc": "720P"},
            {"quality": 16, "new_description": "360P 流畅", "display_desc": "360P"}
          ]
        }
        """
        let info = BilibiliVideoParser.parsePlayInfo(try data(from: raw), width: 1426, height: 1080)
        #expect(info.quality == 64)
        #expect(info.acceptedQualities == [64, 16])
        #expect(info.hasMultipleSegments == false)
        let stream = try #require(info.stream)
        #expect(stream.urls.count == 2)
        #expect(stream.urls[0].absoluteString.hasPrefix("https://upos-sz-mirrorcosov"))
        #expect(stream.sizeBytes == 31_547_719)
        #expect(stream.codec == "h264")
        #expect(stream.gearName == "720P")
        #expect(stream.shortSide == 720)
        #expect(stream.width == 950)
        #expect(stream.height == 720)
        #expect(stream.bitrate == 842_634)
    }

    @Test func testScalesLandscapeAndPortraitDimensions() {
        let landscape = BilibiliVideoParser.parsePlayInfo([
            "quality": 64, "accept_quality": [64], "video_codecid": 7,
            "durl": [["order": 1, "length": 1000, "size": 1000, "url": "https://cdn.example.com/v.mp4"]],
        ], width: 3840, height: 2160)
        #expect(landscape.stream?.width == 1280)
        #expect(landscape.stream?.height == 720)

        let portrait = BilibiliVideoParser.parsePlayInfo([
            "quality": 16, "accept_quality": [16], "video_codecid": 7,
            "durl": [["order": 1, "length": 1000, "size": 1000, "url": "https://cdn.example.com/v.mp4"]],
        ], width: 1080, height: 1920)
        #expect(portrait.stream?.width == 360)
        #expect(portrait.stream?.height == 640)
    }

    @Test func testMultipleSegmentsAreFlaggedInsteadOfSilentlyTruncated() throws {
        let raw = """
        {"quality": 64, "accept_quality": [64], "video_codecid": 7,
         "durl": [
           {"order": 1, "length": 1000, "size": 1000, "url": "https://cdn.example.com/1.mp4"},
           {"order": 2, "length": 1000, "size": 1000, "url": "https://cdn.example.com/2.mp4"}
         ]}
        """
        let info = BilibiliVideoParser.parsePlayInfo(try data(from: raw), width: 1280, height: 720)
        #expect(info.hasMultipleSegments)
        #expect(info.stream == nil)
    }

    @Test func testUnknownSupportFormatFallsBackToNominalName() throws {
        let raw = """
        {"quality": 16, "accept_quality": [16],
         "durl": [{"order": 1, "length": 1000, "size": 1000, "url": "https://cdn.example.com/v.mp4"}]}
        """
        let info = BilibiliVideoParser.parsePlayInfo(try data(from: raw), width: 1280, height: 720)
        #expect(info.stream?.gearName == "360P")
        #expect(BilibiliVideoParser.nominalShortSide(for: 64) == 720)
        #expect(BilibiliVideoParser.nominalShortSide(for: 80) == 1080)
        #expect(BilibiliVideoParser.nominalShortSide(for: 999) == nil)
    }

    @Test func testBilibiliStreamSelectionRespectsRequestedQuality() {
        let streams = [720, 360].map { short in
            VideoStream(urls: [URL(string: "https://cdn.example.com/\(short).mp4")!],
                        width: short == 720 ? 1280 : 640, height: short,
                        bitrate: 0, sizeBytes: 0, codec: "h264", gearName: "\(short)P")
        }
        let video = VideoItem(source: .bilibili, id: "BV1knSMzvEic", description: "标题", author: "作者",
                              durationMS: 1000, streams: streams, coverURL: nil)
        #expect(video.stream(for: .best).shortSide == 720)
        #expect(video.stream(for: .fhd1080).shortSide == 720)
        #expect(video.stream(for: .sd360).shortSide == 360)
        #expect(video.baseName == "作者 - 标题")
        #expect(video.displayAuthor == "作者")
    }
}
