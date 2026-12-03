using System.Text.Json;

namespace DSF.MenusMaster.Core;

public enum SceneMembershipStatus { Unavailable, Absent, Empty, Tracked, Ambiguous }
public sealed record SceneMembershipInfo(SceneMembershipStatus Status, int TrackCount);
public sealed record AutoKeyField(int Channel, float? Value, bool CanKey);

public static partial class WorkspaceAnimation
{
    static readonly int[] TransformChannels = [0, 1, 34, 35];

    public static SceneMembershipInfo Membership(TimelineScene? scene, int? obj)
    {
        if (scene?.SerializedMembers == null || !obj.HasValue) return new(SceneMembershipStatus.Unavailable, 0);
        var matches = scene.SerializedMembers.Where(m => m.Object == obj).ToArray();
        if (matches.Length > 1) return new(SceneMembershipStatus.Ambiguous, matches.Sum(m => m.Channels.Count));
        if (matches.Length == 0) return new(SceneMembershipStatus.Absent, 0);
        int count = matches[0].Channels.Count;
        return new(count == 0 ? SceneMembershipStatus.Empty : SceneMembershipStatus.Tracked, count);
    }

    public static bool SupportsSceneMembership(Page page, MenuObject obj)
    {
        if (!WorkspaceAuthoring.VisualClass(obj) || obj.MaskBits != 0 || page.Objects.Any(o => o.Parent == obj.Offset)) return false;
        var ancestor = obj;
        var seen = new HashSet<int> { obj.Offset };
        while (ancestor.Parent is int parent)
        {
            if (!seen.Add(parent) || page.Objects.FirstOrDefault(o => o.Offset == parent) is not { Class: "CObjectEmpty2D", MaskBits: 0 } group) return false;
            ancestor = group;
        }
        return true;
    }

    public static bool SupportsSecondaryScene(TimelineScene? scene) => scene?.SerializedMembers != null &&
        !scene.Scene.Name.Equals("Main", StringComparison.OrdinalIgnoreCase) && scene.Scene.Flags == 0 && scene.Scene.Gate == 0;

    public static string SceneMembershipStep(Page page, TimelineScene scene, MenuObject obj, bool register, bool authenticated)
    {
        if (!WorkspaceAuthoring.CanAuthor(page, authenticated) || !SupportsSecondaryScene(scene) ||
            !page.Objects.Contains(obj) || !SupportsSceneMembership(page, obj) ||
            Membership(scene, obj.Offset).Status != (register ? SceneMembershipStatus.Absent : SceneMembershipStatus.Empty))
            throw new InvalidDataException("Choose a supported object and a secondary scene with the required membership status.");
        return JsonSerializer.Serialize(new { sceneMembershipV1010 = new { sdf = page.Sdf, page = page.Offset, scene = scene.Scene.Offset,
            sceneName = scene.Scene.Name, @object = obj.Offset, objectName = obj.Name, register } });
    }

    public static IReadOnlyList<AutoKeyField> AutoKeyFields(Page page, TimelineScene scene, MenuObject obj, float frame, bool authenticated)
    {
        if (!CanAutoKey(page, scene, obj, frame, authenticated)) return [];
        return TransformChannels.Select(channel => AutoKeyFieldFor(scene, obj, channel, frame)).ToArray();
    }

    static bool CanAutoKey(Page page, TimelineScene scene, MenuObject obj, float frame, bool authenticated) =>
        WorkspaceAuthoring.CanAuthor(page, authenticated) && SupportsSecondaryScene(scene) && page.Objects.Contains(obj) &&
        WorkspaceAuthoring.VisualClass(obj) && float.IsFinite(frame) && scene.Scene.First >= 0 && scene.Scene.First < scene.Scene.Last &&
        frame >= scene.Scene.First && frame <= scene.Scene.Last && Membership(scene, obj.Offset).Status != SceneMembershipStatus.Ambiguous;

    static AutoKeyField AutoKeyFieldFor(TimelineScene scene, MenuObject obj, int channel, float frame)
    {
        var member = scene.SerializedMembers!.SingleOrDefault(m => m.Object == obj.Offset);
        int count = member?.Channels.Count(ch => ch == (uint)channel) ?? 0;
        var rows = scene.Tracks.Where(t => t.Track.Object == obj.Offset && t.Track.Channel == channel).Take(2).ToArray();
        if (count == 0 && rows.Length == 0)
        {
            float? stored = channel < 2 ? obj.Pivot is { Length: 8 } p ? p[6 + channel] : null :
                obj.Scale is { Length: 2 } s ? s[channel - 34] : null;
            return new(channel, stored, stored is float v && float.IsFinite(v) && Math.Abs(v) <= 32);
        }
        if (count != 1 || rows.Length != 1) return new(channel, null, false);

        var row = rows[0];
        double? sampled = RenderEnvelope.ValueAt(row.Track, frame);
        if (sampled is not double value || !float.IsFinite((float)value)) return new(channel, null, false);
        bool writable = row.Track.Constant.HasValue ? Math.Abs(value) <= 32 : row.Editable is { } curve &&
            (curve.Keys.Any(k => k.Frame == frame) || curve.Keys.Count < 128 && frame > curve.Keys[0].Frame && frame < curve.Keys[^1].Frame);
        return new(channel, (float)value, writable);
    }

    public static string? AutoKeyStep(Page page, TimelineScene scene, MenuObject obj, float frame,
        IReadOnlyList<float?> values, bool authenticated)
    {
        if (!CanAutoKey(page, scene, obj, frame, authenticated) || values.Count != TransformChannels.Length)
            throw new InvalidDataException("Choose an editable secondary scene, a visual object and a frame.");
        var steps = new List<JsonElement>();
        for (int i = 0; i < values.Count; i++)
        {
            if (values[i] is not float value) continue;
            int channel = TransformChannels[i];
            var field = AutoKeyFieldFor(scene, obj, channel, frame);
            if (field.Value == value) continue;
            if (!field.CanKey || field.Value is not float baseline || !float.IsFinite(value) || Math.Abs(value) > 32)
                throw new InvalidDataException($"Channel {channel} is outside the verified Auto Key profile at this frame.");
            var row = scene.Tracks.SingleOrDefault(t => t.Track.Object == obj.Offset && t.Track.Channel == channel);
            string? step;
            if (row?.Editable is { } curve)
            {
                var existing = curve.Keys.SingleOrDefault(k => k.Frame == frame);
                step = existing != null ? KeyStep(page, row, existing.Offset, frame, value, authenticated) :
                    StructureStep(page, row, curve.Keys.First(k => k.Frame > frame).Offset, true, frame, value, authenticated);
            }
            else
            {
                float first = (float)scene.Scene.First, last = (float)scene.Scene.Last;
                var keys = new List<AuthoredFloatKey> { new(first, frame == first ? value : baseline) };
                if (frame > first && frame < last) keys.Add(new(frame, value));
                keys.Add(new(last, frame == last ? value : baseline));
                step = AuthorFloatChannelStep(page, scene.Scene.Name, obj.Offset, channel, keys, row?.Track.Constant != null, authenticated);
            }
            if (step != null)
            {
                using var document = JsonDocument.Parse(step);
                steps.Add(document.RootElement.Clone());
            }
        }
        return steps.Count == 0 ? null : JsonSerializer.Serialize(new { sequence = steps });
    }
}
