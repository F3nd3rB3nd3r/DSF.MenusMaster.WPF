using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using DSF.MenusMaster.Core;
using MenuPage = DSF.MenusMaster.Core.Page;

namespace DSF.MenusMaster.Editor;

internal sealed record ReviewedCrossPackageImport(string Step, ManagedJournalBuildResult Result, CrossPackageDependencyReview Dependencies);

internal static class WorkspaceCrossPackageImportDialog
{
    private sealed record RootRow(CrossPackageRootChoice Choice, string Label);

    public static ReviewedCrossPackageImport? Show(Window owner, MenuPage target, Package donor, string path, bool queue,
        Func<CrossPackageRootChoice[], bool, Task<ReviewedCrossPackageImport>> review)
    {
        var donorPages = donor.Pages.Where(p => p.Version == 173 && p.Objects.Any(IsVisualRoot))
            .OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase).ToArray();
        if (donorPages.Length == 0) throw new InvalidDataException("The donor has no static AD sprite or container roots.");
        var window = new Window
        {
            Owner = owner, Title = "Import visual roots from another package", Width = 650,
            SizeToContent = SizeToContent.Height, ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.CenterOwner
        };
        var panel = new StackPanel { Margin = new Thickness(14) };
        window.Content = panel;
        panel.Children.Add(new TextBlock
        {
            Text = $"{Path.GetFileName(path)} → {target.Name}\nKeep the authenticated donor at this path for journal replay.",
            TextWrapping = TextWrapping.Wrap, ToolTip = path
        });
        void Field(string text, Control control)
        {
            panel.Children.Add(new Label { Content = text, Target = control, Padding = new Thickness(0, 5, 0, 2) });
            panel.Children.Add(control);
        }

        var page = new ComboBox { ItemsSource = donorPages, MaxDropDownHeight = 250 };
        var root = new ComboBox { DisplayMemberPath = nameof(MenuObject.Name), MaxDropDownHeight = 250 };
        var name = new TextBox { MaxLength = 112 };
        Field("Donor page", page);
        Field("Static sprite or container root", root);
        Field("New root name", name);
        var add = new Button { Content = "Add to import", HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 5, 0, 4) };
        panel.Children.Add(add);
        var rows = new ObservableCollection<RootRow>();
        var list = new ListBox { ItemsSource = rows, DisplayMemberPath = nameof(RootRow.Label), Height = 110 };
        Field("Roots to import", list);
        var remove = new Button { Content = "Remove selected", HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 5, 0, 4) };
        panel.Children.Add(remove);
        var merge = new CheckBox { Content = "Import missing sprite, image, and texture dependencies", Margin = new Thickness(0, 5, 0, 4) };
        panel.Children.Add(merge);
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 5, 0, 8) };
        panel.Children.Add(new ScrollViewer { Content = feedback, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, MaxHeight = 146 });

        var commands = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
        var check = new Button { Content = "Review import…", Margin = new Thickness(0, 0, 6, 0) };
        var apply = new Button { Content = queue ? "Stage import" : "Import roots", IsDefault = true, Margin = new Thickness(0, 0, 6, 0) };
        commands.Children.Add(check);
        commands.Children.Add(apply);
        commands.Children.Add(new Button { Content = "Cancel", IsCancel = true });
        panel.Children.Add(commands);
        ReviewedCrossPackageImport? candidate = null;
        bool busy = false;

        bool Taken(string value) => target.Objects.Any(o => o.Name.Equals(value, StringComparison.OrdinalIgnoreCase)) ||
            rows.Any(r => r.Choice.NewName.Equals(value, StringComparison.OrdinalIgnoreCase));
        void SetSuggestion()
        {
            if (root.SelectedItem is not MenuObject selected) { name.Text = ""; return; }
            string stem = selected.Name.Length <= 98 && selected.Name.All(c => c >= 33 && c <= 126)
                ? selected.Name + "_copy" : "Imported_Root";
            string suggestion = stem;
            for (int i = 2; Taken(suggestion); i++) suggestion = $"{stem}{i}";
            name.Text = suggestion;
        }
        void Update()
        {
            add.IsEnabled = root.SelectedItem != null && rows.Count < Package.AtomicSequenceLimit;
            remove.IsEnabled = list.SelectedItem != null;
            check.IsEnabled = rows.Count != 0;
            apply.IsEnabled = candidate != null;
        }
        void InvalidateReview()
        {
            candidate = null;
            feedback.Text = "";
            Update();
        }

        page.SelectionChanged += (_, _) =>
        {
            root.ItemsSource = (page.SelectedItem as MenuPage)?.Objects.Where(IsVisualRoot).OrderBy(o => o.Name, StringComparer.OrdinalIgnoreCase).ToArray();
            root.SelectedIndex = root.Items.Count > 0 ? 0 : -1;
            Update();
        };
        root.SelectionChanged += (_, _) => { SetSuggestion(); Update(); };
        list.SelectionChanged += (_, _) => Update();
        add.Click += (_, _) =>
        {
            if (page.SelectedItem is not MenuPage source || root.SelectedItem is not MenuObject visual) return;
            if (name.Text.Length == 0 || !name.Text.All(c => c >= 33 && c <= 126) || Taken(name.Text))
            {
                feedback.Text = "Enter a unique printable ASCII root name without spaces.";
                return;
            }
            rows.Add(new(new(source.Sdf, source.Offset, visual.Offset, visual.Name, name.Text),
                $"{source.Name} / {visual.Name} → {name.Text}"));
            list.SelectedIndex = rows.Count - 1;
            SetSuggestion();
            InvalidateReview();
        };
        remove.Click += (_, _) =>
        {
            if (list.SelectedItem is RootRow selected) rows.Remove(selected);
            InvalidateReview();
        };
        merge.Checked += (_, _) => InvalidateReview();
        merge.Unchecked += (_, _) => InvalidateReview();
        check.Click += async (_, _) =>
        {
            if (busy) return;
            candidate = null;
            busy = true;
            panel.IsEnabled = false;
            feedback.Text = "Checking the complete import against the verified project…";
            try
            {
                candidate = await review(rows.Select(r => r.Choice).ToArray(), merge.IsChecked == true);
                var result = candidate.Dependencies;
                feedback.Text = $"{result.ImportedObjects} objects ready. Sprites: {result.ReusedSprites} reused, {result.AddedSprites} added.\n" +
                    $"Images: {result.ReusedImages} reused, {result.AddedImages} added. Textures: {result.ReusedTextures} reused, {result.AddedTextures.Count} added.";
                if (result.AddedTextures.Count != 0) feedback.Text += "\nAdded texture UIDs: " + string.Join(", ", result.AddedTextures);
            }
            catch (Exception ex) when (ex is InvalidDataException or InvalidOperationException or ArgumentException or IOException or UnauthorizedAccessException or OverflowException)
            {
                feedback.Text = ex.Message;
            }
            finally
            {
                busy = false;
                panel.IsEnabled = true;
                Update();
            }
        };
        apply.Click += (_, _) => { if (!busy && candidate != null) window.DialogResult = true; };
        window.Closing += (_, e) => { if (busy) e.Cancel = true; };
        page.SelectedIndex = 0;
        Update();
        return window.ShowDialog() == true ? candidate : null;
    }

    private static bool IsVisualRoot(MenuObject o) => o.Parent == null && o.Class is "CObjectSprite" or "CObjectEmpty2D";
}
