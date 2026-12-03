using System.Text.Json;

namespace DSF.MenusMaster.Core;

// UI-facing step builders. They never grant compiler trust or modify package bytes.
public sealed partial class Package {
    private MenuObject ResourceBrowserTarget(int sdf,int page,int obj,string name,string resourceName){
        ValidateNewPageName(resourceName);
        var p=Pages.Single(t=>t.Version==173&&t.Sdf==sdf&&t.Offset==page);
        var o=p.Objects.Single(t=>t.Offset==obj&&t.Name==name&&t.Class=="CObjectSprite");
        _=InspectResourceFork(sdf,page,obj,name);
        return o;
    }
    public string BuildResourceBrowserImportStep(int sdf,int page,int obj,string name,string resourceName,byte[] dds){
        var o=ResourceBrowserTarget(sdf,page,obj,name,resourceName);
        _=InspectImportedDds(dds);
        Need(Textures.Count(t=>t.Uid==o.TextureUid)==1,"Import requires one local donor texture; dependency-only or ambiguous donor not supported");
        return JsonSerializer.Serialize(new{textureImportV530=new{sdf,page,@object=obj,name,resourceName,ddsBase64=Convert.ToBase64String(dds)}});
    }
    public string BuildResourceBrowserAppearanceStep(int sdf,int page,int obj,string name,string resourceName,int sourcePage,int sourceObject,string sourceName,string expectedTexture){
        _=ResourceBrowserTarget(sdf,page,obj,name,resourceName);
        var donor=Pages.Single(p=>p.Version==173&&p.Sdf==sdf&&p.Offset==sourcePage);
        var source=donor.Objects.Single(o=>o.Offset==sourceObject&&o.Name==sourceName&&o.Class=="CObjectSprite");
        var appearance=SpriteAppearance(new AdGraph(this,sdf),donor,source);
        Need(string.Equals(appearance.Texture,expectedTexture,StringComparison.OrdinalIgnoreCase),"Selected texture no longer matches the authored region");
        return JsonSerializer.Serialize(new{privateSpriteAppearanceV500=new{sdf,page,@object=obj,name,resourceName,sourcePage,sourceObject,sourceName,uv=appearance.UV}});
    }
}
