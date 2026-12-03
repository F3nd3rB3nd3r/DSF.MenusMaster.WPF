using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class CameraRecoveryTests {
    static void Need(bool condition,string tag){if(!condition)throw new InvalidDataException("v0.62.0: "+tag);}
    static int I(JsonElement e,string k)=>e.GetProperty(k).GetInt32();
    static string S(JsonElement e,string k)=>e.GetProperty(k).GetString()!;
    static double[] V(JsonElement e)=>e.EnumerateArray().Select(v=>v.GetDouble()).ToArray();
    static string Locate(string root,string name){string f=Path.Combine(root,name);return File.Exists(f)?f:Path.Combine(root,Regex.Replace(name,@"\(\d+\)",""));}
    static string Hash(Action<BinaryWriter> write){using var stream=new MemoryStream();using(var writer=new BinaryWriter(stream,System.Text.Encoding.UTF8,true))write(writer);return Convert.ToHexString(SHA256.HashData(stream.ToArray())).ToLowerInvariant();}
    public static void Run(string resources,string root){
        using var oracle=JsonDocument.Parse(File.ReadAllBytes(Path.Combine(root,"evidence","v0.62.0-camera-recovery-reference.json")));
        int historical=0,recovered=0,models=0;foreach(var group in oracle.RootElement.GetProperty("profiles").EnumerateArray().GroupBy(e=>S(e,"file"))){
            var p=Package.Open(Locate(resources,group.Key));Need(p.Sha256==S(group.First(),"sha"),"stock SHA");var strict=p.ReadAllCameraProfiles().ToDictionary(x=>(x.Sdf,x.Page));var extended=p.ReadAllCameraProfiles(true).ToDictionary(x=>(x.Sdf,x.Page));
            Need(strict.Count==group.Count(e=>S(e,"status")=="historical")&&extended.Count==group.Count(e=>S(e,"status")!="protected-model"),"strict and extended counts");
            foreach(var e in group){int sdf=I(e,"sdf"),page=I(e,"page");string status=S(e,"status"),tag=group.Key+"/"+S(e,"name");
                if(status=="historical"){var a=strict[(sdf,page)];var b=extended[(sdf,page)];Need(a.Order.SequenceEqual(b.Order)&&Hash(w=>{foreach(int id in a.Order)w.Write(id);})==S(e,"orderHash"),tag+" historical order retained");historical++;continue;}
                Need(!strict.ContainsKey((sdf,page)),tag+" strict path retains rejection");
                if(status=="protected-model"){
                    Need(!extended.ContainsKey((sdf,page)),tag+" model remains protected");var m=p.ReadCameraModelEvidence(sdf,page).Single();var expected=e.GetProperty("modelPayload");var obj=e.GetProperty("modelObjects")[0];
                    Need(m.Object==I(obj,"offset")&&m.Name==S(obj,"name")&&m.ResourceName==S(obj,"resourceName")&&m.ModelUid==S(obj,"modelUid")&&m.MaterialUid==S(expected,"material")&&m.MaterialName==S(expected,"materialName")&&m.Declaration==S(expected,"declaration")&&m.VertexHash==S(expected,"vertexHash")&&m.IndexHash==S(expected,"indexHash"),tag+" model identity and raw payload");
                    Need(m.Vertices.Length==20&&m.Indices.SequenceEqual(expected.GetProperty("indices").EnumerateArray().Select(v=>v.GetInt32())),tag+" exact indices");
                    for(int i=0;i<20;i++){var v=expected.GetProperty("vertices")[i];Need(m.Vertices[i].Position.SequenceEqual(V(v.GetProperty("position")))&&m.Vertices[i].Uv.SequenceEqual(V(v.GetProperty("uv")))&&m.Vertices[i].PackedColor==v.GetProperty("packedColor").GetUInt32(),tag+" exact packed vertex "+i);}
                    Need(m.Passes.Length==2&&m.Passes.Select(x=>x.PassSha).SequenceEqual(expected.GetProperty("passes").EnumerateArray().Select(x=>S(x,"passSha")))&&m.Passes.Select(x=>x.Effect).SequenceEqual(expected.GetProperty("passes").EnumerateArray().Select(x=>S(x,"effect"))),tag+" material headers and hashes");
                    var protectedAudit=p.PrepareCameraDrawAudit(sdf,page,recoverStockOrder:true);Need(protectedAudit.Draws.Count==0&&protectedAudit.Omissions.Any(x=>x.Contains("model-backed CObject3D")),tag+" no speculative rendering");models++;continue;
                }
                var profile=extended[(sdf,page)];Need(profile.Zone==I(e,"zone")&&profile.Camera==I(e,"camera")&&profile.Objects.Count==I(e,"objectCount")&&profile.Order.Length==I(e,"orderCount")&&Hash(w=>{foreach(int id in profile.Order)w.Write(id);})==S(e,"orderHash"),tag+" recovered profile");
                var missing=e.GetProperty("missing").EnumerateArray().Select(x=>I(x,"offset")).ToArray();Need(missing.Length==2&&missing.All(id=>profile.Objects.Any(o=>o.Offset==id)&&!profile.Order.Contains(id)),tag+" omitted members remain excluded");
                var worlds=RenderMatrix3D.Worlds(profile.Objects);Need(worlds.Count==511&&Hash(w=>{foreach(var (id,r) in worlds.OrderBy(x=>x.Key)){w.Write(id);foreach(double n in r.World)w.Write((float)(n==0?0:n));}})==S(e,"worldHash"),tag+" raw stored world matrices");
                var baseline=p.PrepareCameraDrawAudit(sdf,page);Need(baseline.Draws.Count==0,tag+" default strict preview");
                var audit=p.PrepareCameraDrawAudit(sdf,page,recoverStockOrder:true);Need(audit.Draws.Count==I(e,"storedSpritePackets")&&audit.Draws.Sum(d=>d.Vertices.Length)==I(e,"storedSpriteVertices")&&audit.Draws.All(d=>!missing.Contains(d.Object)&&d.Vertices.All(v=>v.Rhw>0)),tag+" recovered stored sprite counts");
                string packetHash=Hash(w=>{void F(double x)=>w.Write((float)(x==0?0:x));foreach(var d in audit.Draws){w.Write(d.Object);w.Write(d.Vertices.Length);foreach(var v in d.Vertices){F(v.X);F(v.Y);F(v.Z);F(v.Rhw);F(v.U);F(v.V);}}});Need(packetHash==S(e,"storedSpritePacketHash"),tag+" independent projected vertex hash");
                var scheduled=p.PrepareScheduledDrawAudit(sdf,page,camera:true,recoverCameraOrder:true);Need(scheduled.Draws.Where(d=>(d.Flags&3)==3).Select(d=>d.Object).SequenceEqual(audit.Draws.Select(d=>d.Object)),tag+" scheduled integration");
                Need(p.PrepareCameraDrawAudit(sdf,page,1024,768,recoverStockOrder:true).Draws.Count==0&&p.ReadCameraModelEvidence(sdf,page).Count==0,tag+" aspect ratio and unrelated model guard");recovered++;
            }
        }
        Need(historical==8&&recovered==1&&models==4,"reference totals");Console.WriteLine("PASS 8 strict camera profiles retained, 1 stock camera order recovered (511 world records, 268 stored sprite packets), 4 protected model payloads decoded");
    }
}
