using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using DSF.MenusMaster.Core;

namespace DSF.MenusMaster.Editor;

internal sealed record ButtonHighlightChoice(int Button, int Sprite, int Frames, float Opacity, bool Pulse);

internal static class WorkspaceButtonHighlightDialog
{
    public static ButtonHighlightChoice? Show(Window owner, WorkspaceButton[] controls, MenuObject[] sprites, int? selected, bool canPulse)
    {
        var window = new Window
        {
            Owner = owner, Title = "Add button highlight", Width = 480, SizeToContent = SizeToContent.Height,
            ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.CenterOwner
        };
        var panel = new StackPanel { Margin = new Thickness(14) };
        window.Content = panel;
        var button = new ComboBox { ItemsSource = controls, DisplayMemberPath = nameof(WorkspaceButton.Name), MaxDropDownHeight = 250 };
        var sprite = new ComboBox { ItemsSource = sprites, DisplayMemberPath = nameof(MenuObject.Name), MaxDropDownHeight = 250 };
        var frames = new TextBox { Text = "8" };
        var opacity = new TextBox { Text = "1" };
        Label Field(string text, Control control)
        {
            var label = new Label { Content = text, Target = control, Padding = new Thickness(0, 3, 0, 2) };
            panel.Children.Add(label);
            control.Margin = new Thickness(0, 0, 0, 7);
            panel.Children.Add(control);
            return label;
        }
        Field("Registered button", button);
        Field("Highlight sprite", sprite);
        var pulse = new CheckBox { Content = "Pulse while focused", Margin = new Thickness(0, 2, 0, 4) };
        if (canPulse) panel.Children.Add(pulse);
        var durationLabel = Field("Frames per fade (1–120)", frames);
        Field("Peak opacity (0.01–1)", opacity);
        var description = new TextBlock
        {
            Text = "The sprite starts transparent, fades in on Select, and fades out on Deselect.",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 6)
        };
        panel.Children.Add(description);
        pulse.Checked += (_, _) =>
        {
            if (frames.Text == "8") frames.Text = "50";
            durationLabel.Content = "Frames per pulse (1–120)";
            description.Text = "The sprite repeats the pulse on Select. Deselect stops it and fades out over up to 30 frames.";
        };
        pulse.Unchecked += (_, _) =>
        {
            if (frames.Text == "50") frames.Text = "8";
            durationLabel.Content = "Frames per fade (1–120)";
            description.Text = "The sprite starts transparent, fades in on Select, and fades out on Deselect.";
        };
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) };
        panel.Children.Add(status);
        var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var apply = new Button { Content = "Add highlight", IsDefault = true, Padding = new Thickness(8, 3, 8, 3) };
        actions.Children.Add(apply);
        actions.Children.Add(new Button { Content = "Cancel", IsCancel = true, Margin = new Thickness(8, 0, 0, 0) });
        panel.Children.Add(actions);
        ButtonHighlightChoice? result = null;
        void Sync() => apply.IsEnabled = button.SelectedItem != null && sprite.SelectedItem != null;
        button.SelectionChanged += (_, _) => Sync();
        sprite.SelectionChanged += (_, _) => Sync();
        button.SelectedItem = controls.FirstOrDefault(b => selected.HasValue && b.Visual == selected);
        if (button.SelectedItem == null && controls.Length == 1) button.SelectedIndex = 0;
        sprite.SelectedItem = sprites.FirstOrDefault(s => s.Offset == selected);
        if (sprite.SelectedItem == null && sprites.Length == 1) sprite.SelectedIndex = 0;
        Sync();

        apply.Click += (_, _) =>
        {
            if (button.SelectedItem is not WorkspaceButton control || sprite.SelectedItem is not MenuObject visual)
                return;
            if (!int.TryParse(frames.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int duration) ||
                duration is < 1 or > 120 || !float.TryParse(opacity.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out float peak) ||
                !float.IsFinite(peak) || peak is < 0.01f or > 1)
            {
                status.Text = "Enter 1–120 frames and a peak opacity from 0.01 to 1.";
                return;
            }
            result = new(control.Offset, visual.Offset, duration, peak, pulse.IsChecked == true);
            window.DialogResult = true;
        };
        window.ShowDialog();
        return result;
    }
}
