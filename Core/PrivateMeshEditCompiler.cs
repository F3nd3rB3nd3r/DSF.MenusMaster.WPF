namespace DSF.MenusMaster.Core;

public sealed record PrivateMeshVertexEdit(int Index,float[]? Position,float[]? Color);
public sealed record PrivateMeshStateEdit(int Pass,string Parameter,uint Value);

public sealed partial class Package {
    // Only existing, decoded integer overrides. Stencil-writing passes and
    // unknown fields are protected; no new native GPU authentication is granted.
    private static bool MeshEditStateValue(string name,uint value)=>name switch {
        "rs_cullmode"=>value<=2,"rs_alphafunc"=>value<=7,"rs_alpharef"=>value<=65535,
        "rs_alphablendenable"=>value<=1,_=>false
    };
    public byte[] CompileMeshForkEditV541(int sdf,int page,int obj,string name,string resourceName,IReadOnlyList<PrivateMeshVertexEdit> vertices,IReadOnlyList<PrivateMeshStateEdit> states){
        Need(CanCompile,"Authenticated original or replay-verified session required");
        Need(vertices.Count<=1024&&states.Count<=16&&vertices.Count+states.Count>0,"Private mesh edit count");
        var source=PlanMeshFork(sdf,page,obj,name);var originalMesh=source.Mesh;
        var expected=originalMesh.Vertices.Select(v=>(double[])v.Clone()).ToArray();var used=originalMesh.Indices.ToHashSet();var seen=new HashSet<int>();
        foreach(var edit in vertices){
            Need(edit.Index>=0&&edit.Index<expected.Length&&used.Contains(edit.Index)&&seen.Add(edit.Index),"Duplicate or unreferenced vertex index");
            Need(edit.Position!=null||edit.Color!=null,"Empty vertex edit");
            if(edit.Position is { } pos){Need(pos.Length==2&&pos.All(v=>float.IsFinite(v)&&Math.Abs(v)<=1e7),"Invalid vertex position");for(int i=0;i<2;i++)expected[edit.Index][i]=pos[i];}
            if(edit.Color is { } rgba){Need(rgba.Length==4&&rgba.All(v=>float.IsFinite(v)&&v>=0&&v<=1),"Invalid vertex RGBA");for(int i=0;i<4;i++)expected[edit.Index][i+2]=rgba[i];}
        }
        double[] bounds={expected.Min(v=>v[0]),expected.Min(v=>v[1]),expected.Max(v=>v[0]),expected.Max(v=>v[1])};
        Need(bounds.SequenceEqual(originalMesh.Bounds),"Vertex edits must preserve original model bounds");
        static double Area(double[][] v,int a,int b,int c)=>(v[b][0]-v[a][0])*(v[c][1]-v[a][1])-(v[b][1]-v[a][1])*(v[c][0]-v[a][0]);
        for(int i=0;i<originalMesh.Indices.Length;i+=3){int a=originalMesh.Indices[i],b=originalMesh.Indices[i+1],c=originalMesh.Indices[i+2];if(!seen.Contains(a)&&!seen.Contains(b)&&!seen.Contains(c))continue;double old=Area(originalMesh.Vertices,a,b,c),now=Area(expected,a,b,c);Need(old==0?now==0:Math.Sign(old)==Math.Sign(now)&&Math.Abs(now)>=Math.Abs(old)*.01,"Vertex edit changes winding or collapses a triangle");}
        var oldMaterial=ReadMaterialCatalog().Single(m=>m.Uid==originalMesh.Material);var stateKeys=new HashSet<(int,string)>();
        foreach(var edit in states){
            Need(edit.Pass>=0&&edit.Pass<oldMaterial.Passes.Count&&stateKeys.Add((edit.Pass,edit.Parameter))&&MeshEditStateValue(edit.Parameter,edit.Value),"Unsupported or duplicate material state edit");
            var pass=oldMaterial.Passes[edit.Pass];Need(pass.Technique is 0x4e7019c2u or 0x6814338eu,"Stencil write or unknown material pass protected");
            var plan=GuiMaterialState.Inspect(pass);Need(plan.CandidateD3DStates!=null&&plan.Unresolved.Length==0&&plan.Overrides.ContainsKey(edit.Parameter),"Material parameter must be an existing decoded override");
        }
        foreach(var group in states.GroupBy(e=>e.Pass)){var plan=GuiMaterialState.Inspect(oldMaterial.Passes[group.Key]);var merged=plan.CandidateDefaults.ToDictionary(t=>t.Key,t=>t.Value,StringComparer.Ordinal);foreach(var edit in group)merged[edit.Parameter]=edit.Value;Need(GuiMaterialState.TranslateCandidate(merged)!=null,"Invalid resulting material state");}
        // Fresh fork is the ownership proof. No in-place edits on arbitrary
        // private-looking UIDs or caller-provided binary offsets are accepted.
        int block=Blocks.FindIndex(b=>b.Sdf==sdf);var fork=Parse(CompileMeshResourceForkV540(sdf,page,obj,name,resourceName));int targetSdf=fork.Blocks[block].Sdf;
        var target=fork.PlanMeshFork(targetSdf,page,obj,name);var catalog=fork.ReadMeshCatalog();var profile=catalog[target.Uid]!;var originalProfile=catalog[source.Uid]!;
        Need(target.Name==resourceName&&target.Uid!=source.Uid&&target.Mesh.Material!=originalMesh.Material&&profile.VertexOffset!=originalProfile.VertexOffset&&profile.IndexOffset!=originalProfile.IndexOffset,"Private mesh edit ownership mismatch");
        Need(catalog.Values.Count(p=>p?.VertexOffset==profile.VertexOffset)==1&&catalog.Values.Count(p=>p?.IndexOffset==profile.IndexOffset)==1&&catalog.Values.Count(p=>p?.Material==target.Mesh.Material)==1,"Private pool or material has another model consumer");
        var vertexLeaf=fork.Directory.Single(e=>e.Tag=="VXDT"&&e.Offset==profile.VertexOffset);var newMaterial=fork.ReadMaterialCatalog().Single(m=>m.Uid==target.Mesh.Material);Need(newMaterial.Passes.Count==oldMaterial.Passes.Count,"Private material pass inventory");
        var output=(byte[])fork.data.Clone();var writes=new SortedDictionary<int,uint>();
        void Write(int a,uint word){Need(a>=0&&a<=output.Length-4&&!writes.ContainsKey(a),"Overlapping mesh edit word");if(ReadWord(output,a)==word)return;writes.Add(a,word);PutWord(output,a,word);}
        foreach(var edit in vertices){int a=checked(profile.VertexOffset+24*(profile.Base+edit.Index));Need(a>=vertexLeaf.Offset&&a<=vertexLeaf.Offset+vertexLeaf.Length-24,"Private vertex extent");if(edit.Position!=null)for(int j=0;j<2;j++)Write(a+4*j,unchecked((uint)BitConverter.SingleToInt32Bits(edit.Position[j])));if(edit.Color!=null)for(int j=0;j<4;j++)Write(a+8+4*j,unchecked((uint)BitConverter.SingleToInt32Bits(edit.Color[j])));}
        foreach(var edit in states){var pass=newMaterial.Passes[edit.Pass];var oldPass=oldMaterial.Passes[edit.Pass];Need(pass.Technique==oldPass.Technique&&pass.Effect==oldPass.Effect,"Private material pass identity");var parameters=fork.Directory.Where(e=>e.Parent==pass.Offset&&e.Tag=="MARP").ToArray();int index=Enumerable.Range(0,pass.Parameters.Count).Single(i=>pass.Parameters[i].Name==edit.Parameter);var parameter=pass.Parameters[index];Need(parameters.Length==pass.Parameters.Count&&parameters[index].Length==52&&parameter.Type==11&&parameter.Words.Length==4&&parameter.Words[0]==0&&parameter.Words[2]==0&&parameter.Words[3]==0,"Private material parameter layout");Write(parameters[index].Offset+36,edit.Value);}
        Need(writes.Count>0,"Private mesh edit made no change");
        // Byte comparison outside the explicitly validated payload words.
        int cursor=0;foreach(int a in writes.Keys){Need(fork.data.AsSpan(cursor,a-cursor).SequenceEqual(output.AsSpan(cursor,a-cursor)),"Unexpected private mesh edit bytes");cursor=a+4;}Need(fork.data.AsSpan(cursor).SequenceEqual(output.AsSpan(cursor)),"Unexpected private mesh edit tail");
        var final=Parse(output);var edited=final.ReadMesh(target.Uid);Need(edited!=null&&edited.Vertices.Length==expected.Length&&edited.Vertices.Zip(expected,(a,b)=>a.SequenceEqual(b)).All(t=>t)&&edited.Indices.SequenceEqual(originalMesh.Indices)&&edited.Bounds.SequenceEqual(originalMesh.Bounds),"Private geometry reparse mismatch");var retained=final.ReadMesh(source.Uid);Need(retained!=null&&retained.Vertices.Zip(originalMesh.Vertices,(a,b)=>a.SequenceEqual(b)).All(t=>t)&&retained.Vertices.Length==originalMesh.Vertices.Length&&retained.Indices.SequenceEqual(originalMesh.Indices),"Original geometry changed");
        var editedMaterial=final.ReadMaterialCatalog().Single(m=>m.Uid==target.Mesh.Material);foreach(var edit in states){var pass=editedMaterial.Passes[edit.Pass];var param=pass.Parameters.Single(p=>p.Name==edit.Parameter);var plan=GuiMaterialState.Inspect(pass);Need(param.Words[1]==edit.Value&&plan.CandidateD3DStates!=null&&plan.Overrides[edit.Parameter]==edit.Value,"Private material reparse mismatch");}
        var originalAuth=ReadMeshMaterialCandidates();var finalAuth=final.ReadMeshMaterialCandidates();Need(originalAuth.SetEquals(finalAuth)&&!finalAuth.Contains(target.Mesh.Material),"GPU material authentication changed");return output;
    }
}
