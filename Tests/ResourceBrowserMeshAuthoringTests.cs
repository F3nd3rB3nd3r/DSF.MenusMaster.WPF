using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class ResourceBrowserMeshAuthoringTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("Resource browser mesh: "+tag);}
    static int I(JsonElement x,string k)=>x.GetProperty(k).GetInt32();
    static string S(JsonElement x,string k)=>x.GetProperty(k).GetString()!;
    static void Reject(Action a){try{a();}catch(InvalidDataException){return;}catch(InvalidOperationException){return;}throw new InvalidDataException("Resource browser mesh accepted invalid input");}
    static float[]? Vec(JsonElement x,string key)=>x.TryGetProperty(key,out var a)?a.EnumerateArray().Select(v=>v.GetSingle()).ToArray():null;
    public static void Run(string resources,string root){
        using var doc=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.54.1-mesh-edit-reference.json")));
        foreach(var row in doc.RootElement.EnumerateArray()){
            var file=S(row,"file");var path=Path.Combine(resources,file);var original=Package.Open(File.Exists(path)?path:Path.Combine(resources,Regex.Replace(file,@"\(\d+\)","")));
            Need(original.IsAuthenticatedOriginal&&original.Sha256==S(row,"sourceSha"),"source digest");var op=row.GetProperty("step").GetProperty("meshForkEditV541");int sdf=I(op,"sdf"),page=I(op,"page"),obj=I(op,"object");string name=S(op,"name"),resource=S(op,"resourceName");
            var target=original.ReadResourceBrowserMeshTarget(sdf,page,obj,name);
            Need(target.Binding.Model==S(row,"oldModel")&&target.Geometry.Vertices.Length==I(row,"vertexCount"),"donor identity");
            var verts=op.GetProperty("vertices").EnumerateArray().Select(v=>new PrivateMeshVertexEdit(I(v,"index"),Vec(v,"position"),Vec(v,"color"))).ToArray();
            var states=op.GetProperty("states").EnumerateArray().Select(v=>new PrivateMeshStateEdit(I(v,"pass"),S(v,"parameter"),v.GetProperty("value").GetUInt32())).ToArray();
            Need(states.All(s=>target.EditableStates.Any(t=>t.Pass==s.Pass&&t.Parameter==s.Parameter&&s.Value<=t.Maximum)),"fixture editable material states");
            var step=original.BuildResourceBrowserMeshStep(sdf,page,obj,name,resource,verts,states);
            using(var parsed=JsonDocument.Parse(step)){
                var actual=parsed.RootElement.GetProperty("meshForkEditV541");var actualVerts=actual.GetProperty("vertices").EnumerateArray().ToArray();
                for(int i=0;i<verts.Length;i++){Need(actualVerts[i].TryGetProperty("position",out _)==(verts[i].Position!=null),"optional position omission");Need(actualVerts[i].TryGetProperty("color",out _)==(verts[i].Color!=null),"optional color omission");}
            }
            var built=original.AppendManagedJournal(step);Need(built.Sha256==S(row,"outputSha")&&original.ReplayProjectJournal(built.Journal).Bytes.SequenceEqual(built.Bytes),"independent digest and replay");
            var final=Package.Parse(built.Bytes);var info=final.InspectMeshResourceForkV540(I(row,"newSdf"),page,obj,name);Need(info.Model==S(row,"model")&&info.Material==S(row,"material"),"private identities");
            Reject(()=>final.ReadResourceBrowserMeshTarget(I(row,"newSdf"),page,obj,name));
            var emptyV=Array.Empty<PrivateMeshVertexEdit>();var emptyS=Array.Empty<PrivateMeshStateEdit>();
            Reject(()=>original.BuildResourceBrowserMeshStep(sdf,page,obj,name,resource,emptyV,emptyS));
            Reject(()=>original.BuildResourceBrowserMeshStep(sdf,page,obj,name,resource,new[]{new PrivateMeshVertexEdit(-1,null,new float[]{1,1,1,1})},emptyS));
            Reject(()=>original.BuildResourceBrowserMeshStep(sdf,page,obj,name,resource,emptyV,new[]{new PrivateMeshStateEdit(0,"rs_stencilref",1)}));
            Reject(()=>original.BuildResourceBrowserMeshStep(sdf,page,obj,name,"invalid name",emptyV,emptyS,true));
            Reject(()=>original.BuildResourceBrowserMeshStep(sdf,page,obj,name,resource,verts,states,true));
            if(S(row,"case")=="combined"){
                var forkStep=original.BuildResourceBrowserMeshStep(sdf,page,obj,name,resource,emptyV,emptyS,true);
                Need(original.AppendManagedJournal(forkStep).Sha256==S(row,"forkSha"),"fork-only digest");
                var s=target.EditableStates.First();Reject(()=>original.BuildResourceBrowserMeshStep(sdf,page,obj,name,resource,emptyV,new[]{new PrivateMeshStateEdit(s.Pass,s.Parameter,s.Maximum+1)}));
                Reject(()=>original.BuildResourceBrowserMeshStep(sdf,page,obj,name,resource,new[]{verts[0],verts[0]},emptyS));
                // Bounds/winding remain final compiler checks, not caller assertions.
                var bad=original.BuildResourceBrowserMeshStep(sdf,page,obj,name,resource,new[]{new PrivateMeshVertexEdit(0,new float[]{1000000,1000000},null)},emptyS);
                Reject(()=>original.AppendManagedJournal(bad));Need(original.Sha256==S(row,"sourceSha"),"failed transaction preserves source");
            }
            Console.WriteLine("PASS resource browser mesh "+S(row,"case")+" reference, journal replay, private identities, and rejection cases");
        }
    }
}
