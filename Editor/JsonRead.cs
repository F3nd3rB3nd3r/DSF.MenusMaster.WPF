using System.Text.Json;
namespace DSF.MenusMaster.Editor;
internal static class JsonRead {
    public static string Str(this JsonElement e,string k,string fallback="")=>e.ValueKind==JsonValueKind.Object&&e.TryGetProperty(k,out var v)&&v.ValueKind==JsonValueKind.String?v.GetString()??fallback:fallback;
    public static int Int(this JsonElement e,string k)=>e.GetProperty(k).GetInt32();
    public static bool Bool(this JsonElement e,string k)=>e.ValueKind==JsonValueKind.Object&&e.TryGetProperty(k,out var v)&&v.ValueKind==JsonValueKind.True;
    public static IEnumerable<JsonElement> Rows(this JsonElement e,string k)=>e.ValueKind==JsonValueKind.Object&&e.TryGetProperty(k,out var v)&&v.ValueKind==JsonValueKind.Array?v.EnumerateArray().ToArray():Array.Empty<JsonElement>();
}
