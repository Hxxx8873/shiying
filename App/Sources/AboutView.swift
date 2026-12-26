import AppKit
import ShiYingCore
import SwiftUI

struct AboutView: View {
    let onClose: () -> Void

    var body: some View {
        VStack(spacing: 0) {
            Image(nsImage: NSApplication.shared.applicationIconImage)
                .resizable()
                .interpolation(.high)
                .frame(width: 80, height: 80)
                .padding(.top, 30)

            Text("拾影")
                .font(.system(size: 19, weight: .semibold))
                .foregroundStyle(Theme.ink)
                .padding(.top, 14)

            Text("版本 \(ShiYingInfo.version)")
                .font(.system(size: 12))
                .foregroundStyle(Theme.inkTertiary)
                .padding(.top, 3)

            Text("将抖音视频保存到本地。\n粘贴分享链接或文案，自动挑选最高画质。")
                .font(.system(size: 12.5))
                .foregroundStyle(Theme.inkSecondary)
                .multilineTextAlignment(.center)
                .lineSpacing(3)
                .fixedSize(horizontal: false, vertical: true)
                .padding(.top, 16)
                .padding(.horizontal, 28)

            Text("开发者：Hxxx")
                .font(.system(size: 12))
                .foregroundStyle(Theme.inkSecondary)
                .padding(.top, 12)

            Spacer(minLength: 16)

            Text("GPLv3  ·  © 2026 拾影 contributors")
                .font(.system(size: 11))
                .foregroundStyle(Theme.inkTertiary)

            Button("好") {
                onClose()
            }
            .buttonStyle(PrimaryButtonStyle(compact: true))
            .keyboardShortcut(.defaultAction)
            .padding(.top, 16)
            .padding(.bottom, 24)
        }
        .frame(width: 320, height: 352)
        .background(AppBackground())
        .preferredColorScheme(.dark)
    }
}
