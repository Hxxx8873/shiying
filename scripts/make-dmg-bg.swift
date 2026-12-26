import AppKit

// 生成 DMG 安装窗口背景：660×420 @1x 与 1320×840 @2x。
// 用法：swift scripts/make-dmg-bg.swift <version> <输出目录>

let arguments = CommandLine.arguments
guard arguments.count >= 3 else {
    fputs("usage: make-dmg-bg.swift <version> <outputDir>\n", stderr)
    exit(2)
}
let version = arguments[1]
let outputDirectory = URL(fileURLWithPath: arguments[2], isDirectory: true)

let width: CGFloat = 660
let height: CGFloat = 420

func color(_ hex: UInt32, _ alpha: CGFloat = 1) -> NSColor {
    NSColor(
        srgbRed: CGFloat((hex >> 16) & 0xFF) / 255,
        green: CGFloat((hex >> 8) & 0xFF) / 255,
        blue: CGFloat(hex & 0xFF) / 255,
        alpha: alpha)
}

let mint = color(0x57E3D2)
let mintDeep = color(0x1C9E97)
let ink = color(0xF2F7F5)
let inkSecondary = color(0x9DB3AD, 0.92)
let inkTertiary = color(0x7E958F, 0.9)

func drawBackground(scale: CGFloat) {
    // p(x, y)：以左上角为原点的设计坐标
    func p(_ x: CGFloat, _ y: CGFloat) -> NSPoint { NSPoint(x: x, y: height - y) }

    NSGraphicsContext.current?.imageInterpolation = .high

    // 底色：深炭绿渐变
    NSGradient(colors: [color(0x0A1311), color(0x11201C), color(0x0C1815)])?
        .draw(in: NSRect(x: 0, y: 0, width: width, height: height), angle: -62)

    // 右上角薄荷光晕
    NSGradient(colors: [color(0x3FD8CC, 0.22), color(0x3FD8CC, 0.0)])?
        .draw(
            fromCenter: p(608, 22), radius: 0,
            toCenter: p(608, 22), radius: 300, options: [.drawsAfterEndingLocation])

    // 左下角深青色氛围光
    NSGradient(colors: [color(0x1C7D76, 0.30), color(0x1C7D76, 0.0)])?
        .draw(
            fromCenter: p(36, 400), radius: 0,
            toCenter: p(36, 400), radius: 320, options: [.drawsAfterEndingLocation])

    // 顶部一条细的流光
    NSGradient(colors: [color(0x57E3D2, 0.0), color(0x57E3D2, 0.55), color(0x57E3D2, 0.0)])?
        .draw(in: NSRect(x: 150, y: height - 1, width: 360, height: 1), angle: 0)

    // 颗粒质感
    var seed: UInt64 = 0x51F1_7E5D
    func random() -> CGFloat {
        seed = seed &* 6364136223846793005 &+ 1442695040888963407
        return CGFloat((seed >> 33) & 0xFFFF) / CGFloat(0xFFFF)
    }
    NSColor.white.withAlphaComponent(0.035).setFill()
    for _ in 0..<520 {
        let x = floor(random() * width)
        let y = floor(random() * height)
        NSRect(x: x, y: y, width: 1, height: 1).fill()
    }

    // 细边框
    let frame = NSBezierPath(roundedRect: NSRect(x: 10, y: 10, width: width - 20, height: height - 20), xRadius: 18, yRadius: 18)
    frame.lineWidth = 1
    color(0xFFFFFF, 0.045).setStroke()
    frame.stroke()

    // 顶部品牌区：图标 + 名称
    let logoSize: CGFloat = 38
    let logoRect = NSRect(x: 330 - 62, y: height - 58 - logoSize / 2, width: logoSize, height: logoSize)
    let logoPath = NSBezierPath(roundedRect: logoRect, xRadius: 11, yRadius: 11)
    NSGradient(colors: [color(0x7DF3E5), color(0x2FBFB4), color(0x17837F)])?
        .draw(in: logoPath, angle: -70)

    // 图标外发光
    let glow = NSShadow()
    glow.shadowColor = color(0x3FD8CC, 0.55)
    glow.shadowBlurRadius = 18
    glow.shadowOffset = .zero
    NSGraphicsContext.saveGraphicsState()
    glow.set()
    color(0x3FD8CC, 0.9).setFill()
    NSBezierPath(roundedRect: logoRect, xRadius: 11, yRadius: 11).fill()
    NSGraphicsContext.restoreGraphicsState()
    NSGradient(colors: [color(0x7DF3E5), color(0x2FBFB4), color(0x17837F)])?.draw(in: logoPath, angle: -70)
    color(0xFFFFFF, 0.28).setStroke()
    logoPath.lineWidth = 1
    logoPath.stroke()

    // 播放三角
    let tri = NSBezierPath()
    let triCenterX = logoRect.midX + 1.5
    let triCenterY = logoRect.midY
    tri.move(to: NSPoint(x: triCenterX - 5.5, y: triCenterY + 8.2))
    tri.line(to: NSPoint(x: triCenterX + 8.6, y: triCenterY))
    tri.line(to: NSPoint(x: triCenterX - 5.5, y: triCenterY - 8.2))
    tri.close()
    tri.lineJoinStyle = .round
    color(0xFFFFFF, 0.96).setFill()
    tri.fill()
    color(0xFFFFFF, 0.96).setStroke()
    tri.lineWidth = 2.4
    tri.stroke()

    // 标题
    let title = NSAttributedString(string: "拾影", attributes: [
        .font: NSFont.systemFont(ofSize: 31, weight: .heavy),
        .foregroundColor: ink,
        .kern: 3,
    ])
    let titleSize = title.size()
    let titleOrigin = NSPoint(x: 330 - 62 + logoSize + 12, y: height - 58 - titleSize.height / 2 + 1)
    title.draw(at: titleOrigin)

    // 顶部小字
    let kicker = NSAttributedString(string: "S H I Y I N G   ·   D O U Y I N   V I D E O   S A V E R", attributes: [
        .font: NSFont.systemFont(ofSize: 8.5, weight: .semibold),
        .foregroundColor: color(0x57E3D2, 0.7),
        .kern: 1.2,
    ])
    kicker.draw(at: NSPoint(x: 330 - kicker.size().width / 2, y: height - 24))

    // 副标题
    let subtitle = NSAttributedString(string: "把喜欢的瞬间，留在本地", attributes: [
        .font: NSFont.systemFont(ofSize: 12.5, weight: .regular),
        .foregroundColor: inkSecondary,
        .kern: 1.4,
    ])
    subtitle.draw(at: NSPoint(x: 330 - subtitle.size().width / 2, y: height - 112))

    // 两个图标落位的柔光底座
    let slots: [CGFloat] = [170, 490]
    let slotY: CGFloat = 216
    for x in slots {
        let haloRect = NSRect(x: x - 82, y: height - slotY - 82, width: 164, height: 164)
        let halo = NSBezierPath(ovalIn: haloRect)
        NSGradient(colors: [color(0x57E3D2, 0.13), color(0x57E3D2, 0.02), color(0x57E3D2, 0.0)])?
            .draw(in: halo, relativeCenterPosition: .zero)
        let ring = NSBezierPath(ovalIn: haloRect.insetBy(dx: 5, dy: 5))
        ring.lineWidth = 1
        color(0x57E3D2, 0.16).setStroke()
        ring.setLineDash([3, 6], count: 2, phase: 0)
        ring.stroke()
    }

    // 图标名称底板：Finder 在浅色外观下用黑字、深色外观下用白字，中间调底板两种都读得清
    for x in slots {
        let plateRect = NSRect(x: x - 68, y: 109, width: 136, height: 30)
        let plate = NSBezierPath(roundedRect: plateRect, xRadius: 15, yRadius: 15)
        NSGradient(colors: [color(0x6E9C94, 0.94), color(0x557F78, 0.96)])?.draw(in: plate, angle: -90)
        color(0xFFFFFF, 0.20).setStroke()
        plate.lineWidth = 1
        plate.stroke()
    }

    // 拖拽箭头（略带弧度）
    let arrow = NSBezierPath()
    arrow.move(to: p(262, slotY))
    arrow.curve(to: p(392, slotY), controlPoint1: p(300, slotY - 16), controlPoint2: p(354, slotY - 16))
    arrow.lineWidth = 2.4
    arrow.lineCapStyle = .round
    arrow.lineJoinStyle = .round
    NSGraphicsContext.saveGraphicsState()
    let arrowGlow = NSShadow()
    arrowGlow.shadowColor = color(0x3FD8CC, 0.65)
    arrowGlow.shadowBlurRadius = 9
    arrowGlow.shadowOffset = .zero
    arrowGlow.set()
    mint.setStroke()
    arrow.stroke()
    NSGraphicsContext.restoreGraphicsState()

    let head = NSBezierPath()
    head.move(to: p(379, slotY - 7))
    head.line(to: p(393, slotY))
    head.line(to: p(379, slotY + 7))
    head.lineWidth = 2.4
    head.lineCapStyle = .round
    head.lineJoinStyle = .round
    mint.setStroke()
    head.stroke()

    // 箭头起点的小圆点
    let dot = NSBezierPath(ovalIn: NSRect(x: 262 - 3, y: height - slotY - 3, width: 6, height: 6))
    color(0xBDF6EF, 0.9).setFill()
    dot.fill()

    // 箭头下方提示
    let hint = NSAttributedString(string: "拖到「应用程序」", attributes: [
        .font: NSFont.systemFont(ofSize: 11.5, weight: .medium),
        .foregroundColor: color(0x8FE8DE, 0.95),
        .kern: 0.6,
    ])
    hint.draw(at: NSPoint(x: 330 - hint.size().width / 2, y: height - 250))

    // 底部分隔线
    NSGradient(colors: [color(0xFFFFFF, 0.0), color(0xFFFFFF, 0.12), color(0xFFFFFF, 0.0)])?
        .draw(in: NSRect(x: 96, y: 56, width: 468, height: 1), angle: 0)

    // 底部版本与特性
    let footer = NSAttributedString(string: "v\(version)   ·   macOS   ·   自选分辨率   ·   拖入即安装", attributes: [
        .font: NSFont.systemFont(ofSize: 10.5, weight: .medium),
        .foregroundColor: inkTertiary,
        .kern: 0.8,
    ])
    footer.draw(at: NSPoint(x: 330 - footer.size().width / 2, y: 36))

    // 右下角装饰：三枚薄荷小点
    for (index, alpha) in [0.55, 0.32, 0.18].enumerated() {
        color(0x57E3D2, CGFloat(alpha)).setFill()
        let dotRect = NSRect(x: 604 - CGFloat(index) * 11, y: 40, width: 5, height: 5)
        NSBezierPath(ovalIn: dotRect).fill()
    }
}

