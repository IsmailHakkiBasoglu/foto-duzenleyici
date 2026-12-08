// Mac simgesi (.icns): tools/make-icon.ps1'deki çizimin aynısı, Mac'in simge ölçüsünde (1024'te 824'lük yuvarlak kare).
// Kullanım: swift tools/make-icns.swift installer/macos/app.icns
import AppKit

let out = CommandLine.arguments.count > 1 ? CommandLine.arguments[1] : "app.icns"

func draw(_ px: Int) -> Data {
    let rep = NSBitmapImageRep(bitmapDataPlanes: nil, pixelsWide: px, pixelsHigh: px, bitsPerSample: 8, samplesPerPixel: 4,
                               hasAlpha: true, isPlanar: false, colorSpaceName: .deviceRGB, bytesPerRow: 0, bitsPerPixel: 0)!
    let g = NSGraphicsContext(bitmapImageRep: rep)!.cgContext
    // Çizim birimi 256'lık Windows simgesi: zemin 8..248 → Mac'te 100..924 (1024 üzerinden). Y aşağı doğru.
    let k = CGFloat(px) / 1024, u = 824.0 / 240.0 * k
    g.translateBy(x: 0, y: CGFloat(px)); g.scaleBy(x: 1, y: -1)
    g.translateBy(x: 100 * k - 8 * u, y: 100 * k - 8 * u); g.scaleBy(x: u, y: u)
    let small = px <= 32

    func color(_ r: Int, _ gr: Int, _ b: Int, _ a: Int = 255) -> CGColor {
        CGColor(srgbRed: CGFloat(r) / 255, green: CGFloat(gr) / 255, blue: CGFloat(b) / 255, alpha: CGFloat(a) / 255)
    }
    func round(_ r: CGRect, _ radius: CGFloat) -> CGPath { CGPath(roundedRect: r, cornerWidth: radius, cornerHeight: radius, transform: nil) }
    func fill(_ p: CGPath, _ c: CGColor) { g.addPath(p); g.setFillColor(c); g.fillPath() }
    func clipped(_ p: CGPath, _ body: () -> Void) { g.saveGState(); g.addPath(p); g.clip(); body(); g.restoreGState() }

    // Zemin
    clipped(round(CGRect(x: 8, y: 8, width: 240, height: 240), 54)) {
        let grad = CGGradient(colorsSpace: CGColorSpace(name: CGColorSpace.sRGB), colors: [color(14, 165, 233), color(37, 99, 235)] as CFArray, locations: nil)!
        g.drawLinearGradient(grad, start: CGPoint(x: 8, y: 8), end: CGPoint(x: 248, y: 248), options: [])
    }
    // Arka kart
    if !small { fill(round(CGRect(x: 70, y: 44, width: 140, height: 128), 14), color(255, 255, 255, 110)) }
    // Ön kart ve takvim şeridi
    let f = small ? CGRect(x: 36, y: 56, width: 184, height: 156) : CGRect(x: 40, y: 72, width: 164, height: 140)
    let card = round(f, 16), hdr: CGFloat = small ? 0 : 30
    fill(card, color(255, 255, 255))
    if !small {
        clipped(card) { g.setFillColor(color(239, 68, 68)); g.fill(CGRect(x: f.minX, y: f.minY, width: f.width, height: hdr)) }
        for t in [0.30, 0.70] {
            fill(CGPath(ellipseIn: CGRect(x: f.minX + f.width * t - 6, y: f.minY + hdr / 2 - 6, width: 12, height: 12), transform: nil), color(255, 255, 255))
        }
    }
    // Manzara
    let i = CGRect(x: f.minX + 14, y: f.minY + hdr + 12, width: f.width - 28, height: f.height - hdr - 26)
    func tri(_ a: CGFloat, _ top: CGFloat, _ topY: CGFloat, _ b: CGFloat) -> CGPath {
        let p = CGMutablePath()
        p.addLines(between: [CGPoint(x: i.minX + i.width * a, y: i.maxY), CGPoint(x: i.minX + i.width * top, y: i.minY + i.height * topY),
                             CGPoint(x: i.minX + i.width * b, y: i.maxY)])
        p.closeSubpath(); return p
    }
    clipped(round(i, 8)) {
        g.setFillColor(color(224, 242, 254)); g.fill(i)
        fill(CGPath(ellipseIn: CGRect(x: i.minX + i.width * 0.66, y: i.minY + i.height * 0.14, width: 26, height: 26), transform: nil), color(245, 158, 11))
        fill(tri(0, 0.38, 0.30, 0.76), color(22, 163, 74))
        fill(tri(0.40, 0.72, 0.52, 1.04), color(21, 128, 61))
    }
    return rep.representation(using: .png, properties: [:])!
}

let set = FileManager.default.temporaryDirectory.appendingPathComponent(UUID().uuidString + ".iconset")
try! FileManager.default.createDirectory(at: set, withIntermediateDirectories: true)
for s in [16, 32, 128, 256, 512] {
    try! draw(s).write(to: set.appendingPathComponent("icon_\(s)x\(s).png"))
    try! draw(s * 2).write(to: set.appendingPathComponent("icon_\(s)x\(s)@2x.png"))
}
let p = Process()
p.executableURL = URL(fileURLWithPath: "/usr/bin/iconutil")
p.arguments = ["-c", "icns", set.path, "-o", out]
try! p.run(); p.waitUntilExit()
try? FileManager.default.removeItem(at: set)
exit(p.terminationStatus)
