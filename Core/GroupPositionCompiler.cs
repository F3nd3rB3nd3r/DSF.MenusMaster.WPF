namespace DSF.MenusMaster.Core;

public sealed record GroupPositionEdit(int Object,string Name,float X,float Y);

public sealed partial class Package {
    // Fixed-size translation of independent root visuals, including native control
    // consumers. Unlike duplication, a move does not require exclusive ownership
    // of the visual itself: only the matrix, saved values and animation data.
    public byte[] CompileGroupMoveV492(int sdf,int page,IReadOnlyList<GroupPositionEdit> edits){
        Need(CanCompile,"Authenticated original or replay-verified session required");
        var p=Pages.Single(t=>t.Sdf==sdf&&t.Offset==page&&t.Version==173);var g=new AdGraph(this,sdf);
        Need(edits.Count is >=1 and <=WorkspaceTransforms.BatchLimit&&edits.Select(e=>e.Object).Distinct().Count()==edits.Count,"Invalid group size or duplicate root");
        var objects=edits.Select(e=>p.Objects.Single(o=>o.Offset==e.Object&&o.Name==e.Name)).ToArray();WorkspaceTransforms.ValidateSelection(p,objects);Need(objects.All(o=>o.Parent==null),"Animation-aware group translation requires independent roots");
        var saved=RequiredPtr(g,page+0x11c);Need(g.Ptr(saved+4)==page&&SingleOwner(g,saved,8,page+0x11c),"Saved root registry ownership");var records=GraphChain(g,g.Ptr(saved),4,8);var writes=new Dictionary<int,uint>();var output=(byte[])data.Clone();
        void Write(int a,uint bits){Need(a%4==0&&a>=0&&a<=g.Size-4&&RefSlots(g,a,4).Length==0&&Enumerable.Range(a,4).All(q=>!g.Classes.ContainsKey(q))&&Inbound(g,a,4).Length==0,"Protected group translation word");if(g.Word(a)==bits)return;Need(writes.TryAdd(a,bits),"Overlapping group translation");PutWord(output,g.Start+a,bits);}
        void OwnedValue(int a,int owner,float value){Need(float.IsFinite(value)&&Math.Abs(value)<=32&&a%4==0&&SingleOwner(g,a,4,owner)&&RefSlots(g,a,4).Length==0&&Enumerable.Range(a,4).All(q=>!g.Classes.ContainsKey(q)),"Protected or out-of-range reset/track value");uint bits=TransformBits(value);if(g.Word(a)==bits)return;Need(writes.TryAdd(a,bits),"Overlapping group translation");PutWord(output,g.Start+a,bits);}
        foreach(var pair in edits.Zip(objects)){
            var e=pair.First;var o=pair.Second;float[] next={e.X,e.Y};var old=o.Pivot!.Skip(6).ToArray();Need(next.All(v=>float.IsFinite(v)&&Math.Abs(v)<=32),"Group position outside safe bounds");if(old.SequenceEqual(next))continue;
            int matrix=o.PositionMatrix!.Value;var baseEdit=CompileBasePosition(sdf,page,o.Offset,o.Name,e.X,e.Y);for(int f=28;f<=36;f+=4)Write(matrix+f,ReadWord(baseEdit,g.Start+matrix+f));
            var matched=records.Where(n=>g.Ptr(RequiredPtr(g,n)+8)==o.Offset).ToArray();Need(matched.Length==1,"Missing or repeated saved root record");int rec=RequiredPtr(g,matched[0]);AnimationShape(g,rec,12,null,new[]{0,8});AnimationOwners(g,rec,12,new[]{matched[0]});var reset=GraphChain(g,g.Ptr(rec),8,12);int prev=rec;foreach(int node in reset){AnimationShape(g,node,12,null,new[]{4}.Concat(g.Ptr(node+8).HasValue?new[]{8}:Array.Empty<int>()));AnimationOwners(g,node,12,new[]{prev});AnimationTerminal(g,node+8);prev=node+8;}
            for(int i=0;i<2;i++){if(old[i]==next[i])continue;var matches=reset.Where(n=>g.Word(n)==(uint)i).ToArray();Need(matches.Length==1,"Missing or repeated position reset channel");int n=matches[0],value=RequiredPtr(g,n+4);Need(g.Word(value)==TransformBits(old[i]),"Divergent position reset value");OwnedValue(value,n+4,next[i]);}
            foreach(int sc in PageScenes(g,p)){
                if(!GraphChain(g,g.Ptr(sc+0x40),12,16).Any(n=>g.Ptr(n+4)==o.Offset))continue;
                var plan=PlanGroupScene(g,sc,o.Offset);foreach(var track in plan.Tracks){uint channel=g.Word(track.Track+12);if(channel>1)continue;int i=(int)channel;if(old[i]==next[i])continue;double delta=(double)next[i]-old[i];
                    if(track.Animator==null){Need(g.Word(track.Track+16)==6,"Non-float position track");int value=RequiredPtr(g,track.Track+8);OwnedValue(value,track.Track+8,(float)(SceneFloat(g,value)+delta));}
                    else {Need(track.Holder.HasValue&&Inbound(g,track.Holder.Value,24).Length==2,"Shared position envelope");foreach(int key in track.Keys){Need(g.Word(key+20)==2,"Only linear private position key propagation is supported");float value=(float)(SceneFloat(g,key+24)+delta);Need(float.IsFinite(value)&&Math.Abs(value)<=32,"Translated key outside safe bounds");Write(key+24,TransformBits(value));}}
                }
            }
        }
        Need(writes.Count>0,"No changed group positions");var check=Parse(output);var cp=check.Pages.Single(t=>t.Sdf==sdf&&t.Offset==page);var cg=new AdGraph(check,sdf);Need(check.Pages.Count==Pages.Count&&cp.Objects.Count==p.Objects.Count&&cg.Relocations.SetEquals(g.Relocations)&&cg.Classes.Keys.ToHashSet().SetEquals(g.Classes.Keys)&&writes.All(w=>cg.Word(w.Key)==w.Value),"Group translation reparse mismatch");
        Need(edits.All(e=>cp.Objects.Single(o=>o.Offset==e.Object&&o.Name==e.Name).Pivot!.Skip(6).SequenceEqual(new[]{e.X,e.Y}))&&RegisteredButtons(cp,cg).SequenceEqual(RegisteredButtons(p,g))&&DirectLinks(cp,cg).SequenceEqual(DirectLinks(p,g)),"Group position or input identity mismatch");return output;
    }
}
