import Foundation
import Testing
@testable import ShiYingCore

struct ResolutionTests {
    private func video(_ sizes: [(name: String, width: Int, height: Int)]) throws -> DouyinVideo {
        let streams = sizes.map { size -> [String: Any] in
            let units = size.width / 360
            return [
                "gear_name": size.name, "format": "mp4", "bit_rate": 1_000_000 * units, "is_h265": 0,
                "play_addr": [
                    "url_list": ["https://cdn.example.com/\(size.name).mp4"],
                    "data_size": 1_000_000 * units, "width": size.width, "height": size.height,
                ] as [String: Any],
            ]
        }
        let detail: [String: Any] = [
            "desc": "测试", "author": ["nickname": "作者"], "duration": 10_000,
            "video": ["width": 1080, "height": 1920, "bit_rate": streams] as [String: Any],
        ]
        return try DouyinVideoParser.parse(detail: detail, awemeID: "1")
    }

    @Test func testBestKeepsHighestStream() throws {
        let parsed = try video([("4k", 2160, 3840), ("1080", 1080, 1920), ("720", 720, 1280)])
        #expect(parsed.stream(for: .best).gearName == "4k")
        #expect(parsed.stream(for: .uhd2160).gearName == "4k")
    }

    @Test func testPicksHighestStreamNotAboveRequestedLongSide() throws {
        let parsed = try video([("4k", 2160, 3840), ("1080", 1080, 1920), ("720", 720, 1280)])
        #expect(parsed.stream(for: .qhd1440).gearName == "1080")
        #expect(parsed.stream(for: .fhd1080).gearName == "1080")
        #expect(parsed.stream(for: .hd720).gearName == "720")
    }

    @Test func testFallsBackToSmallestWhenAllStreamsExceedTarget() throws {
        let parsed = try video([("1080", 1080, 1920), ("720", 720, 1280)])
        #expect(parsed.stream(for: .sd360).gearName == "720")
        #expect(parsed.stream(for: .sd480).gearName == "720")
    }

    @Test func testFallsBackToLowestAvailableWhenNoStreamAtTarget() throws {
        let parsed = try video([("4k", 2160, 3840), ("720", 720, 1280)])
        #expect(parsed.stream(for: .fhd1080).gearName == "720")
        #expect(parsed.stream(for: .sd360).gearName == "720")
    }

    @Test func testHorizontalVideoUsesShortSide() throws {
        let parsed = try video([("uhd", 3840, 2160), ("fhd", 1920, 1080), ("hd", 1280, 720)])
        #expect(parsed.stream(for: .fhd1080).gearName == "fhd")
        #expect(parsed.stream(for: .hd720).gearName == "hd")
        #expect(parsed.stream(for: .qhd1440).gearName == "fhd")
        #expect(parsed.stream(for: .uhd2160).gearName == "uhd")
    }

    @Test func testQualityArgumentParsing() {
        #expect(VideoQuality(argument: "best") == .best)
        #expect(VideoQuality(argument: " 4K ") == .uhd2160)
        #expect(VideoQuality(argument: "2160") == .uhd2160)
        #expect(VideoQuality(argument: "1080") == .fhd1080)
        #expect(VideoQuality(argument: "720P") == .hd720)
        #expect(VideoQuality(argument: "540p") == .sd540)
        #expect(VideoQuality(argument: "480") == .sd480)
        #expect(VideoQuality(argument: "360p") == .sd360)
        #expect(VideoQuality(argument: "999") == nil)
        #expect(VideoQuality(argument: "") == nil)
        #expect(VideoQuality.allCases.map(\.rawValue) == [
            "best", "2160p", "1440p", "1080p", "720p", "540p", "480p", "360p",
        ])
    }
}
