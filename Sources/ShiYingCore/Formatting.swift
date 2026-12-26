import Foundation

public enum Formatting {
    public static func duration(milliseconds: Double) -> String {
        let total = max(0, Int(milliseconds / 1000))
        let seconds = total % 60
        let minutes = (total / 60) % 60
        let hours = total / 3600
        if hours > 0 {
            return String(format: "%d:%02d:%02d", hours, minutes, seconds)
        }
        return String(format: "%d:%02d", minutes, seconds)
    }

    public static func bytes(_ value: Int) -> String {
        let amount = max(0, value)
        if amount >= 1_000_000_000 {
            return String(format: "%.2f GB", Double(amount) / 1_000_000_000)
        }
        if amount >= 1_000_000 {
            return String(format: "%.1f MB", Double(amount) / 1_000_000)
        }
        if amount >= 1_000 {
            return String(format: "%.0f KB", Double(amount) / 1_000)
        }
        return "\(amount) B"
    }
}
