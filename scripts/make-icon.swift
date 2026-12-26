#!/usr/bin/env swift
import AppKit
import Foundation

let arguments = CommandLine.arguments
guard arguments.count > 1 else {
    FileHandle.standardError.write(Data("用法：make-icon.swift <输出 png 路径>\n".utf8))
    exit(2)
}
let outputPath = arguments[1]
let canvas = 1024
let scale: CGFloat = 1

guard let rep = NSBitmapImageRep(
    bitmapDataPlanes: nil,
    pixelsWide: canvas,
    pixelsHigh: canvas,
    bitsPerSample: 8,
    samplesPerPixel: 4,
    hasAlpha: true,
    isPlanar: false,
    colorSpaceName: .deviceRGB,
    bytesPerRow: 0,
    bitsPerPixel: 0
) else {
    exit(1)
}
rep.size = NSSize(width: canvas, height: canvas)

func color(_ hex: UInt32, _ alpha: CGFloat = 1) -> NSColor {
    NSColor(
        srgbRed: CGFloat((hex >> 16) & 0xFF) / 255,
        green: CGFloat((hex >> 8) & 0xFF) / 255,
        blue: CGFloat(hex & 0xFF) / 255,
        alpha: alpha)
}

NSGraphicsContext.saveGraphicsState()
NSGraphicsContext.current = NSGraphicsContext(bitmapImageRep: rep)
NSGraphicsContext.current?.imageInterpolation = .high

let inset: CGFloat = 88
let bodyRect = NSRect(x: inset, y: inset, width: CGFloat(canvas) - inset * 2, height: CGFloat(canvas) - inset * 2)
let bodyPath = NSBezierPath(roundedRect: bodyRect, xRadius: 190, yRadius: 190)

let dropShadow = NSShadow()
dropShadow.shadowColor = color(0x000000, 0.35)
dropShadow.shadowBlurRadius = 28
dropShadow.shadowOffset = NSSize(width: 0, height: -14)
NSGraphicsContext.saveGraphicsState()
dropShadow.set()
color(0x0C2E2A).setFill()
bodyPath.fill()
NSGraphicsContext.restoreGraphicsState()

NSGraphicsContext.saveGraphicsState()
bodyPath.addClip()

let base = NSGradient(colors: [color(0x0B2723), color(0x11433D), color(0x1C6E64)], atLocations: [0, 0.55, 1], colorSpace: .sRGB)!
base.draw(in: bodyRect, angle: -55)

let glow = NSGradient(colors: [color(0x39C5BB, 0.85), color(0x39C5BB, 0.28), color(0x39C5BB, 0)])!
let glowCenter = NSPoint(x: 770, y: 800)
glow.draw(fromCenter: glowCenter, radius: 0, toCenter: glowCenter, radius: 560, options: [])

let coolGlow = NSGradient(colors: [color(0x2E7FA8, 0.5), color(0x2E7FA8, 0)])!
let coolCenter = NSPoint(x: 200, y: 170)
coolGlow.draw(fromCenter: coolCenter, radius: 0, toCenter: coolCenter, radius: 470, options: [])

let topSheen = NSGradient(colors: [NSColor.white.withAlphaComponent(0.16), NSColor.white.withAlphaComponent(0)])!
topSheen.draw(in: NSRect(x: inset, y: 690, width: bodyRect.width, height: 300), angle: -90)

NSGraphicsContext.restoreGraphicsState()

let rim = NSBezierPath(roundedRect: bodyRect.insetBy(dx: 3, dy: 3), xRadius: 188, yRadius: 188)
let rimGradient = NSGradient(colors: [NSColor.white.withAlphaComponent(0.55), NSColor.white.withAlphaComponent(0.06)])
rimGradient?.draw(in: rim, angle: -70)
let rimStroke = NSBezierPath(roundedRect: bodyRect.insetBy(dx: 2.5, dy: 2.5), xRadius: 188, yRadius: 188)
rimStroke.lineWidth = 2.5
NSColor.white.withAlphaComponent(0.16).setStroke()
rimStroke.stroke()

let plateRect = NSRect(x: 232, y: 232, width: 560, height: 560)
let plate = NSBezierPath(roundedRect: plateRect, xRadius: 150, yRadius: 150)
NSGraphicsContext.saveGraphicsState()
plate.addClip()
let plateFill = NSGradient(colors: [NSColor.white.withAlphaComponent(0.13), NSColor.white.withAlphaComponent(0.03)])!
plateFill.draw(in: plateRect, angle: -60)
NSGraphicsContext.restoreGraphicsState()
plate.lineWidth = 2
NSColor.white.withAlphaComponent(0.12).setStroke()
plate.stroke()

let glyph = "影"
let fontName = "PingFangSC-Semibold"
let fontSize: CGFloat = 400
let font = NSFont(name: fontName, size: fontSize) ?? NSFont.systemFont(ofSize: fontSize, weight: .semibold)
let textShadow = NSShadow()
textShadow.shadowColor = color(0x021512, 0.55)
textShadow.shadowBlurRadius = 26
textShadow.shadowOffset = NSSize(width: 0, height: -12)
let attributes: [NSAttributedString.Key: Any] = [
    .font: font,
    .foregroundColor: color(0xF4FEFC),
    .shadow: textShadow,
]
let attributed = NSAttributedString(string: glyph, attributes: attributes)
let textSize = attributed.size()
let textOrigin = NSPoint(x: (CGFloat(canvas) - textSize.width) / 2 - 4, y: (CGFloat(canvas) - textSize.height) / 2 + 4)
attributed.draw(at: textOrigin)

let lensRect = NSRect(x: 640, y: 186, width: 150, height: 150)
let lensPath = NSBezierPath(ovalIn: lensRect)
let lensShadow = NSShadow()
lensShadow.shadowColor = color(0x000000, 0.4)
lensShadow.shadowBlurRadius = 18
lensShadow.shadowOffset = NSSize(width: 0, height: -6)
NSGraphicsContext.saveGraphicsState()
lensShadow.set()
let lensGradient = NSGradient(colors: [color(0xA8FBF1), color(0x39C5BB), color(0x1C8B81)])!
lensGradient.draw(in: lensPath, angle: -60)
NSGraphicsContext.restoreGraphicsState()
lensPath.lineWidth = 4
NSColor.white.withAlphaComponent(0.4).setStroke()
lensPath.stroke()

let triangle = NSBezierPath()
let center = NSPoint(x: lensRect.midX + 6, y: lensRect.midY)
triangle.move(to: NSPoint(x: center.x - 24, y: center.y + 34))
triangle.line(to: NSPoint(x: center.x - 24, y: center.y - 34))
triangle.line(to: NSPoint(x: center.x + 36, y: center.y))
triangle.close()
color(0x04211E).setFill()
triangle.fill()

NSGraphicsContext.restoreGraphicsState()

guard let png = rep.representation(using: .png, properties: [:]) else {
    FileHandle.standardError.write(Data("无法生成 PNG\n".utf8))
    exit(1)
}
try png.write(to: URL(fileURLWithPath: outputPath))
