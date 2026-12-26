using System.Globalization;
using System.Text;

namespace ShiYing.Core;

public sealed class ABogus
{
    private const string Salt = "cus";
    private static readonly byte[] UaKey = { 0x00, 0x01, 0x0E };

    private const string Character = "Dkdpgh2ZmsQB80/MfvV36XI1R45-WUAlEixNLwoqYTOPuzKFjJnry79HbGcaStCe";
    private const string Character2 = "ckdp1h4ZKsUB80/Mfvw36XIgR25+WQAlEi7NLboqYTOPuzmFjJnryx9HVGDaStCe";

    private static readonly int[] SortIndex =
    {
        18, 20, 52, 26, 30, 34, 58, 38, 40, 53, 42, 21, 27, 54, 55, 31, 35, 57, 39, 41, 43, 22, 28,
        32, 60, 36, 23, 29, 33, 37, 44, 45, 59, 46, 47, 48, 49, 50, 24, 25, 65, 66, 70, 71,
    };

    private static readonly int[] SortIndex2 =
    {
        18, 20, 26, 30, 34, 38, 40, 42, 21, 27, 31, 35, 39, 41, 43, 22, 28, 32, 36, 23, 29, 33, 37,
        44, 45, 46, 47, 48, 49, 50, 24, 25, 52, 53, 54, 55, 57, 58, 59, 60, 65, 66, 70, 71,
    };

    private static readonly int[] PristineBigArray =
    {
        121, 243, 55, 234, 103, 36, 47, 228, 30, 231, 106, 6, 115, 95, 78, 101, 250, 207, 198, 50,
        139, 227, 220, 105, 97, 143, 34, 28, 194, 215, 18, 100, 159, 160, 43, 8, 169, 217, 180, 120,
        247, 45, 90, 11, 27, 197, 46, 3, 84, 72, 5, 68, 62, 56, 221, 75, 144, 79, 73, 161,
        178, 81, 64, 187, 134, 117, 186, 118, 16, 241, 130, 71, 89, 147, 122, 129, 65, 40, 88, 150,
        110, 219, 199, 255, 181, 254, 48, 4, 195, 248, 208, 32, 116, 167, 69, 201, 17, 124, 125, 104,
        96, 83, 80, 127, 236, 108, 154, 126, 204, 15, 20, 135, 112, 158, 13, 1, 188, 164, 210, 237,
        222, 98, 212, 77, 253, 42, 170, 202, 26, 22, 29, 182, 251, 10, 173, 152, 58, 138, 54, 141,
        185, 33, 157, 31, 252, 132, 233, 235, 102, 196, 191, 223, 240, 148, 39, 123, 92, 82, 128, 109,
        57, 24, 38, 113, 209, 245, 2, 119, 153, 229, 189, 214, 230, 174, 232, 63, 52, 205, 86, 140,
        66, 175, 111, 171, 246, 133, 238, 193, 99, 60, 74, 91, 225, 51, 76, 37, 145, 211, 166, 151,
        213, 206, 0, 200, 244, 176, 218, 44, 184, 172, 49, 216, 93, 168, 53, 21, 183, 41, 67, 85,
        224, 155, 226, 242, 87, 177, 146, 70, 190, 12, 162, 19, 137, 114, 25, 165, 163, 192, 23, 59,
        9, 94, 179, 107, 35, 7, 142, 131, 239, 203, 149, 136, 61, 249, 14, 156,
    };

    public string UserAgent { get; }
    public string BrowserFP { get; }

    public ABogus(string userAgent, string? browserFP = null)
    {
        UserAgent = userAgent;
        BrowserFP = browserFP ?? GenerateFingerprint();
    }

    public static string GenerateFingerprint(string platform = "Win32")
    {
        int Rnd(int a, int b) => Random.Shared.Next(a, b + 1);
        int innerWidth = Rnd(1024, 1920);
        int innerHeight = Rnd(768, 1080);
        int outerWidth = innerWidth + Rnd(24, 32);
        int outerHeight = innerHeight + Rnd(75, 90);
        int screenY = Random.Shared.Next(2) == 0 ? 0 : 30;
        int sizeWidth = Rnd(1024, 1920);
        int sizeHeight = Rnd(768, 1080);
        int availWidth = Rnd(1280, 1920);
        int availHeight = Rnd(800, 1080);
        return string.Create(CultureInfo.InvariantCulture,
            $"{innerWidth}|{innerHeight}|{outerWidth}|{outerHeight}|0|{screenY}|0|0|{sizeWidth}|{sizeHeight}|{availWidth}|{availHeight}|{innerWidth}|{innerHeight}|24|24|{platform}");
    }

