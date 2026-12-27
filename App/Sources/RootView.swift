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
                .padding(.leading, 96)
                .padding(.trailing, 26)
                .padding(.top, 16)
                .padding(.bottom, 14)

            ScrollView(.vertical) {
                VStack(alignment: .leading, spacing: 24) {
                    InputSheet(model: model, inputFocused: $inputFocused)
                    PhaseView(model: model)
                        .animation(.easeInOut(duration: 0.22), value: model.phase.stage)
                }
                .padding(.horizontal, 30)
                .padding(.top, 6)
                .padding(.bottom, 30)
                .frame(maxWidth: 960)
                .frame(maxWidth: .infinity)
            }
            .scrollIndicators(.hidden)

            FooterNote()
                .padding(.horizontal, 34)
                .padding(.bottom, 14)
                .frame(maxWidth: 960, alignment: .leading)
                .frame(maxWidth: .infinity)
        }
        .background(Theme.canvas.ignoresSafeArea())
        .background(WindowConfigurator())
        .sheet(isPresented: $showAbout) {
            AboutView(onClose: { showAbout = false })
        }
        .onAppear {
            DispatchQueue.main.asyncAfter(deadline: .now() + 0.3) {
                inputFocused = true
            }
        }
        .onChange(of: model.phase.stage) { stage in
            // Cancelled, reset or "继续下载下一个" → put the cursor back in the field.
            if stage == 0 {
                DispatchQueue.main.async { inputFocused = true }
            }
        }
    }
}

struct TopBar: View {
    let onAbout: () -> Void
    let onOpenFolder: () -> Void

    var body: some View {
        HStack(spacing: 10) {
            SealMark(size: 30)
            VStack(alignment: .leading, spacing: 0) {
                Text("拾影")
                    .font(.songti(21, black: true))
                    .foregroundStyle(Theme.ink)
                Text("抖音、哔哩哔哩视频解析")
                    .font(.system(size: 10, weight: .medium))
                    .tracking(0.8)
                    .foregroundStyle(Theme.inkTertiary)
            }
            Spacer()
            Button("关于", action: onAbout)
                .buttonStyle(TextButtonStyle())
                .help("查看版本信息")
            IconButton(systemName: "folder", help: "打开保存文件夹", action: onOpenFolder)
        }
        .frame(height: 32)
    }
}

struct InputSheet: View {
    @ObservedObject var model: AppModel
    var inputFocused: FocusState<Bool>.Binding

    private var focused: Bool { inputFocused.wrappedValue }

    var body: some View {
        VStack(alignment: .leading, spacing: 0) {
            HStack(alignment: .center, spacing: 10) {
                TextField(
                    "",
                    text: $model.inputText,
                    prompt: Text("粘贴抖音或哔哩哔哩的分享链接").foregroundColor(Theme.inkTertiary))
                    .textFieldStyle(.plain)
                    .font(.system(size: 17))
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
                .help("读取剪贴板并开始下载（⌘⇧V）")

                Button {
                    model.submit()
                } label: {
                    HStack(spacing: 6) {
                        if model.isBusy {
                            ProgressView()
                                .controlSize(.mini)
                                .tint(Theme.onAccent)
                        }
                        Text(model.isBusy ? "处理中" : "下载")
                    }
                }
                .buttonStyle(PrimaryButtonStyle(compact: true))
                .disabled(!model.canSubmit)
                .keyboardShortcut(.return, modifiers: [.command])
                .help("开始下载（⌘↩）")
            }
            .padding(.leading, 20)
            .padding(.trailing, 12)
            .padding(.vertical, 12)
            .frame(minHeight: 62)

            Rectangle()
                .fill(Theme.hairline)
                .frame(height: 1)

            HStack(spacing: 12) {
                DestinationControl(model: model)
                Spacer(minLength: 8)
                QualityMenu(model: model)
            }
            .padding(.horizontal, 16)
            .frame(height: 38)

            if let error = model.inputError {
                HStack(alignment: .firstTextBaseline, spacing: 6) {
                    Image(systemName: "exclamationmark.triangle")
                        .font(.system(size: 10.5, weight: .medium))
                    Text(error)
                        .font(.system(size: 12))
                        .fixedSize(horizontal: false, vertical: true)
                }
                .foregroundStyle(Theme.danger)
                .padding(.horizontal, 20)
                .padding(.bottom, 11)
                .transition(.opacity)
            }
        }
        .background(RoundedRectangle(cornerRadius: 12, style: .continuous).fill(Theme.sheet))
        .overlay(
            RoundedRectangle(cornerRadius: 12, style: .continuous)
                .stroke(focused ? Theme.accent.opacity(0.6) : Theme.hairline, lineWidth: 1))
        .shadow(color: Color.black.opacity(0.025), radius: 2, y: 1)
        .animation(.easeOut(duration: 0.15), value: focused)
        .animation(.easeOut(duration: 0.15), value: model.inputError)
    }
}

struct DestinationControl: View {
    @ObservedObject var model: AppModel
    @State private var hovering = false

