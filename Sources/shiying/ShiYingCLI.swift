import Foundation
import ShiYingCore

@main
struct ShiYingCLI {
    static let usage = """
    拾影 ShiYing \(ShiYingInfo.version) — 抖音 / 哔哩哔哩视频下载器

    用法：
      shiying [download] <链接或整段分享文案> [--out <目录>] [--resolution <画质>] [--json]
      shiying info <链接或整段分享文案> [--json]
      shiying --version | --help

    选项：
      -o, --out <目录>        保存目录，默认 ~/Desktop
      -r, --resolution <画质>  最佳画质(默认) | 2160p | 1440p | 1080p | 720p | 540p | 480p | 360p
      --json                  以 JSON 输出结果
      -h, --help         显示帮助
      -v, --version      显示版本

    示例：
      shiying "3.51 uFu:/ ... https://v.douyin.com/xxxx/"
      shiying info https://www.douyin.com/video/7719467160490555456
      shiying "https://www.bilibili.com/video/BV1ZfSszkEgj"
      shiying info https://b23.tv/xxxx

    B 站游客态最高 720P；更高画质需要登录，当前版本暂不支持。
    """

    static func main() async {
        var arguments = Array(CommandLine.arguments.dropFirst())
        guard !arguments.isEmpty else {
            print(usage)
            exit(2)
        }
        if arguments.contains("--help") || arguments.contains("-h") {
            print(usage)
            exit(0)
        }
        if arguments.first == "--version" || arguments.first == "-v" {
            print("shiying \(ShiYingInfo.version)")
            exit(0)
        }

        var command = "download"
        if let first = arguments.first, first == "download" || first == "info" {
            command = first
            arguments.removeFirst()
        }

        var outputDirectory = "~/Desktop"
        var quality = VideoQuality.best
        var jsonOutput = false
        var inputParts: [String] = []
        var index = 0
        while index < arguments.count {
            switch arguments[index] {
            case "--out", "-o":
                guard index + 1 < arguments.count else { fail("--out 需要一个目录参数", code: 2) }
                outputDirectory = arguments[index + 1]
                index += 2
            case "--resolution", "-r":
                guard index + 1 < arguments.count else { fail("--resolution 需要一个画质参数", code: 2) }
                guard let parsed = VideoQuality(argument: arguments[index + 1]) else {
                    fail("不支持的画质：\(arguments[index + 1])（可选 best/2160p/1440p/1080p/720p/540p/480p/360p）", code: 2)
                }
                quality = parsed
                index += 2
            case "--json":
                jsonOutput = true
                index += 1
            default:
                inputParts.append(arguments[index])
                index += 1
            }
        }

        let input = inputParts.joined(separator: " ")
        guard !input.isEmpty else { fail("缺少视频链接或分享文案", code: 2) }
        guard VideoSource.detect(in: input) != nil else {
            fail(ShiYingError.invalidLink.errorDescription ?? "无效链接")
        }

        let client = MediaClient()
        do {
            let video = try await client.fetchVideo(link: input) { status in
                if !jsonOutput {
                    writeStderr("\(status)\n")
                }
            }

            if command == "info" {
                if jsonOutput {
                    print(jsonString(infoObject(video, quality: quality, file: nil, fileSize: nil)))
                } else {
                    printInfo(video)
                }
                exit(0)
            }

            let directory = URL(
                fileURLWithPath: (outputDirectory as NSString).expandingTildeInPath,
                isDirectory: true)
            var lastPercent = -1
            let selected = video.stream(for: quality)
            let fileURL = try await client.download(video: video, quality: quality, to: directory) { progress in
                guard !jsonOutput else { return }
                let percent = min(100, Int((progress * 100).rounded(.down)))
                guard percent != lastPercent else { return }
                lastPercent = percent
                writeStderr("\r下载中 \(percent)%")
            }
            if !jsonOutput { writeStderr("\r") }

            let attributes = try? FileManager.default.attributesOfItem(atPath: fileURL.path)
            let actualSize = (attributes?[.size] as? NSNumber)?.intValue ?? selected.sizeBytes

            if jsonOutput {
                print(jsonString(infoObject(video, quality: quality, file: fileURL, fileSize: actualSize)))
            } else {
                print("")
                print("已保存：\(fileURL.path)")
                print("画质：\(streamSummary(selected)) · 时长 \(video.durationText)")
                print("作者：\(video.author.isEmpty ? "未知" : video.author)")
                print("标题：\(FileNaming.cleanTitle(video.description))")
            }
            exit(0)
        } catch {
            fail(error.localizedDescription)
        }
    }

    static func printInfo(_ video: VideoItem) {
        let title = FileNaming.cleanTitle(video.description)
        print("平台：\(video.source.displayName)")
        print("标题：\(title.isEmpty ? "（无）" : title)")
        print("作者：\(video.author.isEmpty ? "未知" : video.author)")
        print("时长：\(video.durationText)")
        print("作品 ID：\(video.awemeID)")
        print("最佳画质：\(streamSummary(video.bestStream))（\(video.bestStream.gearName)）")
        print("候选流：\(video.streams.count) 个")
        for (offset, stream) in video.streams.enumerated() {
            let marker = offset == 0 ? "★" : " "
            print("  \(marker) \(streamSummary(stream))  \(stream.codec.uppercased())  \(stream.gearName)  镜像 \(stream.urls.count)")
        }
    }

    static func streamSummary(_ stream: VideoStream) -> String {
        let mbps = stream.bitrate > 0 ? String(format: "%.2f Mbps", Double(stream.bitrate) / 1_000_000) : "码率未知"
        return "\(stream.width)×\(stream.height) \(mbps) \(Formatting.bytes(stream.sizeBytes))"
    }

    static func infoObject(_ video: VideoItem, quality: VideoQuality, file: URL?, fileSize: Int?) -> [String: Any] {
        let best = video.bestStream
        let selected = video.stream(for: quality)
        var object: [String: Any] = [
            "source": video.source.rawValue,
            "id": video.id,
            "awemeId": video.awemeID,
            "title": FileNaming.cleanTitle(video.description),
            "description": video.description,
            "author": video.author,
            "durationMs": video.durationMS,
            "durationText": video.durationText,
            "bestStream": [
                "width": best.width,
                "height": best.height,
                "codec": best.codec,
                "bitrate": best.bitrate,
                "sizeBytes": best.sizeBytes,
                "gearName": best.gearName,
                "urls": best.urls.map(\.absoluteString),
            ] as [String: Any],
            "streamCount": video.streams.count,
            "coverUrl": video.coverURL?.absoluteString ?? NSNull(),
            "requestedQuality": quality.rawValue,
            "selectedStream": [
                "width": selected.width,
                "height": selected.height,
                "codec": selected.codec,
                "bitrate": selected.bitrate,
                "sizeBytes": selected.sizeBytes,
                "gearName": selected.gearName,
            ] as [String: Any],
        ]
        if let file {
            object["file"] = file.path
        }
        if let fileSize {
            object["fileSizeBytes"] = fileSize
        }
        return object
    }

    static func jsonString(_ object: [String: Any]) -> String {
        let options: JSONSerialization.WritingOptions = [.prettyPrinted, .sortedKeys, .withoutEscapingSlashes]
        guard let data = try? JSONSerialization.data(withJSONObject: object, options: options),
              let text = String(data: data, encoding: .utf8) else { return "{}" }
        return text
    }

    static func writeStderr(_ text: String) {
        FileHandle.standardError.write(Data(text.utf8))
    }

    static func fail(_ message: String, code: Int32 = 1) -> Never {
        writeStderr("错误：\(message)\n")
        exit(code)
    }
}
