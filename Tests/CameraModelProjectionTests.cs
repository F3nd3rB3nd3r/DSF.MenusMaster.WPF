using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class CameraModelProjectionTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("v0.65.0 camera model: "+tag);}
    static string S(JsonElement e,string k)=>e.GetProperty(k).GetString()!;
    static int I(JsonElement e,string k)=>e.GetProperty(k).GetInt32();
    static double[] V(JsonElement e)=>e.EnumerateArray().Select(x=>x.GetDouble()).ToArray();
    static bool Near(double[] a,double[] b)=>a.Length==b.Length&&a.Zip(b).All(x=>Math.Abs(x.First-x.Second)<2e-5);
    public static void Run(string resources,string root){
        // Independent clipper cases: inside, outside, partly clipped, invalid index.
        var identity=new double[]{1,0,0,0,0,1,0,0,0,0,1,0,0,0,0,1};
        CameraModelVertex Vert(double x,double y)=>new(new[]{x,y,.5,1},0xffffffff,new[]{.25,.75});
        var inside=new[]{Vert(-.5,-.5),Vert(.5,-.5),Vert(0,.5)};var ids=new[]{0,1,2};var a=CameraIndexedGeometry.Clip(inside,ids,identity,1280,720);
        Need(a.Length==3&&a.All(v=>v.Color==0xffffffff&&v.U==.25&&v.V==.75&&v.Z==.5&&v.Rhw==1),"inside triangle attributes");
        Need(CameraIndexedGeometry.Clip(new[]{Vert(2,0),Vert(3,0),Vert(2,1)},ids,identity,1280,720).Length==0,"outside right");
        var partial=CameraIndexedGeometry.Clip(new[]{Vert(-.5,-.5),Vert(2,-.5),Vert(0,.5)},ids,identity,1280,720);Need(partial.Length==6&&partial.All(v=>v.X>=0&&v.X<=1280&&v.Y>=0&&v.Y<=720),"clipped quad triangulated");
        bool invalid=false;try{CameraIndexedGeometry.Clip(inside,new[]{0,1,3},identity,1280,720);}catch(InvalidDataException){invalid=true;}Need(invalid,"bad index rejected");
        using var oracle=JsonDocument.Parse(File.ReadAllBytes(Path.Combine(root,"evidence","v0.65.0-model-reference.json")));int count=0;
        foreach(var group in oracle.RootElement.GetProperty("profiles").EnumerateArray().GroupBy(e=>S(e,"file"))){string f=Path.Combine(resources,group.Key);if(!File.Exists(f))f=Path.Combine(resources,Regex.Replace(group.Key,@"\(\d+\)",""));var p=Package.Open(f);Need(p.Sha256==S(group.First(),"sha"),"package identity");
            foreach(var e in group){int sdf=I(e,"sdf"),page=I(e,"page");var m=p.ReadCameraModelProjection(sdf,page).Single();var expected=e.GetProperty("candidateProjection");Need(m.Zone==I(e,"zone")&&m.Camera==I(e.GetProperty("camera"),"offset")&&m.Model.Object==I(e.GetProperty("model"),"offset")&&Near(m.CameraValues,V(e.GetProperty("cameraValues"))),"model zone identity");
                Need(m.SourceTriangles==12&&m.CandidateTriangles==I(expected,"outputTriangles")&&m.CandidateTriangles==0&&m.OutsidePlaneCounts[1]==20&&Near(m.CandidateMatrix,V(expected.GetProperty("matrix"))),"stored candidate projection");
                var clips=expected.GetProperty("clipVertices").EnumerateArray().Select(V).ToArray();Need(m.ClipCoordinates.Length==clips.Length&&m.ClipCoordinates.Zip(clips).All(x=>Near(x.First,x.Second)),"independent clip coordinates");
                var effect=e.GetProperty("effect");Need(m.Material.EffectSha==S(effect,"sha")&&m.Material.OpaqueWhite&&m.Material.TextureUid=="0012218e51b2c428"&&m.Material.TextureSha=="eefe05e7bafa08cc5bc5121df04b8d602570127b6790811c57f12a2dc1503749","effect and texture evidence");
                Need(m.Material.TechniqueWords.SequenceEqual(effect.GetProperty("techniqueWords").EnumerateArray().Select(x=>x.GetUInt32()))&&m.Material.Programs.Select(x=>x.Sha).SequenceEqual(effect.GetProperty("programs").EnumerateArray().Select(x=>S(x,"sha"))),"shader programs and opaque technique table");
                Need(p.ReadCameraProfile(sdf,page,true)==null&&p.PrepareCameraDrawAudit(sdf,page,recoverStockOrder:true).Draws.Count==0,"stock camera renderer remains protected");count++;
            }
        }Need(count==4,"all four model pages");Console.WriteLine("PASS indexed triangle clipping and four authenticated model-camera diagnostics (not native rendering)");
    }
}
