using System.Buffers.Binary;
using System.IO.Compression;

namespace DeckRelay.Mock;

/// <summary>Draws a slide number on a flat color as an 8-bit palette PNG, with no imaging dependency.</summary>
internal static class SyntheticSlideRenderer
{
    // 3x5 digit glyphs, one row per entry, most significant bit on the left.
    private static readonly byte[][] Digits =
    [
        [7, 5, 5, 5, 7], [2, 6, 2, 2, 7], [7, 1, 7, 4, 7], [7, 1, 7, 1, 7], [5, 5, 7, 1, 1],
        [7, 4, 7, 1, 7], [7, 4, 7, 5, 7], [7, 1, 1, 1, 1], [7, 5, 7, 5, 7], [7, 5, 7, 1, 7],
    ];

    public static byte[] Render(int number, int width, int height)
    {
        var pixels = new byte[(width + 1) * height];
        var digits = number.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var cell = Math.Min(height / 10, width / ((digits.Length * 4) + 4));
        var left = (width - (((digits.Length * 4) - 1) * cell)) / 2;
        var top = (height - (5 * cell)) / 2;
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var border = x < cell / 2 || y < cell / 2 || x >= width - (cell / 2) || y >= height - (cell / 2);
                if (border || IsInk(digits, x - left, y - top, cell))
                {
                    pixels[(y * (width + 1)) + 1 + x] = 1;
                }
            }
        }

        var output = new MemoryStream();
        output.Write([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
        var header = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(header, width);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), height);
        header[8] = 8; // bit depth
        header[9] = 3; // palette color
        WriteChunk(output, "IHDR"u8, header);
        var hue = number * 47 % 96;
        WriteChunk(output, "PLTE"u8, [(byte)(24 + hue), 48, (byte)(120 - hue), 240, 240, 240]);
        var compressed = new MemoryStream();
        using (var zlib = new ZLibStream(compressed, CompressionLevel.Fastest, leaveOpen: true))
        {
            zlib.Write(pixels);
        }

        WriteChunk(output, "IDAT"u8, compressed.ToArray());
        WriteChunk(output, "IEND"u8, []);
        return output.ToArray();
    }

    private static bool IsInk(string digits, int x, int y, int cell)
    {
        if (x < 0 || y < 0 || y >= 5 * cell)
        {
            return false;
        }

        var column = x / cell;
        var index = column / 4;
        return index < digits.Length && column % 4 < 3
            && (Digits[digits[index] - '0'][y / cell] >> (2 - (column % 4)) & 1) == 1;
    }

    private static void WriteChunk(Stream output, ReadOnlySpan<byte> type, ReadOnlySpan<byte> data)
    {
        Span<byte> word = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(word, data.Length);
        output.Write(word);
        output.Write(type);
        output.Write(data);
        BinaryPrimitives.WriteUInt32BigEndian(word, ~Crc(Crc(uint.MaxValue, type), data));
        output.Write(word);
    }

    private static uint Crc(uint crc, ReadOnlySpan<byte> data)
    {
        foreach (var value in data)
        {
            crc ^= value;
            for (var bit = 0; bit < 8; bit++)
            {
                crc = (crc & 1) == 1 ? (crc >> 1) ^ 0xEDB88320 : crc >> 1;
            }
        }

        return crc;
    }
}
