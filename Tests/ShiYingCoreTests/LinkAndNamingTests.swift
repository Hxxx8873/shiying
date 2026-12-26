import Foundation
import Testing
@testable import ShiYingCore

struct LinkAndNamingTests {
    @Test func testExtractsShortLinkFromShareText() {
        let text = "3.51 uFu:/ 04/06 F@U.Ym :3pm 复制打开抖音极速版，看看【楠楠跳舞小号的作品】# ... https://v.douyin.com/jxER-xM398Y/"
        #expect(DouyinLink.extractLinks(from: text) == ["https://v.douyin.com/jxER-xM398Y/"])
        #expect(DouyinLink.extractInputs(from: text) == ["https://v.douyin.com/jxER-xM398Y/"])
    }

    @Test func testStripsTrailingPunctuationAndDeduplicates() {
        let text = "看这个（https://v.douyin.com/abc/）。还有 https://v.douyin.com/abc/ 和 https://www.douyin.com/video/7719467160490555456! "
        #expect(DouyinLink.extractLinks(from: text) == ["https://v.douyin.com/abc/", "https://www.douyin.com/video/7719467160490555456"])
    }

    @Test func testAwemeIDPatterns() {
        #expect(DouyinLink.awemeID(from: "https://www.douyin.com/video/7719467160490555456") == "7719467160490555456")
        #expect(DouyinLink.awemeID(from: "https://www.douyin.com/video/7719467160490555456?previous_page=app_code_link") == "7719467160490555456")
        #expect(DouyinLink.awemeID(from: "https://www.douyin.com/note/7719467160490555456") == "7719467160490555456")
        #expect(DouyinLink.awemeID(from: "https://www.douyin.com/discover?modal_id=7719467160490555456") == "7719467160490555456")
        #expect(DouyinLink.awemeID(from: "https://www.iesdouyin.com/share/video/7719467160490555456/?region=CN") == "7719467160490555456")
        #expect(DouyinLink.awemeID(from: "7719467160490555456") == "7719467160490555456")
        #expect(DouyinLink.awemeID(from: "https://www.douyin.com/") == nil)
    }

    @Test func testOnlyDouyinHostsAreAccepted() {
        #expect(DouyinLink.isDouyin("https://v.douyin.com/jxER-xM398Y/"))
        #expect(DouyinLink.isDouyin("https://www.douyin.com/video/123"))
        #expect(DouyinLink.isDouyin("https://www.iesdouyin.com/share/video/123"))
        #expect(!(DouyinLink.isDouyin("https://notdouyin.com/video/123")))
        #expect(!(DouyinLink.isDouyin("https://example.com/douyin.com/video/123")))

        let mixed = "https://example.com/x https://www.douyin.com/video/7719467160490555456"
        #expect(DouyinLink.extractInputs(from: mixed) == ["https://www.douyin.com/video/7719467160490555456"])
        #expect(DouyinLink.extractInputs(from: "  7719467160490555456 \n") == ["7719467160490555456"])
        #expect(DouyinLink.extractInputs(from: "没有链接的普通文字") == [])
        #expect(DouyinLink.extractInputs(from: "https://example.com/video/7719467160490555456") == [])
    }

    @Test func testCleanTitleRemovesMentionsAndHashtags() {
        let desc = "#冬天都来了你还不来 背面超长完整版来了哈😊#广场舞dou起来 #真实生活分享计划 #抖音玩法合伙人计划 @DOU+小助手 @抖音小助手"
        #expect(FileNaming.cleanTitle(desc) == "冬天都来了你还不来 背面超长完整版来了哈😊")
        #expect(FileNaming.cleanTitle("@某人 普通标题 #日常") == "普通标题")
        #expect(FileNaming.cleanTitle("第一行\n\n第二行  #话题") == "第一行 第二行")
        #expect(FileNaming.cleanTitle("#只有话题") == "只有话题")
        #expect(FileNaming.cleanTitle("#话题一 #话题二") == "话题一")
    }

    @Test func testSanitizeReplacesIllegalFilenameCharacters() {
        #expect(FileNaming.sanitize("A/B:C*D?E\"F<G>H|I\\J\nK") == "A B C D E F G H I J K")
        #expect(FileNaming.sanitize("  前后空白  ") == "前后空白")
    }

    @Test func testTruncateUTF8KeepsCharactersWhole() {
        let emoji = String(repeating: "😊", count: 100)
        let cut = FileNaming.truncateUTF8(emoji, maxBytes: 180)
        #expect(cut.utf8.count == 180)
        #expect(cut.count == 45)

        let chinese = String(repeating: "影", count: 100)
        let cutChinese = FileNaming.truncateUTF8(chinese, maxBytes: 180)
        #expect(cutChinese.utf8.count == 180)
        #expect(cutChinese.count == 60)
    }

    @Test func testBaseName() {
        let desc = "#冬天都来了你还不来 背面超长完整版来了哈😊#广场舞dou起来 #真实生活分享计划 #抖音玩法合伙人计划 @DOU+小助手 @抖音小助手"
        #expect(FileNaming.baseName(author: "楠楠跳舞小号", description: desc, awemeID: "7719467160490555456") == "楠楠跳舞小号 - 冬天都来了你还不来 背面超长完整版来了哈😊")
        #expect(FileNaming.baseName(author: "", description: "", awemeID: "7719467160490555456") == "抖音用户 - 抖音视频-7719467160490555456")
        let long = FileNaming.baseName(author: "作者", description: String(repeating: "长", count: 200), awemeID: "1")
        #expect(long.utf8.count <= FileNaming.maxBaseNameBytes)
        #expect(long.hasPrefix("作者 - 长"))
    }

    @Test func testUniqueDestinationAddsNumberedSuffix() throws {
        let directory = FileManager.default.temporaryDirectory
            .appendingPathComponent("shiying-tests-\(UUID().uuidString)", isDirectory: true)
        try FileManager.default.createDirectory(at: directory, withIntermediateDirectories: true)
        defer { try? FileManager.default.removeItem(at: directory) }

        let first = FileNaming.uniqueDestination(in: directory, baseName: "作者 - 标题")
        #expect(first.lastPathComponent == "作者 - 标题.mp4")
        #expect(FileManager.default.createFile(atPath: first.path, contents: Data([1, 2, 3])))

        let second = FileNaming.uniqueDestination(in: directory, baseName: "作者 - 标题")
        #expect(second.lastPathComponent == "作者 - 标题 (2).mp4")
        #expect(FileManager.default.createFile(atPath: second.path, contents: Data([1, 2, 3])))

        let third = FileNaming.uniqueDestination(in: directory, baseName: "作者 - 标题")
        #expect(third.lastPathComponent == "作者 - 标题 (3).mp4")
    }

    @Test func testFormatting() {
        #expect(Formatting.duration(milliseconds: 174_634) == "2:54")
        #expect(Formatting.duration(milliseconds: 0) == "0:00")
        #expect(Formatting.duration(milliseconds: 59_999) == "0:59")
        #expect(Formatting.duration(milliseconds: 3_661_000) == "1:01:01")
        #expect(Formatting.bytes(0) == "0 B")
        #expect(Formatting.bytes(999) == "999 B")
        #expect(Formatting.bytes(45_795_702) == "45.8 MB")
        #expect(Formatting.bytes(1_500_000_000) == "1.50 GB")
    }
}
