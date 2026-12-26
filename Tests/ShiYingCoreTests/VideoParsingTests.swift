import Foundation
import Testing
@testable import ShiYingCore

struct VideoParsingTests {
    private func detail(from json: String) throws -> [String: Any] {
        let data = Data(json.utf8)
        return try #require(try JSONSerialization.jsonObject(with: data) as? [String: Any])
    }


    private func expectParseError(_ detail: [String: Any], _ expected: ShiYingError) {
        do {
            _ = try DouyinVideoParser.parse(detail: detail, awemeID: "1")
            Issue.record("应抛出 \(expected)")
        } catch {
            #expect(error as? ShiYingError == expected)
        }
    }

    private func realisticDetail(includeTopLevelPlayAddr: Bool = true) -> String {
        let topLevelPlayAddr = includeTopLevelPlayAddr
            ? #""play_addr": {"url_list": ["https://cdn.example.com/play-1080.mp4", "https://cdn2.example.com/play-1080.mp4"], "data_size": 45795702, "width": 1080, "height": 1920},"#
            : ""
        return """
        {
          "aweme_id": "7719467160490555456",
          "desc": "#冬天都来了你还不来 背面超长完整版来了哈😊#广场舞dou起来 #真实生活分享计划 #抖音玩法合伙人计划 @DOU+小助手 @抖音小助手",
          "author": {"nickname": "楠楠跳舞小号"},
          "duration": 174634,
          "images": null,
          "video": {
            "has_watermark": true,
            "width": 1080,
            "height": 1920,
            "format": "dash",
            \(topLevelPlayAddr)
            "download_addr": {"url_list": ["https://cdn.example.com/watermarked-720.mp4"], "data_size": 61157355, "width": 720, "height": 720},
            "bit_rate": [
              {
                "gear_name": "normal_1080_0", "format": "mp4", "bit_rate": 2097905,
                "is_h265": 0, "is_bytevc1": 0, "quality_type": 1,
                "play_addr": {"url_list": ["https://cdn.example.com/normal_1080_0.mp4", "https://cdn2.example.com/normal_1080_0.mp4"], "data_size": 45795702, "width": 1080, "height": 1920}
              },
              {
                "gear_name": "1080_1_1", "format": "mp4", "bit_rate": 1010000,
                "is_h265": 1, "quality_type": 1,
                "play_addr": {"url_list": ["https://cdn.example.com/1080_1_1.mp4"], "data_size": 21970000, "width": 1080, "height": 1920}
              },
              {
                "gear_name": "dash_1080", "format": "dash", "bit_rate": 2100000,
                "is_h265": 1, "quality_type": 1,
                "play_addr": {"url_list": ["https://cdn.example.com/media-video-hvc1.mp4"], "data_size": 21970000, "width": 1080, "height": 1920}
              },
              {
                "gear_name": "normal_720_0", "format": "mp4", "bit_rate": 1560000,
                "is_h265": 0, "quality_type": 10,
                "play_addr": {"url_list": ["https://cdn.example.com/normal_720_0.mp4"], "data_size": 34000000, "width": 720, "height": 1280}
              }
            ]
          }
        }
        """
    }

    @Test func testSelectsBestPlayableMP4AndSkipsDashAndWatermarked() throws {
        let parsed = try DouyinVideoParser.parse(
            detail: detail(from: realisticDetail()), awemeID: "7719467160490555456")
        #expect(parsed.streams.count == 3)
        let best = parsed.bestStream
        #expect(best.gearName == "normal_1080_0")
        #expect(best.width == 1080)
        #expect(best.height == 1920)
        #expect(best.codec == "h264")
        #expect(best.bitrate == 2_097_905)
        #expect(best.sizeBytes == 45_795_702)
        #expect(best.urls.count == 2)
        #expect(best.url.absoluteString == "https://cdn.example.com/normal_1080_0.mp4")

        let allURLs = parsed.streams.flatMap { $0.urls.map(\.absoluteString) }
        #expect(!(allURLs.contains("https://cdn.example.com/watermarked-720.mp4")))
        #expect(!(allURLs.contains("https://cdn.example.com/media-video-hvc1.mp4")))

        #expect(parsed.streams.map(\.gearName) == ["normal_1080_0", "1080_1_1", "normal_720_0"])
        #expect(parsed.streams[1].codec == "h265")

        #expect(parsed.author == "楠楠跳舞小号")
        #expect(parsed.durationMS == 174_634)
        #expect(parsed.durationText == "2:54")
        #expect(parsed.baseName == "楠楠跳舞小号 - 冬天都来了你还不来 背面超长完整版来了哈😊")
    }

