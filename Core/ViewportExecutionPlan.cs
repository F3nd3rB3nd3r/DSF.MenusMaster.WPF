using System.Text.Json;
namespace DSF.MenusMaster.Core;

// Counts intended dispatch, regardless of texture upload/shader creation success.
// A prepared descriptor is not evidence that native shader execution occurred.
public sealed record ViewportExecutionPlan(int Draws,int Mesh,int Sprite2D,int Sprite3D,int MaterialSprite,int MaterialMesh,int MaskedMaterial,int StencilResets,int CameraEntryResets,int CameraExitResets) {
    static IEnumerable<JsonElement> Rows(JsonElement e,string key)=>e.ValueKind==JsonValueKind.Object&&e.TryGetProperty(key,out var v)&&v.ValueKind==JsonValueKind.Array?v.EnumerateArray().ToArray():Array.Empty<JsonElement>();
    static int Int(JsonElement e,string key)=>e.TryGetProperty(key,out var v)&&v.TryGetInt32(out int n)?n:0;
    static bool Has(JsonElement e,string key)=>e.TryGetProperty(key,out var v)&&v.ValueKind==JsonValueKind.Object;
    static string Str(JsonElement e,string key)=>e.TryGetProperty(key,out var v)&&v.ValueKind==JsonValueKind.String?v.GetString()??"":"";
    static bool Bool(JsonElement e,string key)=>e.TryGetProperty(key,out var v)&&v.ValueKind==JsonValueKind.True;
    public static ViewportExecutionPlan Read(JsonElement packet,IEnumerable<string> effects){
        var enabled=effects.ToHashSet(StringComparer.Ordinal);bool mesh=enabled.Contains(Package.MeshEffect),s2=enabled.Contains("f8a36b8864000000"),s3=enabled.Contains("be184b1a64000000");
        var draws=Rows(packet,"draws").ToArray();var normal=Rows(packet,"materialEligible").Select(v=>v.GetInt32()).ToHashSet();var masked=Rows(packet,"maskedEligible").Select(v=>v.GetInt32()).ToHashSet();
        var meshMat=packet.TryGetProperty("meshMaterial",out var mm)?Rows(mm,"eligible").Select(v=>v.GetInt32()).ToHashSet():new HashSet<int>();
        int nm=0,n2=0,n3=0,nonempty=0,entry=0;
        for(int i=0;i<draws.Length;i++){
            var d=draws[i];int flags=Int(d,"flags"),drawing=Int(d,"drawing"),applied=Int(d,"applied");if((flags&4)!=0)entry++;flags&=~4;
            if(!Rows(d,"vertices").Any())continue;nonempty++;
            bool stencil=false;if(Has(d,"stencilShader")){var st=d.GetProperty("stencilShader");stencil=Str(st,"role")=="sprite-write"&&Int(st,"bit")==drawing&&applied==0||Str(st,"role")=="sprite-test"&&Int(st,"bit")==applied&&drawing==0;}
            if(mesh&&flags==0&&Has(d,"meshShader")){nm++;continue;}
            if(Str(d,"texture")=="")continue;
            if(s3&&flags==3&&drawing==0&&applied==0&&Int(d,"mode")==2&&Has(d,"spriteShader")){n3++;continue;}
            if(s2&&flags==0&&(Bool(d,"original2dCandidate")||stencil||normal.Contains(i)||masked.Contains(i)))n2++;
        }
        return new(nonempty,nm,n2,n3,s2?normal.Count:0,mesh?meshMat.Count:0,s2?masked.Count:0,Rows(packet,"stencilResetBefore").Count(),entry,Rows(packet,"cameraExitResetBefore").Count());
    }
    public bool Matches(int draws,int mesh,int sprite2D,int sprite3D,int materialSprite,int materialMesh,int maskedMaterial,int stencilResets,int cameraEntryResets,int cameraExitResets,int uploadFailures)=>uploadFailures==0&&Draws==draws&&Mesh==mesh&&Sprite2D==sprite2D&&Sprite3D==sprite3D&&MaterialSprite==materialSprite&&MaterialMesh==materialMesh&&MaskedMaterial==maskedMaterial&&StencilResets==stencilResets&&CameraEntryResets==cameraEntryResets&&CameraExitResets==cameraExitResets;
}
