using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class ManagedGuiViewportTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("Viewport material: "+tag);}
    static Package Open(string resources,string file){string path=Path.Combine(resources,file);if(!File.Exists(path))path=Path.Combine(resources,Regex.Replace(file,@"\(\d+\)",""));return Package.Open(path,true);}
    public static void Run(string resources,string root){
        using var oracle=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","rc1-viewport-blend-oracle.json")));
        var expected=oracle.RootElement.GetProperty("modes").EnumerateArray().Select(e=>e.GetProperty("states").EnumerateArray().Select(x=>x.GetUInt32()).ToArray()).ToArray();
        int profiles=0;
        foreach(string file in new[]{"SfxSprite(5).fchunk","SfxMisc(5).fchunk"}){
            var actual=GuiViewportMaterial.Read(Open(resources,file));Need(actual.Length==6,file+" profile count");
            foreach(var p in actual){Need(p.Mode==profiles%6&&p.MaterialUid==GuiNativeDrawPlan.Sprite2D&&p.EffectUid=="f8a36b8864000000"&&p.States.SequenceEqual(expected[p.Mode]),file+" mode "+p.Mode);profiles++;}
        }
        var front=Open(resources,"GUI_FrontEnd(10).fchunk");Need(GuiViewportMaterial.Read(front).Length==0,"unrelated source must not provide profile");
        var page=front.Pages.GroupBy(p=>p.Offset).Where(g=>g.Count()==1).Select(g=>g.Single()).First(p=>p.Version==173&&p.Objects.Any(o=>o.Class=="CObjectSprite"));
        var o=page.Objects.First(o=>o.Class=="CObjectSprite"&&page.Objects.Count(q=>q.Offset==o.Offset)==1);
        var v=new[]{new PreparedVertex(0,0,0,0,0xffffffff),new PreparedVertex(1,0,1,0,0xffffffff),new PreparedVertex(0,1,0,1,0xffffffff)};
        var d=new PreparedDraw(o.Offset,page.Offset,"test-texture",2,0,0,v,true);
        for(int mode=0;mode<6;mode++)Need(GuiViewportMaterial.Eligible(d with{Mode=mode},173,"CObjectSprite"),"mode eligibility "+mode);
        Need(GuiViewportMaterial.Eligible(d,173,"CObjectText"),"text eligibility");
        foreach(var bad in new[]{d with{Texture=null},d with{Drawing=1},d with{Applied=2},d with{Flags=3},d with{Mode=-1},d with{Mode=6},d with{Vertices=Array.Empty<PreparedVertex>()}})Need(!GuiViewportMaterial.Eligible(bad,173,"CObjectSprite"),"reject unsupported packet");
        foreach(string cls in new[]{"CObjectSprite3D","CObjectText3D","CObjectMesh","CButtonPage"})Need(!GuiViewportMaterial.Eligible(d,173,cls),"reject "+cls);
        Need(!GuiViewportMaterial.Eligible(d,171,"CObjectSprite"),"AB excluded");
        Need(GuiViewportMaterial.EligibleIndices(front,new[]{d,d with{Page=-1},d with{Object=-1},d with{Flags=7},d with{Mode=5}}).SequenceEqual(new[]{0,4}),"packet-index mapping");
        Console.WriteLine($"PASS {profiles} authenticated material profiles, six modes, unsupported packets and packet-index isolation");
    }
}
