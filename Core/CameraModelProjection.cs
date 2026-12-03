namespace DSF.MenusMaster.Core;

// A diagnostic-only indexed 3D path. Never a PreparedDraw: the native model
// matrix, technique selection, depth/culling and runtime substitution remain open.
public sealed record CameraModelMaterialEvidence(string EffectSha,string TextureUid,string TextureSha,int TextureWidth,int TextureHeight,string TextureFormat,bool OpaqueWhite,uint[] TechniqueWords,MaterialPass[] Passes,ShaderProgramMetadata[] Programs);
public sealed record CameraModelProjectionAudit(CameraModelEvidence Model,int Zone,int Camera,double[] CameraValues,double[] CameraWorld,double[] ModelWorld,double[] CandidateMatrix,double[][] ClipCoordinates,int[] OutsidePlaneCounts,int SourceTriangles,PreparedVertex[] CandidateVertices,CameraModelMaterialEvidence Material){
    public int CandidateTriangles=>CandidateVertices.Length/3;
}

public static class CameraIndexedGeometry {
    // Clip homogeneous coordinates before divide, retaining UV and color. The
    // sprite Quad implementation is intentionally untouched for parity.
    public static double Plane(double[] v,int n)=>n switch{0=>v[3]+v[0],1=>v[3]-v[0],2=>v[3]+v[1],3=>v[3]-v[1],4=>v[2],5=>v[3]-v[2],6=>v[3]-1e-6,_=>throw new ArgumentOutOfRangeException(nameof(n))};
    public static double[][] ClipCoordinates(CameraModelVertex[] vertices,double[] matrix){
        if(matrix.Length!=16||matrix.Any(v=>!double.IsFinite(v))||vertices.Length>4096||vertices.Any(v=>v.Position.Length!=4||v.Position[3]!=1||v.Position.Any(x=>!double.IsFinite(x))||v.Uv.Length!=2||v.Uv.Any(x=>!double.IsFinite(x))))throw new InvalidDataException("Invalid indexed camera input");
        var result=vertices.Select(v=>RenderMatrix3D.Vector(matrix,v.Position)).ToArray();if(result.Any(v=>v.Any(x=>!double.IsFinite(x))))throw new InvalidDataException("Nonfinite indexed clip coordinates");return result;
    }
    public static PreparedVertex[] Clip(CameraModelVertex[] vertices,int[] indices,double[] matrix,int width,int height){
        if(width<=0||height<=0||width>8192||height>8192||indices.Length%3!=0||indices.Length>32768||indices.Any(i=>i<0||i>=vertices.Length))throw new InvalidDataException("Invalid indexed camera topology or viewport");
        var coords=ClipCoordinates(vertices,matrix);var attributes=vertices.Select((v,i)=>coords[i].Concat(v.Uv).Concat(new[]{(v.PackedColor>>16&255)/255d,(v.PackedColor>>8&255)/255d,(v.PackedColor&255)/255d,(v.PackedColor>>24)/255d}).ToArray()).ToArray();
        uint Byte(double x)=>(uint)Math.Clamp(Math.Floor(x*255+.5),0,255);
        PreparedVertex Screen(double[] v)=>new((v[0]/v[3]+1)*width/2,(1-v[1]/v[3])*height/2,v[4],v[5],(Byte(v[9])<<24)|(Byte(v[6])<<16)|(Byte(v[7])<<8)|Byte(v[8]),v[2]/v[3],1/v[3]);
        var output=new List<PreparedVertex>();
        for(int i=0;i<indices.Length;i+=3){var poly=new List<double[]>{attributes[indices[i]],attributes[indices[i+1]],attributes[indices[i+2]]};
            for(int plane=0;plane<7&&poly.Count>0;plane++){var next=new List<double[]>();for(int j=0;j<poly.Count;j++){var a=poly[j];var b=poly[(j+1)%poly.Count];double da=Plane(a,plane),db=Plane(b,plane);if(da>=0)next.Add(a);if((da>=0)!=(db>=0)){double t=da/(da-db);next.Add(a.Select((x,k)=>x+t*(b[k]-x)).ToArray());}}poly=next;}
            for(int k=1;k+1<poly.Count;k++){output.Add(Screen(poly[0]));output.Add(Screen(poly[k]));output.Add(Screen(poly[k+1]));}
            if(output.Count>400000)throw new InvalidDataException("Indexed camera vertex budget");
        }return output.ToArray();
    }
}

