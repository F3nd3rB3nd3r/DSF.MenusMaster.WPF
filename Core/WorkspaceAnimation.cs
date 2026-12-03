using System.Text.Json;

namespace DSF.MenusMaster.Core;

/// <summary>Revision-scoped timeline projection. Read-only tracks are never promoted to editable curves.</summary>
public sealed record TimelineTrack(RenderTrack Track,string ObjectName,AnimationCurve? Editable,AdChannelDescriptor? Definition=null){
    public string ChannelLabel=>Definition?.Label??$"Channel {Track.Channel}";
}
public sealed record TimelineScene(RenderScene Scene,IReadOnlyList<TimelineTrack> Tracks,AdChannelCatalog? Catalog=null,
    IReadOnlyList<AdSceneMember>? SerializedMembers=null){public string Display=>$"{Scene.Name} [0x{Scene.Offset:X}]";}
public sealed record TimelineBookmark(int Scene,string SceneName,int? Track,int? Object,int? Channel,int? Key,double Frame);
public static partial class WorkspaceAnimation {
    public static IReadOnlyList<int> AuthorableFloatChannels { get; } = Array.AsReadOnly(new[]{0,1,34,35,58});
    public static string CreateSceneStep(Page page,string name,float first,float last,bool authenticated){
        if(!WorkspaceAuthoring.CanAuthor(page,authenticated)||string.IsNullOrEmpty(name)||name.Length>80||!name.All(c=>c is >= 'A' and <= 'Z' or >= 'a' and <= 'z' or >= '0' and <= '9' or '_')||!float.IsFinite(first)||!float.IsFinite(last)||first<0||last<=first||last>100000)throw new InvalidDataException("Invalid scene name, frame range or authoring context.");
        return JsonSerializer.Serialize(new{createSceneV480=new{sdf=page.Sdf,page=page.Offset,name,first,last}});
    }
    public static string CreateFloatChannelStep(Page page,string sceneName,int obj,int channel,float firstValue,float lastValue,bool authenticated){
        if(!WorkspaceAuthoring.CanAuthor(page,authenticated)||!AuthorableFloatChannels.Contains(channel)||!new[]{firstValue,lastValue}.All(v=>float.IsFinite(v)&&(channel==58?v>=0&&v<=1:Math.Abs(v)<=32)))throw new InvalidDataException("Invalid channel or authoring context.");
        var o=page.Objects.Single(x=>x.Offset==obj);return JsonSerializer.Serialize(new{createFloatChannelV480=new{sdf=page.Sdf,page=page.Offset,sceneName,@object=obj,objectName=o.Name,channel,firstValue,lastValue}});
    }
    public static string AuthorFloatChannelStep(Page page,string sceneName,int obj,int channel,IReadOnlyList<AuthoredFloatKey> keys,bool convertConstant,bool authenticated){
        if(!WorkspaceAuthoring.CanAuthor(page,authenticated)||!AuthorableFloatChannels.Contains(channel)||keys.Count is <2 or >128||!keys.All(k=>float.IsFinite(k.Frame)&&float.IsFinite(k.Value)&&(channel==58?k.Value>=0&&k.Value<=1:Math.Abs(k.Value)<=32))||!keys.Zip(keys.Skip(1),(a,b)=>a.Frame<b.Frame).All(x=>x))throw new InvalidDataException("Invalid channel, ordered key list or authoring context.");
        var o=page.Objects.Single(x=>x.Offset==obj);return JsonSerializer.Serialize(new{authorFloatChannelV481=new{sdf=page.Sdf,page=page.Offset,sceneName,@object=obj,objectName=o.Name,channel,keys=keys.Select(k=>new{frame=k.Frame,value=k.Value}).ToArray(),convertConstant}});
    }
    public static bool ValidRange(RenderScene s)=>double.IsFinite(s.First)&&double.IsFinite(s.Last)&&s.First<=s.Last;
    public static IReadOnlyList<TimelineScene> Read(Package package,Page page){
        if(page.Version!=173)return Array.Empty<TimelineScene>();
        var scenes=package.ReadRenderScenes(page.Sdf,page.Offset);
        var curves=package.ReadPageAnimationCurves(page.Sdf,page.Offset);
        return Project(page,scenes,curves,package.ReadAdChannelCatalog(page.Sdf),package.ReadAdSceneMembers(page));
    }
    public static IReadOnlyList<TimelineScene> Project(Page page,IReadOnlyList<RenderScene> scenes,IReadOnlyList<AnimationCurve> curves,AdChannelCatalog? catalog=null,
        IReadOnlyDictionary<int,IReadOnlyList<AdSceneMember>>? members=null){
        var editable=curves.Where(c=>c.Sdf==page.Sdf&&c.Page==page.Offset).ToLookup(c=>(c.Scene,c.Object,c.Track,c.Channel));
        var names=page.Objects.GroupBy(o=>o.Offset).Where(g=>g.Count()==1).ToDictionary(g=>g.Key,g=>g.Single().Name);
        return scenes.Where(ValidRange).Select(s=>new TimelineScene(s,s.Tracks.Select(t=>{
            var candidates=editable[(s.Offset,t.Object,t.Offset,t.Channel)].Take(2).ToArray();
            var c=candidates.Length==1?candidates[0]:null;
            if(c!=null&&(t.Constant!=null||t.Integer||c.SceneName!=s.Name||c.First!=s.First||c.Last!=s.Last||c.Keys.Count!=t.Keys.Count||!c.Keys.Select((k,i)=>k.Frame==t.Keys[i].Frame&&k.Value==t.Keys[i].Value&&k.Shape==t.Keys[i].Shape).All(x=>x)))c=null;
            return new TimelineTrack(t,names.GetValueOrDefault(t.Object,$"0x{t.Object:X}"),c,catalog?.Find(unchecked((uint)t.Channel)));
        }).ToArray(),catalog,members?.GetValueOrDefault(s.Offset))).ToArray();
    }
    public static double ClampFrame(RenderScene scene,double frame){if(!ValidRange(scene)||!double.IsFinite(frame))throw new InvalidDataException("Invalid timeline frame or scene range.");return Math.Clamp(frame,scene.First,scene.Last);}
    public static string? KeyStep(Page page,TimelineTrack row,int keyOffset,float frame,float value,bool authenticated){
        var c=RequireCurve(page,row,authenticated);int i=Index(c,keyOffset);var k=c.Keys[i];
        Validate(c,frame,value);if((i>0&&frame<=c.Keys[i-1].Frame)||(i+1<c.Keys.Count&&frame>=c.Keys[i+1].Frame))throw new InvalidDataException("Keyframes must remain strictly ordered.");
        if(k.Frame==frame&&k.Value==value)return null;
        return JsonSerializer.Serialize(new{keyframes=new[]{new{sdf=page.Sdf,page=page.Offset,id=c.Id,index=i,frame,value}}});
    }
    public static string? TimedKeyStep(Page page,TimelineTrack row,int keyOffset,float frame,float value,bool authenticated){
        if(KeyStep(page,row,keyOffset,frame,value,authenticated)==null)return null;var c=RequireCurve(page,row,authenticated);return JsonSerializer.Serialize(new{timedAnimationKeyV482=new{sdf=page.Sdf,page=page.Offset,id=c.Id,index=Index(c,keyOffset),frame,value}});
    }
    public static string? TcbStep(Page page,TimelineTrack row,int keyOffset,float[] values,bool authenticated){
        var c=RequireCurve(page,row,authenticated);int i=Index(c,keyOffset);var k=c.Keys[i];
        if(k.Shape!=0||values.Length!=3||values.Any(v=>!float.IsFinite(v)||Math.Abs(v)>1)||row.Track.Keys[i].Parameters.Length<3)throw new InvalidDataException("TCB shape and three values within [-1,1] required.");
        if(values.Select(v=>(double)v).SequenceEqual(row.Track.Keys[i].Parameters.Take(3)))return null;
        return JsonSerializer.Serialize(new{keyframes=new[]{new{sdf=page.Sdf,page=page.Offset,id=c.Id,index=i,tcb=values}}});
    }
    public static string InsertBeforeStep(Page page, TimelineTrack row, int keyOffset, float? frame, float? value, bool authenticated)
    {
        var curve = RequireCurve(page, row, authenticated);
        int index = Index(curve, keyOffset);
        if (index == 0) throw new InvalidDataException("Select the later key of the pair.");
        float targetFrame = frame ?? (float)(((double)curve.Keys[index - 1].Frame + curve.Keys[index].Frame) / 2);
        float targetValue = value ?? (float)(RenderEnvelope.ValueAt(row.Track, targetFrame) ?? double.NaN);
        return StructureStep(page, row, keyOffset, true, targetFrame, targetValue, authenticated);
    }
    public static string StructureStep(Page page,TimelineTrack row,int keyOffset,bool insert,float frame,float value,bool authenticated){
        var c=RequireCurve(page,row,authenticated);int i=Index(c,keyOffset);
        if(insert){if(i==0||c.Keys.Count>=128)throw new InvalidDataException("Insert before a non-first key; maximum 128 keys.");Validate(c,frame,value);if(frame<=c.Keys[i-1].Frame||frame>=c.Keys[i].Frame)throw new InvalidDataException("New frame must be strictly between adjacent keys.");}
        else if(i==0||i==c.Keys.Count-1||c.Keys.Count<=2)throw new InvalidDataException("Only interior keys can be removed.");
        return insert?JsonSerializer.Serialize(new{keyStructure=new{sdf=page.Sdf,page=page.Offset,id=c.Id,index=i,op="insert",frame,value}}):JsonSerializer.Serialize(new{keyStructure=new{sdf=page.Sdf,page=page.Offset,id=c.Id,index=i,op="remove"}});
    }
    static AnimationCurve RequireCurve(Page p,TimelineTrack row,bool authenticated){
        var c=row.Editable;if(!WorkspaceAuthoring.CanAuthor(p,authenticated)||c==null||c.Sdf!=p.Sdf||c.Page!=p.Offset||c.Track!=row.Track.Offset||c.Object!=row.Track.Object||c.Channel!=row.Track.Channel||!p.Objects.Any(o=>o.Offset==c.Object&&o.Name==c.ObjectName))throw new InvalidDataException("Selected track is not an editable private curve in this revision.");return c;
    }
    static int Index(AnimationCurve c,int offset){var indices=c.Keys.Select((k,i)=>(k,i)).Where(x=>x.k.Offset==offset).Take(2).ToArray();if(indices.Length!=1)throw new InvalidDataException("Selected key no longer belongs to this curve.");return indices[0].i;}
    static void Validate(AnimationCurve c,float frame,float value){if(!float.IsFinite(frame)||!float.IsFinite(value)||frame<Math.Min(c.First,c.Last)||frame>Math.Max(c.First,c.Last)||(c.Channel==58?(value<0||value>1):Math.Abs(value)>32))throw new InvalidDataException("Frame or value is outside the verified keyframe bounds.");}
}
