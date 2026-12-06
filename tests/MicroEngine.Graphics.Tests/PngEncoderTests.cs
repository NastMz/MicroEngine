using System.IO.Compression;
using System.Security.Cryptography;
using MicroEngine.Graphics;

namespace MicroEngine.Graphics.Tests;

/// <summary>The PNG files of captures: exact pixels back, and a file that depends on the pixels alone.</summary>
[TestClass]
public sealed class PngEncoderTests
{
    /// <summary>Pixel art with flat areas, repeats along rows and down columns, and a band of unrepeated noise.</summary>
    private static byte[] Pattern(int width, int height)
    {
        var rgba = new byte[width * height * 4];
        uint noise = 12345;
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                int at = (y * width + x) * 4;
                if (y < height / 4) { rgba[at] = 27; rgba[at + 1] = 26; rgba[at + 2] = 46; }
                else if (y < height / 2) { rgba[at] = (byte)(x / 8 * 40); rgba[at + 1] = (byte)(y * 3); rgba[at + 2] = (byte)((x ^ y) & 0xF0); }
                else if (y < height * 3 / 4) { rgba[at] = (byte)(x % 7 * 30); rgba[at + 1] = (byte)(x % 5 * 50); rgba[at + 2] = 200; }
                else
                {
                    for (int c = 0; c < 3; c++) { noise = noise * 1664525 + 1013904223; rgba[at + c] = (byte)(noise >> 24); }
                }
                rgba[at + 3] = (byte)(x % 3 == 0 ? 255 : 128 + y % 100);
            }
        return rgba;
    }

    private static byte[] Scaled(byte[] rgba, int width, int height, int scale)
    {
        var result = new byte[width * scale * height * scale * 4];
        for (int y = 0; y < height * scale; y++)
            for (int x = 0; x < width * scale; x++)
                Array.Copy(rgba, ((y / scale) * width + x / scale) * 4, result, (y * width * scale + x) * 4, 4);
        return result;
    }

    /// <summary>The zlib stream of a PNG: its IDAT chunks, joined.</summary>
    private static byte[] Idat(byte[] png)
    {
        using var data = new MemoryStream();
        for (int at = 8; at < png.Length;)
        {
            int length = System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(at));
            if (png.AsSpan(at + 4, 4).SequenceEqual("IDAT"u8)) data.Write(png, at + 8, length);
            at += 12 + length;
        }
        return data.ToArray();
    }

    /// <summary>The image data of a PNG inflated by the runtime's own decompressor, filter bytes included.</summary>
    private static byte[] Inflate(byte[] png)
    {
        using var data = new MemoryStream(Idat(png));
        using var z = new ZLibStream(data, CompressionMode.Decompress);
        using var raw = new MemoryStream();
        z.CopyTo(raw);
        return raw.ToArray();
    }

    [TestMethod]
    [DataRow(1, 1, 1)]
    [DataRow(3, 2, 1)]
    [DataRow(97, 61, 1)]
    [DataRow(320, 180, 3)]
    [DataRow(960, 540, 1)]
    [DataRow(9000, 4, 1)] // a row longer than deflate's 32 KB window: the row above is out of reach
    public void Every_pixel_comes_back_from_the_file(int width, int height, int scale)
    {
        var rgba = Pattern(width, height);
        var png = PngEncoder.Encode(rgba, width, height, scale);

        var image = PixelImage.Decode(png);
        Assert.AreEqual(width * scale, image.Width);
        Assert.AreEqual(height * scale, image.Height);
        CollectionAssert.AreEqual(Scaled(rgba, width, height, scale), image.ToRgba());

        // The stream is valid zlib for an independent decompressor too (checksum included), rows behind filter type 0.
        var raw = Inflate(png);
        int row = 1 + width * scale * 4;
        Assert.AreEqual(row * height * scale, raw.Length);
        for (int y = 0; y < height * scale; y++) Assert.AreEqual(0, raw[y * row], $"filter of row {y}");
    }

    /// <summary>
    /// Scripted captures are compared byte for byte between runs and platforms, so the file is a function of the
    /// pixels: these exact bytes, whatever the runtime's compression library would write. The runtime's library wrote a
    /// different file for the same frame in a browser now and then (a Trail Duel capture of 94 047 bytes once came out
    /// at 28 551 with the same pixels), which no comparison of files can tell from a changed frame.
    /// </summary>
    [TestMethod]
    public void The_file_depends_on_the_pixels_alone()
    {
        var rgba = Pattern(160, 90);
        var first = PngEncoder.Encode(rgba, 160, 90, 2);
        CollectionAssert.AreEqual(first, PngEncoder.Encode(rgba.ToArray(), 160, 90, 2));
        Assert.AreEqual("10FFA9DE", Convert.ToHexString(SHA256.HashData(first))[..8], "the encoder's output changed: every recorded capture file changes with it");
    }

    /// <summary>Files no larger than the runtime's fastest compression made them, which captures used before.</summary>
    [TestMethod]
    public void A_frame_is_compressed_at_least_as_well_as_the_runtimes_fastest_level()
    {
        var rgba = Pattern(960, 540);
        var png = PngEncoder.Encode(rgba, 960, 540);
        int row = 1 + 960 * 4;
        using var fastest = new MemoryStream();
        using (var z = new ZLibStream(fastest, CompressionLevel.Fastest, leaveOpen: true))
            for (int y = 0; y < 540; y++) { z.WriteByte(0); z.Write(rgba, y * 960 * 4, row - 1); }
        long ours = Idat(png).Length;
        Assert.IsLessThanOrEqualTo(fastest.Length, ours, $"{ours} bytes of image data against {fastest.Length}");
    }
}
