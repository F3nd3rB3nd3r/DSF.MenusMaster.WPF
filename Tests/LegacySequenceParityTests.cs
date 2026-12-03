using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

// Acceptance tests for concrete legacy workflows, kept independent of the worker.
public static class LegacySequenceParityTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException(tag);}
    static int I(JsonElement x,string k)=>x.GetProperty(k).GetInt32();
    static string S(JsonElement x,string k)=>x.GetProperty(k).GetString()!;
    static float F(JsonElement x,string k)=>x.GetProperty(k).GetSingle();
    static string Hash(byte[] bytes)=>Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    static JsonDocument Read(string root,string name)=>JsonDocument.Parse(File.ReadAllBytes(Path.Combine(root,"evidence",name+".json")));
    static string Locate(string resources,string file){var exact=Path.Combine(resources,file);return File.Exists(exact)?exact:Path.Combine(resources,Regex.Replace(file,@"\(\d+\)",""));}
    static Package Open(string resources,string file,string sha,bool dependency=false){var p=Package.Open(Locate(resources,file),dependency);Need(p.Sha256==sha,"Source authentication: "+file);return p;}
    static Package Original(string resources,JsonElement r)=>Open(resources,S(r,"file"),S(r,"sourceSha"));
    static JsonObject Clone(JsonElement e)=>JsonNode.Parse(e.GetRawText())!.AsObject();
    // Catalog lookups use LINQ Single, which throws InvalidOperationException for
    // unknown identities. Require the exact lookup failure, not arbitrary exceptions.
    static void Reject(Action operation,string tag,string? message=null,bool lookup=false){
        try{operation();}
        catch(InvalidDataException e){Need(message==null||e.Message.Contains(message,StringComparison.OrdinalIgnoreCase),tag+" unexpected rejection: "+e.Message);Console.WriteLine("PASS rejected "+tag+": "+e.Message);return;}
        catch(InvalidOperationException e) when(lookup&&e.Message.StartsWith("Sequence contains no matching element",StringComparison.Ordinal)){Console.WriteLine("PASS rejected unknown/protected identity "+tag);return;}
        throw new InvalidDataException("Expected rejection: "+tag);
    }
    static ManagedJournalBuildResult ReplayAndAuthor(Package p,JsonElement j){
        string? prior=null;ManagedJournalBuildResult? last=null;
        foreach(var row in j.GetProperty("steps").EnumerateArray()){
            last=p.AppendManagedJournal(row.GetProperty("step").GetRawText(),prior);
            Need(last.Sha256==S(row,"outputSha")&&last.Bytes.Length==I(row,"outputBytes"),"Authored intermediate output mismatch");prior=last.Journal;
        }
        Need(last!=null,"Empty reference journal");var replay=p.ReplayProjectJournal(j.GetRawText());var own=p.ReplayProjectJournal(last!.Journal);
        Need(replay.Transactions==j.GetProperty("steps").GetArrayLength()&&replay.Bytes.AsSpan().SequenceEqual(last.Bytes)&&own.Bytes.AsSpan().SequenceEqual(last.Bytes),"Independent journal replay mismatch");return last;
    }
    public static void ActionSequence(string resources,string root){
        using var doc=Read(root,"np5b-legacy-sequences");var r=doc.RootElement;var p=Original(resources,r);var a=r.GetProperty("action");var j=a.GetProperty("journal");var steps=j.GetProperty("steps");var step=steps[0].GetProperty("step");var op=step.GetProperty("actionInsert");int sdf=I(op,"sdf"),page=I(op,"page");string target=S(op,"target"),donor=S(op,"donor");
        var first=p.AppendManagedJournal(step.GetRawText());Need(first.Sha256==S(steps[0],"outputSha"),"First action append SHA");var final=ReplayAndAuthor(p,j);
        void Trace(Package pkg,string id,JsonElement expected,JsonElement? requests=null){var result=ManagedActionInterpreter.Run(pkg.ReadManagedActions(sdf,page),id,new ManagedActionFixture{Index=0});Need(result.Completed&&!result.Committed,"Offline action trace: "+result.Error);var actual=JsonSerializer.SerializeToElement(result.Calls,new JsonSerializerOptions{PropertyNamingPolicy=JsonNamingPolicy.CamelCase});Need(JsonElement.DeepEquals(actual,expected),"Appended action call sequence "+id);if(requests is JsonElement q)Need(JsonElement.DeepEquals(JsonSerializer.SerializeToElement(result.Requests),q),"Appended action requests "+id);}
        Trace(p,S(a,"local"),a.GetProperty("before"));Trace(Package.Parse(first.Bytes),S(a,"local"),a.GetProperty("after"));Trace(Package.Parse(final.Bytes),S(a,"event"),a.GetProperty("eventCalls"),a.GetProperty("eventRequests"));
        Reject(()=>p.CompileActionAppend(sdf,page,"local:22236",donor),"control-flow action target","Protected");
        Reject(()=>p.CompileActionAppend(sdf,page,target,"unknown"),"arbitrary action donor",lookup:true);
        var mixed=Clone(step);mixed["spriteUv"]=new JsonObject();Reject(()=>p.AppendManagedJournal(mixed.ToJsonString()),"action with another standalone operation","Mixed standalone");
        Need(Hash(File.ReadAllBytes(Locate(resources,S(r,"file"))))==p.Sha256,"Original action source changed");
    }
    public static void AnimationAndMixed(string resources,string root){
        using var doc=Read(root,"np5b-legacy-sequences");var r=doc.RootElement;var p=Original(resources,r);var k=r.GetProperty("keyframe");int sdf=I(k,"sdf"),page=I(k,"page"),index=I(k,"index"),scene=I(k,"scene");string id=S(k,"id");float frame=F(k,"frame"),value=F(k,"value");var direct=p.CompileAnimationKey(sdf,page,id,index,frame,value);var built=ReplayAndAuthor(p,k.GetProperty("journal"));Need(direct.AsSpan().SequenceEqual(built.Bytes),"Single key direct/journal mismatch");
        var mixed=ReplayAndAuthor(p,r.GetProperty("mixed"));Need(mixed.Sha256!=built.Sha256,"Mixed transaction unchanged");
        var nav=Clone(r.GetProperty("mixed").GetProperty("steps")[0].GetProperty("step"));nav["navigation"]![0]![1]!["destination"]=123;Reject(()=>p.AppendManagedJournal(nav.ToJsonString()),"invalid navigation destination",lookup:true);
        Reject(()=>p.CompileAnimationKey(sdf,page,S(k,"sharedId"),index,frame,value),"shared envelope",lookup:true);
        Reject(()=>p.CompileAnimationKey(sdf,page,id,index,F(k,"duplicateFrame"),value),"duplicate key frame","strictly ordered");
        Reject(()=>p.CompileAnimationKey(sdf,page,id,index,9999,value),"frame outside scene","Key bounds");Reject(()=>p.CompileAnimationKey(sdf,page,id,index,frame,999),"key value outside range","Key bounds");
        var deps=Dependencies(resources,r.GetProperty("dependencies"));
        var old=Prepare(p,sdf,page,deps,scene,frame);var candidate=Package.Parse(built.Bytes);var changed=Prepare(candidate,sdf,page,deps,scene,frame);
        Compare(old,k.GetProperty("before"),"Original key preview");Compare(changed,k.GetProperty("after"),"Edited key preview");Need(old.PositionSha!=changed.PositionSha,"Key edit did not change positions");Need(old==Prepare(p,sdf,page,deps,scene,frame),"Original preview not restored");
        Need(Hash(File.ReadAllBytes(Locate(resources,S(r,"file"))))==p.Sha256,"Original keyframe source changed");
    }
    public static void StructuralKeys(string resources,string root){
        using var doc=Read(root,"key-structure-update");int count=0;
        foreach(var r in doc.RootElement.GetProperty("cases").EnumerateArray().Where(x=>x.TryGetProperty("file",out _))){
            var p=Open(resources,S(r,"file"),S(r,"source"));var t=r.GetProperty("insert");int sdf=I(t,"sdf"),page=I(t,"page"),index=I(t,"index");string id=S(t,"id");float frame=F(t,"frame"),value=F(t,"value");
            var insert=JsonSerializer.Serialize(new{keyStructure=new{sdf,page,id,index,op="insert",frame,value}});var remove=JsonSerializer.Serialize(new{keyStructure=new{sdf,page,id,index,op="remove"}});
            var a=p.AppendManagedJournal(insert);Need(a.Sha256==S(r,"inserted"),"Insert SHA "+S(r,"file"));var b=p.AppendManagedJournal(remove,a.Journal);Need(b.Sha256==S(r,"removed")&&p.ReplayProjectJournal(b.Journal).Bytes.AsSpan().SequenceEqual(b.Bytes),"Insert/remove/replay SHA "+S(r,"file"));
            var old=p.ReadAllAnimationCurves().Single(x=>x.Sdf==sdf&&x.Page==page&&x.Id==id);var final=Package.Parse(b.Bytes).ReadAllAnimationCurves().Single(x=>x.Sdf==sdf&&x.Page==page&&x.Id==id);Need(old.Keys.SequenceEqual(final.Keys),"Retired key round-trip original keys");
            if(count++==0){Reject(()=>p.CompileAnimationKeyStructure(sdf,page,id,0,false),"endpoint removal","interior");Reject(()=>p.CompileAnimationKeyStructure(sdf,page,id,index,true,old.Keys[0].Frame,value),"duplicate insertion frame","bounds");Reject(()=>p.CompileAnimationKeyStructure(sdf,page,"unknown",index,true,frame,value),"unknown structural curve",lookup:true);Reject(()=>p.CompileAnimationKeyStructure(sdf,page,id,index,true,frame,float.PositiveInfinity),"nonfinite key insertion","bounds");var mixed=JsonNode.Parse(insert)!.AsObject();mixed["keyframes"]=JsonSerializer.SerializeToNode(new[]{new{sdf,page,id,index=0,value=1}});Reject(()=>p.AppendManagedJournal(mixed.ToJsonString()),"mixed key structure","Mixed standalone");}
            Need(Hash(File.ReadAllBytes(Locate(resources,S(r,"file"))))==p.Sha256,"Original key structure source changed");Console.WriteLine("PASS insert/remove/replay "+S(r,"file"));
        }Need(count==5,"Structural round-trip fixture count");using var refDoc=Read(root,"np5b-legacy-sequences");var g=refDoc.RootElement.GetProperty("garage");var garage=Open(resources,S(g,"file"),S(g,"sha"));int gs=I(g,"sdf"),gp=I(g,"page");string gid=S(g,"id");Need(garage.ReadAllAnimationCurves().Any(x=>x.Sdf==gs&&x.Page==gp&&x.Id==gid),"Garage valid read-only curve");Reject(()=>garage.CompileAnimationKeyStructure(gs,gp,gid,I(g,"index"),true,F(g,"frame"),F(g,"value")),"streamed garage container");
    }
    public static void ResourceRejections(string resources,string root){
        using var uvDoc=Read(root,"resource-update");var u=uvDoc.RootElement.GetProperty("oracle")[0];var p=Open(resources,S(u,"file"),S(u,"source"));int sdf=I(u,"sdf"),page=I(u,"page"),resource=I(u,"resource");var uv=u.GetProperty("uv").EnumerateArray().Select(v=>v.GetSingle()).ToArray();var row=p.ReadSpriteResources(sdf,page).Single(x=>x.Resource==resource);Need(row.Writable,"UV positive control");
        var step=JsonSerializer.Serialize(new{spriteUv=new{sdf,page,resource,uv}});var good=p.AppendManagedJournal(step);Need(good.Sha256==S(u,"output")&&p.ReplayProjectJournal(good.Journal).Bytes.AsSpan().SequenceEqual(good.Bytes),"UV journal parity");
        var outside=(float[])uv.Clone();outside[0]=-1;foreach(var (bad,name) in new[]{(new float[8],"degenerate"),(outside,"outside range"),(new float[]{1,1,1,0,0,0,0,1},"folded")})Reject(()=>p.CompileSpriteUv(sdf,page,resource,bad),name+" UV","Invalid UV");Reject(()=>p.CompileSpriteUv(sdf,page,-1,uv),"unknown UV resource",lookup:true);
        var mix=JsonNode.Parse(step)!.AsObject();mix["spriteRebind"]=new JsonObject();Reject(()=>p.AppendManagedJournal(mix.ToJsonString()),"mixed UV journal","Mixed standalone");
        using var rebindDoc=Read(root,"sprite-rebind-update");var r=rebindDoc.RootElement.GetProperty("oracle")[0];var q=Open(resources,S(r,"file"),S(r,"source"));int s=I(r,"sdf"),pg=I(r,"page"),obj=I(r,"object"),node=I(r,"node");string name2=S(r,"name");var source=q.ReadSpriteBindings(s,pg).Single(x=>x.Source.Object==obj&&x.Source.Name==name2);Need(source.Source.Node==I(r,"sourceNode")&&source.Choices.Any(x=>x.Node==node),"Rebind positive control");
        var rebindStep=JsonSerializer.Serialize(new{spriteRebind=new{sdf=s,page=pg,@object=obj,name=name2,node}});var bound=q.AppendManagedJournal(rebindStep);Need(bound.Sha256==S(r,"expectedSha")&&q.ReplayProjectJournal(bound.Journal).Bytes.AsSpan().SequenceEqual(bound.Bytes),"Rebind journal parity");
        Reject(()=>q.CompileSpriteBinding(s,pg,obj,name2,source.Source.Node),"same binding",lookup:true);Reject(()=>q.CompileSpriteBinding(s,pg,obj,name2,-1),"unknown binding node",lookup:true);Reject(()=>q.CompileSpriteBinding(s,pg,obj,"wrong",node),"wrong object identity",lookup:true);var mixed=JsonNode.Parse(rebindStep)!.AsObject();mixed["spriteUv"]=new JsonObject();Reject(()=>q.AppendManagedJournal(mixed.ToJsonString()),"mixed sprite journal","Mixed standalone");Need(Hash(File.ReadAllBytes(Locate(resources,S(r,"file"))))==q.Sha256,"Original resource source changed");
    }
    sealed record Summary(int Draws,int Vertices,string IdentitySha,string PositionSha,string UvColorSha,int Candidates);
    static Package[] Dependencies(string resources,JsonElement arr)=>arr.EnumerateArray().Select(e=>Open(resources,S(e,"file"),S(e,"sha"),true)).ToArray();
    static Summary Prepare(Package p,int sdf,int page,Package[] deps,int? scene=null,double? frame=null){
        var audit=p.PrepareScheduledDrawAudit(sdf,page,dependencies:new RenderDependencySet(p,deps),scene:scene,frame:frame,layers:true,camera:true);using var ids=new MemoryStream();using var pos=new MemoryStream();using var uv=new MemoryStream();using var iw=new BinaryWriter(ids);using var pw=new BinaryWriter(pos);using var uw=new BinaryWriter(uv);int vertices=0;
        float Clean(double x)=>x==0?0f:(float)x;foreach(var d in audit.Draws){foreach(int n in new[]{d.Page,d.Object,d.Mode,d.Drawing,d.Applied,d.Vertices.Length,d.Flags,d.Texture==null?0:1})iw.Write(n);if(d.Texture!=null)iw.Write(Convert.FromHexString(d.Texture));foreach(var v in d.Vertices){foreach(double n in new[]{v.X,v.Y,v.Z,v.Rhw})pw.Write(Clean(n));uw.Write(Clean(v.U));uw.Write(Clean(v.V));uw.Write(v.Color);vertices++;}}
        return new(audit.Draws.Count,vertices,Hash(ids.ToArray()),Hash(pos.ToArray()),Hash(uv.ToArray()),audit.Draws.Count(d=>d.Original2dCandidate));
    }
    static void Compare(Summary x,JsonElement e,string tag){Need(x.Draws==I(e,"draws")&&x.Vertices==I(e,"vertices"),tag+" draw/vertex counts");Need(x.IdentitySha==S(e,"identitySha")&&x.PositionSha==S(e,"positionSha")&&x.UvColorSha==S(e,"uvColorSha"),tag+" common-field packet hashes");if(e.TryGetProperty("candidates",out var c))Need(x.Candidates==c.GetInt32(),tag+" 2D candidate count");}
    public static void SfxDependency(string resources,string root){
        using var doc=Read(root,"np5b-legacy-sequences");var r=doc.RootElement;var p=Original(resources,r);var baseDeps=Dependencies(resources,r.GetProperty("dependencies"));var s=r.GetProperty("sfx");var all=baseDeps.Concat(Dependencies(resources,s.GetProperty("dependencies"))).ToArray();int count=0;foreach(var e in s.GetProperty("pages").EnumerateArray()){int sdf=I(e,"sdf"),page=I(e,"page");string tag=S(e,"name");var a=Prepare(p,sdf,page,baseDeps);var b=Prepare(p,sdf,page,all);Compare(a,e,tag+" baseline");Need(a==b,tag+" SFX dependencies changed fallback geometry or texture packets");count++;Console.WriteLine("PASS SFX common packet invariance "+tag);}Need(count==4,"SFX reference pages");
    }
}
