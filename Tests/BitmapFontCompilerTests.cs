using DSF.MenusMaster.Core;

internal static class BitmapFontCompilerTests
{
    const string Agency = Package.EditableBitmapFontHash;

    static void Check(bool success, string message)
    {
        if (!success)
            throw new InvalidDataException(message);
    }

    static void Refuses(Action action, string reason)
    {
        try { action(); }
        catch (InvalidDataException ex) when (ex.Message.Contains(reason, StringComparison.Ordinal)) { return; }
        throw new InvalidDataException("Expected bitmap font rejection: " + reason);
    }

    public static void Run(Func<string, string> locate)
    {
        var input = File.ReadAllBytes(locate("Fonts.fchunk"));
        var source = Package.Parse(input, true);
        var stock = source.ReadDependencyCatalog().Fonts;
        Check(source.IsAuthenticatedStockFonts && stock.Count == 3 && stock[Agency].Glyphs.Count == 819 &&
            stock["0a406ed7"].Glyphs.Count == 10 && stock["6ffb8415"].Glyphs.Count == 186, "Stock font fixture");
        Check(input.SequenceEqual(source.CompileBitmapFontEdits([])), "Stock font no-op");

        var template = source.ReadEditableBitmapGlyph('A');
        int[] requested = [0x2190, 0x2192, 0x2605, 0x2606];
        Check(requested.All(code => !stock[Agency].Glyphs.ContainsKey(code)), "Insertion fixture requires unused code points");
        var insertions = requested.Select((code, index) => new BitmapGlyphEdit(code, 'A', SyntheticGlyph(template, index))).ToArray();
        var output = source.CompileBitmapFontEdits(insertions);
        Check(output.SequenceEqual(source.CompileBitmapFontEdits(insertions.Reverse().ToArray())), "Order-independent replay");
        var patched = Package.Parse(output, true);
        VerifyDifference(input, output, source, patched, requested, 4);
        foreach (var addition in insertions)
            VerifyGlyphImage(input, output, stock[Agency].Glyphs[addition.TemplateCodePoint],
                patched.ReadDependencyCatalog().Fonts[Agency].Glyphs[addition.CodePoint], addition.Image);

        var gui = Package.Open(locate("GUI_FrontEnd(10).fchunk"));
        var active = new RenderDependencySet(gui, [patched]);
        var font = active.Fonts[Agency].Font;
        const string sample = "EXIT \u2190\u2192\u2605\u2606";
        Check(LocalizationFontCoverage.Inspect(font, sample).Missing.Length == 0, "Patched font coverage");
        var layout = BitmapTextLayout.Layout(sample, font, [1, 1]);
        Check(layout != null && layout.Runs.Single().Glyphs.All(g => !g.Fallback), "Patched dependency glyph placement");
        Check(!new RenderDependencySet(gui, [source, patched]).Fonts.ContainsKey(Agency), "Stock and patched font conflict");

        var loc = Package.Open(locate("loc(2).sp"), true);
        var global = Package.Open(locate("global(2).fchunk"), true);
        var retailCharacters = loc.ReadDependencyCatalog().Strings.Values.Concat(global.ReadDependencyCatalog().Strings.Values)
            .SelectMany(text => text).Distinct().ToArray();
        foreach (var code in retailCharacters)
            Check(stock[Agency].Glyphs.GetValueOrDefault(code) == font.Glyphs.GetValueOrDefault(code),
                "English localization glyph placement changed");
        var replacementPixels = new byte[template.GrayAlpha.Length];
        for (int i = 0; i < replacementPixels.Length; i += 2)
        {
            replacementPixels[i] = 255;
            replacementPixels[i + 1] = 255;
        }
        var replace = new BitmapGlyphEdit('A', 'A', template with { GrayAlpha = replacementPixels });
        var replaced = source.CompileBitmapFontEdits([replace]);
        VerifyDifference(input, replaced, source, Package.Parse(replaced, true), ['A'], 0);
        VerifyGlyphImage(input, replaced, stock[Agency].Glyphs['A'], Package.Parse(replaced, true).ReadDependencyCatalog().Fonts[Agency].Glyphs['A'], replace.Image);

        Refuses(() => source.CompileBitmapFontEdits([replace, replace]), "Duplicate glyph");
        Refuses(() => source.CompileBitmapFontEdits([replace with { TemplateCodePoint = 0 }]), "stock template");
        Refuses(() => source.CompileBitmapFontEdits([replace with { CodePoint = 0x200B }]), "visible BMP");
        Refuses(() => source.CompileBitmapFontEdits([replace with { CodePoint = 0xD800 }]), "visible BMP");
        Refuses(() => source.CompileBitmapFontEdits([replace with { CodePoint = 0x1F600 }]), "visible BMP");
        Refuses(() => source.CompileBitmapFontEdits([replace with { Image = new(0, 0, []) }]), "dimensions");
        Refuses(() => source.CompileBitmapFontEdits([replace with { Image = template with { GrayAlpha = [] } }]), "dimensions");
        Refuses(() => source.CompileBitmapFontEdits([replace with { Image = template with { GrayAlpha = new byte[replacementPixels.Length] } }]), "visible alpha");
        Refuses(() => source.CompileBitmapFontEdits(Enumerable.Repeat(replace, Package.BitmapGlyphEditLimit + 1).ToArray()), "edit limit");
        Refuses(() => patched.CompileBitmapFontEdits([replace]), "authenticated retail");
        var altered = (byte[])input.Clone();
        altered[^1] ^= 1;
        Refuses(() => Package.Parse(altered, true).CompileBitmapFontEdits([replace]), "authenticated retail");
        source.Directory.Clear();
        source.Textures.Clear();
        Check(output.SequenceEqual(source.CompileBitmapFontEdits(insertions)), "Caller inventory cannot affect ownership checks");
        Console.WriteLine($"PASS bounded glyph additions and replacement, unchanged unowned bytes, layout coverage and rejection cases ({patched.Sha256})");
    }

