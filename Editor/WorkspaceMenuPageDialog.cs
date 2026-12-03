using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using DSF.MenusMaster.Core;
using MenuPage = DSF.MenusMaster.Core.Page;

namespace DSF.MenusMaster.Editor;

internal static class WorkspaceMenuPageDialog
{
    sealed record ShellChoice(BlankPagePlan Plan, string Label);
    sealed record ButtonChoice(VisualToolboxPlacement Placement, string Label);

    public static (int Sdf, string Name)? Show(Window owner, Package package, MenuPage? context, BlankPagePlan[] shells,
        string[] dependencies, Func<string, Task> submit, bool queue)
    {
        var window = new Window
        {
            Owner = owner, Title = "Create menu page", Width = 660, SizeToContent = SizeToContent.Height,
            ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.CenterOwner
        };
        var panel = new StackPanel { Margin = new Thickness(14) };
        window.Content = panel;
        var name = new TextBox { Text = "New_Menu", MaxLength = 80 };
        bool multipleBlocks = shells.Select(p => p.Sdf).Distinct().Skip(1).Any();
        var choices = shells.Select(p => new ShellChoice(p, multipleBlocks ? $"{p.Name} · SDF 0x{p.Sdf:X}" : p.Name)).ToArray();
        var shell = new ComboBox { ItemsSource = choices, DisplayMemberPath = nameof(ShellChoice.Label), MaxDropDownHeight = 240 };
        void Field(string label, Control control)
        {
            panel.Children.Add(new Label { Content = label, Target = control, Padding = new Thickness(0, 3, 0, 2) });
            control.Margin = new Thickness(0, 0, 0, 8);
            panel.Children.Add(control);
        }
        Field("Page name", name);
        Field("Template for background, foreground, and cursor", shell);
        var message = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 8) };
        var create = new Button
        {
            Content = queue ? "Stage page" : "Create page", IsDefault = true, Padding = new Thickness(10, 4, 10, 4)
        };
        var cancel = new Button { Content = "Cancel", IsCancel = true, Margin = new Thickness(8, 0, 0, 0) };
        (string Name, string Kind, CanvasPlacementPoint Position)[] fields =
            [("Title", "text", new(.18f, .20f)), ("Sprite", "sprite", new(.60f, .40f))];
        var selections = new VisualToolboxPlacement?[fields.Length];
        var summaries = new TextBlock[fields.Length];
        var clearButtons = new Button[fields.Length];
        (int Sdf, string Name)? createdPage = null;
        bool busy = false;
        var buttons = new ObservableCollection<ButtonChoice>();
        var buttonList = new ListBox { ItemsSource = buttons, DisplayMemberPath = nameof(ButtonChoice.Label), Height = 108 };
        var addLink = new Button { Content = "Add page link…", Margin = new Thickness(0, 0, 6, 0) };
        var addBack = new Button { Content = "Add Back button…", Margin = new Thickness(0, 0, 6, 0) };
        var editButton = new Button { Content = "Edit…", Margin = new Thickness(0, 0, 6, 0) };
        var removeButton = new Button { Content = "Remove" };
        var entryOrigin = new ComboBox { DisplayMemberPath = nameof(MenuPage.Name), MaxDropDownHeight = 240 };
        var chooseEntry = new Button { Content = "Choose entry button…", Margin = new Thickness(0, 0, 6, 0) };
        var clearEntry = new Button { Content = "Clear entry button" };
        var entrySummary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 3, 0, 0) };
        MenuPageEntryPlacement? entry = null;

        string[] ReservedNames() => selections.OfType<VisualToolboxPlacement>().Select(p => p.Name)
            .Concat(buttons.Select(b => b.Placement.Name)).ToArray();

        void Update()
        {
            bool hasShell = shell.SelectedItem is ShellChoice;
            for (int i = 0; i < fields.Length; i++)
            {
                var choice = selections[i];
                summaries[i].Text = choice?.Text ?? choice?.SourceName ?? "None";
                clearButtons[i].IsEnabled = choice != null;
            }
            addLink.IsEnabled = hasShell && buttons.Count(b => b.Placement.Kind == "page") < Package.MenuPageChoiceLimit;
            addBack.IsEnabled = hasShell && buttons.All(b => b.Placement.Kind != "back");
            editButton.IsEnabled = removeButton.IsEnabled = buttonList.SelectedItem is ButtonChoice;
            chooseEntry.IsEnabled = hasShell && entryOrigin.SelectedItem is MenuPage && !string.IsNullOrWhiteSpace(name.Text);
            clearEntry.IsEnabled = entry != null;
            entrySummary.Text = entry == null ? "No entry button will be added." : $"{entry.Button.Text} opens {name.Text}";
            create.IsEnabled = hasShell && !string.IsNullOrWhiteSpace(name.Text);
        }

        for (int i = 0; i < fields.Length; i++)
        {
            int index = i;
            var field = fields[index];
            var row = new DockPanel { Margin = new Thickness(0, 4, 0, 4) };
            var select = new Button { Content = $"Choose {field.Name.ToLowerInvariant()}…", MinWidth = 136, Margin = new Thickness(0, 0, 9, 0) };
            var clear = new Button { Content = $"Clear {field.Name.ToLowerInvariant()}", Margin = new Thickness(8, 0, 0, 0) };
            clearButtons[index] = clear;
            row.Children.Add(select);
            DockPanel.SetDock(clear, Dock.Right);
            row.Children.Add(clear);
            summaries[index] = new TextBlock { TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
            row.Children.Add(summaries[index]);
            panel.Children.Add(row);
            clear.Click += (_, _) => { selections[index] = null; message.Text = ""; Update(); };
            select.Click += (_, _) =>
            {
                try
                {
                    if (shell.SelectedItem is not ShellChoice { Plan: var plan })
                        return;
                    var target = package.Pages.Single(p => p.Sdf == plan.Sdf && p.Offset == plan.Page);
                    var initial = selections[index];
                    int? preferredPage = context is { } current && current.Sdf == plan.Sdf ? current.Offset : null;
                    var choice = WorkspaceVisualToolboxDialog.Show(window, package, target, field.Kind, null,
                        field.Position, dependencies, name.Text, preferredPage, initial, ReservedNames());
                    if (choice != null)
                    {
                        selections[index] = choice;
                        message.Text = "";
                        Update();
                    }
                }
                catch (Exception ex) when (ex is InvalidDataException or InvalidOperationException or ArgumentException or IOException)
                {
                    message.Text = ex.Message;
                }
            };
        }

        Field("Buttons on the new page", buttonList);
        var buttonCommands = new WrapPanel();
        buttonCommands.Children.Add(addLink);
        buttonCommands.Children.Add(addBack);
        buttonCommands.Children.Add(editButton);
        buttonCommands.Children.Add(removeButton);
        panel.Children.Add(buttonCommands);

        void ChooseButton(string kind, ButtonChoice? initial = null)
        {
            if (shell.SelectedItem is not ShellChoice { Plan: var plan }) return;
            try
            {
                var target = package.Pages.Single(p => p.Sdf == plan.Sdf && p.Offset == plan.Page);
                int? preferred = context?.Sdf == plan.Sdf ? context.Offset : null;
                int linkCount = buttons.Count(b => b.Placement.Kind == "page");
                var proposed = new CanvasPlacementPoint(.18f, kind == "back" ? .87f : .32f + .045f * linkCount);
                var choice = WorkspaceVisualToolboxDialog.Show(window, package, target, kind, null,
                    proposed, dependencies, name.Text, preferred, initial?.Placement, ReservedNames());
                if (choice == null) return;
                string destination = choice.Kind == "page"
                    ? package.Pages.Single(p => p.Sdf == plan.Sdf && p.Offset == choice.Destination).Name
                    : "Previous page (Back)";
                var row = new ButtonChoice(choice, $"{choice.Text}   →   {destination}");
                if (initial != null) buttons[buttons.IndexOf(initial)] = row;
                else buttons.Add(row);
                buttonList.SelectedItem = row;
                message.Text = "";
                Update();
            }
            catch (Exception ex) when (ex is InvalidDataException or InvalidOperationException or ArgumentException or IOException)
            {
                message.Text = ex.Message;
            }
        }
        addLink.Click += (_, _) => ChooseButton("page");
        addBack.Click += (_, _) => ChooseButton("back");
        editButton.Click += (_, _) => { if (buttonList.SelectedItem is ButtonChoice row) ChooseButton(row.Placement.Kind, row); };
        removeButton.Click += (_, _) =>
        {
            if (buttonList.SelectedItem is ButtonChoice row) buttons.Remove(row);
            message.Text = "";
            Update();
        };
        buttonList.SelectionChanged += (_, _) => Update();

        var entryPanel = new StackPanel { Margin = new Thickness(4) };
        var originLabel = new Label { Content = "Page to add the entry button to", Target = entryOrigin };
        entryPanel.Children.Add(originLabel);
        entryPanel.Children.Add(entryOrigin);
        var entryCommands = new WrapPanel { Margin = new Thickness(0, 5, 0, 0) };
        entryCommands.Children.Add(chooseEntry);
        entryCommands.Children.Add(clearEntry);
        entryPanel.Children.Add(entryCommands);
        entryPanel.Children.Add(entrySummary);
        panel.Children.Add(new Expander { Header = "Entry from an existing page (optional)", Content = entryPanel, Margin = new Thickness(0, 8, 0, 0) });
        entryOrigin.SelectionChanged += (_, _) => { entry = null; Update(); };
        chooseEntry.Click += (_, _) =>
        {
            if (entryOrigin.SelectedItem is not MenuPage origin || shell.SelectedItem is not ShellChoice { Plan: var plan }) return;
            try
            {
                var choice = WorkspaceVisualToolboxDialog.Show(window, package, origin, "page", null,
                    new CanvasPlacementPoint(.18f, .78f), dependencies, preferredPage: origin.Offset, initial: entry?.Button,
                    futureDestinationShell: plan.Page, futureDestinationName: name.Text);
                if (choice == null) return;
                entry = new(origin.Offset, choice);
                message.Text = "";
                Update();
            }
            catch (Exception ex) when (ex is InvalidDataException or InvalidOperationException or ArgumentException or IOException)
            {
                message.Text = ex.Message;
            }
        };
        clearEntry.Click += (_, _) => { entry = null; Update(); };

        panel.Children.Add(message);
        var commands = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        commands.Children.Add(create);
        commands.Children.Add(cancel);
        panel.Children.Add(commands);
        shell.SelectionChanged += (_, _) =>
        {
            Array.Clear(selections);
            buttons.Clear();
            entry = null;
            if (shell.SelectedItem is ShellChoice { Plan: var plan })
            {
                message.Text = $"Background {plan.Background} · Foreground {plan.Foreground} · Cursor {plan.Cursor}";
                var origins = package.Pages.Where(p => p.Sdf == plan.Sdf && p.Version == 173)
                    .GroupBy(p => p.Name, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() == 1)
                    .Select(g => g.Single()).OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase).ToArray();
                entryOrigin.ItemsSource = origins;
                entryOrigin.SelectedItem = origins.FirstOrDefault(p => p.Offset == context?.Offset && p.Sdf == context?.Sdf);
            }
            Update();
        };
        name.TextChanged += (_, _) => Update();
        create.Click += async (_, _) =>
        {
            if (busy || shell.SelectedItem is not ShellChoice { Plan: var plan })
                return;
            var (pageName, title, sprite, entrance) = (name.Text, selections[0], selections[1], entry);
            var links = buttons.Select(row => row.Placement).Where(p => p.Kind == "page").ToArray();
            var back = buttons.SingleOrDefault(row => row.Placement.Kind == "back")?.Placement;
            busy = true;
            panel.IsEnabled = false;
            message.Text = "Validating and compiling the page…";
            try
            {
                string step = await Task.Run(() => package.BuildFunctionalMenuPageStep(plan.Sdf, plan.Page, pageName, title, sprite, links, back, entrance));
                await submit(step);
                createdPage = (plan.Sdf, pageName);
            }
            catch (Exception ex) when (ex is InvalidDataException or InvalidOperationException or ArgumentException or IOException)
            {
                message.Text = ex.Message;
            }
            finally
            {
                panel.IsEnabled = true;
                busy = false;
            }
            if (createdPage != null)
                window.DialogResult = true;
        };
        window.Closing += (_, e) => { if (busy) e.Cancel = true; };
        shell.SelectedItem = choices.FirstOrDefault(choice => choice.Plan.Sdf == context?.Sdf && choice.Plan.Page == context?.Offset) ??
            choices.FirstOrDefault(choice => choice.Plan.Sdf == context?.Sdf) ?? choices[0];
        window.ShowDialog();
        return createdPage;
    }
}