func render(pixelScale: CGFloat, to url: URL) throws {
    let pixelWidth = Int(width * pixelScale)
    let pixelHeight = Int(height * pixelScale)
    guard let rep = NSBitmapImageRep(
        bitmapDataPlanes: nil,
        pixelsWide: pixelWidth, pixelsHigh: pixelHeight,
        bitsPerSample: 8, samplesPerPixel: 4, hasAlpha: true, isPlanar: false,
        colorSpaceName: .deviceRGB, bytesPerRow: 0, bitsPerPixel: 0) else {
        fatalError("无法创建位图上下文")
    }
    rep.size = NSSize(width: width, height: height)
    guard let context = NSGraphicsContext(bitmapImageRep: rep) else {
        fatalError("无法创建绘图上下文")
    }
    NSGraphicsContext.saveGraphicsState()
    NSGraphicsContext.current = context
    drawBackground(scale: pixelScale)
    context.flushGraphics()
    NSGraphicsContext.restoreGraphicsState()
    guard let data = rep.representation(using: .png, properties: [:]) else {
        fatalError("PNG 编码失败")
    }
    try data.write(to: url)
}

try FileManager.default.createDirectory(at: outputDirectory, withIntermediateDirectories: true)
try render(pixelScale: 1, to: outputDirectory.appendingPathComponent("background.png"))
try render(pixelScale: 2, to: outputDirectory.appendingPathComponent("background@2x.png"))
print("🎨 背景已生成：\(outputDirectory.path)")
