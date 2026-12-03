using System.Buffers.Binary;

namespace DSF.MenusMaster.Core;

/// <summary>Single-level DXT5 atlas with whole-block allocation and a one-texel sampling guard.</summary>
internal sealed class BitmapFontAtlas
{
    const int HeaderSize = 128;
    const int BlockSize = 16;
    readonly byte[] dds;
    readonly int columns;
    readonly int rows;
    readonly bool[] occupied;
    static readonly byte[] alphaLevels = [255, 0, 218, 182, 145, 109, 72, 36];

    public BitmapFontAtlas(byte[] dds, int width, int height, IEnumerable<FontGlyph> glyphs)
    {
        this.dds = dds;
        columns = width / 4;
        rows = height / 4;
        occupied = new bool[columns * rows];
        Span<byte> alpha = stackalloc byte[16];
        for (int i = 0; i < occupied.Length; i++)
        {
            DecodeAlpha(Block(i), alpha);
            occupied[i] = alpha.ContainsAnyExcept((byte)0);
        }

        foreach (var glyph in glyphs)
        {
            if (glyph.Width == 0 || glyph.Height == 0)
                continue;
            if (glyph.X + glyph.Width > width || glyph.Y + glyph.Height > height)
                throw new InvalidDataException("Stock glyph outside its atlas.");
            int right = Math.Min(width - 1, glyph.X + glyph.Width) / 4;
            int bottom = Math.Min(height - 1, glyph.Y + glyph.Height) / 4;
            for (int y = Math.Max(0, glyph.Y - 1) / 4; y <= bottom; y++)
                for (int x = Math.Max(0, glyph.X - 1) / 4; x <= right; x++)
                    occupied[y * columns + x] = true;
        }
    }

    Span<byte> Block(int index) => dds.AsSpan(HeaderSize + index * BlockSize, BlockSize);

    public BitmapGlyphImage Read(FontGlyph glyph)
    {
        var pixels = new byte[glyph.Width * glyph.Height * 2];
        Span<byte> alpha = stackalloc byte[16];
        for (int y = 0; y < glyph.Height; y++)
        {
            int previous = -1;
            uint selectors = 0;
            int dark = 0, light = 0;
            for (int x = 0; x < glyph.Width; x++)
            {
                int sx = glyph.X + x, sy = glyph.Y + y;
                int index = sy / 4 * columns + sx / 4;
                if (index != previous)
                {
                    var block = Block(index);
                    light = Green(BinaryPrimitives.ReadUInt16LittleEndian(block[8..]));
                    dark = Green(BinaryPrimitives.ReadUInt16LittleEndian(block[10..]));
                    selectors = BinaryPrimitives.ReadUInt32LittleEndian(block[12..]);
                    DecodeAlpha(block, alpha);
                    previous = index;
                }
                int cell = sy % 4 * 4 + sx % 4;
                int pos = 2 * (y * glyph.Width + x);
                pixels[pos] = (byte)GrayLevel(light, dark, (int)(selectors >> (2 * cell)) & 3);
                pixels[pos + 1] = alpha[cell];
            }
        }
        return new(glyph.Width, glyph.Height, pixels);
    }

    public (int X, int Y) Insert(BitmapGlyphImage image)
    {
        int width = (image.Width + 5) / 4, height = (image.Height + 5) / 4;
        for (int y = 0; y <= rows - height; y++)
        {
            for (int x = 0; x <= columns - width; x++)
            {
                if (!IsEmpty(x, y, width, height))
                    continue;
                Write(x, y, width, height, image);
                return (x * 4 + 1, y * 4 + 1);
            }
        }
        throw new InvalidDataException("No transparent, unowned DXT5 blocks fit this glyph and its sampling border.");
    }

    bool IsEmpty(int x, int y, int width, int height)
    {
        for (int dy = 0; dy < height; dy++)
            if (occupied.AsSpan((y + dy) * columns + x, width).Contains(true))
                return false;
        return true;
    }

    void Write(int x, int y, int width, int height, BitmapGlyphImage image)
    {
        Span<byte> pixels = stackalloc byte[32];
        for (int dy = 0; dy < height; dy++)
        {
            for (int dx = 0; dx < width; dx++)
            {
                int blockIndex = (y + dy) * columns + x + dx;
                occupied[blockIndex] = true;
                pixels.Clear();
                for (int cell = 0; cell < 16; cell++)
                {
                    int px = dx * 4 + cell % 4 - 1, py = dy * 4 + cell / 4 - 1;
                    if (px >= 0 && px < image.Width && py >= 0 && py < image.Height)
                        image.GrayAlpha.AsSpan(2 * (py * image.Width + px), 2).CopyTo(pixels[(2 * cell)..]);
                }
                EncodeBlock(pixels, Block(blockIndex));
            }
        }
    }

    static void DecodeAlpha(ReadOnlySpan<byte> block, Span<byte> alpha)
    {
        Span<byte> levels = stackalloc byte[8];
        levels[0] = block[0];
        levels[1] = block[1];
        int count = levels[0] > levels[1] ? 7 : 5;
        for (int i = 1; i < count; i++)
            levels[i + 1] = (byte)(((count - i) * levels[0] + i * levels[1]) / count);
        if (count == 5)
        {
            levels[6] = 0;
            levels[7] = 255;
        }
        ulong bits = BinaryPrimitives.ReadUInt64LittleEndian(block) >> 16;
        for (int i = 0; i < 16; i++)
            alpha[i] = levels[(int)(bits >> (i * 3)) & 7];
    }

    static int Green(ushort color)
    {
        int green = (color >> 5) & 63;
        return (green << 2) | (green >> 4);
    }

    static ushort Gray565(int v)
    {
        int five = (v * 31 + 127) / 255, six = (v * 63 + 127) / 255;
        return (ushort)((five << 11) | (six << 5) | five);
    }

    static int GrayLevel(int a, int b, int index) => index switch
    {
        0 => a,
        1 => b,
        2 => (2 * a + b) / 3,
        _ => (a + 2 * b) / 3
    };

    static void EncodeBlock(ReadOnlySpan<byte> pixels, Span<byte> block)
    {
        ulong alphaBits = 255;
        int low = 255, high = 0;
        for (int cell = 0; cell < 16; cell++)
        {
            int value = pixels[cell * 2 + 1];
            int index = 1, distance = value;
            for (int i = 0; i < alphaLevels.Length; i++)
            {
                int error = Math.Abs(value - alphaLevels[i]);
                if (error < distance)
                {
                    index = i;
                    distance = error;
                }
            }
            alphaBits |= (ulong)index << (16 + cell * 3);
            if (index != 1)
            {
                int gray = pixels[cell * 2];
                low = Math.Min(low, gray);
                high = Math.Max(high, gray);
            }
        }

        if (high < low)
            low = high = 0;
        ushort first = Gray565(high), second = Gray565(low);
        uint selectors = 0;
        for (int cell = 0; cell < 16; cell++)
        {
            int gray = pixels[cell * 2];
            int index = 0, distance = int.MaxValue;
            for (int i = 0; i < 4; i++)
            {
                int error = Math.Abs(gray - GrayLevel(Green(first), Green(second), i));
                if (error < distance)
                {
                    index = i;
                    distance = error;
                }
            }
            selectors |= (uint)index << (cell * 2);
        }
        BinaryPrimitives.WriteUInt64LittleEndian(block, alphaBits);
        BinaryPrimitives.WriteUInt16LittleEndian(block[8..], first);
        BinaryPrimitives.WriteUInt16LittleEndian(block[10..], second);
        BinaryPrimitives.WriteUInt32LittleEndian(block[12..], selectors);
    }
}
