using System.Buffers.Binary;
namespace DSF.MenusMaster.Core;

// Diagnostic payload, never implicitly dispatched through the 2D material renderer.
public sealed record CameraModelVertex(double[] Position,uint PackedColor,double[] Uv);
public sealed record CameraModelPass(uint Technique,string Effect,string PassSha);
public sealed record CameraModelEvidence(int Object,string Name,string ResourceName,string ModelUid,string MaterialUid,string MaterialName,string Declaration,string VertexHash,string IndexHash,CameraModelVertex[] Vertices,int[] Indices,CameraModelPass[] Passes);
public sealed partial class Package {
    const string BoxReferenceModel="001221b8dbb3c428", BoxReferenceMaterial="0012218fd8b2c428";
    const string BoxReferenceDecl="03000000000000000400000008000000b3a1fefb130000000400000006000000dd0cd35908000000020000000800000072ecde90";
    public IReadOnlyList<CameraModelEvidence> ReadCameraModelEvidence(int sdf,int page){
        var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page&&x.Version==173);
        // Bounded exact retail identities. A matching UID by itself is not enough.
        int expectedObject=(Sha256,sdf,page) switch {
            ("ccd5f0e459bf34260172916e2062d7479dde404e114e06359c53477e97e4e8b2",5906464,4105020)=>3243972,
            ("8d33fcb803934b962b393e049ae1b65caa611e88ee57d883d4370f239f06e7a3",8441888,4103048)=>3242316,
            ("8d33fcb803934b962b393e049ae1b65caa611e88ee57d883d4370f239f06e7a3",20705312,3657856)=>2779556,
            ("3be7fc3c08c85b607881e557f3a41e7c1756a4f9e72e597c36cd6285e08bf527",7712800,4103048)=>3242316,
            _=>-1
        };
        if(expectedObject<0)return Array.Empty<CameraModelEvidence>();
        var g=RenderGraph(sdf);var o=p.Objects.Single(x=>x.Offset==expectedObject);Need(o.Class=="CObject3D"&&o.Name=="Dummy_Vehicle","Camera model object identity");
        int node=RequiredPtr(g,o.Offset+0x104),res=RequiredPtr(g,node+0x1c),model=RequiredPtr(g,res+0x10);
        Need(g.Classes.GetValueOrDefault(node)=="IResNode"&&g.Classes.GetValueOrDefault(res)=="CResMesh3D"&&model<=g.Size-16&&Hex(g.Start+model+8,8)==BoxReferenceModel&&g.Name(RequiredPtr(g,node+4))=="box_ref","Camera model resource identity");
        var m=ReadMeshCatalog().GetValueOrDefault(BoxReferenceModel);Need(m!=null&&m.Material==BoxReferenceMaterial&&m.Stride==16&&!m.Supported&&m.VertexCount==20&&m.Count==36,"Packed camera model profile");
        var payload=Directory.Single(e=>e.Tag=="VXDT"&&e.Offset==m!.VertexOffset);var decl=Directory.Single(e=>e.Parent==payload.Parent&&e.Tag=="VDCL");Need(Hex(decl.Offset,decl.Length)==BoxReferenceDecl,"Packed camera declaration");
        int va=checked(m!.VertexOffset+16*m.Base),ia=checked(m.IndexOffset+2*m.First);string vs=ResourceSha(va,320),isig=ResourceSha(ia,72);
        Need(vs=="ccfcd358d215d0244a5b476a151baa16de35e07c26e6551ee8bc852cfb6cd852"&&isig=="c7b69c5dd86fed747de55583995fd723b446e4338cddaede6916f04bf683680d","Packed camera payload authentication");
        ushort Word16(int a)=>BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(a,2));double HalfAt(int a)=>(double)BitConverter.UInt16BitsToHalf(Word16(a));
        var verts=Enumerable.Range(0,20).Select(i=>{int a=va+i*16;return new CameraModelVertex(Enumerable.Range(0,4).Select(k=>HalfAt(a+2*k)).ToArray(),U(a+8),new[]{HalfAt(a+12),HalfAt(a+14)});}).ToArray();
        var indices=Enumerable.Range(0,36).Select(i=>(int)Word16(ia+2*i)).ToArray();Need(indices.All(i=>i>=0&&i<verts.Length)&&verts.All(v=>v.Position.All(double.IsFinite)&&v.Position[3]==1&&v.Uv.All(x=>double.IsFinite(x)&&x>=0&&x<=1)),"Packed camera vertex bounds");
        var material=ReadMaterialCatalog().Single(x=>x.Uid==BoxReferenceMaterial);var passes=material.Passes.Select(x=>{var chunk=Directory.Single(e=>e.Tag=="MARC"&&e.Offset==x.Offset);return new CameraModelPass(x.Technique,x.Effect,ResourceSha(chunk.Offset,chunk.Length));}).ToArray();
        Need(passes.Length==2&&passes[0].PassSha=="b7eb2754d0d8d428f551b8dbeb8122b84640a77e8b380ccb1bae16bc7580febe"&&passes[1].PassSha=="d4dd530d9f0ea56f8d0d5c17d1131df3492e435ccc57ec4e10a195641c637d19","Packed camera material authentication");
        return new[]{new CameraModelEvidence(o.Offset,o.Name,"box_ref",BoxReferenceModel,BoxReferenceMaterial,material.Name,BoxReferenceDecl,vs,isig,verts,indices,passes)};
    }
}
