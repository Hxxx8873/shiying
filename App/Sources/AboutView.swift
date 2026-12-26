import AppKit
import ShiYingCore
import SwiftUI

struct AboutView: View {
    let onClose: () -> Void

    var body: some View {
        VStack(spacing: 0) {
            SealMark(size: 44)
                .padding(.top, 30)

            Text("拾影")
                .font(.songti(27, black: true))
                .foregroundStyle(Theme.ink)
                .padding(.top, 14)

            Text("版本 \(ShiYingInfo.version)")
                .font(.monoLabel(11))
                .foregroundStyle(Theme.inkTertiary)
                .padding(.top, 4)

            Text("把喜欢的视频，干净地留在本地。\n抖音、哔哩哔哩的分享链接都可以。")
                .font(.system(size: 12.5))
                .foregroundStyle(Theme.inkSecondary)
                .multilineTextAlignment(.center)
                .lineSpacing(3)
                .fixedSize(horizontal: false, vertical: true)
                .padding(.top, 18)
                .padding(.horizontal, 30)

            Rectangle()
                .fill(Theme.hairline)
                .frame(height: 1)
                .padding(.horizontal, 30)
                .padding(.top, 20)

            HStack(spacing: 0) {
                Text("开发者：Hxxx")
                Spacer()
                Text("GPLv3")
            }
            .font(.system(size: 11.5))
            .foregroundStyle(Theme.inkTertiary)
            .padding(.horizontal, 34)
            .padding(.top, 12)

            Text("© 2026 拾影 contributors")
                .font(.system(size: 11))
                .foregroundStyle(Theme.inkTertiary)
                .padding(.top, 4)

            Button("好") {
                onClose()
            }
            .buttonStyle(PrimaryButtonStyle(compact: true))
            .keyboardShortcut(.defaultAction)
            .padding(.top, 18)
            .padding(.bottom, 24)
        }
        .frame(width: 340, height: 392)
        .background(Theme.canvas)
    }
}
