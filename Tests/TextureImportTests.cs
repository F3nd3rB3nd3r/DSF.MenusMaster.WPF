using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class TextureImportTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("v0.53.0: "+tag);}
    static int I(JsonElement x,string k)=>x.GetProperty(k).GetInt32();
    static string S(JsonElement x,string k)=>x.GetProperty(k).GetString()!;
    static string Sha(byte[] b)=>Convert.ToHexString(SHA256.HashData(b)).ToLowerInvariant();
    static void Reject(Action a){try{a();}catch(InvalidDataException){return;}catch(InvalidOperationException){return;}throw new InvalidDataException("Expected protected import rejection");}
    public static void Run(string resources,string root){
        using var doc=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.53.0-texture-import-reference.json")));var cases=doc.RootElement.EnumerateArray().ToArray();string file=S(cases[0],"file"),path=Path.Combine(resources,file);var original=Package.Open(File.Exists(path)?path:Path.Combine(resources,Regex.Replace(file,@"\(\d+\)","")));Need(original.IsAuthenticatedOriginal&&original.Sha256==S(cases[0],"sourceSha"),"original digest");
        for(int i=0;i<cases.Length;i++){
            var row=cases[i];var step=row.GetProperty("step");var op=step.GetProperty("textureImportV530");int sdf=I(op,"sdf"),page=I(op,"page"),obj=I(op,"object");string name=S(op,"name"),resourceName=S(op,"resourceName"),uid=S(row,"newUid");var dds=Convert.FromBase64String(S(op,"ddsBase64"));var info=Package.InspectImportedDds(dds);Need(info.Format==(i==0?"DXT1":"DXT5")&&Sha(dds)==S(row,"ddsSha"),"DDS profile");
            var before=original.Pages.Single(p=>p.Sdf==sdf&&p.Offset==page);var originalObject=before.Objects.Single(o=>o.Offset==obj&&o.Name==name);string json=i==1?JsonSerializer.Serialize(new{sequence=new[]{new{named=new{block=original.Blocks.FindIndex(b=>b.Sdf==sdf),page=before.Name,op="textureImportV530",@object=name,resourceName,ddsBase64=S(op,"ddsBase64")}}}}):step.GetRawText();
            var built=original.AppendManagedJournal(json);Need(built.Sha256==S(row,"outputSha")&&built.Bytes.Length==I(row,"outputBytes"),"independent digest "+built.Sha256);var final=Package.Parse(built.Bytes);int newSdf=I(row,"newSdf");var after=final.Pages.Single(p=>p.Sdf==newSdf&&p.Offset==page);var changed=after.Objects.Single(o=>o.Offset==obj);var tex=final.Textures.Single(t=>t.Uid==uid);Need(changed.TextureUid==uid&&changed.Uid==originalObject.Uid&&changed.NativeSize!.SequenceEqual(originalObject.NativeSize!)&&changed.Pivot!.SequenceEqual(originalObject.Pivot!)&&final.Textures.Count==I(row,"finalTextures")&&final.ReadTexture(tex).SequenceEqual(dds),"private binding and texture bytes");var appearance=final.ReadSpriteResources(newSdf,page).Single(t=>t.Resource==I(row,"spriteResource"));Need(appearance.Users.Length==1&&appearance.Names.Contains(resourceName)&&appearance.UV.SequenceEqual(new float[]{0,0,1,0,0,1,1,1}),"private sprite and full UVs");Need(original.ReplayProjectJournal(built.Journal).Sha256==built.Sha256,"embedded replay");Console.WriteLine($"PASS {info.Width}x{info.Height} {info.Format}, UID {uid}, SDF 0x{newSdf:X}: {built.Sha256}");
        }
        var first=cases[0].GetProperty("step").GetProperty("textureImportV530");var bytes=Convert.FromBase64String(S(first,"ddsBase64"));Reject(()=>Package.InspectImportedDds(bytes[..^1]));var cube=(byte[])bytes.Clone();cube[112]=0x00;cube[113]=0x02;Reject(()=>Package.InspectImportedDds(cube));Reject(()=>original.CompileTextureImportV530(I(first,"sdf"),I(first,"page"),I(first,"object"),S(first,"name"),"invalid name",bytes));Console.WriteLine("PASS malformed DDS and unsupported resource-name rejection");
    }
}
