using System.Text.Json;
using DSF.MenusMaster.Core;

public static class ManagedViewportProfileTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("Viewport profiles: "+tag);}
    public static void Run(){
        var baseline=ViewportRenderSettings.Preset(ViewportProfile.OriginalShaders);
        Need(baseline.Sprites&&baseline.Meshes&&!baseline.Materials&&!baseline.MaskedMaterials&&baseline.Target==ViewportTarget.DirectX8&&!baseline.IsolateStencil&&!baseline.IsolateDepth,"RC4 default preserved");
        var fixedFunction=ViewportRenderSettings.Preset(ViewportProfile.FixedFunction);
        var materials=ViewportRenderSettings.Preset(ViewportProfile.RecoveredMaterials);
        var alpha=ViewportRenderSettings.Preset(ViewportProfile.RecoveredA8);
        Need(!fixedFunction.Sprites&&!fixedFunction.Meshes&&!fixedFunction.Materials,"fixed function");
        Need(materials.Materials&&materials.MaskedMaterials&&materials.Target==ViewportTarget.DirectX8,"recovered material profile");
        Need(alpha==(materials with{Target=ViewportTarget.AlphaA8}),"A8 changes only target");
        int scopes=0;foreach(var profile in Enum.GetValues<ViewportProfile>())foreach(int version in new[]{171,173})foreach(bool scheduled in new[]{false,true})foreach(bool layers in new[]{false,true})foreach(bool camera in new[]{false,true})foreach(bool authenticated in new[]{false,true}){
            var requested=ViewportRenderSettings.Preset(profile) with{IsolateStencil=true,IsolateDepth=true};var effective=requested.ForScope(version,scheduled,layers,camera,authenticated);scopes++;
            if(version==171)Need(effective==fixedFunction,"AB fixed-function restriction");else{
                Need(effective.Meshes==(requested.Meshes&&authenticated),"mesh authentication");
                Need(effective.MaskedMaterials==(requested.MaskedMaterials&&requested.Sprites&&scheduled),"mask scheduling");
                Need(effective.IsolateStencil==(scheduled&&layers)&&effective.IsolateDepth==(scheduled&&camera),"policy scope");
                Need(effective.Target==requested.Target,"AD target unchanged");
            }
        }
        var packet=JsonDocument.Parse("""
        {"draws":[
          {"vertices":[{}],"flags":0,"meshShader":{}},
          {"vertices":[{}],"texture":"tex","flags":0,"original2dCandidate":true},
          {"vertices":[{}],"texture":"missing","flags":0,"mode":0},
          {"vertices":[{}],"texture":"tex","flags":0,"drawing":0,"applied":2,"stencilShader":{"role":"sprite-test","bit":2}},
          {"vertices":[{}],"texture":"tex","flags":7,"mode":2,"spriteShader":{}},
          {"vertices":[{}],"flags":0},
          {"vertices":[],"flags":0,"texture":"tex","original2dCandidate":true},
          {"vertices":[{}],"texture":"tex","flags":3,"mode":2,"original2dCandidate":true}
        ],"materialEligible":[2],"maskedEligible":[3],"meshMaterial":{"eligible":[0]},"stencilResetBefore":[3],"cameraExitResetBefore":[5]}
        """).RootElement;
        var all=ViewportExecutionPlan.Read(packet,new[]{Package.MeshEffect,"f8a36b8864000000","be184b1a64000000"});
        Need(all==new ViewportExecutionPlan(7,1,3,1,1,1,1,1,1,1),"prepared dispatch counts (includes missing texture, excludes empty and wrong flags)");
        Need(all.Matches(7,1,3,1,1,1,1,1,1,1,0),"complete execution");
        Need(!all.Matches(7,0,3,1,1,0,1,1,1,1,0),"failed mesh initialization detected despite complete geometry");
        Need(!all.Matches(7,1,2,1,0,1,1,1,1,1,0),"failed sprite material execution");
        Need(!all.Matches(6,1,2,1,0,1,1,1,1,1,1),"texture upload failure");
        Need(!all.Matches(7,1,3,1,1,1,1,1,0,1,0),"missing camera reset");
        var off=ViewportExecutionPlan.Read(packet,Array.Empty<string>());
        Need(off==new ViewportExecutionPlan(7,0,0,0,0,0,0,1,1,1),"comparison baseline preserves resets but disables shaders");
        var partial=ViewportExecutionPlan.Read(packet,new[]{Package.MeshEffect});
        Need(partial.Mesh==1&&partial.Sprite2D==0&&partial.Sprite3D==0&&partial.MaterialMesh==1&&partial.MaterialSprite==0&&partial.MaskedMaterial==0,"missing sprite dependencies excluded from prepared plan");
        Console.WriteLine($"PASS {scopes} profile/scope combinations and prepared/executed dispatch coverage");
    }
}