    var body: some View {
        Button(action: { model.chooseDestination() }) {
            HStack(spacing: 6) {
                Image(systemName: "folder")
                    .font(.system(size: 11, weight: .medium))
                    .foregroundStyle(Theme.inkTertiary)
                Text("存入")
                    .font(.system(size: 12))
                    .foregroundStyle(Theme.inkTertiary)
                Text(model.destinationLabel)
                    .font(.system(size: 12, weight: .medium))
                    .foregroundStyle(Theme.ink)
                Text(model.destinationDirectory.path.abbreviatingWithTilde)
                    .font(.system(size: 11, design: .monospaced))
                    .foregroundStyle(Theme.inkTertiary)
                    .lineLimit(1)
                    .truncationMode(.middle)
                Image(systemName: "chevron.down")
                    .font(.system(size: 8, weight: .semibold))
                    .foregroundStyle(Theme.inkTertiary)
            }
            .padding(.horizontal, 7)
            .frame(height: 26)
            .background(
                RoundedRectangle(cornerRadius: 6, style: .continuous)
                    .fill(Theme.ink.opacity(hovering ? 0.05 : 0)))
            .contentShape(Rectangle())
        }
        .buttonStyle(.plain)
        .disabled(model.isBusy)
        .opacity(model.isBusy ? 0.5 : 1)
        .onHover { hovering = $0 }
        .help("更换保存位置")
    }
}

struct QualityMenu: View {
    @ObservedObject var model: AppModel
    @State private var hovering = false
    @State private var isPresented = false

    var body: some View {
        Button {
            isPresented.toggle()
        } label: {
            HStack(spacing: 6) {
                Text("画质")
                    .font(.system(size: 12))
                    .foregroundStyle(Theme.inkTertiary)
                Text(model.quality.title)
                    .font(.system(size: 12, weight: .medium))
                    .foregroundStyle(Theme.ink)
                Image(systemName: "chevron.down")
                    .font(.system(size: 8, weight: .semibold))
                    .foregroundStyle(Theme.inkTertiary)
                    .rotationEffect(.degrees(isPresented ? 180 : 0))
            }
            .padding(.horizontal, 7)
            .frame(height: 26)
            .background(
                RoundedRectangle(cornerRadius: 6, style: .continuous)
                    .fill(Theme.ink.opacity(hovering || isPresented ? 0.05 : 0)))
            .contentShape(Rectangle())
        }
        .buttonStyle(.plain)
        .fixedSize()
        .disabled(model.isBusy)
        .opacity(model.isBusy ? 0.5 : 1)
        .onHover { hovering = $0 }
        .popover(isPresented: $isPresented, arrowEdge: .bottom) {
            QualityList(selection: $model.quality) {
                isPresented = false
            }
        }
        .help("选择保存时的视频画质")
    }
}

private struct QualityList: View {
    @Binding var selection: VideoQuality
    let dismiss: () -> Void

    var body: some View {
        VStack(alignment: .leading, spacing: 1) {
            Text("下载画质")
                .font(.system(size: 11, weight: .semibold))
                .foregroundStyle(Theme.inkTertiary)
                .padding(.horizontal, 12)
                .padding(.top, 10)
                .padding(.bottom, 5)

            ForEach(VideoQuality.allCases, id: \.self) { quality in
                QualityOptionRow(
                    title: quality.title,
                    selected: quality == selection,
                    action: {
                        selection = quality
                        dismiss()
                    })
            }

            Rectangle()
                .fill(Theme.hairline)
                .frame(height: 1)
                .padding(.horizontal, 10)
                .padding(.vertical, 6)

            Text("没有所选档位时，自动取不高于它的最高画质。\n哔哩哔哩游客态最高 720p。")
                .font(.system(size: 10.5))
                .lineSpacing(2)
                .foregroundStyle(Theme.inkTertiary)
                .fixedSize(horizontal: false, vertical: true)
                .padding(.horizontal, 12)
                .padding(.bottom, 10)
        }
        .frame(width: 252)
        .background(Theme.sheet)
    }
}

private struct QualityOptionRow: View {
    let title: String
    let selected: Bool
    let action: () -> Void
    @State private var hovering = false

    var body: some View {
        Button(action: action) {
            HStack(spacing: 8) {
                Image(systemName: "checkmark")
                    .font(.system(size: 9.5, weight: .bold))
                    .foregroundStyle(Theme.accent)
                    .frame(width: 12)
                    .opacity(selected ? 1 : 0)
                Text(title)
                    .font(.system(size: 12.5, weight: selected ? .semibold : .regular))
                    .foregroundStyle(Theme.ink)
                Spacer(minLength: 0)
            }
            .padding(.horizontal, 8)
            .frame(height: 26)
            .frame(maxWidth: .infinity, alignment: .leading)
            .background(
                RoundedRectangle(cornerRadius: 6, style: .continuous)
                    .fill(Theme.ink.opacity(hovering ? 0.05 : 0)))
            .contentShape(Rectangle())
        }
        .buttonStyle(.plain)
        .padding(.horizontal, 5)
        .onHover { hovering = $0 }
    }
}

struct FooterNote: View {
    var body: some View {
        HStack(spacing: 14) {
            Text("链接只在本机解析，不会上传")
            Spacer(minLength: 12)
            Text("⌘⇧V 粘贴并下载   ⌘↩ 开始")
                .font(.system(size: 10.5, design: .monospaced))
            Spacer(minLength: 12)
            Text("请仅保存你有权使用的视频")
        }
        .font(.system(size: 11))
        .foregroundStyle(Theme.inkTertiary)
    }
}
