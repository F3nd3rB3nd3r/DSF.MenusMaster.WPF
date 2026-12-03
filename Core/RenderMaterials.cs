using System.Text;
namespace DSF.MenusMaster.Core;

// Read-only serialized material records. Raw parameter words are retained; they
// are not blindly converted into D3D render states or scheduled as extra draws.
public sealed record MaterialParameter(string Name,uint Type,uint[] Words);
public sealed record MaterialPass(int Offset,uint Technique,string Effect,uint[] Header,IReadOnlyList<MaterialParameter> Parameters);
public sealed record RenderMaterial(string Uid,string Name,int Offset,IReadOnlyList<MaterialPass> Passes);
public sealed record PreparedMeshVertex(double X,double Y,double R,double G,double B,double A);
public sealed record PreparedMeshShader(string Effect,string Material,int Mode,double[] Tint,PreparedMeshVertex[] Vertices);
public sealed partial class Package {
    public const string MeshEffect="3d53b8e264000000";
    public const string FilmMeshEffect="ae7b78d364000000";
    sealed record VerifiedEffectProfile(string Uid,string Sha,int Length,int Pixel,int Vertex);
    sealed record VerifiedMaterialProfile(string Uid,string Sha,int Length,string[] Effects);
    sealed record VerifiedMeshProfileTable(VerifiedEffectProfile[] Effects,VerifiedMaterialProfile[] Materials);
    static readonly Lazy<VerifiedMeshProfileTable> MeshProfiles=new(()=>{
        using var stream=typeof(Package).Assembly.GetManifestResourceStream("DSF.MenusMaster.Core.VerifiedMeshProfiles.json")??throw new InvalidDataException("Missing verified mesh profile table");
        return System.Text.Json.JsonSerializer.Deserialize<VerifiedMeshProfileTable>(stream,new System.Text.Json.JsonSerializerOptions{PropertyNameCaseInsensitive=true})??throw new InvalidDataException("Invalid verified mesh profile table");
    });
    // Authenticate original GPU resource chunks independently from SDF edits.
    // No executable shader code is accepted solely on the basis of its UID.
    Dictionary<string,(Entry Chunk,VerifiedEffectProfile Profile)> VerifiedMeshEffectChunks(){
        var groups=Directory.ToLookup(e=>e.Parent);var candidates=new List<(string Uid,Entry Chunk)>();
        foreach(var chunk in Directory.Where(e=>e.Tag=="GPCH")){
            var ids=groups[chunk.Offset].Where(e=>e.Tag=="GPCI"&&e.Length==8).ToArray();if(ids.Length==1)candidates.Add((Hex(ids[0].Offset,8),chunk));
        }
        var result=new Dictionary<string,(Entry,VerifiedEffectProfile)>(StringComparer.Ordinal);
        foreach(var group in candidates.GroupBy(x=>x.Uid,StringComparer.Ordinal)){
            if(group.Count()!=1)continue;var x=group.Single();var possible=MeshProfiles.Value.Effects.Where(r=>r.Uid==x.Uid&&r.Length==x.Chunk.Length).ToArray();if(possible.Length==0)continue;string sha=ResourceSha(x.Chunk.Offset,x.Chunk.Length);var match=possible.SingleOrDefault(r=>r.Sha==sha);if(match!=null)result.Add(x.Uid,(x.Chunk,match));
        }return result;
    }
    public IReadOnlyList<string> ReadAuthenticatedMeshEffectUids()=>VerifiedMeshEffectChunks().Keys.OrderBy(x=>x,StringComparer.Ordinal).ToArray();
    public bool HasAuthenticatedMeshShader=>VerifiedMeshEffectChunks().ContainsKey(MeshEffect);
    public IReadOnlyList<OriginalShader> ReadVerifiedMeshShaders(){
        var effects=VerifiedMeshEffectChunks();Need(effects.TryGetValue(MeshEffect,out var row),"Mesh shader requires authenticated original GPCH resource");
        // Check the alternate pair independently before using it as equivalent
        // bytecode. Native technique dispatch and pass state remain separate.
        foreach(var x in effects.Values){_=ReadShaderRows(new (string uid,string stage,int offset,int size,string sha)[]{
            (x.Profile.Uid,"pixel",x.Chunk.Offset+x.Profile.Pixel,1692,"465dc5e7a8331104e866f88cbac779aa41e7d27395ef7d8c14f50f04a8030456"),
            (x.Profile.Uid,"vertex",x.Chunk.Offset+x.Profile.Vertex,1004,"de0fdbba5dd31467738ba10ef2749e4be6adfbd43d1a322dfad7706180ce241d")});}
        return ReadShaderRows(new (string uid,string stage,int offset,int size,string sha)[]{
            (MeshEffect,"pixel",row.Chunk.Offset+row.Profile.Pixel,1692,"465dc5e7a8331104e866f88cbac779aa41e7d27395ef7d8c14f50f04a8030456"),
            (MeshEffect,"vertex",row.Chunk.Offset+row.Profile.Vertex,1004,"de0fdbba5dd31467738ba10ef2749e4be6adfbd43d1a322dfad7706180ce241d")});
    }
    public IReadOnlyList<RenderMaterial> ReadMaterialCatalog(){
        var groups=Directory.ToLookup(e=>e.Parent);var result=new List<RenderMaterial>();
        string Ascii(int a,int n,bool terminated){Extent(a,n);int end=a;while(end<a+n&&data[end]!=0){Need(data[end]>=32&&data[end]<127,"Material ASCII field");end++;}Need(!terminated||end<a+n,"Unterminated material field");return Encoding.ASCII.GetString(data,a,end-a);}
        foreach(var container in Directory.Where(e=>e.Tag=="MACO")){
            var rows=groups[container.Offset];var head=rows.SingleOrDefault(e=>e.Tag=="MAHE");var name=rows.SingleOrDefault(e=>e.Tag=="MATX");var children=rows.Where(e=>e.Tag=="MARC").ToArray();
            Need(head!=null&&head.Length==16&&name!=null&&name.Length>0&&name.Length<=4096&&children.Length<=64,"Unsupported material header");
            Need(U(head!.Offset+8)==children.Length,"Material pass count");var passes=new List<MaterialPass>();
            foreach(var child in children){var members=groups[child.Offset];var h=members.SingleOrDefault(e=>e.Tag=="MARH");var pars=members.Where(e=>e.Tag=="MARP").ToArray();Need(h!=null&&h.Length==40&&pars.Length<=256,"Unsupported material pass");int a=h!.Offset;Need(U(a+32)==pars.Length,"Material parameter count");var parameters=new List<MaterialParameter>();
                foreach(var par in pars){Need(par.Length==52,"Unsupported material parameter extent");parameters.Add(new(Ascii(par.Offset,32,true),U(par.Offset+48),Enumerable.Range(0,4).Select(i=>U(par.Offset+32+i*4)).ToArray()));}
                passes.Add(new(child.Offset,U(a),Hex(a+16,8),Enumerable.Range(0,10).Select(i=>U(a+4*i)).ToArray(),parameters));}
            result.Add(new(Hex(head.Offset,8),Ascii(name!.Offset,name.Length,false),container.Offset,passes));
        }return result;
    }
    public IReadOnlySet<string> ReadMeshMaterialCandidates(){
        var effects=VerifiedMeshEffectChunks();if(!effects.ContainsKey(MeshEffect))return new HashSet<string>();
        _=ReadVerifiedMeshShaders();var chunks=Directory.Where(e=>e.Tag=="MACO").ToDictionary(e=>e.Offset);var result=new HashSet<string>(StringComparer.Ordinal);
        foreach(var group in ReadMaterialCatalog().GroupBy(m=>m.Uid,StringComparer.Ordinal)){
            if(group.Count()!=1)continue;var m=group.Single();var chunk=chunks[m.Offset];var rows=MeshProfiles.Value.Materials.Where(r=>r.Uid==m.Uid&&r.Length==chunk.Length&&r.Effects.All(effects.ContainsKey)).ToArray();if(rows.Length==0)continue;
            string sha=ResourceSha(chunk.Offset,chunk.Length);if(rows.Any(r=>r.Sha==sha)&&m.Passes.Count>0&&m.Passes.All(p=>effects.ContainsKey(p.Effect)))result.Add(m.Uid);
        }return result;
    }
    public static double[] ShadeMesh(double[] vertex,double[] tint,int mode){
        Need(vertex.Length==4&&tint.Length==4&&mode>=0&&mode<=5&&vertex.All(double.IsFinite)&&tint.All(double.IsFinite),"Invalid mesh color");
        return vertex.Select((x,i)=>Math.Clamp(mode switch{0=>x,1=>x+tint[i],2=>x-tint[i],3=>x*tint[i],4=>(x+tint[i])*.5,_=>tint[i]},0,1)).ToArray();
    }
}
