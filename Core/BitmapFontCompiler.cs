using System.Buffers.Binary;

namespace DSF.MenusMaster.Core;

public sealed record BitmapGlyphImage(int Width, int Height, byte[] GrayAlpha);
public sealed record BitmapGlyphEdit(int CodePoint, int TemplateCodePoint, BitmapGlyphImage Image);

public sealed partial class Package
{
    public const string EditableBitmapFontHash = "671481df";
    public const int BitmapGlyphEditLimit = 16;
    public const int BitmapGlyphSizeLimit = 128;
    const string StockFontsSha = "23b1724a878cb9937a764b55f7adcf0e2d7403c0c63e8504a78566d8ee4602f2";
    const int GlyphStart = 48;
    const int GlyphSize = 20;

    public bool IsAuthenticatedStockFonts => Bytes == 1679360 && Sha256 == StockFontsSha;

    (Package Source, BitmapFont Font, Entry Description, Texture Texture, Entry NonRenderer, Entry Owner) ReadEditableFont()
    {
        Need(IsAuthenticatedStockFonts, "Bitmap glyph authoring requires the authenticated retail Fonts.fchunk.");
        // The public inventory lists are mutable. Authoring decisions come from a fresh parse of the private byte snapshot.
        var source = ParseOwned(data, true);
        var catalog = source.ReadDependencyCatalog();
        var font = catalog.Fonts[EditableBitmapFontHash];
        var description = source.Directory.Single(e => e.Tag == "FNTD" && source.Hex(e.Offset + 12, 4) == "df811467");
        var non = source.Directory.Single(e => e.Tag == "NONR" && e.Offset == description.Parent);
        var owner = source.Directory.Single(e => e.Tag == "PCKG" && e.Offset == non.Parent && e.Parent == 0);
        var model = source.Directory.Single(e => e.Tag == "MDXN" && e.Parent == owner.Offset);
        var renderer = source.Directory.Single(e => e.Tag == "DRSP" && e.Parent == model.Offset);
        var textureOwner = source.Directory.Single(e => e.Tag == "TEXC" && e.Parent == renderer.Offset);
        var texture = source.Textures.Single(t => t.Uid == font.AtlasUid);
        var dds = source.Directory.Single(e => e.Tag == "DXTC" && e.Parent == textureOwner.Offset);
        Need(font.TextureCount == 1 && catalog.Fonts.Values.Count(f => f.AtlasUid == font.AtlasUid) == 1 &&
            dds.Offset == texture.Offset && dds.Length == texture.Length &&
            texture is { Width: 1024, Height: 1024, FourCC: "DXT5" } &&
            source.U(dds.Offset + 28) == 0 && dds.Length == 128 + texture.Width * texture.Height &&
            source.I(description.Offset + 40) == texture.Width && source.I(description.Offset + 44) == texture.Height &&
            description.Length == GlyphStart + font.Glyphs.Count * GlyphSize + source.I(description.Offset + 8) * 6,
            "The Agency FB font or atlas ownership does not match the authenticated profile.");
        return (source, font, description, texture, non, owner);
    }

    static FontGlyph GlyphTemplate(BitmapFont font, int code)
    {
        Need(font.Glyphs.TryGetValue(code, out var glyph) &&
            glyph is { Width: > 0 and <= BitmapGlyphSizeLimit, Height: > 0 and <= BitmapGlyphSizeLimit },
            "Choose a stock template glyph with a visible atlas rectangle.");
        return glyph!;
    }

    public BitmapGlyphImage ReadEditableBitmapGlyph(int codePoint)
    {
        var (source, font, _, texture, _, _) = ReadEditableFont();
        var atlas = new BitmapFontAtlas(source.ReadTexture(texture), texture.Width, texture.Height, font.Glyphs.Values);
        return atlas.Read(GlyphTemplate(font, codePoint));
    }

