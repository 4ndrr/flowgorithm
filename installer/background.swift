import CoreGraphics
import CoreText
import Foundation
import ImageIO

let width = 640
let height = 400
let folder = URL(fileURLWithPath: CommandLine.arguments[1], isDirectory: true)
let rgb = CGColorSpace(name: CGColorSpace.sRGB)!

func color(_ hex: UInt32) -> CGColor {
    CGColor(srgbRed: CGFloat((hex >> 16) & 255) / 255,
            green: CGFloat((hex >> 8) & 255) / 255,
            blue: CGFloat(hex & 255) / 255, alpha: 1)
}

func draw(scale: Int, filename: String) {
    let context = CGContext(data: nil, width: width * scale, height: height * scale,
                            bitsPerComponent: 8, bytesPerRow: 0, space: rgb,
                            bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)!
    context.scaleBy(x: CGFloat(scale), y: CGFloat(scale))
    context.setFillColor(color(0xF5F7FA))
    context.fill(CGRect(x: 0, y: 0, width: width, height: height))

    func centeredText(_ text: String, size: CGFloat, font: String, y: CGFloat, ink: CGColor) {
        let line = CTLineCreateWithAttributedString(NSAttributedString(string: text, attributes: [
            NSAttributedString.Key(kCTFontAttributeName as String): CTFontCreateWithName(font as CFString, size, nil),
            NSAttributedString.Key(kCTForegroundColorAttributeName as String): ink
        ]))
        let bounds = CTLineGetBoundsWithOptions(line, .useOpticalBounds)
        context.textPosition = CGPoint(x: (CGFloat(width) - bounds.width) / 2 - bounds.minX, y: y)
        CTLineDraw(line, context)
    }

    centeredText("Install Flowgorithm M1", size: 25, font: "HelveticaNeue-Medium",
                 y: 344, ink: color(0x151D2C))
    centeredText("Drag the app to Applications", size: 15, font: "HelveticaNeue",
                 y: 316, ink: color(0x526174))

    // The Finder icons sit at x=160 and x=480, 168 points from the top.
    context.setStrokeColor(color(0x3478B9))
    context.setLineWidth(4)
    context.setLineCap(.round)
    context.setLineJoin(.round)
    context.move(to: CGPoint(x: 281, y: 232))
    context.addLine(to: CGPoint(x: 359, y: 232))
    context.move(to: CGPoint(x: 345, y: 246))
    context.addLine(to: CGPoint(x: 359, y: 232))
    context.addLine(to: CGPoint(x: 345, y: 218))
    context.strokePath()

    context.setStrokeColor(color(0xDCE2E9))
    context.setLineWidth(1)
    context.move(to: CGPoint(x: 48, y: 118))
    context.addLine(to: CGPoint(x: 592, y: 118))
    context.strokePath()
    centeredText("Apple Silicon  •  macOS 13 or later", size: 13, font: "HelveticaNeue",
                 y: 91, ink: color(0x526174))

    let destination = CGImageDestinationCreateWithURL(folder.appendingPathComponent(filename) as CFURL,
                                                       "public.png" as CFString, 1, nil)!
    let properties = [kCGImagePropertyDPIWidth: 72 * scale, kCGImagePropertyDPIHeight: 72 * scale]
    CGImageDestinationAddImage(destination, context.makeImage()!, properties as CFDictionary)
    precondition(CGImageDestinationFinalize(destination))
}

draw(scale: 1, filename: "background.png")
draw(scale: 2, filename: "background@2x.png")