public sealed partial class Package {
    const string BoxReferenceEffect="4af6eaab64000000", BoxReferenceTexture="0012218e51b2c428";
    CameraModelMaterialEvidence ReadCameraModelMaterial(CameraModelEvidence model){
        var group=Directory.ToLookup(e=>e.Parent);var id=Directory.Single(e=>e.Tag=="GPCI"&&e.Length==8&&Hex(e.Offset,8)==BoxReferenceEffect);var effect=Directory.Single(e=>e.Tag=="GPCH"&&e.Offset==id.Parent);string sha=ResourceSha(effect.Offset,effect.Length);
        string expected=Sha256 switch{
            "ccd5f0e459bf34260172916e2062d7479dde404e114e06359c53477e97e4e8b2"=>"3407438244b870c76c1926b6807aaffcd0dc2f86e8df32ea533c03b1f313e4eb",
            "8d33fcb803934b962b393e049ae1b65caa611e88ee57d883d4370f239f06e7a3"=>"2ee1c97ae658b198cca349dd499c4f556d07b9bd61cb02590873a4989909c388",
            "3be7fc3c08c85b607881e557f3a41e7c1756a4f9e72e597c36cd6285e08bf527"=>"06d3208c65ede263b18b9a186d35160a56ef8bbd85c905723495ea601ed61ad5",_=>""};
        Need(sha==expected,"Camera model effect chunk authentication");
        var gpvd=group[effect.Offset].Single(e=>e.Tag=="GPVD");Need(Hex(gpvd.Offset,gpvd.Length)==model.Declaration,"Camera model/effect vertex declaration parity");
        var gpts=group[effect.Offset].Single(e=>e.Tag=="GPTS");var us=group[effect.Offset].Single(e=>e.Tag=="GPUS");
        var ps=ReadProgramMetadata(effect.Offset+4132,us.Offset+us.Length);var vs=ReadProgramMetadata(effect.Offset+5048,us.Offset+us.Length);
        Need(ps!=null&&vs!=null&&ps.Stage=="PS"&&vs.Stage=="VS"&&ps.Bytes==892&&vs.Bytes==1100&&ps.Sha=="49ba18cf74d0b766589465ef3ba4c758545c6270d7519dc50a25c205b41f698b"&&vs.Sha=="c31f4c951a4cfc78b63a2be28e269bddaa3bb2ffc6ca9be96d7b3faed6246a4c","Camera model shader authentication");
        Need(ps.Constants.Any(c=>c.Name=="g_samDiffuseMap"&&c.RegisterSet==3&&c.Register==0&&c.Count==1)&&ps.Constants.Any(c=>c.Name=="g_vec4TintColour1_Alpha"&&c.RegisterSet==2&&c.Register==0&&c.Count==1)&&vs.Constants.Any(c=>c.Name=="g_ObjectToScreen"&&c.RegisterSet==2&&c.Register==0&&c.Count==4),"Camera model shader registers");
        var material=ReadMaterialCatalog().Single(m=>m.Uid==model.MaterialUid);var passes=material.Passes.ToArray();
        foreach(var pass in passes){Need(pass.Effect==BoxReferenceEffect&&pass.Parameters.Count==4,"Boxmap material pass shape");
            bool Param(string name,uint type,uint[] words)=>pass.Parameters.Count(p=>p.Name==name&&p.Type==type&&p.Words.SequenceEqual(words))==1;
            Need(Param("g_texDiffuseMap",9,new uint[]{2384531968,683979345,0,0})&&Param("g_vec4TintColour1_Alpha",3,Enumerable.Repeat(0x3f800000u,4).ToArray())&&Param("SortBias",10,new uint[4])&&Param("SortMode",10,new uint[4]),"Boxmap material parameters");}
        var tex=Textures.Single(t=>t.Uid==BoxReferenceTexture);string texSha=ResourceSha(tex.Offset,tex.Length);
        Need(tex.Width==4&&tex.Height==4&&tex.FourCC=="DXT5"&&tex.Length==144&&texSha=="eefe05e7bafa08cc5bc5121df04b8d602570127b6790811c57f12a2dc1503749"&&Hex(tex.Offset+128,16)=="ffff000000000000ffff000000000000","Boxmap opaque white texture");
        return new(sha,tex.Uid,texSha,tex.Width,tex.Height,tex.FourCC,true,ResourceWords(gpts.Offset,gpts.Length/4),passes,new[]{ps,vs});
    }