    static BitmapGlyphImage SyntheticGlyph(BitmapGlyphImage size, int variant)
    {
        var image = new byte[size.GrayAlpha.Length];
        for (int y = 0; y < size.Height; y++)
        {
            int x = 1 + (y + variant) % (size.Width - 2);
            int offset = 2 * (y * size.Width + x);
            image[offset] = 224;
            image[offset + 1] = 255;
            image[offset + 2] = 192;
            image[offset + 3] = 114;
        }
        return size with { GrayAlpha = image };
    }

    static void VerifyDifference(byte[] input, byte[] output, Package original, Package patched, int[] edited, int added)
    {
        const int atlas = 0x2870, non = 0x104000, fontAt = 0x104020, nonLengthField = 0x102C;
        const int fontEnd = 0x10804C, ownerNonEnd = 0x108060, atlasData = atlas + 128;
        var before = original.ReadDependencyCatalog().Fonts[Agency];
        var after = patched.ReadDependencyCatalog().Fonts[Agency];
        var texture = original.Textures.Single(t => t.Uid == before.AtlasUid);
        var all = patched.ReadDependencyCatalog().Fonts;
        Check(after.AtlasUid == before.AtlasUid && patched.Textures.SequenceEqual(original.Textures) &&
            all["0a406ed7"].Glyphs.Count == 10 && all["6ffb8415"].Glyphs.Count == 186, "Texture or unrelated font identities changed");
        Check(after.Glyphs.Count == before.Glyphs.Count + added && after.Glyphs.Keys.Order().SequenceEqual(after.Glyphs.Keys), "Sorted glyph table");
        Check(before.Glyphs.All(g => edited.Contains(g.Key) || after.Glyphs.GetValueOrDefault(g.Key) == g.Value), "Existing glyph records changed");
        var oldCodes = before.Glyphs.Keys.ToArray();
        var newCodes = after.Glyphs.Keys.ToArray();
        for (int i = 0; i < oldCodes.Length; i++)
        {
            if (edited.Contains(oldCodes[i]))
                continue;
            int j = Array.BinarySearch(newCodes, oldCodes[i]);
            Check(input.AsSpan(fontAt + 48 + i * 20, 20).SequenceEqual(output.AsSpan(fontAt + 48 + j * 20, 20)),
                "Unedited serialized glyph record changed");
        }

        int extended = BitConverter.ToInt32(output, nonLengthField) - BitConverter.ToInt32(input, nonLengthField);
        Check(output.Length == input.Length && extended == added * 20 &&
            output.AsSpan(fontEnd + added * 20, 14).SequenceEqual(input.AsSpan(fontEnd, 14)) &&
            output.AsSpan(ownerNonEnd + extended, 17).SequenceEqual(input.AsSpan(ownerNonEnd, 17)), "Container bounds or description labels");
        var allowed = new HashSet<int>();
        foreach (int code in edited)
        {
            var g = after.Glyphs[code];
            Check(g.X % 4 == 1 && g.Y % 4 == 1, "The new glyph must leave a sampling border");
            bool visible = false;
            for (int y = (g.Y - 1) / 4; y <= (g.Y + g.Height) / 4; y++)
                for (int x = (g.X - 1) / 4; x <= (g.X + g.Width) / 4; x++)
                {
                    Check(allowed.Add(y * (texture.Width / 4) + x), "Overlapping new glyph blocks");
                    Check(!before.Glyphs.Values.Any(old => old.Width > 0 && old.Height > 0 &&
                        x * 4 <= old.X + old.Width && x * 4 + 3 >= old.X - 1 &&
                        y * 4 <= old.Y + old.Height && y * 4 + 3 >= old.Y - 1), "Modified stock glyph sampling blocks");
                    int at = atlasData + (y * (texture.Width / 4) + x) * 16;
                    for (int i = 0; i < 16; i++)
                    {
                        Check(Alpha(input, at, i) == 0, "Modified nontransparent stock block");
                        int px = x * 4 + i % 4, py = y * 4 + i / 4;
                        if (px < g.X || px >= g.X + g.Width || py < g.Y || py >= g.Y + g.Height)
                            Check(Alpha(output, at, i) == 0, "Nontransparent glyph sampling border");
                        else
                            visible |= Alpha(output, at, i) > 0;
                    }
                }
            Check(visible, "New glyph has no ink");
        }
        for (int i = 0; i < input.Length; i++)
        {
            if (i >= nonLengthField && i < nonLengthField + 4 || i >= non && i < ownerNonEnd + 17 + extended ||
                i >= atlasData && i < atlas + texture.Length && allowed.Contains((i - atlasData) / 16))
                continue;
            if (input[i] != output[i])
                throw new InvalidDataException($"Changed unowned byte 0x{i:X}");
        }
    }