    @Test func testTopLevelPlayAddrIsFallbackWhenBitRateIsEmpty() throws {
        let json = realisticDetail(includeTopLevelPlayAddr: true).replacingOccurrences(
            of: #""bit_rate": \[[\s\S]*?\]\s*\}\s*\}"#,
            with: #""bit_rate": []}}"#,
            options: .regularExpression)
        let parsed = try DouyinVideoParser.parse(detail: detail(from: json), awemeID: "7719467160490555456")
        #expect(parsed.streams.count == 1)
        #expect(parsed.bestStream.gearName == "play_addr")
        #expect(parsed.bestStream.width == 1080)
        #expect(parsed.bestStream.height == 1920)
        #expect(parsed.bestStream.sizeBytes == 45_795_702)
    }

    @Test func testHigherResolutionWinsEvenForHEVC() throws {
        let json = """
        {
          "desc": "4K", "author": {"nickname": "作者"}, "duration": 10000,
          "video": {
            "width": 1080, "height": 1920,
            "play_addr": {"url_list": ["https://cdn.example.com/top.mp4"], "data_size": 1000, "width": 1080, "height": 1920},
            "bit_rate": [
              {"gear_name": "h264_1080", "format": "mp4", "bit_rate": 8000000, "is_h265": 0,
               "play_addr": {"url_list": ["https://cdn.example.com/h264_1080.mp4"], "data_size": 1000, "width": 1080, "height": 1920}},
              {"gear_name": "h265_4k", "format": "mp4", "bit_rate": 6000000, "is_h265": 1,
               "play_addr": {"url_list": ["https://cdn.example.com/h265_4k.mp4"], "data_size": 2000, "width": 2160, "height": 3840}}
            ]
          }
        }
        """
        let parsed = try DouyinVideoParser.parse(detail: detail(from: json), awemeID: "1")
        #expect(parsed.bestStream.gearName == "h265_4k")
        #expect(parsed.bestStream.codec == "h265")
        #expect(parsed.bestStream.pixelCount == 2160 * 3840)
    }

    @Test func testH264WinsTieAtSameResolution() throws {
        let json = """
        {
          "desc": "同分辨率", "author": {"nickname": "作者"}, "duration": 10000,
          "video": {
            "width": 1080, "height": 1920,
            "bit_rate": [
              {"gear_name": "h265_big", "format": "mp4", "bit_rate": 4000000, "is_h265": 1,
               "play_addr": {"url_list": ["https://cdn.example.com/h265.mp4"], "data_size": 2000, "width": 1080, "height": 1920}},
              {"gear_name": "h264_standard", "format": "mp4", "bit_rate": 2000000, "is_h265": 0,
               "play_addr": {"url_list": ["https://cdn.example.com/h264.mp4"], "data_size": 1000, "width": 1080, "height": 1920}},
              {"gear_name": "h264_low", "format": "mp4", "bit_rate": 1000000, "is_h265": 0,
               "play_addr": {"url_list": ["https://cdn.example.com/h264_low.mp4"], "data_size": 500, "width": 1080, "height": 1920}}
            ]
          }
        }
        """
        let parsed = try DouyinVideoParser.parse(detail: detail(from: json), awemeID: "1")
        #expect(parsed.streams.map(\.gearName) == ["h264_standard", "h264_low", "h265_big"])
        #expect(parsed.bestStream.gearName == "h264_standard")
    }