    /// <summary>Exact stock model resources, evaluated under the existing sprite-camera convention only. Not a native visibility or rendering claim.</summary>
    public IReadOnlyList<CameraModelProjectionAudit> ReadCameraModelProjection(int sdf,int page,int width=1280,int height=720){
        var models=ReadCameraModelEvidence(sdf,page);if(models.Count==0)return Array.Empty<CameraModelProjectionAudit>();
        Need(width>0&&height>0&&width<=8192&&height<=8192,"Model preview viewport bounds");var m=models.Single();var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page&&x.Version==173);var g=RenderGraph(sdf);
        var zone=p.Objects.Single(x=>x.Class=="CObjectZone3D"&&g.Ptr(x.Offset+0xe8)!=null);var camera=p.Objects.Single(x=>x.Class=="CObjectCamera");int z=zone.Offset,c=camera.Offset;
        int[] List(int slot){int storage=RequiredPtr(g,RequiredPtr(g,z+slot)+8);var nodes=GraphChain(g,g.Ptr(storage+4),4,16).ToArray();Need(g.Ptr(storage+12)==(nodes.Length==0?(int?)null:nodes[^1]),"Model zone list tail");return nodes.Select(n=>{Need(g.Classes.GetValueOrDefault(n)=="CObjectList::CNodeRef","Model zone member class");return RequiredPtr(g,n+8);}).ToArray();}
        Need(g.Ptr(z+0xe8)==c&&g.Word(z+0x118)==1&&List(0xd8).SequenceEqual(new[]{c})&&List(0xdc).Length==0&&List(0xe0).SequenceEqual(new[]{m.Object})&&List(0xe4).Length==0,"Model camera authored membership");
        var objects=p.Objects.Where(IsCameraObject).Select(o=>ReadCameraObject(g,o)).ToArray();Need(objects.Length==2&&objects.All(o=>o.Parent==null&&o.Bypass&&!o.Constraint&&o.Inheritance==0x777&&o.Profile==0),"Bounded root model and camera pose");
        var cam=objects.Single(o=>o.Offset==c);Need(cam.Projection==0&&cam.Camera is {Length:5}&&cam.Camera.SequenceEqual(new double[]{20,(double)2.4434609413146973f,1,1,2000}),"Model camera parameters");
        var worlds=RenderMatrix3D.Worlds(objects);Need(worlds.Values.All(w=>!w.RelativePending),"Unresolved model pose");var cw=worlds[c].World;var mw=worlds[m.Object].World;
        var vp=RenderMatrix3D.Mul4(RenderMatrix3D.Projection(cam.Camera!,width,height),RenderMatrix3D.View(RenderMatrix3D.Convert(cw,true)));var matrix=RenderMatrix3D.Mul4(vp,RenderMatrix3D.Convert(mw));
        var clips=CameraIndexedGeometry.ClipCoordinates(m.Vertices,matrix);var counts=Enumerable.Range(0,7).Select(i=>clips.Count(v=>CameraIndexedGeometry.Plane(v,i)<0)).ToArray();var candidate=CameraIndexedGeometry.Clip(m.Vertices,m.Indices,matrix,width,height);
        return new[]{new CameraModelProjectionAudit(m,z,c,cam.Camera!,cw,mw,matrix,clips,counts,m.Indices.Length/3,candidate,ReadCameraModelMaterial(m))};
    }
}
