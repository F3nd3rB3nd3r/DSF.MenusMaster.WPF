using System.Text;

namespace DSF.MenusMaster.Core;

public sealed partial class Package {
    // Observed simple native scene binding. The opaque atom/cache is copied
    // privately; no runtime meaning is assigned to its unknown scalar fields.
    private static bool SimpleButtonAnimation(AdGraph g,int e,int button,int owner,int action){
        try{
            Need(GraphKind(g,e)=="CbuttonParamAnimList"&&g.Word(e+4)==3&&g.Word(e+8)==action&&g.Ptr(e+12)==button,"Animation event identity");
            AnimationShape(g,e,200,"CbuttonParamAnimList",new[]{12,20,188}.Concat(g.Ptr(e+16).HasValue?new[]{16}:Array.Empty<int>()));AnimationOwners(g,e,200,new[]{owner});AnimationTerminal(g,e+16);
            string name=g.Name(RequiredPtr(g,e+20));Need(name.Length>0&&g.Word(e+24)==PagePacked(name),"Animation name packing");
            Need(new[]{0x1c,0x24,0x28,0x2c,0x30,0x34,0x38,0x40,0x44,0x58,0x60}.All(f=>g.Word(e+f)==0)&&g.Word(e+0x5c)<=1&&SceneFloat(g,e+0x68)>0&&FiniteWord(g,e+0x68),"Unsupported animation event mode");
            int cache=RequiredPtr(g,e+188),atom=RequiredPtr(g,cache),menu=g.Classes.Single(x=>x.Value=="CMenu").Key;
            AnimationShape(g,cache,28,null,new[]{0,16});AnimationOwners(g,cache,28,new[]{e+188});AnimationShape(g,atom,16,null,Array.Empty<int>());AnimationOwners(g,atom,16,new[]{cache});
            Need(g.Ptr(cache+16)==menu+0x50&&new[]{0,0,1}.Select(x=>(uint)x).SequenceEqual(Enumerable.Range(1,3).Select(i=>g.Word(cache+4*i)))&&g.Word(cache+20)==1&&g.Word(cache+24)==0&&Enumerable.Range(0,4).Select(i=>g.Word(atom+4*i)).SequenceEqual(new uint[]{1,0,0,0}),"Unsupported private animation cache");
            return true;
        }catch(InvalidDataException){return false;}
    }
    public byte[] CompileBindButtonAnimationV482(int sdf,int page,int button,string buttonName,int action,string sceneName)=>CompileBindButtonAnimationCore(sdf,page,button,buttonName,action,sceneName,null);
    private byte[] CompileBindButtonAnimationCore(int sdf,int page,int button,string buttonName,int action,string sceneName,int? sourceEvent){
        Need(CanCompile,"Authenticated original or replay-verified session required");Need(action is 0 or 1 or 6 or 7,"Unsupported native animation event ID");Need(sceneName.Length is >=1 and <=120&&sceneName.All(c=>c>=32&&c<=126),"Unsupported scene name encoding");
        var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page&&x.Version==173);var g=new AdGraph(this,sdf);var row=RegisteredButtons(p,g).Single(x=>x.Button==button);
        Need(StandardControl(GraphKind(g,button))&&g.Name(RequiredPtr(g,button+4))==buttonName&&g.Word(button+0xb8)==1&&g.Word(button+0xbc)==row.Index,"Unsupported or stale registered button");
        var wrappers=ReadTimingWrappers(p,g).Where(w=>string.Equals(w.Name,sceneName,StringComparison.OrdinalIgnoreCase)).ToArray();Need(wrappers.Length==1&&wrappers[0].Name==sceneName&&wrappers[0].Type==5&&wrappers[0].Gate==null&&wrappers[0].Nodes.Length==1,"Unique simple scene wrapper required");var node=wrappers[0].Nodes[0];var sc=ReadRenderScenes(p,g).Single(x=>x.Offset==node.Scene);
        Need(sceneName!="Main"&&sc.Name==sceneName&&sc.Flags==0&&sc.Gate==0&&node.Cut==0&&node.Reverse==0&&node.First==InheritSceneBound&&node.Last==InheritSceneBound&&double.IsFinite(sc.First)&&double.IsFinite(sc.Last)&&sc.Last>sc.First,"Unsupported scene playback profile");
        var events=GraphChain(g,g.Ptr(button+16),16,24);Need(events.Count<64&&events.All(e=>g.Ptr(e+12)==button&&GraphKind(g,e)?.StartsWith("CbuttonParam",StringComparison.Ordinal)==true),"Unsupported event list");Need(!events.Any(e=>g.Word(e+4)==3&&g.Word(e+8)==action),"Animation event already exists");
        var command=events.Where(e=>GraphKind(g,e)=="CbuttonParamCommand"&&g.Word(e+4)==9&&g.Word(e+8)==action).ToArray();Need(command.Length==1,"Unique native command anchor required");int anchor=command[0],ix=events.IndexOf(anchor);AnimationShape(g,anchor,24,"CbuttonParamCommand",new[]{12}.Concat(new[]{16,20}.Where(f=>g.Ptr(anchor+f).HasValue)));AnimationOwners(g,anchor,24,new[]{ix==0?button+16:events[ix-1]+16});AnimationTerminal(g,anchor+16);
        int donor=-1;foreach(var dp in Pages.Where(x=>x.Sdf==sdf&&x.Version==173)){
            foreach(var dr in RegisteredButtons(dp,g)){
                var es=GraphChain(g,g.Ptr(dr.Button+16),16,24);for(int i=1;i<es.Count;i++){
                    int e=es[i],previous=es[i-1];if(sourceEvent.HasValue&&e!=sourceEvent.Value)continue;if(g.Word(previous+4)!=9||g.Word(previous+8)!=action||!SimpleButtonAnimation(g,e,dr.Button,previous+16,action))continue;
                    // Exclude data-list and multi-scene animation profiles.
                    string dn=g.Name(RequiredPtr(g,e+20));var dw=ReadTimingWrappers(dp,g).Where(w=>string.Equals(w.Name,dn,StringComparison.OrdinalIgnoreCase)).ToArray();if(dw.Length!=1||dw[0].Type!=5||dw[0].Gate!=null||dw[0].Nodes.Length!=1)continue;
                    donor=e;break;
                }if(donor>=0)break;
            }if(donor>=0)break;
        }Need(donor>=0,"No verified native animation template for this event ID");
        var b=new PageRebuild(this,g,sdf);int dc=RequiredPtr(g,donor+188),da=RequiredPtr(g,dc),eNew=b.Allocate(b.Raw(donor,200)),nm=b.Allocate(Encoding.ASCII.GetBytes(sceneName+"\0")),cNew=b.Allocate(b.Raw(dc,28)),aNew=b.Allocate(b.Raw(da,16));b.Type(eNew);
        b.Pointer(eNew+12,button);if(g.Ptr(anchor+16) is int next)b.Pointer(eNew+16,next);else b.Scalar(eNew+16,0);b.Pointer(eNew+20,nm);b.Scalar(eNew+24,PagePacked(sceneName));b.Pointer(eNew+188,cNew);b.Pointer(cNew,aNew);b.Pointer(cNew+16,RequiredPtr(g,dc+16));b.Pointer(anchor+16,eNew);
        var result=b.Build();var check=Parse(result);var cg=new AdGraph(check,sdf);var cp=check.Pages.Single(x=>x.Sdf==sdf&&x.Offset==page);Need(GraphChain(cg,cg.Ptr(button+16),16,24).SequenceEqual(events.Take(ix+1).Append(eNew).Concat(events.Skip(ix+1)))&&SimpleButtonAnimation(cg,eNew,button,anchor+16,action),"New native event ownership mismatch");
        Need(check.ReadAuthoredTiming(cp,cg).Selections.Any(x=>x.Button==button&&x.Action==action&&x.Event==eNew&&x.Scene==node.Scene),"New animation binding not visible in timing reader");return result;
    }
}
