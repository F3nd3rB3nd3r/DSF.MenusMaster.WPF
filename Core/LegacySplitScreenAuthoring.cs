namespace DSF.MenusMaster.Core;

public sealed record LegacySplitScreenPosition(int Object,string Name,float X,float Y,int ResetValues,int ConstantTracks);
public sealed record LegacySplitScreenOrder(int Object,string Name,int? Parent,int Index,int Count,bool CanMoveEarlier,bool CanMoveLater);

public sealed partial class Package {
    private const string SplitScreenOriginalSha="8f7c133493e8e4cadd53fdd063a70a5ef42d090816114f34d6b7db9e1fa07cb7";
    public bool IsAuthenticatedLegacySplitScreenOriginal=>Sha256==SplitScreenOriginalSha;
    public bool IsAuthenticatedJournalSource=>IsAuthenticatedOriginal||IsAuthenticatedLegacySplitScreenOriginal;
    private bool LegacySplitScreenProfile=>Blocks.Count==2&&Blocks.All(b=>b.Version==171);
    private bool CanCompileLegacySplitScreen=>LegacySplitScreenProfile&&(IsAuthenticatedLegacySplitScreenOriginal||journalVerified);
    private AdGraph LegacyAuthorGraph(int sdf){Need(LegacySplitScreenProfile,"Requires two SDF 171 blocks");return new AdGraph(this,sdf,true,true);}
    private sealed record LegacyHierarchy(Page Page,AdGraph Graph,int Container,int[] RootNodes,int[] Roots,Dictionary<int,StructuralHierarchyNode> Nodes);
    private LegacyHierarchy PlanLegacyHierarchy(int sdf,int page){
        var p=LegacyPage(sdf,page);var g=LegacyAuthorGraph(sdf);var h=ReadStructuralHierarchy(p,g).ToDictionary(n=>n.Object);int cont=RequiredPtr(g,page+0xac);
        var nodes=GraphChain(g,g.Ptr(cont),4,16).ToArray();var roots=nodes.Select(n=>RequiredPtr(g,n+8)).ToArray();
        Need(g.Word(cont+8)==p.Objects.Count&&roots.Order().SequenceEqual(p.Objects.Where(o=>o.Parent==null).Select(o=>o.Offset).Order()),"AB root registration mismatch");
        for(int i=0;i<nodes.Length;i++){
            int n=nodes[i],owner=i==0?cont:nodes[i-1]+4;bool terminal=i==nodes.Length-1;
            Need(GraphKind(g,n)=="CObjectList::CNode"&&g.Word(n+12)==0&&SingleOwner(g,n,16,owner)&&Enumerable.Range(n+1,15).All(q=>!g.Classes.ContainsKey(q))&&RefSlots(g,n,16).SequenceEqual(terminal?new[]{n+8}:new[]{n+4,n+8})&&(!terminal||g.Word(n+4)==0),"Protected AB root node profile");
        }
        return new(p,g,cont,nodes,roots,h);
    }
    public int[] ReadLegacySplitScreenObjectOrder(int sdf,int page){
        var plan=PlanLegacyHierarchy(sdf,page);var seen=new HashSet<int>();var order=new List<int>();var stack=new Stack<int>(plan.Roots.Reverse());
        while(stack.Count>0){int a=stack.Pop();Need(seen.Add(a)&&plan.Nodes.ContainsKey(a),"AB hierarchy cycle");order.Add(a);foreach(int q in plan.Nodes[a].Children.Reverse())stack.Push(q);}
        Need(order.Count==plan.Page.Objects.Count,"AB incomplete hierarchy");return order.ToArray();
    }
    public LegacySplitScreenOrder InspectLegacySplitScreenOrder(int sdf,int page,int obj,string name){
        var plan=PlanLegacyHierarchy(sdf,page);var o=plan.Page.Objects.Single(q=>q.Offset==obj&&q.Name==name);var list=o.Parent is int par?plan.Nodes[par].Children:plan.Roots;int i=Array.IndexOf(list,obj);
        Need(i>=0,"Missing AB hierarchy member");return new(obj,name,o.Parent,i,list.Length,i>0&&i<list.Length-1,i<list.Length-2);
    }
    // Rewire only three already-relocated words. No allocation, class table or
    // relocation-table modification; the terminal link stays null in its original slot.
    public byte[] CompileLegacySplitScreenOrder(int sdf,int page,int obj,string name,int direction){
        Need(CanCompileLegacySplitScreen,"Authenticated SplitScreen original or replay required");Need(direction is -1 or 1,"AB order direction must be -1 or 1");
        var plan=PlanLegacyHierarchy(sdf,page);var g=plan.Graph;var o=plan.Page.Objects.Single(q=>q.Offset==obj&&q.Name==name);
        int[] list=o.Parent is int par?plan.Nodes[par].Children:plan.Roots;int i=Array.IndexOf(list,obj),j=i+direction,k=Math.Min(i,j);Need(i>=0&&j>=0&&Math.Max(i,j)<list.Length-1,"AB order cannot move the terminal member");
        int head,first,next,following,linkA,linkB;
        if(o.Parent is int parent){
            head=k==0?plan.Nodes[parent].Node!.Value:plan.Nodes[list[k-1]].Node!.Value+4;
            first=list[k];next=list[k+1];following=list[k+2];linkA=plan.Nodes[first].Node!.Value+4;linkB=plan.Nodes[next].Node!.Value+4;
        }else{
            head=k==0?plan.Container:plan.RootNodes[k-1]+4;first=plan.RootNodes[k];next=plan.RootNodes[k+1];following=plan.RootNodes[k+2];linkA=first+4;linkB=next+4;
        }
        Need(g.Ptr(head)==first&&g.Ptr(linkA)==next&&g.Ptr(linkB)==following,"AB stale order links");
        var copy=(byte[])data.Clone();PutWord(copy,g.Start+head,(uint)next);PutWord(copy,g.Start+linkA,(uint)following);PutWord(copy,g.Start+linkB,(uint)first);
        var check=Parse(copy);var after=check.PlanLegacyHierarchy(sdf,page);var expected=(int[])list.Clone();(expected[i],expected[j])=(expected[j],expected[i]);
        Need(check.Blocks.SequenceEqual(Blocks)&&check.Bytes==Bytes&&after.Page.Objects.Select(q=>(q.Offset,q.Parent,q.Name,q.Uid)).SequenceEqual(plan.Page.Objects.Select(q=>(q.Offset,q.Parent,q.Name,q.Uid))),"AB hierarchy identity changed");
        Need(after.Roots.SequenceEqual(o.Parent==null?expected:plan.Roots)&&plan.Nodes.All(row=>after.Nodes[row.Key].Children.SequenceEqual(o.Parent==row.Key?expected:row.Value.Children)),"AB order reparse mismatch");
        var oldDraw=RawDrawOrder(plan.Page,g);var newDraw=check.RawDrawOrder(after.Page,after.Graph);Need(oldDraw==null?newDraw==null:newDraw!=null&&oldDraw.SequenceEqual(newDraw),"AB independent render order changed");return copy;
    }
    private sealed record LegacyPositionPlan(Page Page,MenuObject Object,AdGraph Graph,int Matrix,int[] X,int[] Y,int Constants);
    private LegacyPositionPlan PlanLegacyPosition(int sdf,int page,int obj,string name){
        var p=LegacyPage(sdf,page);var g=LegacyAuthorGraph(sdf);var o=p.Objects.Single(q=>q.Offset==obj&&q.Name==name);
        Need(o.Class is "CObjectSprite" or "CObjectText" or "CObjectMesh2D" or "CObjectEmpty2D","AB supported 2D object required");
        Need((g.Word(obj+0x40)&~0x777u)==0,"AB relative or unsupported transform flags");
        int m=RequiredPtr(g,obj+0x7c);Need(GraphKind(g,m)=="CMatrix2D"&&o.Pivot is {Length:8}&&IdentityBasis(o.Pivot)&&SingleOwner(g,m,40,obj+0x7c)&&RefSlots(g,m,40).Length==0&&Enumerable.Range(m+1,39).All(q=>!g.Classes.ContainsKey(q)),"Protected AB position matrix");
        Need(g.Word(m+36)==(o.Pivot[6]==0&&o.Pivot[7]==0?7u:5u),"AB matrix flags");
        var slots=new[]{new List<int>{m+28},new List<int>{m+32}};int constants=0;
        void Value(int channel,int owner){int v=RequiredPtr(g,owner);Need(v%4==0&&SingleOwner(g,v,4,owner)&&RefSlots(g,v,4).Length==0&&Enumerable.Range(v,4).All(q=>!g.Classes.ContainsKey(q))&&g.Word(v)==g.Word(m+28+4*channel)&&!slots[channel].Contains(v),"Shared or divergent AB position value");slots[channel].Add(v);}
        int sh=RequiredPtr(g,page+0x11c);var records=GraphChain(g,g.Ptr(sh),4,8).Select(n=>RequiredPtr(g,n)).Where(r=>g.Ptr(r+8)==obj).ToArray();Need(records.Length==1,"AB saved position record required");
        var reset=GraphChain(g,g.Ptr(records[0]),8,12);for(int c=0;c<2;c++){var matches=reset.Where(n=>g.Word(n)==(uint)c).ToArray();Need(matches.Length==1,"AB reset channel required");Value(c,matches[0]+4);}
        var scenes=PageScenes(g,p);Need(scenes.Count>0,"AB scene list required");foreach(int sc in scenes){var members=GraphChain(g,g.Ptr(sc+0x40),12,16).Where(n=>g.Ptr(n+4)==obj).ToArray();Need(members.Length<=1,"Repeated AB scene member");foreach(int item in members){var used=new HashSet<uint>();foreach(int t in GraphChain(g,g.Ptr(item+8),20,24)){uint c=g.Word(t+12);if(c>1)continue;Need(used.Add(c)&&g.Ptr(t+4)==null&&g.Word(t+4)==0&&g.Word(t+16)==6,"Animated or unsupported AB position track");Value((int)c,t+8);constants++;}}}
        Need(!slots[0].Intersect(slots[1]).Any(),"AB position storage overlap");return new(p,o,g,m,slots[0].ToArray(),slots[1].ToArray(),constants);
    }
    public LegacySplitScreenPosition InspectLegacySplitScreenPosition(int sdf,int page,int obj,string name){var p=PlanLegacyPosition(sdf,page,obj,name);return new(obj,name,p.Object.Pivot![6],p.Object.Pivot[7],2,p.Constants);}
    public byte[] CompileLegacySplitScreenPosition(int sdf,int page,int obj,string name,float x,float y){
        Need(CanCompileLegacySplitScreen,"Authenticated SplitScreen original or replay required");Need(float.IsFinite(x)&&float.IsFinite(y)&&Math.Abs(x)<=32&&Math.Abs(y)<=32,"AB position bounds");var p=PlanLegacyPosition(sdf,page,obj,name);var g=p.Graph;
        uint xb=TransformBits(x),yb=TransformBits(y);Need(xb!=g.Word(p.Matrix+28)||yb!=g.Word(p.Matrix+32),"No changed AB position");var copy=(byte[])data.Clone();foreach(int a in p.X)PutWord(copy,g.Start+a,xb);foreach(int a in p.Y)PutWord(copy,g.Start+a,yb);PutWord(copy,g.Start+p.Matrix+36,x==0&&y==0?7u:5u);
        var check=Parse(copy);var after=check.PlanLegacyPosition(sdf,page,obj,name);Need(check.Blocks.SequenceEqual(Blocks)&&check.Bytes==Bytes&&after.Matrix==p.Matrix&&after.X.SequenceEqual(p.X)&&after.Y.SequenceEqual(p.Y)&&TransformBits(after.Object.Pivot![6])==xb&&TransformBits(after.Object.Pivot[7])==yb,"AB position reparse mismatch");return copy;
    }
}
