namespace DSF.MenusMaster.Core;

public sealed record LocalizationGlyphReport(int[] Missing,int[] Unsupported);

public static class LocalizationFontCoverage {
    // These are preview-layout rules, not a claim about native game rich text.
    public static LocalizationGlyphReport Inspect(BitmapFont font,string text)=>BitmapTextLayout.InspectGlyphCoverage(font,text);
    public static string Describe(BitmapFont font,string text){
        var r=Inspect(font,text);
        string Codes(int[] values)=>string.Join(", ",values.Take(20).Select(v=>$"U+{v:X4}"))+(values.Length>20?" …":"");
        return $"Selected-object bitmap font {font.Hash}: "+(r.Missing.Length==0&&r.Unsupported.Length==0?"all glyphs covered by bounded preview rules.":$"{r.Missing.Length} missing ({Codes(r.Missing)}); {r.Unsupported.Length} unsupported ({Codes(r.Unsupported)}).")+" Native formatting and layout not validated.";
    }
}
public sealed partial class Package {
    public string? ReadLocalizationFontHash(int sdf,int page,int objectOffset){
        var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page&&x.Version==173);
        if(!p.Objects.Any(x=>x.Offset==objectOffset&&x.Class=="CObjectText"))return null;
        var g=RenderGraph(sdf);int a=objectOffset;
        if(g.Ptr(a+0xc0) is not int node||g.Classes.GetValueOrDefault(node)!="IResNode"||g.Ptr(node+4) is not int name)return null;
        return RenderDependencySet.FontHash(g.Name(name));
    }
}
