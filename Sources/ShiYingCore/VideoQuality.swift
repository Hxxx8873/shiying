import Foundation

public enum VideoQuality: String, CaseIterable, Codable, Sendable {
    case best
    case uhd2160 = "2160p"
    case qhd1440 = "1440p"
    case fhd1080 = "1080p"
    case hd720 = "720p"
    case sd540 = "540p"
    case sd480 = "480p"
    case sd360 = "360p"

    public var title: String {
        switch self {
        case .best: return "最佳画质"
        case .uhd2160: return "4K（2160p）"
        case .qhd1440: return "2K（1440p）"
        case .fhd1080: return "1080p"
        case .hd720: return "720p"
        case .sd540: return "540p"
        case .sd480: return "480p"
        case .sd360: return "360p"
        }
    }

    /// 目标档位对应的短边像素；nil 表示不限制，直接取最高画质。
    public var shortSide: Int? {
        switch self {
        case .best: return nil
        case .uhd2160: return 2160
        case .qhd1440: return 1440
        case .fhd1080: return 1080
        case .hd720: return 720
        case .sd540: return 540
        case .sd480: return 480
        case .sd360: return 360
        }
    }

    public init?(argument: String) {
        let normalized = argument.trimmingCharacters(in: .whitespacesAndNewlines).lowercased()
        switch normalized {
        case "best", "auto", "max":
            self = .best
        case "2160", "2160p", "4k", "uhd":
            self = .uhd2160
        case "1440", "1440p", "2k", "qhd":
            self = .qhd1440
        case "1080", "1080p", "fhd":
            self = .fhd1080
        case "720", "720p", "hd":
            self = .hd720
        case "540", "540p":
            self = .sd540
        case "480", "480p":
            self = .sd480
        case "360", "360p":
            self = .sd360
        default:
            return nil
        }
    }
}
