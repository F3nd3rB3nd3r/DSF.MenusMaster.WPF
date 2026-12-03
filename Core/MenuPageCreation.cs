using System.Text.Json;

namespace DSF.MenusMaster.Core;

public sealed record MenuPageEntryPlacement(int OriginPage, VisualToolboxPlacement Button);

public sealed partial class Package
{
    public const int MenuPageChoiceLimit = AtomicSequenceLimit - 5;

    public BlankPagePlan[] ReadMenuPageShells() =>
        Blocks.Where(block => block.Version == 173).SelectMany(block => ReadMenuPageShells(block.Sdf)).ToArray();

    public BlankPagePlan[] ReadMenuPageShells(int sdf)
    {
        var emptyPages = Pages.Where(p => p.Sdf == sdf && p.Version == 173 && p.Objects.Count == 0).ToArray();
        if (emptyPages.Length == 0)
            return [];
        var graph = new AdGraph(this, sdf);
        var candidates = new List<BlankPagePlan>();
        foreach (var page in emptyPages)
        {
            if (HasUniquePageName(page))
            {
                try
                {
                    var plan = PlanEmptyPage(graph, page);
                    candidates.Add(new(sdf, page.Offset, page.Name, plan.Spans.Length, plan.Spans.Sum(span => span.Size),
                        page.Background, page.Foreground, page.Cursor));
                }
                catch (InvalidDataException)
                {
                    // This empty page does not match the bounded clone profile.
                }
            }
        }
        return candidates.OrderBy(plan => plan.Name, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    public string BuildMenuPageStep(int sdf, int shellOffset, string pageName, VisualToolboxPlacement? title,
        VisualToolboxPlacement? sprite, VisualToolboxPlacement? link) =>
        BuildFunctionalMenuPageStep(sdf, shellOffset, pageName, title, sprite, link == null ? [] : [link], null, null);

    public string BuildFunctionalMenuPageStep(int sdf, int shellOffset, string pageName, VisualToolboxPlacement? title,
        VisualToolboxPlacement? sprite, IReadOnlyList<VisualToolboxPlacement> choices, VisualToolboxPlacement? back,
        MenuPageEntryPlacement? entry)
    {
        ValidateNewPageName(pageName);
        int block = Blocks.FindIndex(b => b.Sdf == sdf && b.Version == 173);
        var shell = Pages.SingleOrDefault(p => p.Sdf == sdf && p.Version == 173 && p.Offset == shellOffset);
        Need(block >= 0 && shell != null && HasUniquePageName(shell), "Choose a uniquely named AD page shell.");
        Need(!Pages.Any(p => p.Sdf == sdf && string.Equals(p.Name, pageName, StringComparison.OrdinalIgnoreCase)),
            "The new page name already exists in this SDF.");
        _ = InspectBlankPageCreation(sdf, shellOffset);

        Need((title == null || title.Kind == "text") && (sprite == null || sprite.Kind == "sprite") &&
            choices.All(link => link.Kind == "page") && (back == null || back.Kind == "back"),
            "Each selected style must match its page item.");
        Need(choices.Count <= MenuPageChoiceLimit, $"Use at most {MenuPageChoiceLimit} page links in one menu.");
        var objects = new[] { title, sprite }.OfType<VisualToolboxPlacement>().Concat(choices)
            .Concat(back == null ? [] : new[] { back }).ToArray();
        Need(objects.Select(p => p.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() == objects.Length,
            "Use distinct names for the new page objects.");

        var rows = new List<object> { new { named = new { block, page = shell!.Name, op = "blankPage", name = pageName } } };
        foreach (var placement in objects)
        {
            string? destinationName = null;
            if (placement.Kind == "page")
            {
                var destination = Pages.SingleOrDefault(p => p.Sdf == sdf && p.Version == 173 && p.Offset == placement.Destination);
                Need(destination != null && HasUniquePageName(destination), "Choose a uniquely named link destination in this SDF.");
                destinationName = destination.Name;
            }
            // Validate against the verified shell. The compiler checks the growing page after each step.
            AddPlacement(placement, shell, pageName, destinationName);
        }
        if (entry != null)
        {
            var origin = Pages.SingleOrDefault(p => p.Sdf == sdf && p.Version == 173 && p.Offset == entry.OriginPage);
            Need(origin != null && HasUniquePageName(origin), "Choose a uniquely named entry page in this SDF.");
            Need(entry.Button.Kind == "page" && entry.Button.Destination == -1, "The entry button must open the new menu page.");
            // The chosen shell stands in for the future page only during validation.
            // The named step resolves the actual destination after creating it.
            AddPlacement(entry.Button with { Destination = shellOffset }, origin, origin.Name, pageName);
        }
        return JsonSerializer.Serialize(new { sequence = rows });

        void AddPlacement(VisualToolboxPlacement placement, Page target, string targetName, string? destination)
        {
            var source = Pages.SingleOrDefault(p => p.Sdf == sdf && p.Version == 173 && p.Offset == placement.SourcePage);
            Need(source != null && HasUniquePageName(source) &&
                source.Objects.Count(o => string.Equals(o.Name, placement.SourceName, StringComparison.OrdinalIgnoreCase)) == 1,
                "Choose a style with an unambiguous source page and object name.");
            if (WorkspaceVisualToolbox.IsControl(placement.Kind))
                Need(placement.List == -1, "Menu page buttons must use automatic input registration.");
            InspectVisualPlacement(sdf, target.Offset, placement, true, true, true);
            var named = new Dictionary<string, object>
            {
                ["block"] = block,
                ["page"] = targetName,
                ["op"] = "placeVisualV500",
                ["kind"] = placement.Kind,
                ["sourcePage"] = source!.Name,
                ["sourceObject"] = placement.SourceName,
                ["name"] = placement.Name,
                ["x"] = placement.X,
                ["y"] = placement.Y
            };
            if (placement.Text != null)
                named["text"] = placement.Text;
            if (destination != null)
                named["destination"] = destination;
            if (WorkspaceVisualToolbox.IsControl(placement.Kind))
            {
                named["sound"] = placement.Sound;
                named["feedbackOffset"] = placement.FeedbackOffset;
            }
            rows.Add(new { named });
        }
    }

    bool HasUniquePageName(Page page) =>
        Pages.Count(p => p.Sdf == page.Sdf && string.Equals(p.Name, page.Name, StringComparison.OrdinalIgnoreCase)) == 1;
}