    private static int[] Sm3ToArray(byte[] bytes) => SM3.Hash(bytes).Select(b => (int)b).ToArray();

    private static int[] ParamsToArray(string text, bool addSalt = true)
    {
        var source = addSalt ? text + Salt : text;
        return Sm3ToArray(Encoding.UTF8.GetBytes(source));
    }

    private static int[] ParamsToArray(int[] bytes) => Sm3ToArray(bytes.Select(v => (byte)(v & 0xff)).ToArray());

    private static int[] TransformBytes(int[] values, int[] big)
    {
        var result = new int[values.Length];
        int indexB = big[1];
        int initialValue = 0;
        int valueE = 0;
        int n = big.Length;

        for (int index = 0; index < values.Length; index++)
        {
            int charValue = values[index];
            int sumInitial;
            if (index == 0)
            {
                initialValue = big[indexB];
                sumInitial = indexB + initialValue;
                big[1] = initialValue;
                big[indexB] = indexB;
            }
            else
            {
                sumInitial = initialValue + valueE;
            }

            sumInitial %= n;
            int valueF = big[sumInitial];
            result[index] = charValue ^ valueF;

            int idx = (index + 2) % n;
            valueE = big[idx];
            sumInitial = (indexB + valueE) % n;
            initialValue = big[sumInitial];
            big[sumInitial] = big[idx];
            big[idx] = initialValue;
            indexB = sumInitial;
        }
        return result;
    }

    private static byte[] Base64Encode(byte[] input, int alphabetIndex)
    {
        string alphabet = alphabetIndex == 0 ? Character : Character2;
        var bits = new StringBuilder(input.Length * 8);
        foreach (byte b in input) bits.Append(Convert.ToString(b, 2).PadLeft(8, '0'));
        int paddingLength = (6 - bits.Length % 6) % 6;
        bits.Append('0', paddingLength);

        var output = new List<byte>();
        for (int i = 0; i < bits.Length; i += 6)
        {
            int value = Convert.ToInt32(bits.ToString(i, 6), 2);
            output.Add((byte)alphabet[value]);
        }
        for (int i = 0; i < paddingLength / 2; i++) output.Add(0x3D);
        return output.ToArray();
    }

    private static string AbogusEncode(int[] values, int alphabetIndex)
    {
        string alphabet = alphabetIndex == 0 ? Character : Character2;
        var sb = new StringBuilder();
        (int Shift, int Mask)[] masks = { (18, 0xFC0000), (12, 0x03F000), (6, 0x0FC0), (0, 0x3F) };
        int i = 0;
        while (i < values.Length)
        {
            int n;
            if (i + 2 < values.Length) n = (values[i] << 16) | (values[i + 1] << 8) | values[i + 2];
            else if (i + 1 < values.Length) n = (values[i] << 16) | (values[i + 1] << 8);
            else n = values[i] << 16;

            foreach (var (shift, mask) in masks)
            {
                if (shift == 6 && i + 1 >= values.Length) break;
                if (shift == 0 && i + 2 >= values.Length) break;
                sb.Append(alphabet[(n & mask) >> shift]);
            }
            i += 3;
        }
        int pad = (4 - sb.Length % 4) % 4;
        sb.Append('=', pad);
        return sb.ToString();
    }

    private static byte[] Rc4Encrypt(byte[] key, byte[] plaintext)
    {
        var s = new int[256];
        for (int i = 0; i < 256; i++) s[i] = i;
        int j = 0;
        for (int i = 0; i < 256; i++)
        {
            j = (j + s[i] + key[i % key.Length]) % 256;
            (s[i], s[j]) = (s[j], s[i]);
        }
        var output = new byte[plaintext.Length];
        int a = 0;
        j = 0;
        for (int index = 0; index < plaintext.Length; index++)
        {
            a = (a + 1) % 256;
            j = (j + s[a]) % 256;
            (s[a], s[j]) = (s[j], s[a]);
            int k = s[(s[a] + s[j]) % 256];
            output[index] = (byte)(plaintext[index] ^ (byte)(k & 0xff));
        }
        return output;
    }