    static void VerifyGlyphImage(byte[] input, byte[] output, FontGlyph template, FontGlyph glyph, BitmapGlyphImage image)
    {
        const int atlas = 0x28F0, columns = 256;
        int Block(int x, int y) => atlas + (y / 4 * columns + x / 4) * 16;
        Check(glyph.Advance == template.Advance && glyph.BearingX + (glyph.Width - template.Width) / 2 == template.BearingX &&
            glyph.BearingY + glyph.Height == template.BearingY + template.Height, "Template advance or baseline changed");
        for (int y = 0; y < image.Height; y++)
            for (int x = 0; x < image.Width; x++)
            {
                int px = glyph.X + x, py = glyph.Y + y;
                int visible = Alpha(output, Block(px, py), py % 4 * 4 + px % 4);
                Check(Math.Abs(visible - image.GrayAlpha[(y * image.Width + x) * 2 + 1]) <= 18,
                    "DXT5 glyph differs from its submitted opacity");
            }
        Check(input.AsSpan(Block(template.X, template.Y), 16).SequenceEqual(output.AsSpan(Block(template.X, template.Y), 16)),
            "The original template atlas block changed");
    }

    static int Alpha(byte[] bytes, int at, int cell)
    {
        int lo = bytes[at], hi = bytes[at + 1];
        int index = (int)(BitConverter.ToUInt64(bytes, at) >> (16 + 3 * cell)) & 7;
        if (index == 0) return lo;
        if (index == 1) return hi;
        if (lo > hi) return ((8 - index) * lo + (index - 1) * hi) / 7;
        if (index < 6) return ((6 - index) * lo + (index - 1) * hi) / 5;
        return index == 6 ? 0 : 255;
    }
}
