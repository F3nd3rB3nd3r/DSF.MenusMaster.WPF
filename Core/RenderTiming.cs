namespace DSF.MenusMaster.Core;

public sealed record AuthoredTimingNode(int Wrapper,string WrapperName,int Node,int Scene,string SceneName,double First,double Last,double Rate);
public sealed record AuthoredSelection(int Button,string ButtonName,int List,int Index,int Action,int Event,int Wrapper,int Scene,double First,double Last,double Speed,int End);
public sealed record AuthoredTimingPlan(IReadOnlyList<AuthoredTimingNode> Main,IReadOnlyList<AuthoredSelection> Selections,string? MainError,string? ButtonError) {
    public IReadOnlyList<SceneRequest> Requests(double mainPhase,AuthoredSelection? selection=null,double buttonPhase=0) {
        if(MainError!=null)throw new InvalidDataException(MainError);
        if(!double.IsFinite(mainPhase)||mainPhase<0||mainPhase>1||!double.IsFinite(buttonPhase)||buttonPhase<0||buttonPhase>1)throw new InvalidDataException("Normalized phase outside 0–1");
        var rows=Main.Select(n=>new SceneRequest(n.Scene,n.First+(n.Last-n.First)*mainPhase)).ToList();
        if(selection!=null){if(!Selections.Contains(selection)||rows.Any(n=>n.Scene==selection.Scene))throw new InvalidDataException("Selection is unsupported or overlaps Main scene");rows.Add(new(selection.Scene,selection.First+(selection.Last-selection.First)*buttonPhase));}
        if(rows.Count>256||rows.Select(n=>n.Scene).Distinct().Count()!=rows.Count)throw new InvalidDataException("Repeated or oversized scene set");return rows;
    }
}

