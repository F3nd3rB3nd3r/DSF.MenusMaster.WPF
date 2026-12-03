namespace DSF.MenusMaster.Core;

public sealed record SceneRequest(int Scene,double Frame);
public sealed record ActivationObject(uint Flags,int Low20,int Count) {
    public bool Eligible=>(Flags&1)!=0&&(Flags&0x4304)==0&&(Low20&255)!=0;
}
public sealed record ActivationSummary(int Objects,int ActiveScenes,int Referenced,int Shared,int Eligible,int BlockedOther);
public sealed record SceneActivationAudit(IReadOnlyDictionary<int,ActivationObject> Objects,IReadOnlyList<int> ActiveScenes,SceneSample Sample,ActivationSummary Summary);

/// <summary>Scalar authored scene membership diagnostic only. No callbacks or native state writes.</summary>
public sealed class SceneActivationState {
    readonly Dictionary<int,ActivationObject> objects;
    readonly Dictionary<int,RenderScene> scenes;
    readonly HashSet<int> active=new();
    public SceneActivationState(IReadOnlyDictionary<int,ActivationObject> source,IEnumerable<RenderScene> sceneList){
        objects=source.ToDictionary(x=>x.Key,x=>x.Value);scenes=sceneList.ToDictionary(s=>s.Offset);
        Require(objects.Values.All(o=>o.Count==0&&o.Low20>=0&&o.Low20<=255),"Unsupported initial scene counter");Require(scenes.Values.All(s=>s.Members.Distinct().Count()==s.Members.Count&&s.Members.All(objects.ContainsKey)),"Invalid authored scene membership");
    }
    static void Require(bool ok,string message){if(!ok)throw new InvalidDataException(message);}
    public bool Transition(int scene,bool on){Require(scenes.TryGetValue(scene,out var s)&&s.Flags==0&&s.Gate==0,"Unsupported scene identity or gate");if(active.Contains(scene)==on)return false;
        int delta=on?1:-1;foreach(int id in s!.Members)Require(objects[id].Count+delta>=0&&objects[id].Count+delta<=32767,"Scene reference count bounds");
        foreach(int id in s.Members){var o=objects[id];int count=o.Count+delta;uint flags=on&&count>0?o.Flags&~4u:!on&&count<=0?o.Flags|4u:o.Flags;objects[id]=o with{Count=count,Flags=flags};}
        if(on)active.Add(scene);else active.Remove(scene);return true;
    }
    internal void ApplyActivationChannels(IReadOnlyDictionary<int,Dictionary<int,double>> values){foreach(var (id,channels) in values)if(channels.TryGetValue(62,out double value)&&objects.TryGetValue(id,out var stored))objects[id]=ActivationChannelPreview.Apply(stored,value);}
    public bool Eligible(int id)=>objects.TryGetValue(id,out var o)&&o.Eligible;
    public IReadOnlyDictionary<int,ActivationObject> Snapshot()=>objects.ToDictionary(x=>x.Key,x=>x.Value);
    public IReadOnlyList<int> ActiveScenes=>active.OrderBy(x=>x).ToArray();
    public ActivationSummary Summary()=>new(objects.Count,active.Count,objects.Values.Count(o=>o.Count>0),objects.Values.Count(o=>o.Count>1),objects.Values.Count(o=>o.Eligible),objects.Values.Count(o=>o.Count>0&&!o.Eligible));
}

public sealed partial class Package {
    Dictionary<int,ActivationObject> ActivationObjects(Page p,AdGraph g)=>p.Objects.ToDictionary(o=>o.Offset,o=>new ActivationObject(o.Flags,(int)(g.Word(o.Offset+0x20)&255),unchecked((short)(g.Word(o.Offset+0x28)>>16))));
    public SceneActivationState CreateSceneActivation(int sdf,int page){var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page&&x.Version==173);var g=new AdGraph(this,sdf);return new(ActivationObjects(p,g),ReadRenderScenes(p,g));}
    public SceneActivationAudit SampleSceneSet(int sdf,int page,IReadOnlyList<SceneRequest> requests,bool camera=false,bool textScale=false,bool spriteDimensions=false,bool activationChannels=false){var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page&&x.Version==173);var g=new AdGraph(this,sdf);return SampleSceneSet(p,g,requests,camera,textScale,spriteDimensions,activationChannels);}
    SceneActivationAudit SampleSceneSet(Page p,AdGraph g,IReadOnlyList<SceneRequest> requests,bool camera=false,bool textScale=false,bool spriteDimensions=false,bool activationChannels=false){Need(requests.Count<=256&&requests.Select(x=>x.Scene).Distinct().Count()==requests.Count,"Repeated or oversized scene set");var scenes=RenderScenesForSampling(p,g,camera,textScale,spriteDimensions,activationChannels);var state=new SceneActivationState(ActivationObjects(p,g),scenes);var values=new Dictionary<int,Dictionary<int,double>>();var rejected=new HashSet<(int,int)>();int unresolved=0,conflicts=0;
        foreach(var request in requests){var sc=scenes.Single(s=>s.Offset==request.Scene);Need(double.IsFinite(request.Frame)&&double.IsFinite(sc.First)&&double.IsFinite(sc.Last)&&request.Frame>=Math.Min(sc.First,sc.Last)&&request.Frame<=Math.Max(sc.First,sc.Last),"Frame outside authored scene bounds");state.Transition(sc.Offset,true);foreach(var track in sc.Tracks){double? value=RenderEnvelope.ValueAt(track,request.Frame);if(value is not double n||!double.IsFinite(n)||!float.IsFinite((float)n)){unresolved++;continue;}double v=(float)n;if(!values.TryGetValue(track.Object,out var channels))values[track.Object]=channels=new();var id=(track.Object,track.Channel);if(rejected.Contains(id))continue;if(channels.TryGetValue(track.Channel,out var old)&&old!=v){channels.Remove(track.Channel);rejected.Add(id);conflicts++;}else channels[track.Channel]=v;}}
        if(activationChannels)state.ApplyActivationChannels(values);
        return new(state.Snapshot(),state.ActiveScenes,new(-1,0,values,unresolved,conflicts),state.Summary());
    }
}
