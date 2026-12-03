using System.Text.Json;
using DSF.MenusMaster.Core;

public static class ManagedLifecycleTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException(tag);}
    static int I(JsonElement e,string k)=>e.GetProperty(k).GetInt32();
    static string? S(JsonElement e,string k)=>e.GetProperty(k).GetString();
    static string Locate(string root,string n){var f=Path.Combine(root,n);return File.Exists(f)?f:Path.Combine(root,System.Text.RegularExpressions.Regex.Replace(n,@"\(\d+\)",""));}
    static readonly JsonSerializerOptions Opt=new(){PropertyNamingPolicy=JsonNamingPolicy.CamelCase};
    public static void Run(string resources,string root){
        using var oracle=JsonDocument.Parse(File.ReadAllBytes(Path.Combine(root,"evidence","managed-lifecycle-oracle.json")));var doc=oracle.RootElement;
        var pkg=Package.Open(Locate(resources,"GUI_FrontEnd(10).fchunk"));Need(pkg.Sha256==S(doc,"sourceSha"),"Source authentication");
        var deps=doc.GetProperty("dependencies").EnumerateArray().Select(e=>{var p=Package.Open(Locate(resources,S(e,"file")!),true);Need(p.Sha256==S(e,"sha"),"Dependency authentication");return p;}).ToArray();var dependencySet=new RenderDependencySet(pkg,deps);
        var catalogs=new Dictionary<(int,int),(ManagedActionCatalog Catalog,IReadOnlyDictionary<int,ManagedActionText> Texts)>();
        (ManagedActionCatalog Catalog,IReadOnlyDictionary<int,ManagedActionText> Texts) Get(int sdf,int page){if(!catalogs.TryGetValue((sdf,page),out var ctx)){var cat=pkg.ReadManagedActions(sdf,page);ctx=(cat,pkg.ReadManagedActionTexts(cat,dependencySet));catalogs.Add((sdf,page),ctx);}return ctx;}
        var chapter=Get(0x131a020,0x57a738);int texts=0;foreach(var e in doc.GetProperty("textResources").EnumerateArray()){int q=I(e,"offset");Need(chapter.Catalog.Resources.Any(r=>r.Name==S(e,"name")&&r.Offset==q&&r.Class=="CResText"),"Text identity");var t=chapter.Texts[q];Need(t.Raw==S(e,"raw")&&t.Resolved==S(e,"resolved"),"Text decoding/translation: "+S(e,"name"));texts++;}
        int completed=0,stopped=0,steps=0;foreach(var e in doc.GetProperty("cases").EnumerateArray()){var ctx=Get(I(e,"sdf"),I(e,"page"));var seq=e.GetProperty("ids").EnumerateArray().Select(x=>new ManagedActionStep(x.GetString()!)).ToArray();var fixture=ManagedActionFixture.Parse(e.GetProperty("fixture").GetRawText());var result=ManagedActionInterpreter.RunSequence(ctx.Catalog,seq,fixture,e.GetProperty("textGetter").GetBoolean()?ctx.Texts:null);var actual=JsonSerializer.SerializeToElement(result.Result,Opt);var want=e.GetProperty("result");foreach(var key in new[]{"completed","error","steps","calls","commands","requests","committed","effects"})Need(JsonElement.DeepEquals(actual.GetProperty(key),want.GetProperty(key)),ctx.Catalog.PageName+" / "+string.Join(" → ",seq.Select(x=>x.Id))+" / "+key+" mismatch\nactual: "+actual.GetProperty(key)+"\nexpected: "+want.GetProperty(key)+"\ntrace error: "+(result.Result.Error??"<none>")+"\nlast command: "+(result.Result.Commands.Count==0?"<none>":$"0x{result.Result.Commands[^1]:x}")+"\nlast callback: "+(result.Result.Calls.Count==0?"<none>":JsonSerializer.Serialize(result.Result.Calls[^1],Opt)));Need(result.RequestedEntries==seq.Length&&result.Result.Completed==(result.CompletedEntries==seq.Length)&&!result.Result.Committed,"Sequence accounting");if(result.Result.Completed){completed++;steps+=result.CompletedEntries;}else stopped++;
            if(ctx.Catalog.Sdf==0x131a020&&ctx.Catalog.PageName=="ChapterSelect"&&result.Result.Completed&&seq.Length==1){var page=pkg.Pages.Single(x=>x.Sdf==ctx.Catalog.Sdf&&x.Offset==ctx.Catalog.Page);var effects=result.Result.Effects!;Need(effects.Texts.Length==5&&effects.Channels.Length==5,"Chapter population outputs");var projected=ManagedActionProjection.MergeChannels(page.Objects,null,effects.Channels,true);Need(projected.Applied==5&&projected.Conflicts==0&&projected.Unsupported==0,"Chapter channel candidates");if(!e.GetProperty("fixture").TryGetProperty("variables",out _)){var audit=pkg.PrepareScheduledDrawAudit(page.Sdf,page.Offset,1280,720,dependencySet,camera:true,actionTrace:result.Result,projectActionChannels:true);Need(audit.Omissions.Any(x=>x.Contains("5 candidate writes")),"Chapter channel projection integration");}}
        }
        foreach(var (first,unlocked) in new[]{(1,1),(2,3),(5,9)}){
            var plan=pkg.PrepareChapterLabels(0x131a020,0x57a738,first,unlocked,dependencySet);Need(plan.Slots.Count==5&&plan.SerializedSelectedValue==1,"Chapter label plan shape");
            var expected=doc.GetProperty("cases").EnumerateArray().Single(e=>I(e,"sdf")==0x131a020&&e.GetProperty("fixture").TryGetProperty("variables",out var v)&&v.TryGetProperty("currentChapterState",out var state)&&state.GetInt32()==first-1&&I(v,"chaptersUnlocked")==unlocked).GetProperty("result").GetProperty("effects");
            Need(JsonElement.DeepEquals(JsonSerializer.SerializeToElement(plan.Action.Effects,Opt),expected),"Chapter label plan effects");
            for(int i=0;i<5;i++){var slot=plan.Slots[i];Need(slot.Slot==i+1&&slot.Alpha==(first+i<=unlocked?1d:(double)(float).4),"Chapter label plan slot");}
        }
        Need(!pkg.SupportsChapterLabels(0x1b54020,0x70764),"Secondary chapter page is outside primary profile");
        foreach(var (first,unlocked) in new[]{(0,1),(6,9),(1,0),(1,10)}){bool rejected=false;try{pkg.PrepareChapterLabels(0x131a020,0x57a738,first,unlocked,dependencySet);}catch(InvalidDataException){rejected=true;}Need(rejected,"Invalid chapter fixture range");}
        Synthetic();Console.WriteLine($"PASS {texts} resource strings, {completed} completed sequences ({steps} steps), {stopped} bounded stops, synthetic state and projection tests");
    }
    static void Synthetic(){
        ActionAtom Literal(object v)=>new(1,v is string?7:1,0,0,0,null,null,v);
        ActionAtom Variable(int q,int type=2)=>new(2,type,(uint)q,0,0,q,null,null);
        ActionAtom Op(int n)=>new(3,0,0,n,0,null,null,null);
        ActionAtom Fn(string n,int count)=>new(4,10,0,1,count,null,n,null);
        ActionCommand Std(int n,params ActionAtom[] a)=>new(n,"CExpressionItemStd",a,null);
        ActionEntry Entry(string name,params ActionCommand[] a)=>new(name,"local",0,name,name,Array.Empty<ActionAtom>(),a);
        var cat=new ManagedActionCatalog(0,0,"Synthetic",new[]{
            Entry("increment",Std(1,Variable(4),Variable(4),Literal(1d),Op(8),Op(18))),
            Entry("write",Std(2,Literal(1d),Literal("Label"),Literal("updated"),Fn("UpdateTextResource",3))),
            Entry("read",Std(3,Variable(8,8),Literal("Label"),Fn("GetTextResource",2))),
            Entry("fail",Std(4,Fn("NotImplemented",0))),
            Entry("wrongDest",Std(5,Variable(4),Literal("Label"),Fn("GetTextResource",2))),
            Entry("predicate",new ActionCommand(6,"CExpressionItemIf",new[]{Variable(8,8),Literal("Label"),Fn("GetTextResource",2)},null))},
            new[]{new ActionVariable(4,"value",0,0d),new ActionVariable(8,"text",1,"")},Array.Empty<ActionDataList>(),new[]{new ActionResource("Label",100,"CResText",101)},Array.Empty<ActionButtonList>(),Array.Empty<ActionObject>(),Array.Empty<ActionWrapper>());
        var texts=new Dictionary<int,ManagedActionText>{{100,new(100,"ID:10","original")}};
        ManagedActionSequenceResult Run(params string[] ids)=>ManagedActionInterpreter.RunSequence(cat,ids.Select(x=>new ManagedActionStep(x)).ToArray(),textResources:texts);
        var a=Run("increment","increment","write","read");Need(a.Result.Completed&&a.CompletedEntries==4&&a.Result.Effects!.Variables.Any(x=>x.Name=="value"&&(double)x.Value==2)&&a.Result.Effects.Variables.Any(x=>x.Name=="text"&&(string)x.Value=="updated"),"Persistent variables and resource read-after-write");
        var b=Run("increment","fail");Need(!b.Result.Completed&&b.CompletedEntries==1&&b.Result.Effects==null,"Atomic failure discards earlier state");
        var c=Run("read");Need(c.Result.Completed&&(string)c.Result.Effects!.Variables.Single().Value=="original","New sequence starts from original resource state");
        Need(!Run("wrongDest").Result.Completed&&!Run("predicate").Result.Completed&&!Run().Result.Completed&&!Run(Enumerable.Repeat("increment",33).ToArray()).Result.Completed,"Getter/sequence rejection");
        Need(!ManagedActionInterpreter.Run(cat,"read").Completed,"Legacy interpreter getter remains opt-in");
        var missing=ManagedActionInterpreter.RunSequence(cat,new[]{new ManagedActionStep("read")},textResources:new Dictionary<int,ManagedActionText>{{100,new(100,"ID:10",null)}});Need(!missing.Result.Completed&&missing.Result.Effects==null,"Missing localization rejection");
        MenuObject Obj(int id,string kind)=>new(id,kind,"x"+id,null,1,0,0,null,null,false,false,null,null,null,null,null);
        var objects=new[]{Obj(1,"CObjectText"),Obj(2,"CObjectSprite3D")};var original=new SceneSample(10,0,new Dictionary<int,Dictionary<int,double>>{{1,new(){{0,.5},{1,.25}}}},0,0);
        var writes=new[]{new ActionChannelWrite(1,new(){{0,.5},{1,.75},{58,.4},{53,1},{57,1.5}}),new ActionChannelWrite(2,new(){{14,2},{34,2}})};
        var p=ManagedActionProjection.MergeChannels(objects,original,writes,true);Need(p.Applied==2&&p.Unchanged==1&&p.Conflicts==1&&p.Unsupported==3&&p.Sample.Values[1][1]==.25&&p.Sample.Values[1][58]==(float).4&&p.Sample.Values[2][14]==2&&!original.Values[1].ContainsKey(58),"Projection merge, conflicts and immutability");
        var q=ManagedActionProjection.MergeChannels(objects,original with{Conflicts=1},writes,true);Need(q.Applied==0&&q.Conflicts==3,"Unresolved authored conflict conservatively blocks additions");
        bool rejected=false;try{ManagedActionProjection.MergeChannels(objects,null,new[]{new ActionChannelWrite(999,new(){{0,1}})},false);}catch(InvalidDataException){rejected=true;}Need(rejected,"Unknown channel target rejection");
    }
}
