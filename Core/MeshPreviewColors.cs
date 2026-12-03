using System.Security.Cryptography;

namespace DSF.MenusMaster.Core;

// Stock Online voice-chat meshes contain two slightly overshooting alpha
// words. Preserve those exact Float32 values (not per-vertex clamping), but
// never relax the general color range or material/shader authentication.
public static class MeshPreviewColors {
    static readonly IReadOnlyDictionary<string,(int Vertices,int Indices,string Sha)> Stock=new Dictionary<string,(int,int,string)>(StringComparer.Ordinal){
        ["6012c9a344d3e829"]=(181,882,"a23f3e6747fdc11b2aeb4a8881719455d1cda0ebf02ac0ca046123b887b989fe"),
        ["6012c9df60aaec29"]=(181,882,"02d2c3cde75b8f3e610915721b0bb51f7c21fd3885420dec06fbb6edfd820282"),
        ["a01260becfadb82a"]=(133,702,"fa39445f234e1a0685130d4088174d6b5f6ba9b6829f94b66178198e9ae0c226")
    };
    public static bool Eligible(MeshData mesh){
        if(mesh.Vertices.Length==0||mesh.Vertices.Any(v=>v.Length!=6||v.Any(c=>!double.IsFinite(c))))return false;
        if(mesh.Vertices.All(v=>v.Skip(2).All(c=>c>=0&&c<=1)))return true;
        if(mesh.Material!="00123cee4e9a5e26"||!Stock.TryGetValue(mesh.Uid,out var profile)||mesh.Vertices.Length!=profile.Vertices||mesh.Indices.Length!=profile.Indices)return false;
        if(mesh.Vertices.Any(v=>v.Take(2).Any(c=>Math.Abs(c)>1e7)||v.Skip(2).Take(3).Any(c=>c<0||c>1)||v[5]<0||v[5]>1.001)||mesh.Indices.Any(i=>i<0||i>=mesh.Vertices.Length))return false;
        // BinaryWriter writes little-endian Float32 and UInt16. ReadMesh
        // promotes exact Float32s to doubles without changing their bits.
        using var buffer=new MemoryStream();using(var writer=new BinaryWriter(buffer,System.Text.Encoding.UTF8,true)){foreach(var v in mesh.Vertices)foreach(double c in v){float f=(float)c;if((double)f!=c)return false;writer.Write(f);}foreach(int i in mesh.Indices)writer.Write((ushort)i);}
        return Convert.ToHexString(SHA256.HashData(buffer.GetBuffer().AsSpan(0,checked((int)buffer.Length)))).Equals(profile.Sha,StringComparison.OrdinalIgnoreCase);
    }
}
