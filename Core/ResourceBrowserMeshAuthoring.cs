using System.Text.Json;

namespace DSF.MenusMaster.Core;

public sealed record ResourceBrowserMeshState(int Pass,string Parameter,uint Value,uint Maximum);
public sealed record ResourceBrowserMeshTarget(MeshForkInfo Binding,MeshData Geometry,RenderMaterial Material,ResourceBrowserMeshState[] EditableStates);

public sealed partial class Package {
    // Inspection does not confer journal trust. The compiler independently checks
    // the complete donor layout, ownership, generated identities and output.
    public ResourceBrowserMeshTarget ReadResourceBrowserMeshTarget(int sdf,int page,int obj,string name){
        var info=InspectMeshResourceForkV540(sdf,page,obj,name);
        Need(ReadMeshMaterialCandidates().Contains(info.Material),"Mesh donor material is not an authenticated profile; repeated private forks are not supported");
        var mesh=ReadMesh(info.Model)??throw new InvalidDataException("Mesh geometry unavailable");
        var material=ReadMaterialCatalog().Single(m=>m.Uid==info.Material);
        var states=new List<ResourceBrowserMeshState>();
        for(int i=0;i<material.Passes.Count;i++){
            var pass=material.Passes[i];if(pass.Technique is not (0x4e7019c2u or 0x6814338eu))continue;
            var plan=GuiMaterialState.Inspect(pass);if(plan.CandidateD3DStates==null||plan.Unresolved.Length!=0)continue;
            foreach(var pair in plan.Overrides.OrderBy(x=>x.Key,StringComparer.Ordinal)){
                uint? max=pair.Key switch{"rs_cullmode"=>2u,"rs_alphafunc"=>7u,"rs_alpharef"=>65535u,"rs_alphablendenable"=>1u,_=>null};
                if(max is uint limit&&MeshEditStateValue(pair.Key,pair.Value))states.Add(new(i,pair.Key,pair.Value,limit));
            }
        }
        return new(info,mesh,material,states.ToArray());
    }
    public string BuildResourceBrowserMeshStep(int sdf,int page,int obj,string name,string resourceName,IReadOnlyList<PrivateMeshVertexEdit> vertices,IReadOnlyList<PrivateMeshStateEdit> states,bool forkOnly=false){
        ValidateNewPageName(resourceName);
        var target=ReadResourceBrowserMeshTarget(sdf,page,obj,name);
        Need(vertices.Count<=1024&&states.Count<=16,"Private mesh edit count");
        if(forkOnly){Need(vertices.Count==0&&states.Count==0,"Fork-only cannot discard staged edits");return JsonSerializer.Serialize(new{meshResourceForkV540=new{sdf,page,@object=obj,name,resourceName}});}
        Need(vertices.Count+states.Count>0,"Stage a vertex or material edit first");
        var referenced=target.Geometry.Indices.ToHashSet();var seen=new HashSet<int>();var rows=new List<Dictionary<string,object>>();
        foreach(var edit in vertices){
            Need(edit.Index>=0&&edit.Index<target.Geometry.Vertices.Length&&referenced.Contains(edit.Index)&&seen.Add(edit.Index),"Duplicate or unreferenced vertex index");
            Need(edit.Position!=null||edit.Color!=null,"Empty vertex edit");
            var row=new Dictionary<string,object>{{"index",edit.Index}};
            if(edit.Position is {} xy){Need(xy.Length==2&&xy.All(v=>float.IsFinite(v)&&Math.Abs(v)<=1e7),"Invalid vertex position");row.Add("position",xy.ToArray());}
            if(edit.Color is {} rgba){Need(rgba.Length==4&&rgba.All(v=>float.IsFinite(v)&&v>=0&&v<=1),"Invalid vertex RGBA");row.Add("color",rgba.ToArray());}
            rows.Add(row);
        }
        var keys=new HashSet<(int,string)>();foreach(var edit in states){
            Need(keys.Add((edit.Pass,edit.Parameter))&&target.EditableStates.Any(s=>s.Pass==edit.Pass&&s.Parameter==edit.Parameter&&edit.Value<=s.Maximum),"Protected, invalid or duplicate material state");
        }
        // Missing optional vertex fields must be omitted, not encoded as null.
        // Preserve the established v0.54.1 journal schema verbatim.
        return JsonSerializer.Serialize(new{meshForkEditV541=new{sdf,page,@object=obj,name,resourceName,vertices=rows,states=states.Select(s=>new{pass=s.Pass,parameter=s.Parameter,value=s.Value}).ToArray()}});
    }
}