public sealed partial class Package {
    sealed record TimingNode(int Offset,int Scene,uint Reverse,double Cut,double First,double Last,double Speed,uint OutOfTime);
    sealed record TimingWrapper(int Offset,string Name,double Speed,uint Type,int? Gate,TimingNode[] Nodes);
    const double InheritSceneBound=-666999;
    string TimingName(AdGraph g,int slot)=>g.Ptr(slot) is int p?g.Name(p):"";
    TimingWrapper[] ReadTimingWrappers(Page p,AdGraph g){int a=p.Offset,n=g.Int(a+0x5c);int? arr=g.Ptr(a+0xb4);Need(n<10000&&g.ArrayOk(arr,n,4),"Menu-scene array");var result=new List<TimingWrapper>();
        for(int i=0;i<n;i++){if(g.Ptr(arr!.Value+4*i) is not int m||g.Ptr(m+8)!=a)continue;var nodes=GraphChain(g,g.Ptr(m+0x10),0x20,0x24).Select(q=>new TimingNode(q,RequiredPtr(g,q+0x18),g.Word(q),SceneFloat(g,q+4),SceneFloat(g,q+8),SceneFloat(g,q+0xc),SceneFloat(g,q+0x10),g.Word(q+0x14))).ToArray();result.Add(new(m,TimingName(g,m),SceneFloat(g,m+0xc),g.Word(m+0x14),g.Ptr(m+0x18),nodes));}return result.ToArray();}
    public AuthoredTimingPlan ReadAuthoredTiming(int sdf,int page){var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page&&x.Version==173);var g=RenderGraph(sdf);return ReadAuthoredTiming(p,g);}
    public IEnumerable<(int Sdf,int Page,AuthoredTimingPlan Plan)> ReadAllAuthoredTiming(){foreach(var group in Pages.Where(p=>p.Version==173).GroupBy(p=>p.Sdf)){var g=RenderGraph(group.Key);foreach(var p in group)yield return(p.Sdf,p.Offset,ReadAuthoredTiming(p,g));}}
    AuthoredTimingPlan ReadAuthoredTiming(Page p,AdGraph g){var main=new List<AuthoredTimingNode>();var choices=new List<AuthoredSelection>();string? mainError=null,buttonError=null;TimingWrapper[] wrappers;IReadOnlyList<RenderScene> scenes;
        try{scenes=ReadRenderScenes(p,g);wrappers=ReadTimingWrappers(p,g);Need(wrappers.SelectMany(w=>w.Nodes).All(n=>scenes.Any(s=>s.Offset==n.Scene)),"Wrapper scene outside page");}catch(InvalidDataException ex){return new(main,choices,ex.Message,ex.Message);}
        RenderScene Allowed(int id){var s=scenes.Single(x=>x.Offset==id);Need(s.Flags==0&&s.Gate==0,"Unsupported linked scene gate");return s;}
        try{var starts=wrappers.Where(w=>w.Type==0).ToArray();Need(starts.Length>0,"No authored type-0 wrapper");foreach(var w in starts){Need(w.Gate==null&&double.IsFinite(w.Speed)&&w.Speed>=0,"Unsupported wrapper gate/rate");foreach(var n in w.Nodes){var s=Allowed(n.Scene);Need(n.Reverse==0&&n.OutOfTime==1&&n.Cut==0,"Unsupported Main timing mode");Need(new[]{n.First,n.Last,n.Speed,s.First,s.Last}.All(double.IsFinite)&&n.Speed>=0,"Invalid bounds/rate");double first=n.First==InheritSceneBound?s.First:n.First,last=n.Last==InheritSceneBound?s.Last:n.Last;Need(first>=s.First&&last<=s.Last&&first<=last,"Invalid authored range");main.Add(new(w.Offset,w.Name,n.Offset,s.Offset,s.Name,first,last,w.Speed!=0?w.Speed:n.Speed));}}
            // Validate membership and scene identity before enabling the pose.
            _=SampleSceneSet(p,g,main.Select(n=>new SceneRequest(n.Scene,(n.First+n.Last)/2)).ToArray());
        }catch(InvalidDataException ex){main.Clear();mainError=ex.Message;}
        try{int a=p.Offset,menu=g.Classes.Single(x=>x.Value=="CMenu").Key;var dataNames=new HashSet<string>(StringComparer.OrdinalIgnoreCase);foreach(var (owner,cont) in new[]{(menu,g.Ptr(menu+0x228)),(a,g.Ptr(a+0xbc))}){if(cont is not int c)continue;Need(g.Ptr(c)==menu&&(owner==menu||g.Ptr(c+4)==a),"Data list container owner");foreach(int d in GraphChain(g,g.Ptr(c+8),20,28)){Need(g.Ptr(d+24)==c,"Data list owner");dataNames.Add(TimingName(g,d));}}
            int n=g.Int(a+0x1c);int? q=g.Ptr(a+0x24);Need(n<=100&&g.ArrayOk(q,n,24),"Input zone extent");var seenLists=new HashSet<int>();var seenButtons=new HashSet<int>();
            for(int i=0;i<n;i++){int t=q!.Value+24*i;Need(g.Ptr(t+8)==a,"Input zone owner");if(g.Ptr(t+16) is not int z)continue;Need(z<=g.Size-80,"Button zone extent");for(int j=0;j<4;j++){int l=z+20*j,c=g.Int(l+4);int? arr=g.Ptr(l+8);Need(g.Ptr(l+16)==a&&c<=100&&g.ArrayOk(arr,c,4),"Button zone owner/extent");for(int k=0;k<c;k++){int li=RequiredPtr(g,arr!.Value+4*k);Need(g.Ptr(li+0xa8)==l&&seenLists.Add(li),"Button list owner/identity");int m=(int)(g.Word(li+0x58)&65535);int? ba=g.Ptr(li+0x48);Need(m<=1000&&g.ArrayOk(ba,m,4),"Button array extent");for(int index=0;index<m;index++){int v=RequiredPtr(g,ba!.Value+4*index);Need(g.Ptr(v+0xc0)==li&&g.Classes.GetValueOrDefault(v)?.Contains("button",StringComparison.OrdinalIgnoreCase)==true&&seenButtons.Add(v),"Button owner/index/class");var events=GraphChain(g,g.Ptr(v+0x10),0x10,20).ToArray();Need(events.All(e=>g.Classes.GetValueOrDefault(e)?.StartsWith("CbuttonParam",StringComparison.Ordinal)==true),"Button event class");foreach(int e in events.Where(e=>g.Classes.GetValueOrDefault(e)=="CbuttonParamAnimList"))Need(g.Word(e+4)==3&&e<=g.Size-0xc8,"Animation parameter extent/type");if(g.Word(v+0xb8)!=1||g.Word(v+0xbc)!=(uint)index)continue;
                foreach(int action in new[]{0,1,6,7}){var ev=events.Where(e=>g.Word(e+4)==3&&g.Word(e+8)==(uint)action).ToArray();if(ev.Length!=1)continue;int e=ev[0];if(g.Classes.GetValueOrDefault(e)!="CbuttonParamAnimList")continue;string nm=TimingName(g,e+0x14);if(nm.Length==0||dataNames.Contains(nm)||new[]{0x1c,0x24,0x28,0x2c,0x30,0x34,0x38,0x40,0x44,0x58,0x60}.Any(off=>g.Word(e+off)!=0))continue;double speed=SceneFloat(g,e+0x68);uint end=g.Word(e+0x5c);if(!double.IsFinite(speed)||speed<=0||end>1)continue;var ws=wrappers.Where(w=>string.Equals(w.Name,nm,StringComparison.OrdinalIgnoreCase)).ToArray();if(ws.Length!=1)continue;var w=ws[0];if(w.Type!=5||w.Gate!=null||w.Nodes.Length!=1)continue;var node=w.Nodes[0];var sc=scenes.Single(s=>s.Offset==node.Scene);if(sc.Flags!=0||sc.Gate!=0||node.Cut!=0||node.Reverse!=0||node.First!=InheritSceneBound||node.Last!=InheritSceneBound||!double.IsFinite(sc.First)||!double.IsFinite(sc.Last)||sc.Last<sc.First)continue;choices.Add(new(v,TimingName(g,v+4),li,index,action,e,w.Offset,sc.Offset,sc.First,sc.Last,speed,(int)end));}
            }}}}
        }catch(InvalidDataException ex){choices.Clear();buttonError=ex.Message;}
        return new(main,choices,mainError,buttonError);
    }
}