    private static int[] RandomBytes(int length = 3)
    {
        static int JsShiftRight(int val, int n) => (int)(((long)val % 0x100000000L) >> n);
        var result = new List<int>();
        for (int i = 0; i < length; i++)
        {
            int rd = Random.Shared.Next(0, 10000);
            result.Add(((rd & 255) & 170) | 1);
            result.Add(((rd & 255) & 85) | 2);
            result.Add((JsShiftRight(rd, 8) & 170) | 5);
            result.Add((JsShiftRight(rd, 8) & 85) | 40);
        }
        return result.ToArray();
    }

    public string Sign(string parms, string body = "", long? timestamp = null, int[]? randomOverride = null)
    {
        var big = (int[])PristineBigArray.Clone();

        var array1 = ParamsToArray(ParamsToArray(parms));
        var array2 = ParamsToArray(ParamsToArray(body));

        var uaCipher = Rc4Encrypt(UaKey, Encoding.UTF8.GetBytes(UserAgent));
        var uaBase64 = Base64Encode(uaCipher, 1);
        var array3 = Sm3ToArray(uaBase64);

        long startEncryption = timestamp ?? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        int[] options = { 0, 1, 14 };
        const int aid = 6383;
        const int pageId = 0;

        var abDir = new Dictionary<int, int>
        {
            [8] = 3,
            [18] = 44,
            [66] = 0,
            [69] = 0,
            [70] = 0,
            [71] = 0,
        };

        abDir[20] = (int)((startEncryption >> 24) & 255);
        abDir[21] = (int)((startEncryption >> 16) & 255);
        abDir[22] = (int)((startEncryption >> 8) & 255);
        abDir[23] = (int)(startEncryption & 255);
        abDir[24] = (int)((double)startEncryption / Math.Pow(256, 4));
        abDir[25] = (int)((double)startEncryption / Math.Pow(256, 5));

        abDir[26] = (options[0] >> 24) & 255;
        abDir[27] = (options[0] >> 16) & 255;
        abDir[28] = (options[0] >> 8) & 255;
        abDir[29] = options[0] & 255;

        abDir[30] = (int)((double)options[1] / 256) & 255;
        abDir[31] = (options[1] % 256) & 255;
        abDir[32] = (options[1] >> 24) & 255;
        abDir[33] = (options[1] >> 16) & 255;

        abDir[34] = (options[2] >> 24) & 255;
        abDir[35] = (options[2] >> 16) & 255;
        abDir[36] = (options[2] >> 8) & 255;
        abDir[37] = options[2] & 255;

        abDir[38] = array1[21];
        abDir[39] = array1[22];
        abDir[40] = array2[21];
        abDir[41] = array2[22];
        abDir[42] = array3[23];
        abDir[43] = array3[24];

        long endEncryption = timestamp ?? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        abDir[44] = (int)((endEncryption >> 24) & 255);
        abDir[45] = (int)((endEncryption >> 16) & 255);
        abDir[46] = (int)((endEncryption >> 8) & 255);
        abDir[47] = (int)(endEncryption & 255);
        abDir[48] = abDir[8];
        abDir[49] = (int)((double)endEncryption / Math.Pow(256, 4));
        abDir[50] = (int)((double)endEncryption / Math.Pow(256, 5));

        abDir[51] = (pageId >> 24) & 255;
        abDir[52] = (pageId >> 16) & 255;
        abDir[53] = (pageId >> 8) & 255;
        abDir[54] = pageId & 255;
        abDir[55] = pageId;
        abDir[56] = aid;
        abDir[57] = aid & 255;
        abDir[58] = (aid >> 8) & 255;
        abDir[59] = (aid >> 16) & 255;
        abDir[60] = (aid >> 24) & 255;
        int fpByteCount = Encoding.UTF8.GetByteCount(BrowserFP);
        abDir[64] = fpByteCount;
        abDir[65] = fpByteCount;

        var sortedValues = SortIndex.Select(i => abDir.GetValueOrDefault(i, 0)).ToList();
        var fpBytes = Encoding.UTF8.GetBytes(BrowserFP).Select(b => (int)b).ToArray();
        int abXor = ((BrowserFP.Length & 255) >> 8) & 255;
        for (int index = 0; index < SortIndex2.Length - 1; index++)
        {
            if (index == 0) abXor = abDir.GetValueOrDefault(SortIndex2[index], 0);
            abXor ^= abDir.GetValueOrDefault(SortIndex2[index + 1], 0);
        }
        sortedValues.AddRange(fpBytes);
        sortedValues.Add(abXor & 0xff);

        var transformed = TransformBytes(sortedValues.ToArray(), big);
        var payload = (randomOverride ?? RandomBytes()).Concat(transformed).ToArray();
        return AbogusEncode(payload, 0);
    }
}
