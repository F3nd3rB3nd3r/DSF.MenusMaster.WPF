using System.Buffers.Binary;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DSF.MenusMaster.Core;
using Microsoft.Win32;

namespace DSF.MenusMaster.Editor;

internal sealed record BitmapFontExport(string Path, string Sha256);

internal static class WorkspaceBitmapFontWindow
{
    sealed record Revision(BitmapGlyphEdit[] Edits, string Sha256);
    sealed record Row(int Code, FontGlyph Glyph)
    {
        public string Display => $"U+{Code:X4}  {(char)Code}";
        public override string ToString() => Display;
    }

    public static BitmapFontExport? Show(Window owner, string sourcePath, Package source, string? gameRoot)
    {
        var fonts = source.ReadDependencyCatalog().Fonts;
        var window = new Window
        {
            Owner = owner, Title = "Bitmap font workspace", Width = 940, Height = 720,
            MinWidth = 720, MinHeight = 550, WindowStartupLocation = WindowStartupLocation.CenterOwner
        };
        var body = new DockPanel { Margin = new Thickness(12) };
        window.Content = body;
        var header = new StackPanel();
        DockPanel.SetDock(header, Dock.Top);
        body.Children.Add(header);
        header.Children.Add(new TextBlock { Text = sourcePath, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 7) });
        var fontPicker = new ComboBox { ItemsSource = fonts.Keys.ToArray(), SelectedItem = Package.EditableBitmapFontHash };
        header.Children.Add(fontPicker);
        var fontDetails = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 5, 0, 8) };
        header.Children.Add(fontDetails);

        var footer = new StackPanel();
        DockPanel.SetDock(footer, Dock.Bottom);
        body.Children.Add(footer);
        var commands = new WrapPanel();
        footer.Children.Add(commands);
        Button Command(string title)
        {
            var button = new Button { Content = title, Margin = new Thickness(0, 4, 8, 4), Padding = new Thickness(8, 3, 8, 3) };
            commands.Children.Add(button);
            return button;
        }
        var undo = Command("Undo");
        var redo = Command("Redo");
        var export = Command("Export font package…");
        var status = new TextBlock
        {
            Text = "Stage glyphs and export a copy for preview or deployment.",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0)
        };
        footer.Children.Add(status);

        var sidebar = new DockPanel { Width = 175, Margin = new Thickness(0, 0, 12, 0) };
        DockPanel.SetDock(sidebar, Dock.Left);
        body.Children.Add(sidebar);
        var filter = new TextBox { ToolTip = "Search glyphs by character or U+ code point", Margin = new Thickness(0, 0, 0, 5) };
        AutomationProperties.SetName(filter, "Search glyphs");
        DockPanel.SetDock(filter, Dock.Top);
        sidebar.Children.Add(filter);
        var glyphs = new ListBox();
        AutomationProperties.SetName(glyphs, "Stock glyphs");
        sidebar.Children.Add(glyphs);
        var panel = new DockPanel();
        body.Children.Add(panel);
        var editPanel = new StackPanel();
        DockPanel.SetDock(editPanel, Dock.Top);
        panel.Children.Add(editPanel);
        var metrics = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        editPanel.Children.Add(metrics);
        var edit = new WrapPanel();
        editPanel.Children.Add(edit);
        var target = new TextBox { Width = 95, Margin = new Thickness(0, 3, 8, 3) };
        edit.Children.Add(new Label { Content = "Target code point", Target = target });
        edit.Children.Add(target);
        var savePng = new Button { Content = "Save template PNG…", Padding = new Thickness(6, 3, 6, 3), Margin = new Thickness(0, 3, 8, 3) };
        var import = new Button { Content = "Stage glyph PNG…", Padding = new Thickness(6, 3, 6, 3), Margin = new Thickness(0, 3, 8, 3) };
        edit.Children.Add(savePng);
        edit.Children.Add(import);
        var shots = new Grid { Margin = new Thickness(0, 6, 0, 5) };
        shots.ColumnDefinitions.Add(new ColumnDefinition());
        shots.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(156) });
        DockPanel.SetDock(shots, Dock.Top);
        panel.Children.Add(shots);
        var editsLabel = new TextBlock { TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
        shots.Children.Add(editsLabel);
        var imagePanel = new Border { Background = Brushes.DimGray, Padding = new Thickness(4) };
        Grid.SetColumn(imagePanel, 1);
        shots.Children.Add(imagePanel);
        var glyphImage = new Image { Height = 65, Stretch = Stretch.Uniform };
        AutomationProperties.SetName(glyphImage, "Selected or staged glyph preview");
        RenderOptions.SetBitmapScalingMode(glyphImage, BitmapScalingMode.NearestNeighbor);
        imagePanel.Child = glyphImage;
        var atlasImage = new Image { Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly };
        AutomationProperties.SetName(atlasImage, "Original bitmap font atlas");
        panel.Children.Add(atlasImage);

        var history = new List<Revision> { new([], source.Sha256) };
        int index = 0;
        bool busy = false;
        BitmapFontExport? result = null;
        var thumbnails = new Dictionary<string, BitmapSource>();
        BitmapFont CurrentFont() => fonts[(string)fontPicker.SelectedItem];
        bool Editable() => source.IsAuthenticatedStockFonts && CurrentFont().Hash == Package.EditableBitmapFontHash;
        void Controls()
        {
            var current = history[index];
            bool editable = Editable();
            edit.Visibility = editable ? Visibility.Visible : Visibility.Collapsed;
            import.IsEnabled = savePng.IsEnabled = glyphs.SelectedItem is Row row &&
                row.Glyph is { Width: > 0 and <= Package.BitmapGlyphSizeLimit, Height: > 0 and <= Package.BitmapGlyphSizeLimit };
            undo.IsEnabled = index > 0;
            redo.IsEnabled = index + 1 < history.Count;
            export.IsEnabled = current.Edits.Length != 0;
            editsLabel.Text = current.Edits.Length == 0 ? "No glyphs staged." :
                "Staged glyphs\n" + string.Join("  ", current.Edits.Select(g => $"U+{g.CodePoint:X4} {(char)g.CodePoint}"));
        }
        void UpdateGlyph()
        {
            Controls();
            glyphImage.Source = null;
            if (glyphs.SelectedItem is not Row row)
            {
                metrics.Text = "Select a stock glyph to inspect its metrics.";
                return;
            }
            target.Text = $"U+{row.Code:X4}";
            var g = row.Glyph;
            metrics.Text = $"{row.Display} · {g.Width} × {g.Height} at ({g.X}, {g.Y}) · Bearing ({g.BearingX}, {g.BearingY}) · Advance {g.Advance}";
            if (Editable() && savePng.IsEnabled)
                glyphImage.Source = ToBitmap(source.ReadEditableBitmapGlyph(row.Code));
        }
        void Filter()
        {
            string query = filter.Text.Trim();
            int? selected = (glyphs.SelectedItem as Row)?.Code;
            var rows = CurrentFont().Glyphs.Select(g => new Row(g.Key, g.Value))
                .Where(r => r.Display.Contains(query, StringComparison.OrdinalIgnoreCase)).ToArray();
            glyphs.ItemsSource = rows;
            glyphs.SelectedItem = rows.FirstOrDefault(r => r.Code == selected) ??
                rows.FirstOrDefault(r => r.Code == 'A') ?? rows.FirstOrDefault();
        }
        void ShowFont()
        {
            var f = CurrentFont();
            var texture = source.Textures.Single(t => t.Uid == f.AtlasUid);
            string name = f.Hash switch
            {
                Package.EditableBitmapFontHash => "Agency FB 30pt",
                "0a406ed7" => "Digital numbers",
                "6ffb8415" => "Vehicles font",
                _ => f.Hash
            };
            fontDetails.Text = $"{name} · {f.Glyphs.Count} glyphs · {f.Pairs.Count} kerning pairs · Height {f.Height} · Tracking {f.Tracking} · Line gap {f.LineGap}\n" +
                $"Atlas {f.AtlasUid} · {texture.Width} × {texture.Height} {texture.FourCC}" + (Editable() ? "" : " · Inspection only");
            if (!thumbnails.TryGetValue(f.Hash, out var thumbnail))
                thumbnails[f.Hash] = thumbnail = WorkspaceDdsThumbnail.Decode(new TextureSource(source, texture));
            atlasImage.Source = thumbnail;
            Filter();
            Controls();
        }
        async Task Run(Func<Task> work)
        {
            if (busy) return;
            busy = true;
            body.IsEnabled = false;
            try { await work(); }
            catch (Exception ex) { status.Text = ex.Message; }
            finally { busy = false; body.IsEnabled = true; Controls(); }
        }
        async Task Stage(BitmapGlyphEdit addition)
        {
            var pending = history[index].Edits.ToDictionary(g => g.CodePoint);
            pending[addition.CodePoint] = addition;
            var proposed = pending.Values.OrderBy(g => g.CodePoint).ToArray();
            string hash = await Task.Run(() => Hash(source.CompileBitmapFontEdits(proposed)));
            if (hash == history[index].Sha256)
            {
                status.Text = "These glyphs already match the staged revision.";
                return;
            }
            history.RemoveRange(index + 1, history.Count - index - 1);
            history.Add(new(proposed, hash));
            if (history.Count > 32) history.RemoveAt(0);
            index = history.Count - 1;
            glyphImage.Source = ToBitmap(addition.Image);
            status.Text = $"Validated {proposed.Length} staged glyph edit(s). The preview shows the supplied bitmap before DXT5 encoding.";
        }
        void MoveHistory(int increment)
        {
            index += increment;
            UpdateGlyph();
            status.Text = increment < 0 ? "Undid the last staging action." : "Redid the staging action.";
        }

        fontPicker.SelectionChanged += (_, _) => ShowFont();
        glyphs.SelectionChanged += (_, _) => UpdateGlyph();
        filter.TextChanged += (_, _) => Filter();
        undo.Click += (_, _) => MoveHistory(-1);
        redo.Click += (_, _) => MoveHistory(1);
        import.Click += async (_, _) => await Run(async () =>
        {
            if (glyphs.SelectedItem is not Row template) return;
            int code = ParseCodePoint(target.Text);
            var picker = new OpenFileDialog { Title = "Choose a grayscale PNG glyph with opacity", Filter = "PNG image|*.png" };
            if (picker.ShowDialog(window) != true) return;
            var bitmap = await Task.Run(() => ReadPng(picker.FileName));
            await Stage(new(code, template.Code, bitmap));
        });
        savePng.Click += async (_, _) => await Run(async () =>
        {
            if (glyphs.SelectedItem is not Row row) return;
            var save = new SaveFileDialog { Filter = "PNG image|*.png", FileName = $"Glyph-{row.Code:X4}.png", OverwritePrompt = false };
            if (save.ShowDialog(window) != true) return;
            string path = OutsideInstallation(save.FileName, gameRoot);
            var glyph = await Task.Run(() => source.ReadEditableBitmapGlyph(row.Code));
            WriteNewFile(path, stream =>
            {
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(ToBitmap(glyph)));
                encoder.Save(stream);
            });
            status.Text = "Saved template PNG.";
        });
        export.Click += async (_, _) => await Run(async () =>
        {
            var save = new SaveFileDialog
            {
                Filter = "Bitmap font package|*.fchunk", FileName = "Fonts (1).fchunk",
                OverwritePrompt = false, InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
            };
            if (save.ShowDialog(window) != true) return;
            string output = OutsideInstallation(save.FileName, gameRoot);
            if (DependencyDiscovery.Canonical(output) != "fonts.fchunk")
                throw new InvalidDataException("Use Fonts.fchunk or a numbered filename such as Fonts (1).fchunk.");
            var revision = history[index];
            await Task.Run(() =>
            {
                var replay = Package.Open(sourcePath, true).CompileBitmapFontEdits(revision.Edits);
                if (Hash(replay) != revision.Sha256)
                    throw new InvalidDataException("Font package differs from the validated staging revision.");
                WriteNewFile(output, stream => stream.Write(replay));
            });
            result = new(output, revision.Sha256);
            status.Text = "Verified font copy exported. Close this window to return to the menu editor.";
        });
        window.Closing += (_, e) =>
        {
            if (busy)
            {
                e.Cancel = true;
                return;
            }
            var current = history[index];
            if (current.Edits.Length > 0 && current.Sha256 != result?.Sha256)
                e.Cancel = MessageBox.Show(window, "Discard staged glyph edits that haven't been exported?",
                    "Close bitmap font workspace", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes;
        };
        ShowFont();
        window.ShowDialog();
        return result;
    }

    static int ParseCodePoint(string text)
    {
        string value = text.Trim();
        if (value.Length == 1) return value[0];
        if (value.Length is >= 3 and <= 6 && value.StartsWith("U+", StringComparison.OrdinalIgnoreCase) &&
            int.TryParse(value.AsSpan(2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out int code))
            return code;
        throw new InvalidDataException("Enter a character or a BMP code such as U+0150.");
    }

    static BitmapGlyphImage ReadPng(string path)
    {
        using var stream = File.OpenRead(path);
        if (stream.Length is < 33 or > 512 * 1024)
            throw new InvalidDataException("Glyph PNG must be at most 512 KiB.");
        Span<byte> header = stackalloc byte[24];
        stream.ReadExactly(header);
        uint width = BinaryPrimitives.ReadUInt32BigEndian(header[16..]);
        uint height = BinaryPrimitives.ReadUInt32BigEndian(header[20..]);
        ReadOnlySpan<byte> signature = [137, 80, 78, 71, 13, 10, 26, 10, 0, 0, 0, 13, 73, 72, 68, 82];
        if (!header[..16].SequenceEqual(signature) || width is 0 or > Package.BitmapGlyphSizeLimit || height is 0 or > Package.BitmapGlyphSizeLimit)
            throw new InvalidDataException("Choose a PNG with dimensions of 1–128 pixels per side.");
        stream.Position = 0;
        var decoder = new PngBitmapDecoder(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        var frame = decoder.Frames.Single();
        if (frame.PixelWidth != width || frame.PixelHeight != height)
            throw new InvalidDataException("PNG dimensions differ from its header.");
        var bitmap = new FormatConvertedBitmap(frame, PixelFormats.Bgra32, null, 0);
        int w = bitmap.PixelWidth, h = bitmap.PixelHeight;
        var pixels = new byte[w * h * 4];
        bitmap.CopyPixels(pixels, w * 4, 0);
        var grayAlpha = new byte[w * h * 2];
        for (int i = 0; i < w * h; i++)
        {
            int p = 4 * i;
            if (pixels[p + 3] != 0 && (pixels[p] != pixels[p + 1] || pixels[p] != pixels[p + 2]))
                throw new InvalidDataException("Visible pixels must be grayscale. Use PNG opacity for transparent areas.");
            grayAlpha[2 * i] = pixels[p];
            grayAlpha[2 * i + 1] = pixels[p + 3];
        }
        return new(w, h, grayAlpha);
    }

    static BitmapSource ToBitmap(BitmapGlyphImage image)
    {
        var pixels = new byte[image.Width * image.Height * 4];
        for (int i = 0; i < image.Width * image.Height; i++)
        {
            pixels[i * 4] = pixels[i * 4 + 1] = pixels[i * 4 + 2] = image.GrayAlpha[i * 2];
            pixels[i * 4 + 3] = image.GrayAlpha[i * 2 + 1];
        }
        return BitmapSource.Create(image.Width, image.Height, 96, 96, PixelFormats.Bgra32, null, pixels, image.Width * 4);
    }

    static string Hash(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));

    static string OutsideInstallation(string path, string? gameRoot)
    {
        string full = Path.GetFullPath(path);
        if (gameRoot != null)
        {
            string relative = Path.GetRelativePath(gameRoot, full);
            if (!Path.IsPathRooted(relative) && !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal))
                throw new InvalidDataException("Choose a new file outside the game installation.");
        }
        for (var dir = new FileInfo(full).Directory; dir != null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "Driver.exe")) || (dir.Attributes & FileAttributes.ReparsePoint) != 0)
                throw new InvalidDataException("Choose a regular output folder outside the game installation.");
        return full;
    }

    static void WriteNewFile(string path, Action<FileStream> write)
    {
        if (File.Exists(path)) throw new IOException("Choose a new output filename.");
        string temporary = Path.Combine(Path.GetDirectoryName(path)!, ".bitmap-font-" + Guid.NewGuid().ToString("N") + ".tmp");
        bool created = false;
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                created = true;
                write(stream);
                stream.Flush(true);
            }
            File.Move(temporary, path, false);
            created = false;
        }
        finally { if (created) File.Delete(temporary); }
    }
}