    /// <summary>Compile one standalone dependency revision from stock and a bounded glyph edit set.</summary>
    public byte[] CompileBitmapFontEdits(IReadOnlyList<BitmapGlyphEdit> edits)
    {
        var (source, font, description, texture, non, owner) = ReadEditableFont();
        Need(edits.Count <= BitmapGlyphEditLimit, "Bitmap glyph edit limit exceeded.");
        var requests = edits.Take(BitmapGlyphEditLimit + 1).OrderBy(edit => edit.CodePoint).ToArray();
        Need(requests.Length <= BitmapGlyphEditLimit && requests.Select(e => e.CodePoint).Distinct().Count() == requests.Length,
            "Duplicate glyph code point or bitmap glyph edit limit exceeded.");
        if (requests.Length == 0)
            return (byte[])data.Clone();

        var changes = new Dictionary<int, FontGlyph>();
        var dds = source.ReadTexture(texture);
        var atlas = new BitmapFontAtlas(dds, texture.Width, texture.Height, font.Glyphs.Values);
        var originalFont = data.AsSpan(description.Offset, description.Length);
        var stockRecords = new SortedDictionary<int, byte[]>();
        for (int i = 0; i < font.Glyphs.Count; i++)
        {
            var record = originalFont.Slice(GlyphStart + i * GlyphSize, GlyphSize);
            stockRecords.Add(BinaryPrimitives.ReadUInt16LittleEndian(record), record.ToArray());
        }

        var records = new SortedDictionary<int, byte[]>(stockRecords);
        foreach (var request in requests)
        {
            int code = request.CodePoint;
            Need(code is >= 33 and <= 0xFFFD && !char.IsControl((char)code) && !char.IsSurrogate((char)code) &&
                (font.Glyphs.ContainsKey(code) || BitmapTextLayout.InspectGlyphCoverage(font, ((char)code).ToString()).Missing.Contains(code)),
                "Choose a visible BMP code point supported by the bitmap layout.");
            var template = GlyphTemplate(font, request.TemplateCodePoint);
            var image = request.Image;
            Need(image.Width is > 0 and <= BitmapGlyphSizeLimit && image.Height is > 0 and <= BitmapGlyphSizeLimit &&
                Math.Abs(image.Width - template.Width) <= 16 && Math.Abs(image.Height - template.Height) <= 16 &&
                image.GrayAlpha.Length == image.Width * image.Height * 2,
                "Glyph bitmap dimensions must be within 16 pixels of the template and at most 128 × 128.");
            image = image with { GrayAlpha = (byte[])image.GrayAlpha.Clone() };
            Need(Enumerable.Range(0, image.Width * image.Height).Any(i => image.GrayAlpha[i * 2 + 1] >= 19),
                "Glyph requires visible alpha after DXT5 quantization.");
            var (x, y) = atlas.Insert(image);
            var glyph = new FontGlyph(x, y, image.Width, image.Height,
                template.BearingX + (template.Width - image.Width) / 2,
                template.BearingY + template.Height - image.Height, template.Advance);
            // Copy the opaque per-glyph field (+16) and texture index (+18) from the stock template.
            byte[] record = (byte[])stockRecords[request.TemplateCodePoint].Clone();
            int[] values = [code, glyph.X, glyph.Y, glyph.Width, glyph.Height, glyph.BearingX, glyph.BearingY, glyph.Advance];
            for (int i = 0; i < values.Length; i++)
                BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(i * 2), unchecked((ushort)values[i]));
            records[code] = record;
            changes.Add(code, glyph);
        }

        var rebuiltFont = new byte[description.Length + (records.Count - font.Glyphs.Count) * GlyphSize];
        originalFont[..GlyphStart].CopyTo(rebuiltFont);
        PutWord(rebuiltFont, 4, (uint)records.Count);
        int cursor = GlyphStart;
        foreach (var record in records.Values)
        {
            record.CopyTo(rebuiltFont, cursor);
            cursor += GlyphSize;
        }
        originalFont[(GlyphStart + font.Glyphs.Count * GlyphSize)..].CopyTo(rebuiltFont.AsSpan(cursor));

        var originalNon = data.AsSpan(non.Offset, non.Length);
        var (nonRows, nonTail) = ReadTextureChunk(originalNon.ToArray(), 16, ["FNTD"]);
        Need(nonRows.Count == 1 && nonRows[0].Offset == description.Offset - non.Offset &&
            PackTextureChunk(nonRows, nonTail, 16).AsSpan().SequenceEqual(originalNon), "FNTD container round-trip mismatch.");
        nonRows[0] = nonRows[0] with { Body = rebuiltFont };
        var packed = PackTextureChunk(nonRows, nonTail, 16);
        // The stock PCKG has an extra alignment block before NONR. Keep every PCKG child offset
        // and grow only its last child into the verified label and filler at the end.
        int ownerEnd = owner.Offset + owner.Length;
        int childRow = owner.Offset + 32;
        int tailStart = non.Offset + non.Length;
        int labelLength = (source.I(childRow + 8) >> 8) & 255;
        Need(source.I(owner.Offset + 8) == 2 && source.Tag(childRow) == "NONR" &&
            source.I(childRow + 4) == non.Offset - owner.Offset && source.I(childRow + 12) == non.Length &&
            labelLength == "Non-renderer data"u8.Length &&
            tailStart <= ownerEnd - labelLength &&
            data.AsSpan(tailStart, labelLength).SequenceEqual("Non-renderer data"u8) &&
            !data.AsSpan(tailStart + labelLength, ownerEnd - tailStart - labelLength).ContainsAnyExcept((byte)'>'),
            "The fixed font owner padding does not match the authenticated profile.");
        Need(packed.Length >= non.Length && packed.Length <= ownerEnd - non.Offset - labelLength,
            "Glyph records exceed the fixed font package allocation.");

        var output = (byte[])data.Clone();
        PutWord(output, childRow + 12, (uint)packed.Length);
        packed.CopyTo(output, non.Offset);
        data.AsSpan(tailStart, labelLength).CopyTo(output.AsSpan(non.Offset + packed.Length));
        dds.CopyTo(output, texture.Offset);
        var verified = ParseOwned(output, true);
        var result = verified.ReadDependencyCatalog().Fonts[font.Hash];
        var expectedDirectory = source.Directory.Select(e => e == non ? e with { Length = packed.Length } :
            e == description ? e with { Length = rebuiltFont.Length } : e);
        Need(verified.Directory.SequenceEqual(expectedDirectory) &&
            result.AtlasUid == font.AtlasUid && result.TextureCount == font.TextureCount &&
            result.Tracking == font.Tracking && result.LineGap == font.LineGap && result.Height == font.Height &&
            result.Space == font.Space && result.Tab == font.Tab && result.Glyphs.Count == records.Count &&
            result.Pairs.SequenceEqual(font.Pairs) && verified.Textures.SequenceEqual(source.Textures) &&
            changes.All(edit => result.Glyphs.GetValueOrDefault(edit.Key) == edit.Value) &&
            font.Glyphs.All(g => changes.ContainsKey(g.Key) || result.Glyphs.GetValueOrDefault(g.Key) == g.Value),
            "Rebuilt bitmap glyph metadata or atlas identity failed reparse.");
        return output;
    }
}
