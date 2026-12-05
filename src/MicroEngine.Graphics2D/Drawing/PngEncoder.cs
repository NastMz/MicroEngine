using System.Buffers.Binary;

namespace MicroEngine.Graphics;

/// <summary>Writes 8-bit RGBA PNG files (no filtering), for backends that read frames back as raw pixels.</summary>
/// <remarks>
/// The file depends only on the pixels: the encoder compresses with code of its own (one block of the fixed codes of
/// the deflate format, repeats of the pixel to the left, the row above and earlier bytes of the same hash), never with
/// the runtime's compression library, whose output can change with its version, the processor and, in browsers,
/// from one run to the next. So the same frame is the same file on every run and platform, and scripted captures can
/// be compared byte for byte.
/// </remarks>
public static class PngEncoder
{
    private static readonly uint[] CrcTable = BuildCrcTable();

    /// <summary>Encodes <paramref name="rgba"/> (width × height × 4 bytes, rows top to bottom), each pixel repeated <paramref name="scale"/> times in both directions.</summary>
    public static byte[] Encode(ReadOnlySpan<byte> rgba, int width, int height, int scale = 1)
    {
        if (width <= 0 || height <= 0) throw new ArgumentOutOfRangeException(nameof(width));
        if (rgba.Length != width * height * 4) throw new ArgumentException("Pixel data does not match the size.", nameof(rgba));
        scale = Math.Max(1, scale);
        int w = width * scale, h = height * scale;
        int rowBytes = 1 + w * 4; // filter type 0, then the row's pixels
        var raw = new byte[(long)rowBytes * h];
        for (int y = 0; y < h; y++)
        {
            var source = rgba.Slice(y / scale * width * 4, width * 4);
            var line = raw.AsSpan(y * rowBytes + 1, w * 4);
            if (scale == 1) source.CopyTo(line);
            else for (int x = 0; x < w; x++) source.Slice(x / scale * 4, 4).CopyTo(line.Slice(x * 4, 4));
        }
        using var png = new MemoryStream();
        png.Write([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
        Span<byte> header = stackalloc byte[13];
        BinaryPrimitives.WriteInt32BigEndian(header, w);
        BinaryPrimitives.WriteInt32BigEndian(header[4..], h);
        header[8] = 8; header[9] = 6; header[10] = header[11] = header[12] = 0;
        Chunk(png, "IHDR"u8, header);
        Chunk(png, "IDAT"u8, Deflate.Compress(raw, rowBytes));
        Chunk(png, "IEND"u8, []);
        return png.ToArray();
    }

    private static void Chunk(Stream s, ReadOnlySpan<byte> type, ReadOnlySpan<byte> body)
    {
        Span<byte> number = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(number, body.Length);
        s.Write(number);
        s.Write(type);
        s.Write(body);
        uint crc = Crc(Crc(0xFFFFFFFFu, type), body) ^ 0xFFFFFFFFu;
        BinaryPrimitives.WriteUInt32BigEndian(number, crc);
        s.Write(number);
    }

    private static uint Crc(uint crc, ReadOnlySpan<byte> data)
    {
        foreach (var b in data) crc = CrcTable[(crc ^ b) & 0xFF] ^ (crc >> 8);
        return crc;
    }

    private static uint[] BuildCrcTable()
    {
        var table = new uint[256];
        for (uint n = 0; n < 256; n++)
        {
            uint c = n;
            for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
            table[n] = c;
        }
        return table;
    }

    /// <summary>
    /// A zlib stream (RFC 1950) holding one deflate block with the fixed codes (RFC 1951, 3.2.6). Greedy matching: at
    /// each position the longest of three candidates (4 bytes back, one row back, the last position whose first four
    /// bytes had the same hash) of at least four bytes, else a literal. Every choice depends on the input alone.
    /// </summary>
    private static class Deflate
    {
        private const int MinMatch = 4, MaxMatch = 258, Window = 32768, HashBits = 15;

        private static readonly int[] LengthBase = [3, 4, 5, 6, 7, 8, 9, 10, 11, 13, 15, 17, 19, 23, 27, 31, 35, 43, 51, 59, 67, 83, 99, 115, 131, 163, 195, 227, 258];
        private static readonly int[] LengthExtra = [0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1, 2, 2, 2, 2, 3, 3, 3, 3, 4, 4, 4, 4, 5, 5, 5, 5, 0];
        private static readonly int[] DistanceBase = [1, 2, 3, 4, 5, 7, 9, 13, 17, 25, 33, 49, 65, 97, 129, 193, 257, 385, 513, 769, 1025, 1537, 2049, 3073, 4097, 6145, 8193, 12289, 16385, 24577];
        private static readonly int[] DistanceExtra = [0, 0, 0, 0, 1, 1, 2, 2, 3, 3, 4, 4, 5, 5, 6, 6, 7, 7, 8, 8, 9, 9, 10, 10, 11, 11, 12, 12, 13, 13];

        // The fixed literal/length codes, bit-reversed (deflate sends a code's most significant bit first).
        private static readonly uint[] LiteralCode = new uint[288];
        private static readonly byte[] LiteralBits = new byte[288];
        private static readonly uint[] DistanceCode = new uint[30];
        private static readonly byte[] LengthSymbol = new byte[MaxMatch + 1];
        private static readonly byte[] DistanceSymbol = new byte[Window];

        static Deflate()
        {
            for (int v = 0; v < 288; v++)
            {
                (uint code, int bits) = v switch
                {
                    < 144 => ((uint)(0x30 + v), 8),
                    < 256 => ((uint)(0x190 + v - 144), 9),
                    < 280 => ((uint)(v - 256), 7),
                    _ => ((uint)(0xC0 + v - 280), 8),
                };
                LiteralCode[v] = Reverse(code, bits);
                LiteralBits[v] = (byte)bits;
            }
            for (int d = 0; d < 30; d++) DistanceCode[d] = Reverse((uint)d, 5);
            for (int s = 0; s < LengthBase.Length; s++)
                for (int length = LengthBase[s]; length < LengthBase[s] + (1 << LengthExtra[s]) && length <= MaxMatch; length++)
                    LengthSymbol[length] = (byte)s;
            LengthSymbol[MaxMatch] = 28; // 258 has a code of its own, not 227 + 31
            for (int s = 0; s < DistanceBase.Length; s++)
                for (int d = DistanceBase[s]; d < DistanceBase[s] + (1 << DistanceExtra[s]) && d <= Window; d++)
                    DistanceSymbol[d - 1] = (byte)s;
        }

        private static uint Reverse(uint code, int bits)
        {
            uint reversed = 0;
            for (int k = 0; k < bits; k++, code >>= 1) reversed = (reversed << 1) | (code & 1);
            return reversed;
        }

        public static byte[] Compress(byte[] raw, int rowBytes)
        {
            var bits = new BitWriter(raw.Length + raw.Length / 8 + 64); // all literals take 9 bits at most
            bits.Write(0x78, 8); // 32 KB window, deflate
            bits.Write(0x01, 8); // no preset dictionary; (0x78 << 8 | 0x01) is a multiple of 31
            bits.Write(0b011, 3); // the final block, fixed codes
            var head = new int[1 << HashBits]; // a position + 1 per hash, 0 for none
            int n = raw.Length;
            for (int i = 0; i < n;)
            {
                int best = 0, bestDistance = 0;
                int limit = Math.Min(MaxMatch, n - i);
                if (limit >= MinMatch)
                {
                    uint key = BinaryPrimitives.ReadUInt32LittleEndian(raw.AsSpan(i, 4));
                    int slot = (int)((key * 2654435761u) >> (32 - HashBits));
                    int earlier = head[slot] - 1;
                    head[slot] = i + 1;
                    Candidate(raw, i, 4, limit, ref best, ref bestDistance);
                    Candidate(raw, i, rowBytes, limit, ref best, ref bestDistance);
                    if (earlier >= 0) Candidate(raw, i, i - earlier, limit, ref best, ref bestDistance);
                }
                if (best >= MinMatch)
                {
                    int s = LengthSymbol[best];
                    bits.Write(LiteralCode[257 + s], LiteralBits[257 + s]);
                    if (LengthExtra[s] > 0) bits.Write((uint)(best - LengthBase[s]), LengthExtra[s]);
                    int d = DistanceSymbol[bestDistance - 1];
                    bits.Write(DistanceCode[d], 5);
                    if (DistanceExtra[d] > 0) bits.Write((uint)(bestDistance - DistanceBase[d]), DistanceExtra[d]);
                    i += best;
                }
                else
                {
                    bits.Write(LiteralCode[raw[i]], LiteralBits[raw[i]]);
                    i++;
                }
            }
            bits.Write(LiteralCode[256], LiteralBits[256]); // end of block
            bits.AlignToByte();
            Span<byte> adler = stackalloc byte[4];
            BinaryPrimitives.WriteUInt32BigEndian(adler, Adler32(raw));
            foreach (byte b in adler) bits.Write(b, 8);
            return bits.ToArray();
        }

        /// <summary>Keeps the match <paramref name="distance"/> bytes back when it is longer than the best so far (the first of equals wins).</summary>
        private static void Candidate(byte[] raw, int at, int distance, int limit, ref int best, ref int bestDistance)
        {
            if (distance <= 0 || distance > at || distance > Window) return;
            // Overlapping spans are what deflate means by a repeat closer than its length, so comparing them is exact.
            int length = raw.AsSpan(at, limit).CommonPrefixLength(raw.AsSpan(at - distance, limit));
            if (length > best) { best = length; bestDistance = distance; }
        }

        private static uint Adler32(byte[] data)
        {
            uint a = 1, b = 0;
            for (int i = 0; i < data.Length;)
            {
                int end = Math.Min(data.Length, i + 5552); // the longest run whose sums cannot overflow before the modulo
                for (; i < end; i++) { a += data[i]; b += a; }
                a %= 65521; b %= 65521;
            }
            return (b << 16) | a;
        }
    }

    /// <summary>Bits in deflate's order: each value's least significant bit first, bytes filled from their low bit.</summary>
    private sealed class BitWriter(int capacity)
    {
        private byte[] _bytes = new byte[capacity];
        private int _count;
        private ulong _pending;
        private int _pendingBits;

        public void Write(uint value, int bits)
        {
            _pending |= (ulong)value << _pendingBits;
            _pendingBits += bits;
            while (_pendingBits >= 8)
            {
                if (_count == _bytes.Length) Array.Resize(ref _bytes, _bytes.Length * 2);
                _bytes[_count++] = (byte)_pending;
                _pending >>= 8;
                _pendingBits -= 8;
            }
        }

        public void AlignToByte()
        {
            if (_pendingBits > 0) Write(0, 8 - _pendingBits);
        }

        public byte[] ToArray() => _bytes.AsSpan(0, _count).ToArray();
    }
}
