using System.Text.Json;

namespace DSF.MenusMaster.Core;

/// <summary>One high-level placement. The source identifies a visual style, not a native input donor.
/// Coordinates are authored root coordinates, not viewport pixels.</summary>
public sealed record VisualToolboxPlacement(string Kind,int SourcePage,int SourceObject,string SourceName,string Name,float X,float Y,string? Text,int Destination=-1,int List=-1,bool Sound=false,float FeedbackOffset=0);
public sealed record VisualToolboxStyle(int Page,int Object,string Name,string Class,float X,float Y,string? Text,string? Texture);

public static class WorkspaceVisualToolbox {
    public static string ClassFor(string kind)=>kind switch{
        "text" or "button" or "page" or "back"=>"CObjectText", "sprite"=>"CObjectSprite", "container"=>"CObjectEmpty2D", "mesh"=>"CObjectMesh2D", _=>throw new InvalidDataException("Unknown visual toolbox item")};
    public static bool IsControl(string kind)=>kind is "button" or "page" or "back";
    public static string ControlName(string name)=>name+"_Control";
    public static string ResourceName(string name)=>name+"_Resource";
    public static string SceneName(string name,bool selected)=>name+(selected?"_Select":"_Deselect");
    public static string Step(Package package,Page page,VisualToolboxPlacement placement,string revision,bool authenticated,bool expanded=false,bool multiScene=false,bool shellProfile=false){
        if(!authenticated||package.Sha256!=revision||page.Version!=173||!package.Pages.Any(p=>p.Sdf==page.Sdf&&p.Offset==page.Offset&&p.Name==page.Name))throw new InvalidDataException("Protected or stale toolbox revision");
        package.InspectVisualPlacement(page.Sdf,page.Offset,placement,expanded,multiScene,shellProfile);
        var operation=new{sdf=page.Sdf,page=page.Offset,kind=placement.Kind,sourcePage=placement.SourcePage,sourceObject=placement.SourceObject,sourceName=placement.SourceName,name=placement.Name,x=placement.X,y=placement.Y,text=placement.Text,destination=placement.Destination,list=placement.List,sound=placement.Sound,feedbackOffset=placement.FeedbackOffset};
        return JsonSerializer.Serialize(new Dictionary<string,object>{{shellProfile?"placeVisualV500":multiScene?"placeVisualV492":expanded?"placeVisualV491":"placeVisualV490",operation}});
    }
}

