import Foundation

/// 国密 SM3 摘要算法（用于抖音 a_bogus 签名）
enum SM3 {
    private static let iv: [UInt32] = [
        0x7380166f, 0x4914b2b9, 0x172442d7, 0xda8a0600,
        0xa96f30bc, 0x163138aa, 0xe38dee4d, 0xb0fb0e4e,
    ]

    @inline(__always)
    private static func rotl(_ x: UInt32, _ n: UInt32) -> UInt32 {
        let n = n % 32
        if n == 0 { return x }
        return (x << n) | (x >> (32 - n))
    }

    @inline(__always)
    private static func p0(_ x: UInt32) -> UInt32 { x ^ rotl(x, 9) ^ rotl(x, 17) }

    @inline(__always)
    private static func p1(_ x: UInt32) -> UInt32 { x ^ rotl(x, 15) ^ rotl(x, 23) }

    @inline(__always)
    private static func ff(_ j: Int, _ x: UInt32, _ y: UInt32, _ z: UInt32) -> UInt32 {
        j < 16 ? (x ^ y ^ z) : ((x & y) | (x & z) | (y & z))
    }

    @inline(__always)
    private static func gg(_ j: Int, _ x: UInt32, _ y: UInt32, _ z: UInt32) -> UInt32 {
        j < 16 ? (x ^ y ^ z) : ((x & y) | (~x & z))
    }

    static func hash(_ message: [UInt8]) -> [UInt8] {
        var msg = message
        let bitLen = UInt64(message.count) &* 8
        msg.append(0x80)
        while msg.count % 64 != 56 { msg.append(0x00) }
        var shift: UInt64 = 56
        while true {
            msg.append(UInt8((bitLen >> shift) & 0xff))
            if shift == 0 { break }
            shift -= 8
        }

        var v = iv
        var w = [UInt32](repeating: 0, count: 68)
        var w1 = [UInt32](repeating: 0, count: 64)

        var offset = 0
        while offset < msg.count {
            for i in 0..<16 {
                let b = offset + i * 4
                w[i] = (UInt32(msg[b]) << 24) | (UInt32(msg[b + 1]) << 16)
                    | (UInt32(msg[b + 2]) << 8) | UInt32(msg[b + 3])
            }
            for j in 16..<68 {
                let x = w[j - 16] ^ w[j - 9] ^ rotl(w[j - 3], 15)
                w[j] = p1(x) ^ rotl(w[j - 13], 7) ^ w[j - 6]
            }
            for j in 0..<64 { w1[j] = w[j] ^ w[j + 4] }

            var a = v[0], b = v[1], c = v[2], d = v[3]
            var e = v[4], f = v[5], g = v[6], h = v[7]

            for j in 0..<64 {
                let t: UInt32 = j < 16 ? 0x79cc4519 : 0x7a879d8a
                let a12 = rotl(a, 12)
                let ss1 = rotl(a12 &+ e &+ rotl(t, UInt32(j % 32)), 7)
                let ss2 = ss1 ^ a12
                let tt1 = ff(j, a, b, c) &+ d &+ ss2 &+ w1[j]
                let tt2 = gg(j, e, f, g) &+ h &+ ss1 &+ w[j]
                d = c
                c = rotl(b, 9)
                b = a
                a = tt1
                h = g
                g = rotl(f, 19)
                f = e
                e = p0(tt2)
            }

            v[0] ^= a; v[1] ^= b; v[2] ^= c; v[3] ^= d
            v[4] ^= e; v[5] ^= f; v[6] ^= g; v[7] ^= h
            offset += 64
        }

        var out = [UInt8]()
        out.reserveCapacity(32)
        for word in v {
            out.append(UInt8((word >> 24) & 0xff))
            out.append(UInt8((word >> 16) & 0xff))
            out.append(UInt8((word >> 8) & 0xff))
            out.append(UInt8(word & 0xff))
        }
        return out
    }
}
