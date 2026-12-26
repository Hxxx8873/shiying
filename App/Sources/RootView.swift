import ShiYingCore
import SwiftUI

struct RootView: View {
    @StateObject private var model = AppModel()
    @FocusState private var inputFocused: Bool
    @State private var showAbout = false

    var body: some View {
        VStack(spacing: 0) {
            TopBar(
                onAbout: { showAbout = true },
                onOpenFolder: { model.openDestinationFolder() })
                .padding(.leading, 92)
                .padding(.trailing, 20)
                .padding(.top, 14)
                .padding(.bottom, 8)

            ScrollView(.vertical) {
                VStack(alignment: .leading, spacing: 18) {
                    InputCard(model: model, inputFocused: $inputFocused)
                    PhaseView(model: model)
                        .animation(.easeInOut(duration: 0.2), value: model.phase.stage)
                }
                .padding(.horizontal, 32)
                .padding(.top, 12)
                .padding(.bottom, 24)
                .frame(maxWidth: 1000)
                .frame(maxWidth: .infinity)
                .animation(.easeInOut(duration: 0.2), value: model.recent)
            }
            .scrollIndicators(.hidden)

            FooterNote()
                .padding(.horizontal, 32)
                .padding(.top, 6)
                .padding(.bottom, 18)
                .frame(maxWidth: 1000, alignment: .leading)
                .frame(maxWidth: .infinity)
        }
        .background(AppBackground())
        .background(WindowConfigurator())
        .preferredColorScheme(.dark)
        .sheet(isPresented: $showAbout) {
            AboutView(onClose: { showAbout = false })
        }
        .onAppear {
            DispatchQueue.main.asyncAfter(deadline: .now() + 0.3) {
                inputFocused = true
            }
        }
    }
}

struct TopBar: View {
    let onAbout: () -> Void
    let onOpenFolder: () -> Void

    var body: some View {
        HStack(spacing: 6) {
            Text("拾影")
                .font(.system(size: 16, weight: .semibold))
                .foregroundStyle(Theme.ink)
            Button("关于", action: onAbout)
                .buttonStyle(TextButtonStyle())
                .help("查看版本与许可信息")
            Spacer()
            IconButton(systemName: "folder", help: "打开保存文件夹", action: onOpenFolder)
        }
        .frame(height: 28)
    }
}

struct InputCard: View {
    @ObservedObject var model: AppModel
    var inputFocused: FocusState<Bool>.Binding

    private var focused: Bool { inputFocused.wrappedValue }

    var body: some View {
        VStack(alignment: .leading, spacing: 0) {
            HStack(spacing: 10) {
                Image(systemName: "link")
                    .font(.system(size: 13, weight: .medium))
                    .foregroundStyle(focused ? Theme.accent : Theme.inkTertiary)

                TextField(
                    "",
                    text: $model.inputText,
                    prompt: Text("粘贴抖音链接或分享文案").foregroundColor(Theme.inkTertiary))
                    .textFieldStyle(.plain)
                    .font(.system(size: 15))
                    .foregroundStyle(Theme.ink)
                    .focused(inputFocused)
                    .onSubmit { model.submit() }
                    .onChange(of: model.inputText) { _ in model.inputChanged() }
                    .disabled(model.isBusy)

                if !model.inputText.isEmpty && !model.isBusy {
                    Button {
                        model.inputText = ""
                        model.inputChanged()
                    } label: {
                        Image(systemName: "xmark.circle.fill")
                            .font(.system(size: 13))
                            .foregroundStyle(Theme.inkTertiary)
                    }
                    .buttonStyle(.plain)
                    .help("清空输入")
                }

                Button("粘贴") {
                    model.pasteFromClipboard()
                }
                .buttonStyle(SecondaryButtonStyle(compact: true))
                .disabled(model.isBusy)
                .keyboardShortcut("v", modifiers: [.command, .shift])
                .help("粘贴剪贴板中的链接并开始下载（⌘⇧V）")

                Button {
                    model.submit()
                } label: {
                    HStack(spacing: 6) {
                        if model.isBusy {
                            ProgressView()
                                .controlSize(.small)
                                .tint(Theme.onAccent)
                        }
                        Text(model.isBusy ? "处理中…" : "下载")
                    }
                }
                .buttonStyle(PrimaryButtonStyle(compact: true))
                .disabled(!model.canSubmit)
                .keyboardShortcut(.return, modifiers: [.command])
                .help("开始下载（⌘↩）")
            }
            .padding(.horizontal, 14)
            .padding(.vertical, 14)

            Rectangle()
                .fill(Theme.hairline)
                .frame(height: 1)

            HStack(spacing: 12) {
                Button(action: { model.chooseDestination() }) {
                    HStack(spacing: 5) {
                        Image(systemName: "folder")
                            .font(.system(size: 11.5, weight: .medium))
                            .foregroundStyle(Theme.inkTertiary)
                        Text("保存到")
                            .font(.system(size: 12))
                            .foregroundStyle(Theme.inkTertiary)
                        Text(model.destinationLabel)
                            .font(.system(size: 12, weight: .medium))
                            .foregroundStyle(Theme.ink)
                        Text(model.destinationDirectory.path.abbreviatingWithTilde)
                            .font(.system(size: 11.5, design: .monospaced))
                            .foregroundStyle(Theme.inkTertiary)
                            .lineLimit(1)
                            .truncationMode(.middle)
                        Image(systemName: "chevron.down")
                            .font(.system(size: 8, weight: .semibold))
                            .foregroundStyle(Theme.inkTertiary)
                    }
                }
                .buttonStyle(.plain)
                .disabled(model.isBusy)
                .help("更换保存位置")

                Spacer(minLength: 8)

                Text("⌘⇧V 粘贴并下载  ·  ⌘↩ 开始")
                    .font(.system(size: 11.5))
                    .foregroundStyle(Theme.inkTertiary)
                    .lineLimit(1)
            }
            .padding(.horizontal, 14)
            .padding(.vertical, 11)

            if let error = model.inputError {
                HStack(alignment: .firstTextBaseline, spacing: 6) {
                    Image(systemName: "exclamationmark.circle")
                        .font(.system(size: 11.5))
                    Text(error)
                        .font(.system(size: 12))
                        .fixedSize(horizontal: false, vertical: true)
                }
                .foregroundStyle(Theme.danger)
                .padding(.horizontal, 14)
                .padding(.bottom, 12)
                .transition(.opacity)
            }
        }
        .background(
            RoundedRectangle(cornerRadius: 12, style: .continuous)
                .fill(Theme.surface))
        .overlay(
            RoundedRectangle(cornerRadius: 12, style: .continuous)
                .stroke(focused ? Theme.accent.opacity(0.55) : Theme.hairline, lineWidth: 1))
        .animation(.easeOut(duration: 0.15), value: focused)
        .animation(.easeOut(duration: 0.15), value: model.inputError)
    }
}

struct FooterNote: View {
    var body: some View {
        Text("链接只在本机解析，不会上传 · 请仅保存你有权使用的视频")
            .font(.system(size: 11.5))
            .foregroundStyle(Theme.inkTertiary)
            .multilineTextAlignment(.leading)
    }
}
