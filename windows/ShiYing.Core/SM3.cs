namespace ShiYing.Core;

public static class SM3
{
    private static readonly uint[] Iv =
    {
        0x7380166f, 0x4914b2b9, 0x172442d7, 0xda8a0600,
        0xa96f30bc, 0x163138aa, 0xe38dee4d, 0xb0fb0e4e,
    };

    private static uint Rotl(uint x, int n)
    {
        n %= 32;
        if (n == 0) return x;
        return (x << n) | (x >> (32 - n));
    }

    private static uint P0(uint x) => x ^ Rotl(x, 9) ^ Rotl(x, 17);

    private static uint P1(uint x) => x ^ Rotl(x, 15) ^ Rotl(x, 23);

    private static uint Ff(int j, uint x, uint y, uint z) =>
        j < 16 ? (x ^ y ^ z) : ((x & y) | (x & z) | (y & z));

    private static uint Gg(int j, uint x, uint y, uint z) =>
        j < 16 ? (x ^ y ^ z) : ((x & y) | (~x & z));

    public static byte[] Hash(ReadOnlySpan<byte> message)
    {
        ulong bitLen = (ulong)message.Length * 8;
        int paddedLength = ((message.Length + 1 + 8 + 63) / 64) * 64;
        var msg = new byte[paddedLength];
        message.CopyTo(msg);
        msg[message.Length] = 0x80;
        for (int i = 0; i < 8; i++)
        {
            msg[paddedLength - 1 - i] = (byte)((bitLen >> (i * 8)) & 0xff);
        }

        var v = (uint[])Iv.Clone();
        var w = new uint[68];
        var w1 = new uint[64];

        for (int offset = 0; offset < msg.Length; offset += 64)
        {
            for (int i = 0; i < 16; i++)
            {
                int b = offset + i * 4;
                w[i] = ((uint)msg[b] << 24) | ((uint)msg[b + 1] << 16) | ((uint)msg[b + 2] << 8) | msg[b + 3];
            }
            for (int j = 16; j < 68; j++)
            {
                uint x = w[j - 16] ^ w[j - 9] ^ Rotl(w[j - 3], 15);
                w[j] = P1(x) ^ Rotl(w[j - 13], 7) ^ w[j - 6];
            }
            for (int j = 0; j < 64; j++) w1[j] = w[j] ^ w[j + 4];

            uint a = v[0], b0 = v[1], c = v[2], d = v[3];
            uint e = v[4], f = v[5], g = v[6], h = v[7];

            for (int j = 0; j < 64; j++)
            {
                uint t = j < 16 ? 0x79cc4519u : 0x7a879d8au;
                uint a12 = Rotl(a, 12);
                uint ss1 = Rotl(a12 + e + Rotl(t, j % 32), 7);
                uint ss2 = ss1 ^ a12;
                uint tt1 = Ff(j, a, b0, c) + d + ss2 + w1[j];
                uint tt2 = Gg(j, e, f, g) + h + ss1 + w[j];
                d = c;
                c = Rotl(b0, 9);
                b0 = a;
                a = tt1;
                h = g;
                g = Rotl(f, 19);
                f = e;
                e = P0(tt2);
            }

            v[0] ^= a; v[1] ^= b0; v[2] ^= c; v[3] ^= d;
            v[4] ^= e; v[5] ^= f; v[6] ^= g; v[7] ^= h;
        }

        var output = new byte[32];
        for (int i = 0; i < 8; i++)
        {
            output[i * 4] = (byte)((v[i] >> 24) & 0xff);
            output[i * 4 + 1] = (byte)((v[i] >> 16) & 0xff);
            output[i * 4 + 2] = (byte)((v[i] >> 8) & 0xff);
            output[i * 4 + 3] = (byte)(v[i] & 0xff);
        }
        return output;
    }
}
