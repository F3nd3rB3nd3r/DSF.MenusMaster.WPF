using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class TexturedTechniqueTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("v0.66.0: "+tag);}
    static string S(JsonElement e,string k)=>e.GetProperty(k).GetString()!;
    static int I(JsonElement e,string k)=>e.GetProperty(k).GetInt32();
    static uint[] Words(JsonElement e)=>e.EnumerateArray().Select(x=>x.GetUInt32()).ToArray();
    public static void Run(string resources,string root){
        const uint d=TexturedTechniqueRemap.Default,a=TexturedTechniqueRemap.Alternate,f=TexturedTechniqueRemap.ConditionalTarget,unknown=0x12345678;
        Need(TexturedTechniqueRemap.NormalizeDefault(a,unknown)==unknown&&TexturedTechniqueRemap.NormalizeDefault(f,unknown)==unknown&&TexturedTechniqueRemap.NormalizeDefault(d,unknown)==d,"default remapping uses explicit global word");
        Need(TexturedTechniqueRemap.SubstituteContext(a,unknown)==unknown&&TexturedTechniqueRemap.SubstituteContext(TexturedTechniqueRemap.OtherContextAlias,unknown)==unknown&&TexturedTechniqueRemap.SubstituteContext(d,unknown)==null,"context remapping bounded branches");
        Need(TexturedTechniqueRemap.ConditionalCommon(a,true,unknown)==unknown&&TexturedTechniqueRemap.ConditionalCommon(d,true,unknown)==unknown&&TexturedTechniqueRemap.ConditionalCommon(a,false,unknown)==null&&TexturedTechniqueRemap.ConditionalCommon(f,true,unknown)==f,"flag-conditioned remapping");
        Need(TexturedTechniqueRemap.SharedOutput(d,1,2)==1&&TexturedTechniqueRemap.SharedOutput(a,1,2)==1&&TexturedTechniqueRemap.SharedOutput(TexturedTechniqueRemap.OtherSharedInput,1,2)==2&&TexturedTechniqueRemap.SharedOutput(unknown,1,2)==unknown,"common native epilogues");
        using var oracle=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.66.0-textured-technique-reference.json")));int count=0;
        foreach(var group in oracle.RootElement.GetProperty("materials").EnumerateArray().GroupBy(x=>S(x,"file"))){
            string file=Path.Combine(resources,group.Key);if(!File.Exists(file))file=Path.Combine(resources,Regex.Replace(group.Key,@"\(\d+\)",""));var p=Package.Open(file);Need(p.Sha256==S(group.First(),"packageSha"),"package identity");
            var actual=p.ReadTexturedTechniqueEvidence();Need(actual.Count==group.Count(),"stock pair inventory");var ordinary=p.ReadMeshOrdinaryPasses();var candidates=p.ReadMeshMaterialCandidates();
            foreach(var r in group){var m=actual.Single(x=>x.Material==S(r,"material"));Need(!m.NativeDispatchValidated&&m.MaterialSha==S(r,"materialSha")&&m.NormalizedPassSha==S(r,"normalizedPassSha"),"exact pair identity");
                var effect=r.GetProperty("effect");Need(m.Effect.Sha==S(effect,"sha")&&m.Effect.VertexWords.SequenceEqual(Words(effect.GetProperty("declaration")))&&m.Effect.TableWords.SequenceEqual(Words(effect.GetProperty("gptsWords"))),"effect and raw technique table");
                Need(m.Effect.Programs.Count==2&&m.Effect.Programs.All(x=>effect.GetProperty("programs").EnumerateArray().Any(y=>S(y,"stage")==x.Stage&&S(y,"sha")==x.Sha&&I(y,"bytes")==x.Bytes)),"program hashes");
                var samplers=effect.GetProperty("samplerEngineValues");Need(m.CompiledEffect.Unresolved.Length==0&&m.CompiledEffect.SamplerRows.Length==samplers.EnumerateObject().Count()&&m.CompiledEffect.SamplerRows.All(s=>s.Register==0&&s.Value==samplers.GetProperty(s.Name).GetUInt32()),"compiled sampler values");
                Need(m.SelectSerializedPass(d)==m.Passes[0]&&m.SelectSerializedPass(a)==m.Passes[1]&&m.SelectSerializedPass(unknown)==null&&m.Passes.Length==2,"one explicit serialized pass, no automatic extra draw");
                var raw=r.GetProperty("passes").EnumerateArray().ToArray();for(int i=0;i<2;i++){var x=m.Passes[i];var y=raw[i];Need(x.Pass.Offset==I(y,"offset")&&x.Sha==S(y,"sha")&&x.Pass.Header.SequenceEqual(Words(y.GetProperty("header"))),"pass header and hash");}
                Need(m.Passes[0].Candidate.CandidateD3DStates!.OrderBy(x=>x.Key).SequenceEqual(m.Passes[1].Candidate.CandidateD3DStates!.OrderBy(x=>x.Key))&&m.Passes[0].Compiled.Retained.SequenceEqual(m.Passes[1].Compiled.Retained),"equivalent candidate state inputs");
                uint blend=m.Family=="boxmap"?0u:1u;Need(m.Passes.All(x=>x.Candidate.CandidateD3DStates!["ALPHABLENDENABLE"]==blend),"family blend distinction");
                var t=r.GetProperty("texture");Need(m.TextureUid==S(t,"uid")&&m.TextureSha==S(t,"sha")&&m.TextureWidth==I(t,"width")&&m.TextureHeight==I(t,"height")&&m.TextureMipCount==I(t,"mips")&&m.TextureFormat==S(t,"fourCC")&&m.AllStoredTextureBlocksOpaque==t.GetProperty("allStoredBlocksOpaque").GetBoolean(),"texture identity");
                var g=r.GetProperty("model");Need(m.Model.Uid==S(g,"uid")&&m.Model.Stride==I(g,"stride")&&m.Model.Vertices.Length==I(g,"vertexCount")&&m.Model.Indices.Length==I(g,"indexCount")&&m.Model.VertexHash==S(g,"vertexHash")&&m.Model.IndexHash==S(g,"indexHash"),"model identity");
                var colors=m.Model.Vertices.GroupBy(x=>x.PackedColor).ToDictionary(x=>x.Key.ToString(System.Globalization.CultureInfo.InvariantCulture),x=>x.Count());Need(colors.Count==g.GetProperty("colors").EnumerateObject().Count()&&colors.All(x=>g.GetProperty("colors").GetProperty(x.Key).GetInt32()==x.Value),"packed color preservation");
                Need(!ordinary.ContainsKey(m.Material)&&!candidates.Contains(m.Material),"legacy 2D execution whitelist unchanged");count++;
            }
            // Alter a single DDS payload byte; the package no longer qualifies,
            // but its structural directories remain valid and parseable.
            var bytes=File.ReadAllBytes(file);var tex=group.First().GetProperty("texture");bytes[I(tex,"offset")+128]^=1;var edited=Package.Parse(bytes);Need(edited.ReadTexturedTechniqueEvidence().Count==0,"edited package protected");
        }Need(count==7,"all seven historical alternate pass instances");Console.WriteLine("PASS seven authenticated textured pass pairs, native branch models and original 2D execution exclusions (diagnostic only)");
    }
}
