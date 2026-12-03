using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

// Tests the user-visible consequence of resource authoring, not just output bytes.
// This compares the common fallback draw fields, not every original shader descriptor.
public static class LegacyEditedPreviewTests {
    static void Need(bool condition,string tag){if(!condition)throw new InvalidDataException("Legacy edited preview: "+tag);}
    static int I(JsonElement x,string k)=>x.GetProperty(k).GetInt32();
    static string S(JsonElement x,string k)=>x.GetProperty(k).GetString()!;
    static string Locate(string root,string name){string p=Path.Combine(root,name);return File.Exists(p)?p:Path.Combine(root,Regex.Replace(name,@"\(\d+\)",""));}
    static string Hash(byte[] bytes)=>Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    static float F(double x)=>x==0?0f:(float)x;
    sealed record Summary(int Draws,int Vertices,string IdentitySha,string PositionSha,string UvColorSha,string[] Packet);
    static Summary Summarize(StoredDrawAudit audit){
        using var id=new MemoryStream();using var pos=new MemoryStream();using var uv=new MemoryStream();
        using var iw=new BinaryWriter(id);using var pw=new BinaryWriter(pos);using var uw=new BinaryWriter(uv);var packets=new List<string>();int vertices=0;
        foreach(var d in audit.Draws){
            using var packet=new MemoryStream();using var dw=new BinaryWriter(packet);
            foreach(int n in new[]{d.Page,d.Object,d.Mode,d.Drawing,d.Applied,d.Vertices.Length,d.Flags,d.Texture==null?0:1}){iw.Write(n);dw.Write(n);}
            if(d.Texture!=null){var texture=Convert.FromHexString(d.Texture);iw.Write(texture);dw.Write(texture);}
            Need(d.Vertices.Length>0&&d.Vertices.Length%3==0,"triangle packet");vertices=checked(vertices+d.Vertices.Length);
            foreach(var v in d.Vertices){
                Need(double.IsFinite(v.X)&&double.IsFinite(v.Y)&&double.IsFinite(v.Z)&&double.IsFinite(v.Rhw)&&double.IsFinite(v.U)&&double.IsFinite(v.V),"finite vertex");
                foreach(float f in new[]{F(v.X),F(v.Y),F(v.Z),F(v.Rhw)}){pw.Write(f);dw.Write(f);}
                foreach(float f in new[]{F(v.U),F(v.V)}){uw.Write(f);dw.Write(f);}uw.Write(v.Color);dw.Write(v.Color);
            }
            packets.Add(Hash(packet.ToArray()));
        }
        return new(audit.Draws.Count,vertices,Hash(id.ToArray()),Hash(pos.ToArray()),Hash(uv.ToArray()),packets.ToArray());
    }
    static void Compare(Summary a,JsonElement e,string tag){
        Need(a.Draws==I(e,"draws")&&a.Vertices==I(e,"vertices"),tag+$" counts expected {I(e,"draws")}/{I(e,"vertices")}, actual {a.Draws}/{a.Vertices}");
        Need(a.IdentitySha==S(e,"identitySha"),tag+" packet identity SHA");Need(a.PositionSha==S(e,"positionSha"),tag+" XY/Z/RHW SHA");Need(a.UvColorSha==S(e,"uvColorSha"),tag+" UV/ARGB SHA");
    }
    public static void Run(string resources,string root){
        using var doc=JsonDocument.Parse(File.ReadAllBytes(Path.Combine(root,"evidence","np5-edited-preview-reference.json")));var r=doc.RootElement;
        Need(S(r,"format")=="DSF-MM-NP5-EDITED-PREVIEW-1","fixture schema");
        var deps=r.GetProperty("dependencies").EnumerateArray().Select(e=>{var p=Package.Open(Locate(resources,S(e,"file")),true);Need(p.Sha256==S(e,"sha"),"dependency SHA");return p;}).ToArray();
        var failures=new List<string>();int cases=0;
        foreach(var c in r.GetProperty("cases").EnumerateArray()){
            cases++;string name=S(c,"file"),tag=S(c,"kind")+" "+name+"/"+S(c,"pageName");
            try{
                var original=Package.Open(Locate(resources,name));Need(original.Sha256==S(c,"sourceSha"),tag+" source SHA");int sdf=I(c,"sdf"),page=I(c,"page");var edit=c.GetProperty("edit");
                byte[] changed=S(c,"kind") switch{
                    "uv"=>original.CompileSpriteUv(sdf,page,I(edit,"resource"),edit.GetProperty("uv").EnumerateArray().Select(x=>x.GetSingle()).ToArray()),
                    "binding"=>original.CompileSpriteBinding(sdf,page,I(edit,"object"),S(edit,"name"),I(edit,"node")),
                    _=>throw new InvalidDataException("Unknown edit kind")};
                Need(Hash(changed)==S(c,"outputSha"),tag+" compiled SHA");var candidate=Package.Parse(changed);
                Summary Prepare(Package p)=>Summarize(p.PrepareScheduledDrawAudit(sdf,page,dependencies:new RenderDependencySet(p,deps),layers:true,camera:true));
                var a=Prepare(original);var b=Prepare(candidate);Compare(a,c.GetProperty("before"),tag+" before");Compare(b,c.GetProperty("after"),tag+" after");
                Need(a.PositionSha==b.PositionSha&&a.Draws==b.Draws&&a.Vertices==b.Vertices,tag+" edit must not move geometry");
                var changes=Enumerable.Range(0,a.Packet.Length).Where(i=>a.Packet[i]!=b.Packet[i]);Need(changes.SequenceEqual(c.GetProperty("changedPacketIndices").EnumerateArray().Select(x=>x.GetInt32())),tag+" changed common-field packets");
                Console.WriteLine("PASS "+tag);
            }catch(Exception ex){failures.Add(tag+": "+ex.Message);Console.Error.WriteLine("GAP "+failures.Last());}
        }
        Need(cases==5,"fixture count");Need(failures.Count==0,string.Join(Environment.NewLine,failures));
    }
}
