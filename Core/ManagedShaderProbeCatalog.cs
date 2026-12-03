namespace DSF.MenusMaster.Core;

/// <summary>Legacy authenticated creation-probe scope, independent of the selected page's draw packet.</summary>
public static class ManagedShaderProbeCatalog {
    public static IReadOnlyList<OriginalShader> Read(Package original,IEnumerable<Package> dependencies){
        var result=new Dictionary<(string Effect,string Stage),OriginalShader>();
        void Add(IEnumerable<OriginalShader> shaders){foreach(var shader in shaders){var key=(shader.EffectUid,shader.Stage);if(result.TryGetValue(key,out var old)){if(old.Sha256!=shader.Sha256||!old.Code.AsSpan().SequenceEqual(shader.Code))throw new InvalidDataException("Conflicting authenticated shader "+key);continue;}result.Add(key,shader);}}
        foreach(var p in new[]{original}.Concat(dependencies)){
            switch(p.Sha256){
                case "f122dea701d468424bdb07a44262aed5c2da11f34ed1688b97418853be279d28":Add(p.ReadVerifiedFrontEndShaders());break;
                case "1688e2c7865f7f5a399970b12340723413eea8fa51ea1f4a0249bb414265c651":Add(p.ReadVerifiedSpriteShaders());break;
                case "aec519cfabde5d625d4dfe4fe859021b7bbf6e1bcec427d21cc8a11a41621111":Add(p.ReadVerifiedMiscShaders());break;
                default:if(p.HasAuthenticatedMeshShader)Add(p.ReadVerifiedMeshShaders());break;
            }
        }
        return result.Values.ToArray();
    }
}
