using System.Text.Json;

namespace DSF.MenusMaster.Core;

public sealed record RequestedSelection(int List,int Button,string Name,int Index);
public sealed record RequestedCarousel(int Button,int? Minimum,int? Maximum,int? RequestedIndex);
public sealed record RequestedNavigation(int Page,string Name);
public sealed record LifecycleRequestSummary(IReadOnlyList<RequestedSelection> Selections,IReadOnlyList<RequestedCarousel> Carousels,IReadOnlyList<RequestedNavigation> Navigation,int OtherRequests);

/// <summary>Reduce only completed, validated offline requests. This is not native selection state,
/// does not dispatch events, and does not infer a starting index or a successful navigation.</summary>
public static class ManagedLifecycleRequests {
    public static LifecycleRequestSummary Summarize(ManagedActionCatalog cat,ManagedActionResult result){
        if(!result.Completed||result.Effects==null||result.Committed)throw new InvalidDataException("Completed offline action trace required");
        var selections=new Dictionary<int,RequestedSelection>();var carousels=new Dictionary<int,RequestedCarousel>();var navigation=new List<RequestedNavigation>();int other=0;
        foreach(var request in result.Requests){var r=JsonSerializer.SerializeToElement(request);string? kind=r.GetProperty("type").GetString();
            if(kind is "ButtonSelect" or "ButtonSetCarouselRange" or "ButtonSetAnimationIndex" or "ChangePage"){
                if(!r.GetProperty("nativeEventsNotDispatched").GetBoolean())throw new InvalidDataException("Unverified native request");
                var a=r.GetProperty("args");
                if(kind=="ChangePage"){
                    int page=r.GetProperty("page").GetInt32();var p=cat.PageTargets?.SingleOrDefault(x=>x.Offset==page&&x.Name==r.GetProperty("name").GetString());if(p==null)throw new InvalidDataException("Unresolved page request");navigation.Add(new(p.Offset,p.Name));continue;
                }
                int button=r.GetProperty("button").GetInt32();var l=cat.Buttons.Single(x=>x.Buttons.Any(b=>b.Offset==button));var b=l.Buttons.Single(x=>x.Offset==button);
                if(l.Input!=a[1].GetInt32()||l.Zone!=a[2].GetInt32()||!string.Equals(l.Name,a[3].GetString(),StringComparison.OrdinalIgnoreCase)||!string.Equals(b.Name,a[4].GetString(),StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Request ownership mismatch");
                if(kind=="ButtonSelect"){int index=Enumerable.Range(0,l.Buttons.Count).Single(i=>l.Buttons[i].Offset==button);selections[l.Offset]=new(l.Offset,b.Offset,b.Name??"",index);continue;}
                int steps=b.CarouselSteps??throw new InvalidDataException("Unknown carousel steps");var previous=carousels.GetValueOrDefault(button,new RequestedCarousel(button,null,null,null));int x=a[5].GetInt32();
                if(x<0||x>steps)throw new InvalidDataException("Carousel request out of bounds");
                if(kind=="ButtonSetCarouselRange"){int y=a[6].GetInt32();if(y<x||y>steps)throw new InvalidDataException("Carousel range out of bounds");carousels[button]=previous with{Minimum=x,Maximum=y};}
                else carousels[button]=previous with{RequestedIndex=x}; // raw request, not the clamped runtime index
            }else other++;
        }
        return new(selections.Values.ToArray(),carousels.Values.ToArray(),navigation,other);
    }
}

public sealed record MissionPreviewPlan(int Index,int Minimum,int Maximum,int Scene,double Frame,ManagedActionResult Action,LifecycleRequestSummary Requests);
public sealed partial class Package {
    public bool SupportsMissionPreview(int sdf,int page)=>Sha256=="f122dea701d468424bdb07a44262aed5c2da11f34ed1688b97418853be279d28"&&sdf==0x131a020&&page==0x574e58&&Pages.Any(p=>p.Sdf==sdf&&p.Offset==page&&p.Version==173&&p.Name=="MissionBrowser");
    // Serialized startup fixture only. An explicit index samples the authored carousel,
    // independently of native selection/animation state. No save data or invented mission titles.
    public MissionPreviewPlan PrepareMissionPreview(int sdf,int page,int index,RenderDependencySet dependencies){
        Need(SupportsMissionPreview(sdf,page),"Authenticated primary MissionBrowser required");Need(index is >=0 and <=4,"Mission fixture index must be 0–4");
        var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page);var g=new AdGraph(this,sdf);var cat=ReadManagedActions(p,g,true);
        var list=cat.Buttons.Single(l=>l.Offset==0x42b00&&l.Name=="blist"&&l.Input==0&&l.Zone==0);var button=list.Buttons.Single(b=>b.Offset==0x35cb4&&b.Name=="button"&&b.CarouselSteps==19);
        int ev=0x623f00;Need(g.Classes.GetValueOrDefault(ev)=="CbuttonParamAnimList"&&GraphChain(g,g.Ptr(button.Offset+0x10),0x10,20).Contains(ev)&&g.Word(ev+4)==3&&g.Word(ev+8)==0&&g.Word(ev+0x40)==1&&g.Word(ev+0x44)==19&&TimingName(g,ev+0x14)=="missionCycle","Mission carousel event identity");
        var wrapper=ReadTimingWrappers(p,g).Single(w=>w.Offset==0x2ee008&&w.Name=="missionCycle"&&w.Type==5&&w.Gate==null);var node=wrapper.Nodes.Single();Need(node.Scene==0x5a3c20&&node.First==InheritSceneBound&&node.Last==InheritSceneBound&&node.Reverse==1&&node.Cut==0,"Mission carousel wrapper identity");
        var scene=ReadRenderScenes(p,g,true).Single(s=>s.Offset==node.Scene&&s.Name=="missionSelect"&&s.First==0&&s.Last==280&&s.Flags==0&&s.Gate==0);
        var start=cat.Selectable.Single(e=>e.Id=="local:22748"&&e.Name=="start");var arrows=cat.Selectable.Single(e=>e.Id=="local:20956"&&e.Name=="showArrows");var fixture=new ManagedActionFixture{Index=index};var result=ManagedActionInterpreter.RunSequence(cat,new[]{new ManagedActionStep(start.Id),new ManagedActionStep(arrows.Id)},fixture,ReadManagedActionTexts(cat,dependencies),true).Result;
        Need(result.Completed&&result.Effects!=null,"Mission fixture stopped: "+result.Error);var summary=ManagedLifecycleRequests.Summarize(cat,result);var range=summary.Carousels.Single(c=>c.Button==button.Offset);Need(range.Minimum==0&&range.Maximum==4&&range.RequestedIndex==null,"Unexpected serialized mission range");
        // Explicit forward sample of stored scene, intentionally not native wrapper reverse/clock behavior.
        double frame=(float)((double)(float)index*(float)((scene.Last-scene.First)/button.CarouselSteps!.Value)+scene.First);return new(index,0,4,scene.Offset,frame,result,summary);
    }
}
