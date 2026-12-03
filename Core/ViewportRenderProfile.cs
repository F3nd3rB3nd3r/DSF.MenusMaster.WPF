namespace DSF.MenusMaster.Core;

// RC5: profiles select rendering features, not authored scene/geometry semantics.
public enum ViewportProfile { FixedFunction, OriginalShaders, RecoveredMaterials, RecoveredA8 }
public enum ViewportTarget { DirectX8, SeparateX8, AlphaA8 }
public sealed record ViewportRenderSettings(bool Sprites,bool Meshes,bool Materials,bool MaskedMaterials,ViewportTarget Target,bool IsolateStencil=false,bool IsolateDepth=false) {
    public static ViewportRenderSettings Preset(ViewportProfile profile)=>profile switch {
        ViewportProfile.FixedFunction=>new(false,false,false,false,ViewportTarget.DirectX8),
        ViewportProfile.OriginalShaders=>new(true,true,false,false,ViewportTarget.DirectX8),
        ViewportProfile.RecoveredMaterials=>new(true,true,true,true,ViewportTarget.DirectX8),
        ViewportProfile.RecoveredA8=>new(true,true,true,true,ViewportTarget.AlphaA8),
        _=>throw new ArgumentOutOfRangeException(nameof(profile))
    };
    public ViewportRenderSettings ForScope(int version,bool scheduled,bool layers,bool camera,bool meshAuthenticated){
        if(version is not (171 or 173))throw new InvalidDataException("Unsupported viewport version");
        if(!Enum.IsDefined(Target))throw new InvalidDataException("Unsupported viewport target");
        if(version==171)return Preset(ViewportProfile.FixedFunction);
        bool mesh=Meshes&&meshAuthenticated;
        return this with {Meshes=mesh,Materials=Materials&&(Sprites||mesh),MaskedMaterials=MaskedMaterials&&Sprites&&scheduled,IsolateStencil=IsolateStencil&&scheduled&&layers,IsolateDepth=IsolateDepth&&scheduled&&camera};
    }
}
