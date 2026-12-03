using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

// Reference-side scripts completed separately; no JS executable is needed here.
public static class LegacyFinalParityTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException(tag);}
    static string S(JsonElement e,string k)=>e.GetProperty(k).GetString()!;
    static int I(JsonElement e,string k)=>e.GetProperty(k).GetInt32();
    static JsonDocument Read(string root,string name)=>JsonDocument.Parse(File.ReadAllBytes(Path.Combine(root,"evidence",name+".json")));
    static string Locate(string root,string name){string f=Path.Combine(root,name);return File.Exists(f)?f:Path.Combine(root,Regex.Replace(name,@"\(\d+\)",""));}
    static string Hash(Action<BinaryWriter> write){using var stream=new MemoryStream();using(var w=new BinaryWriter(stream,System.Text.Encoding.UTF8,true))write(w);return Convert.ToHexString(SHA256.HashData(stream.ToArray())).ToLowerInvariant();}
    static string FileHash(string file){using var stream=File.OpenRead(file);return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();}
    static Package Open(string resources,JsonElement e,bool dependency=false){var p=Package.Open(Locate(resources,S(e,"file")),dependency);Need(p.Sha256==S(e,"sha"),"Source authentication "+S(e,"file"));return p;}
    static Package[] Deps(string resources,JsonElement e)=>e.GetProperty("dependencies").EnumerateArray().Select(x=>Open(resources,x,true)).ToArray();
    static string Uv(PreparedDraw d)=>Hash(w=>{foreach(var v in d.Vertices){w.Write(v.U);w.Write(v.V);w.Write(v.Color);}});
    static string Pos(PreparedDraw d)=>Hash(w=>{foreach(var v in d.Vertices){w.Write(v.X==0?0f:(float)v.X);w.Write(v.Y==0?0f:(float)v.Y);}});
    static readonly JsonSerializerOptions Opt=new(){PropertyNamingPolicy=JsonNamingPolicy.CamelCase};
    static void Equal(object actual,JsonElement expected,string tag)=>Need(JsonElement.DeepEquals(JsonSerializer.SerializeToElement(actual,Opt),expected),tag);
    public static void StoredSceneCrosscheck(string resources,string root){
        using var report=Read(root,"np5c-managed-render-scene-check");using var oracle=Read(root,"managed-render-deps-oracle");var deps=Deps(resources,oracle.RootElement);int cases=0,packets=0,vertices=0;
        foreach(var group in report.RootElement.GetProperty("cases").EnumerateArray().GroupBy(e=>S(e,"file"))){
            var pkg=oracle.RootElement.GetProperty("packages").EnumerateArray().Single(e=>S(e,"file")==group.Key);var p=Open(resources,pkg);var set=new RenderDependencySet(p,deps);
            foreach(var r in group){var e=pkg.GetProperty("pages").EnumerateArray().Single(x=>S(x,"name")==S(r,"page"));int sdf=I(e,"sdf"),page=I(e,"page");string tag=group.Key+"/"+S(r,"page");var pg=p.Pages.Single(x=>x.Sdf==sdf&&x.Offset==page);Need(string.IsNullOrEmpty(pg.Background)&&string.IsNullOrEmpty(pg.Foreground)&&pg.Objects.All(o=>o.MaskBits==0),tag+" stored subset eligibility");
                var stored=p.PrepareStoredDrawAudit(sdf,page,dependencies:set);var scheduled=p.PrepareScheduledDrawAudit(sdf,page,dependencies:set,layers:true,camera:true);var expected=e.GetProperty("draws");Need(stored.Draws.Count==I(r,"draws")&&scheduled.Draws.Count==stored.Draws.Count&&expected.GetArrayLength()==stored.Draws.Count,tag+" packet count");
                for(int i=0;i<expected.GetArrayLength();i++){var want=expected[i];foreach(var d in new[]{stored.Draws[i],scheduled.Draws[i]}){Need(d.Object==I(want,"object")&&d.Page==page&&d.Texture==want.GetProperty("texture").GetString()&&d.Mode==I(want,"mode")&&d.Drawing==0&&d.Applied==0&&d.Vertices.Length==I(want,"vertices")&&d.Original2dCandidate==want.GetProperty("original2dCandidate").GetBoolean(),tag+" packet identity "+i);Need(Uv(d)==S(want,"uvColorSha")&&Pos(d)==S(want,"positionSha"),tag+" packet hash "+i);}packets++;vertices+=stored.Draws[i].Vertices.Length;}
                Need(stored.Draws.Sum(d=>d.Vertices.Length)==I(r,"vertices")&&e.GetProperty("text").GetArrayLength()==I(r,"textObjects"),tag+" reference totals");cases++;Console.WriteLine("PASS stored/scheduled/reference "+tag);
            }
        }Need(cases==12,"Stored crosscheck case count");Console.WriteLine($"PASS {cases} cases, {packets} packets, {vertices} vertices per path");
    }
    public static void ActionTrace(string resources,string root){
        using var report=Read(root,"np5c-action-trace-update");var rows=report.RootElement.GetProperty("cases");using var refDoc=Read(root,"np5b-legacy-sequences");var r=refDoc.RootElement;string file=Locate(resources,S(r,"file"));var p=Package.Open(file);Need(p.Sha256==S(r,"sourceSha"),"Action source SHA");var main=p.ReadManagedActions(20029472,5720740);var mediaPage=p.Pages.Single(x=>x.Sdf==main.Sdf&&x.Name=="MediaSelect");var media=p.ReadManagedActions(mediaPage.Sdf,mediaPage.Offset);
        ManagedActionResult Run(ManagedActionCatalog cat,string name,string fixture="{}",string kind="local"){
            var matches=cat.Selectable.Where(x=>x.Kind==kind&&x.Name==name).ToArray();
            Need(matches.Length==1,$"{cat.PageName}: expected unique selectable {kind} action {name}; found {matches.Length}");
            return ManagedActionInterpreter.Run(cat,matches[0].Id,ManagedActionFixture.Parse(fixture));
        }
        var a=Run(main,"pageIn");Need(a.Completed&&!a.Committed&&a.Calls.Count==I(rows[0],"calls")&&a.Effects!=null,"pageIn status");Equal(a.Effects!.Visibility,rows[0].GetProperty("visibility"),"pageIn visibility");
        var b=Run(media,"showArrows");Need(b.Completed&&!b.Committed&&b.Calls.Count==I(rows[1],"calls")&&b.Effects!.Visibility.Length==I(rows[1],"visibility")&&b.Effects.Texts.Length==I(rows[1],"texts"),"MediaSelect showArrows");
        var c=Run(main,"start","{\"variables\":{\"enableDevMenu\":0}}");Need(c.Completed&&!c.Committed&&c.Calls.Count==I(rows[2],"calls"),"start calls");Equal(c.Effects!.ButtonStates,rows[2].GetProperty("buttonStates"),"start button states");var requests=JsonSerializer.SerializeToElement(c.Requests,Opt);Equal(requests.EnumerateArray().Where(x=>S(x,"type")=="SceneStop").Select(x=>S(x,"name")).ToArray(),rows[2].GetProperty("sceneStops"),"start scene stops");Need(requests.EnumerateArray().Where(x=>S(x,"type")=="ButtonEnable").All(x=>x.GetProperty("nativeEventsNotDispatched").GetBoolean()),"no native button dispatch");
        Need(main.Selectable.Any(x=>x.Id=="global:10396"&&x.Kind=="global"&&x.Name=="recordButton"),"recordButton global reference identity");var stop=Run(main,"recordButton",kind:"global");Need(!stop.Completed&&!stop.Committed&&stop.Effects==null&&stop.Error==S(rows[3],"error"),"missing index rollback");var indexed=Run(main,"recordButton","{\"index\":2}",kind:"global");Need(indexed.Completed&&!indexed.Committed,"explicit index completion");Equal(indexed.Effects!.Variables,rows[4].GetProperty("effects"),"one-based index write");
        const string expression="event:6493960:0x18d884",id="event:6493960";var option=p.ReadCompatibleLogicReferences(main.Sdf,main.Page,expression,1).Single(x=>x.Label=="Menu_move");var candidate=Package.Parse(p.CompileLogicReference(main.Sdf,main.Page,expression,1,option.Reference));var original=ManagedActionInterpreter.Run(main,id);var modified=ManagedActionInterpreter.Run(candidate.ReadManagedActions(main.Sdf,main.Page),id);Equal(original.Calls[0],rows[5].GetProperty("original"),"Original event call");Equal(modified.Calls[0],rows[5].GetProperty("modified"),"Modified event call");Need(original.Completed==rows[5].GetProperty("originalCompleted").GetBoolean()&&modified.Completed==rows[5].GetProperty("modifiedCompleted").GetBoolean()&&!original.Committed&&!modified.Committed,"trace status");
        bool rejected=false;try{ManagedActionFixture.Parse("{\"event\":6493960}");}catch(InvalidDataException){rejected=true;}Need(rejected,"fixture scope override accepted");var unknown=ManagedActionInterpreter.Run(main,"unknown");Need(!unknown.Completed&&!unknown.Committed&&unknown.Effects==null,"unknown action accepted");Need(FileHash(file)==p.Sha256,"action original modified");Console.WriteLine("PASS legacy action trace behavioral sequence; retired worker envelope not reproduced");
    }
    public static void MaterialPreview(string resources,string root){
        using var report=Read(root,"np5c-material-update");var rows=report.RootElement.GetProperty("cases");using var refDoc=Read(root,"np5b-legacy-sequences");var r=refDoc.RootElement;var p=Package.Open(Locate(resources,S(r,"file")));Need(p.Sha256==S(r,"sourceSha"),"Material source SHA");var deps=Deps(resources,r);var set=new RenderDependencySet(p,deps);var pg=p.Pages.Single(x=>x.Sdf==20029472&&x.Offset==5720740);var main=p.ReadRenderScenes(pg.Sdf,pg.Offset).Single(x=>x.Name=="Main");
        var full=p.PrepareScheduledDrawAudit(pg.Sdf,pg.Offset,dependencies:set,scene:main.Offset,frame:0,layers:true,camera:true);var allMesh=full.Draws.Where(d=>d.MeshShader!=null).ToArray();
        // The archived legacy oracle predates masked mesh shader support. Preserve its
        // ordinary-mesh contract and separately require the authenticated masked draw.
        var mesh=allMesh.Where(d=>d.Drawing==0&&d.Applied==0).ToArray();
        var maskedMesh=allMesh.Where(d=>d.Drawing!=0||d.Applied!=0).ToArray();
        using var maskRef=Read(root,"v0.50.9-main-masked-mesh-reference");var mask=maskRef.RootElement;
        Need(p.Sha256==S(mask,"sourceSha")&&pg.Offset==I(mask,"page")&&pg.Sdf==I(mask,"sdf")&&main.Offset==I(mask,"scene"),"Main masked mesh reference context");
        int expectedDraws=I(rows[0],"draws"),expectedVertices=I(rows[0],"vertices"),expectedMeshes=I(rows[0].GetProperty("meshReport"),"originalShaderCandidates");
        int actualVertices=full.Draws.Sum(d=>d.Vertices.Length);
        if(full.Draws.Count!=expectedDraws||actualVertices!=expectedVertices||mesh.Length!=expectedMeshes||maskedMesh.Length!=1){
            Console.WriteLine($"DIAG Main frame 0: draws {full.Draws.Count}/{expectedDraws}, vertices {actualVertices}/{expectedVertices}, ordinary mesh candidates {mesh.Length}/{expectedMeshes}, masked {maskedMesh.Length}/1, total {allMesh.Length}/{expectedMeshes+1} (actual/expected)");
            Console.WriteLine($"DIAG dependencies: strings={set.Strings.Count}, fonts={set.Fonts.Count}, stringConflicts={set.StringConflicts.Count}, fontConflicts={set.FontConflicts.Count}, textures={set.Textures.Count}, unresolvedTextures={set.Textures.Count(x=>x.Value==null)}");
            var pageMap=p.Pages.Where(x=>x.Sdf==pg.Sdf).ToDictionary(x=>x.Offset);
            foreach(var layer in full.Draws.GroupBy(d=>d.Page)){
                var layerPage=pageMap.GetValueOrDefault(layer.Key);
                var objects=layerPage?.Objects.ToDictionary(o=>o.Offset);
                foreach(var group in layer.GroupBy(d=>objects?.GetValueOrDefault(d.Object)?.Class??"unknown"))Console.WriteLine($"DIAG layer {layer.Key} {layerPage?.Name}, class={group.Key}, draws={group.Count()}, vertices={group.Sum(d=>d.Vertices.Length)}, mesh={group.Count(d=>d.MeshShader!=null)}");
                foreach(var obj in layer.GroupBy(d=>d.Object))Console.WriteLine($"DIAG object {obj.Key} {objects?.GetValueOrDefault(obj.Key)?.Name}, draws={obj.Count()}, vertices={obj.Sum(d=>d.Vertices.Length)}, mesh={obj.Count(d=>d.MeshShader!=null)}, masks={string.Join(",",obj.Select(d=>$"{d.Drawing}/{d.Applied}").Distinct())}");
            }
            foreach(var d in allMesh)Console.WriteLine($"DIAG mesh page={d.Page}, object={d.Object}, material={d.MeshShader!.Material}, drawing={d.Drawing}, applied={d.Applied}, stencil={d.StencilShader?.Role??"none"}");
            foreach(var omission in full.Omissions)Console.WriteLine("DIAG omission: "+omission);
        }
        Need(full.Draws.Count==expectedDraws&&actualVertices==expectedVertices&&mesh.Length==expectedMeshes,$"Main frame 0 reference counts (actual/expected): draws {full.Draws.Count}/{expectedDraws}, vertices {actualVertices}/{expectedVertices}, ordinary mesh candidates {mesh.Length}/{expectedMeshes}");
        Need(maskedMesh.Length==1&&allMesh.Length==expectedMeshes+1,$"Main masked mesh candidate count {maskedMesh.Length}/1; total {allMesh.Length}/{expectedMeshes+1}");
        var masked=maskedMesh[0];var stencil=masked.StencilShader;
        Need(masked.Page==pg.Offset&&masked.Object==I(mask,"object")&&masked.Texture==null&&masked.Flags==0&&masked.Mode==2&&masked.Drawing==0&&masked.Applied==I(mask,"applied")&&masked.Vertices.Length==I(mask,"vertices")&&masked.MeshShader!.Material==S(mask,"material"),"Main masked mesh packet identity");
        Need(stencil!=null&&stencil.Role=="mesh-test"&&stencil.Bit==masked.Applied&&stencil.Technique==mask.GetProperty("technique").GetUInt32()&&stencil.Effect==S(mask,"effect"),"Main masked mesh stencil identity");
        var passes=p.ReadMeshStencilPasses();Need(passes.TryGetValue(S(mask,"material"),out var maskedPass)&&maskedPass.Offset==I(mask,"passOffset")&&maskedPass.Technique==stencil?.Technique&&maskedPass.Effect==stencil?.Effect,"Main authenticated stencil pass");
        var zeros=mesh.Where(d=>d.MeshShader!.Vertices.Any(v=>v.A>0)&&d.Vertices.All(v=>v.Color>>24==0)).Select(d=>pg.Objects.Single(o=>o.Offset==d.Object).Name).OrderBy(n=>n,StringComparer.Ordinal).ToArray();Equal(zeros,rows[0].GetProperty("zeroAlphaMeshes"),"Zero alpha mesh names");var materials=mesh.Select(d=>d.MeshShader!.Material).Distinct().OrderBy(x=>x,StringComparer.Ordinal);Need(materials.SequenceEqual(rows[1].GetProperty("materials").EnumerateArray().Select(x=>x.GetString()!).OrderBy(x=>x,StringComparer.Ordinal)),"Material identity");
        foreach(var d in allMesh){var m=d.MeshShader!;Need(m.Effect==Package.MeshEffect&&d.Mode==2&&d.Drawing==0&&(d.Applied==0?d.StencilShader==null:ReferenceEquals(d,masked))&&m.Vertices.Length==d.Vertices.Length,"Mesh descriptor");for(int i=0;i<d.Vertices.Length;i++){var a=m.Vertices[i];var b=d.Vertices[i];var raw=new[]{a.R,a.G,a.B,a.A};Need(a.X==b.X&&a.Y==b.Y&&raw.All(x=>double.IsFinite(x)&&x>=0&&x<=1),"Mesh raw geometry");var color=Package.ShadeMesh(raw,m.Tint,m.Mode);uint word=0;int[] shifts={16,8,0,24};for(int k=0;k<4;k++)word|=(uint)Math.Floor(255*Math.Clamp(color[k],0,1)+.5)<<shifts[k];Need(b.Color==word,"Fallback tint parity");}}
        Need(p.ReadVerifiedMeshShaders().Count==2,"Authenticated mesh pair");Need(FileHash(Locate(resources,S(r,"file")))==p.Sha256,"Material source changed");Console.WriteLine("PASS combined raw scene material baseline and fallback tint; 17 ordinary + 1 authenticated masked mesh; authored Main selection/host overlay remain separate");
    }
    static string SpriteHash(PreparedSpriteShader s)=>Hash(w=>{void F(double x)=>w.Write(x==0?0f:(float)x);foreach(var c in s.Constants)F(c);foreach(var v in s.Vertices){F(v.X);F(v.Y);F(v.Z);F(v.Index);F(v.U);F(v.V);w.Write(v.Color);}});
    public static void SpriteDescriptors(string resources,string root){
        using var report=Read(root,"np5c-sprite-descriptors");var r=report.RootElement;var p=Open(resources,r);var deps=Deps(resources,r);var shader=Open(resources,r.GetProperty("shader"),true);using var historical=Read(root,"sprite-shader-update");var expectedPair=historical.RootElement.GetProperty("cases")[0].GetProperty("rows");var pair=shader.ReadVerifiedSpriteShaders().Where(x=>x.EffectUid=="be184b1a64000000").ToArray();Need(pair.Length==2,"Authenticated camera shader pair");foreach(var e in expectedPair.EnumerateArray()){var a=pair.Single(x=>x.Stage==S(e,"stage"));Need(a.Offset==I(e,"offset")&&a.Bytes==I(e,"bytes")&&a.Sha256==S(e,"sha256"),"Camera shader span");}
        var baseSet=new RenderDependencySet(p,deps);var fullSet=new RenderDependencySet(p,deps.Append(shader));int cases=0,packets=0,candidates=0;
        foreach(var e in r.GetProperty("cases").EnumerateArray()){
            int sdf=I(e,"sdf"),page=I(e,"page");int? scene=e.GetProperty("scene").ValueKind==JsonValueKind.Null?null:I(e,"scene");double? frame=e.GetProperty("frame").ValueKind==JsonValueKind.Null?null:e.GetProperty("frame").GetDouble();string tag=S(e,"name");var baseline=p.PrepareScheduledDrawAudit(sdf,page,dependencies:baseSet,scene:scene,frame:frame,layers:true,camera:true);var full=p.PrepareScheduledDrawAudit(sdf,page,dependencies:fullSet,scene:scene,frame:frame,layers:true,camera:true);var hashes=e.GetProperty("hashes");Need(full.Draws.Count==I(e,"draws")&&baseline.Draws.Count==full.Draws.Count&&hashes.GetArrayLength()==full.Draws.Count&&full.Draws.Sum(d=>d.Vertices.Length)==I(e,"vertices"),tag+" packet counts");int count=0;
            for(int i=0;i<full.Draws.Count;i++){var a=baseline.Draws[i];var b=full.Draws[i];Need(a.Object==b.Object&&a.Page==b.Page&&a.Texture==b.Texture&&a.Mode==b.Mode&&a.Flags==b.Flags&&a.Drawing==b.Drawing&&a.Applied==b.Applied&&a.Original2dCandidate==b.Original2dCandidate&&a.Vertices.SequenceEqual(b.Vertices),tag+" shader dependency changed fallback draw "+i);var want=hashes[i];if(want.ValueKind==JsonValueKind.Null){Need(b.SpriteShader==null,tag+" unexpected shader "+i);}else{var d=b.SpriteShader;Need(d!=null&&d.Effect=="be184b1a64000000"&&b.Texture!=null&&fullSet.ResolveTexture(b.Texture)!=null&&b.Mode==2&&(b.Flags&1)!=0&&d.Constants.Length==16&&d.Vertices.Length==6&&d.Vertices.All(v=>v.Index==0)&&SpriteHash(d)==want.GetString(),tag+" shader descriptor hash "+i);count++;}packets++;}
            Need(count==I(e,"candidates"),tag+" descriptor count");candidates+=count;cases++;
        }Need(cases==5&&candidates==2369,"Sprite descriptor coverage");Need(FileHash(Locate(resources,S(r,"file")))==p.Sha256&&FileHash(Locate(resources,S(r.GetProperty("shader"),"file")))==shader.Sha256,"Sprite original changed");Console.WriteLine($"PASS {cases} sprite preview cases, {packets} packets, {candidates} exact candidate descriptors; GPU execution not included");
    }
}