public sealed partial class Package {
    // Leaf 2D roots and explicitly requested cross-page container shells. Never import another page's
    // control events, non-Main animation memberships or hierarchy implicitly.
    private GroupMemberPlan PlanToolboxStyle(AdGraph g,Page source,Page target,MenuObject o,bool expanded,bool multiScene,bool shellProfile){
        bool shell=shellProfile&&o.Class=="CObjectEmpty2D"&&source.Offset!=target.Offset;
        Need(o.Parent==null&&(shell||source.Objects.All(t=>t.Parent!=o.Offset)),"Toolbox requires a standalone visual style (or a cross-page container shell)");
        GroupMemberPlan[] plans=source.Offset==target.Offset?PlanGroup(g,source,o.Offset,o.Name,out _,true):PlanCrossPageCopy(g,source,target,o.Offset,o.Name,expanded,multiScene,shell).Members;
        Need(plans.Length==1,"Toolbox does not implicitly copy a subtree");var m=plans[0];
        Need(m.Scenes.All(s=>g.Name(RequiredPtr(g,s.Scene))=="Main"&&s.Tracks.All(t=>!t.Animator.HasValue)),"Choose a static Main-scene style; animated styles use the duplication tools");
        Need(o.PrivatePosition&&o.Pivot is {Length:8}&&o.Pivot.All(float.IsFinite),"Private finite root position required");
        if(source.Offset==target.Offset)Need(m.Channels.Take(2).Select(c=>c.Id).SequenceEqual(new uint[]{0,1}),"Same-page clone requires both reset axes");
        if(o.Class is "CObjectText" or "CObjectSprite")_=PlanResourceFork(source,g,o);
        return m;
    }
    public VisualToolboxStyle[] ReadVisualToolboxStyles(int sdf,int page,int sourcePage,string kind,bool expanded=false,bool multiScene=false,bool shellProfile=false){
        string cls=WorkspaceVisualToolbox.ClassFor(kind);var target=Pages.Single(p=>p.Sdf==sdf&&p.Offset==page&&p.Version==173);var source=Pages.Single(p=>p.Sdf==sdf&&p.Offset==sourcePage&&p.Version==173);var g=new AdGraph(this,sdf);var result=new List<VisualToolboxStyle>();
        foreach(var o in source.Objects.Where(o=>o.Class==cls&&o.Parent==null).OrderBy(o=>o.Name,StringComparer.Ordinal).ThenBy(o=>o.Offset))try{
            _=PlanToolboxStyle(g,source,target,o,expanded,multiScene,shellProfile);result.Add(new(sourcePage,o.Offset,o.Name,o.Class,o.Pivot![6],o.Pivot[7],o.StoredText,o.TextureUid));
        }catch(Exception e) when(e is InvalidDataException or InvalidOperationException or ArgumentException or KeyNotFoundException or OverflowException){}
        return result.ToArray();
    }
    public void InspectVisualPlacement(int sdf,int page,VisualToolboxPlacement p,bool expanded=false,bool multiScene=false,bool shellProfile=false){
        string cls=WorkspaceVisualToolbox.ClassFor(p.Kind);bool control=WorkspaceVisualToolbox.IsControl(p.Kind);
        Need(p.Name.Length is >=1 and <=80&&p.Name.All(c=>c>=33&&c<=126),"Use a unique printable ASCII object name (1–80 characters)");
        Need(float.IsFinite(p.X)&&float.IsFinite(p.Y)&&Math.Abs(p.X)<=32&&Math.Abs(p.Y)<=32&&float.IsFinite(p.FeedbackOffset)&&Math.Abs(p.X+p.FeedbackOffset)<=32&&Math.Abs(p.FeedbackOffset)<=1,"Authored position or feedback outside safe bounds");
        Need(p.List>=-1&&p.Destination>=-1&&(p.Kind=="page")== (p.Destination>=0)&&(control||p.List==-1&&!p.Sound&&p.FeedbackOffset==0),"Invalid control options");
        Need((cls=="CObjectText")== (p.Text!=null)&& (p.Text==null||StoredTextAuthoring.IsSupported(p.Text)),"Text styles require a printable ASCII label or canonical localization reference");
        var dst=Pages.Single(t=>t.Sdf==sdf&&t.Offset==page&&t.Version==173);var src=Pages.Single(t=>t.Sdf==sdf&&t.Offset==p.SourcePage&&t.Version==173);
        var o=src.Objects.Single(t=>t.Offset==p.SourceObject&&t.Name==p.SourceName&&t.Class==cls);Need(!dst.Objects.Any(t=>string.Equals(t.Name,p.Name,StringComparison.OrdinalIgnoreCase)),"Duplicate visual name");
        var g=new AdGraph(this,sdf);var plan=PlanToolboxStyle(g,src,dst,o,expanded,multiScene,shellProfile);var xy=new[]{p.X,p.Y};for(int i=0;i<2;i++)if(xy[i]!=o.Pivot![6+i])Need(plan.Channels.Count(c=>c.Id==(uint)i)==1,"Style has no private reset value for the requested axis");
        if(control){var rows=RegisteredButtons(dst,g);Need(!rows.Any(r=>string.Equals(g.Name(RequiredPtr(g,r.Button+4)),WorkspaceVisualToolbox.ControlName(p.Name),StringComparison.OrdinalIgnoreCase)),"Duplicate generated control name");Need(p.List==-1||rows.Any(r=>r.List==p.List),"Unknown destination input list");if(p.Kind=="page")Need(Pages.Count(t=>t.Sdf==sdf&&t.Offset==p.Destination&&t.Version==173)==1,"Choose a destination page in the same SDF");if(p.Sound)Need(ReadNativeControlSoundPreset(sdf,p.Kind)!=null,"No verified sound preset for this native class");}
    }
    // Newly copied style has private transform, reset values and static tracks.
    // Update all three, before registering the control. Do not change legacy layout journals.
    private byte[] MoveToolboxRoot(int sdf,int page,MenuObject o,float x,float y){
        var p=Pages.Single(t=>t.Sdf==sdf&&t.Offset==page);var g=new AdGraph(this,sdf);var plan=PlanGroupMember(g,p,o,ReadStructuralHierarchy(p,g).ToDictionary(n=>n.Object),true);
        var target=new[]{x,y};var old=o.Pivot!.Skip(6).ToArray();var output=CompileBasePosition(sdf,page,o.Offset,o.Name,x,y);var writes=new Dictionary<int,uint>();
        void Write(int a,float value){Need(float.IsFinite(value)&&Math.Abs(value)<=32&&a>=0&&a%4==0&&a<=g.Size-4&&!g.Relocations.Contains(a)&&!g.Classes.ContainsKey(a)&&Enumerable.Range(a+1,3).All(q=>!g.Relocations.Contains(q)&&!g.Classes.ContainsKey(q)&&!g.Incoming.ContainsKey(q))&&writes.TryAdd(a,unchecked((uint)BitConverter.SingleToInt32Bits(value))),"Protected or overlapping placement value");PutWord(output,g.Start+a,writes[a]);}
        for(int i=0;i<2;i++){if(old[i]==target[i])continue;var r=plan.Channels.Single(c=>c.Id==(uint)i);Need(g.Word(r.Value)==unchecked((uint)BitConverter.SingleToInt32Bits(old[i])),"Reset value disagrees with base");Write(r.Value,target[i]);
            foreach(var t in LayoutTracks(g,p,o.Offset).Where(t=>t.Channel==i)){Need(t.Value.HasValue,"Animated or shared position is not a toolbox style");int a=t.Value!.Value;float v=BitConverter.Int32BitsToSingle(unchecked((int)g.Word(a)));Write(a,(float)((double)v+target[i]-old[i]));}}
        var check=Parse(output);var cp=check.Pages.Single(t=>t.Sdf==sdf&&t.Offset==page);var co=cp.Objects.Single(t=>t.Offset==o.Offset&&t.Name==o.Name);var cg=new AdGraph(check,sdf);Need(co.Pivot!.Skip(6).SequenceEqual(target)&&writes.All(w=>cg.Word(w.Key)==w.Value)&&cg.Relocations.SetEquals(g.Relocations)&&cg.Classes.Keys.ToHashSet().SetEquals(g.Classes.Keys),"Placement reparse mismatch");_=PlanGroupMember(cg,cp,co,ReadStructuralHierarchy(cp,cg).ToDictionary(n=>n.Object),true);return output;
    }
    public byte[] CompileVisualPlacement(int sdf,int page,VisualToolboxPlacement p,bool expanded=false,bool multiScene=false,bool shellProfile=false){
        Need(CanCompile,"Authenticated original or replay-verified session required");InspectVisualPlacement(sdf,page,p,expanded,multiScene,shellProfile);
        var source=Pages.Single(t=>t.Sdf==sdf&&t.Offset==p.SourcePage);var style=source.Objects.Single(t=>t.Offset==p.SourceObject);var originalPage=Pages.Single(t=>t.Sdf==sdf&&t.Offset==page);var oldLogic=ReadWorkspaceLogic(sdf,page);
        var current=this;byte[]? result=null;
        Page Target()=>current.Pages.Single(t=>t.Sdf==sdf&&t.Offset==page);
        MenuObject Added()=>Target().Objects.Single(t=>t.Name==p.Name);
        void Apply(string stage,Func<Package,byte[]> compile){try{var bytes=compile(current);var next=Parse(bytes);Need(next.Sha256!=current.Sha256,"No change");Need(next.Blocks.Count==current.Blocks.Count&&next.Pages.Count==current.Pages.Count,"Placement changed page inventory");next.journalVerified=true;next.journalButtonProofName=journalButtonProofName;current=next;result=bytes;}catch(Exception e) when(e is InvalidDataException or InvalidOperationException or ArgumentException or KeyNotFoundException or OverflowException or NotSupportedException){throw new InvalidDataException("Toolbox "+stage+": "+e.Message,e);}}
        // Clone at original coordinates so all relative position data is preserved
        // until the dedicated placement update can move the reset and scene values together.
        Apply("visual creation",q=>p.SourcePage==page?q.CompileGroupDuplicateCore(sdf,page,p.SourceObject,p.SourceName,p.Name,style.Pivot![6],style.Pivot[7],true):q.CompileCrossPageCopy(sdf,p.SourcePage,p.SourceObject,p.SourceName,page,p.Name,expanded,multiScene,shellProfile&&style.Class=="CObjectEmpty2D"));
        if(Added().Pivot![6]!=p.X||Added().Pivot![7]!=p.Y)Apply("root position",q=>q.MoveToolboxRoot(sdf,page,Added(),p.X,p.Y));
        if(style.Class is "CObjectText" or "CObjectSprite")Apply("private resource",q=>q.CompileResourceFork(sdf,page,Added().Offset,p.Name,WorkspaceVisualToolbox.ResourceName(p.Name)));
        if(p.Text!=null&&Added().StoredText!=p.Text)Apply("stored text",q=>q.CompileStoredText(sdf,page,Added().Offset,p.Name,p.Text));
        bool control=WorkspaceVisualToolbox.IsControl(p.Kind);string buttonName=WorkspaceVisualToolbox.ControlName(p.Name);
        if(control)Apply("native registration",q=>q.CompileNativeControl(sdf,page,p.Kind,Added().Offset,p.Name,buttonName,p.Destination,p.List,p.Sound));
        if(control&&p.FeedbackOffset!=0){
            // Optional explicit horizontal select/deselect preset, with distinct
            // local scenes and reciprocal endpoints. No activation semantics invented.
            foreach(bool selected in new[]{true,false}){string scene=WorkspaceVisualToolbox.SceneName(p.Name,selected);float a=selected?p.X:p.X+p.FeedbackOffset,b=selected?p.X+p.FeedbackOffset:p.X;
                Apply("feedback scene",q=>q.CompileCreateSceneV480(sdf,page,scene,0,10));
                Apply("feedback curve",q=>q.CompileAuthorFloatChannelV481(sdf,page,scene,Added().Offset,p.Name,0,new[]{new AuthoredFloatKey(0,a),new AuthoredFloatKey(10,b)},false));
                Apply("feedback binding",q=>q.CompileBindButtonAnimationV482(sdf,page,q.ReadWorkspaceLogic(sdf,page).Buttons.Single(t=>t.Name==buttonName).Offset,buttonName,selected?0:1,scene));
            }
        }
        var final=Added();var finalLogic=current.ReadWorkspaceLogic(sdf,page);Need(Target().Objects.Count==originalPage.Objects.Count+1&&final.Class==style.Class&&final.Parent==null&&Target().Objects.All(t=>t.Parent!=final.Offset)&&final.Pivot!.Skip(6).SequenceEqual(new[]{p.X,p.Y})&&(p.Text==null||final.StoredText==p.Text),"Placed visual identity mismatch");
        Need(finalLogic.Buttons.Count==oldLogic.Buttons.Count+(control?1:0)&&finalLogic.Buttons.Where(b=>!control||b.Name!=buttonName).Select(b=>(b.Offset,b.Name,b.Class,b.Visual,b.List)).SequenceEqual(oldLogic.Buttons.Select(b=>(b.Offset,b.Name,b.Class,b.Visual,b.List))),"Placement changed existing input registration");
        if(control){var b=finalLogic.Buttons.Single(t=>t.Name==buttonName);Need(b.Class==NativeControlClass(p.Kind)&&b.Visual==final.Offset,"Placed control binding mismatch");}
        foreach(var prior in Pages.Where(t=>t.Sdf==sdf)){var now=current.Pages.Single(t=>t.Sdf==sdf&&t.Offset==prior.Offset);var by=now.Objects.ToDictionary(t=>t.Offset);Need(now.Objects.Count==prior.Objects.Count+(prior.Offset==page?1:0)&&prior.Objects.All(t=>by.TryGetValue(t.Offset,out var ob)&&ob.Name==t.Name&&ob.Class==t.Class&&ob.Uid==t.Uid&&ob.StoredText==t.StoredText&&ob.Parent==t.Parent),"Placement changed an existing visual");}
        return result!;
    }
}