    @Test func testOnlyDashBitsMeansNoVideoStream() throws {
        let json = """
        {
          "desc": "只有 DASH", "author": {"nickname": "作者"}, "duration": 10000,
          "video": {
            "width": 1080, "height": 1920,
            "bit_rate": [
              {"gear_name": "dash", "format": "dash", "bit_rate": 2000000, "is_h265": 1,
               "play_addr": {"url_list": ["https://cdn.example.com/media-video.mp4"], "data_size": 1000, "width": 1080, "height": 1920}}
            ]
          }
        }
        """
        expectParseError(try detail(from: json), .noVideoStream)
    }

    @Test func testImagesWithoutVideoIsNotAVideo() throws {
        let json = #"{"desc": "图文", "author": {"nickname": "作者"}, "duration": 0, "images": [{"url_list": ["https://cdn.example.com/a.jpg"]}]}"#
        expectParseError(try detail(from: json), .notAVideo)

        let mixed = #"{"desc": "混合", "author": {"nickname": "作者"}, "images": [{"url_list": ["https://cdn.example.com/a.jpg"]}], "video": {"play_addr": {"url_list": []}}}"#
        expectParseError(try detail(from: mixed), .notAVideo)

        let empty = #"{"desc": "空", "author": {"nickname": "作者"}}"#
        expectParseError(try detail(from: empty), .noVideoStream)
    }

    @Test func testDurationUsesMillisecondsAndFallsBackToVideoDuration() throws {
        let json = """
        {
          "desc": "时长", "author": {"nickname": "作者"},
          "music": {"duration": 174.634},
          "video": {
            "duration": 174634, "width": 1080, "height": 1920,
            "play_addr": {"url_list": ["https://cdn.example.com/a.mp4"], "data_size": 3000, "width": 1080, "height": 1920}
          }
        }
        """
        let parsed = try DouyinVideoParser.parse(detail: detail(from: json), awemeID: "1")
        #expect(parsed.durationMS == 174_634)
        #expect(parsed.durationText == "2:54")
    }

    @Test func testIgnoresNonHTTPURLsAndMissingAuthorOrDescription() throws {
        let json = """
        {
          "video": {
            "width": 1080, "height": 1920,
            "bit_rate": [
              {"gear_name": "only_bad", "format": "mp4", "bit_rate": 1000, "is_h265": 0,
               "play_addr": {"url_list": ["ftp://cdn.example.com/a.mp4", ""], "data_size": 3000, "width": 1080, "height": 1920}},
              {"gear_name": "good", "format": "mp4", "bit_rate": 2000, "is_h265": 0,
               "play_addr": {"url_list": ["ftp://bad.example.com/x.mp4", "http://cdn.example.com/good.mp4?token=1&sig=%20"], "data_size": 3000, "width": 1080, "height": 1920}}
            ]
          }
        }
        """
        let parsed = try DouyinVideoParser.parse(detail: detail(from: json), awemeID: "7719467160490555456")
        #expect(parsed.streams.count == 1)
        #expect(parsed.bestStream.urls.map(\.absoluteString) == ["http://cdn.example.com/good.mp4?token=1&sig=%20"])
        #expect(parsed.author == "")
        #expect(parsed.baseName == "抖音用户 - 抖音视频-7719467160490555456")
        #expect(parsed.durationMS == 0)
        #expect(parsed.durationText == "0:00")
    }

    @Test func testDouyinCoverIsParsed() throws {
        let json = """
        {"desc":"标题","author":{"nickname":"作者"},"duration":1000,
         "video":{"width":720,"height":1280,
                  "cover":{"url_list":["https://cdn.example.com/cover.jpg"]},
                  "play_addr":{"url_list":["https://cdn.example.com/v.mp4"],"data_size":9000},
                  "bit_rate":[]}}
        """
        let parsed = try DouyinVideoParser.parse(detail: detail(from: json), awemeID: "1")
        #expect(parsed.source == .douyin)
        #expect(parsed.id == "1")
        #expect(parsed.coverURL?.absoluteString == "https://cdn.example.com/cover.jpg")
    }
}
