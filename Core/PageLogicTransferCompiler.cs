using System.Text;
using System.Text.Json;

namespace DSF.MenusMaster.Core;

public sealed partial class Package {
    private sealed record LogicTransferEvent(string Button,int Id,int Owner);
    private sealed record PageLogicTransferPlan(int Container,int[] Actions,SpriteAlloc[] Spans,Dictionary<int,string> Strings,HashSet<int> SelfPageStrings,LogicTransferEvent[] Events);
    public NativeSubtreeTransferPlan InspectPopulatedPageV510(int sdf,int page,int shell){
        var plan=InspectAnimatedPageCore(sdf,page,shell,true);var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page);var g=new AdGraph(this,sdf);_=PlanPageLogicTransfer(p,g);return plan;
    }
    public byte[] CompileDuplicatePageV510(int sdf,int page,int shell,string name)=>CompileDuplicatePageCore(sdf,page,shell,name,true,true);

    // Only observed Manual actions, typed literal commands, named menu integers,
    // and a terminal If -> true Std... -> Goto(end) -> false Std... are admitted.
    // The full private graph is rebuilt in one allocation transaction. Shared
    // named menu variables and native descriptors deliberately retain identity.
    private PageLogicTransferPlan PlanPageLogicTransfer(Page p,AdGraph g){
        int menu=RequiredPtr(g,p.Offset+0xb8),container=RequiredPtr(g,p.Offset+0xb0);var actions=LocalActions(p,g);
        Need(actions.Count<=64&&g.Word(container+16)==0,"Unsupported local action count or container flags");
        var rows=ReadLogic(p,g);var byId=rows.ToDictionary(x=>x.Id);var names=ActionScopeNames(p,g);var local=actions.Select(a=>names[$"local:{a}"]).ToHashSet(StringComparer.Ordinal);
        Need(local.Count==actions.Count&&actions.All(a=>names.Count(x=>string.Equals(x.Value,names[$"local:{a}"],StringComparison.OrdinalIgnoreCase))==1),"Ambiguous local/global action name");
        var spans=new List<SpriteAlloc>();var strings=new Dictionary<int,string>();var self=new HashSet<int>();var events=new List<LogicTransferEvent>();var edges=actions.ToDictionary(a=>names[$"local:{a}"],_=>new List<string>(),StringComparer.Ordinal);VariableTable? vars=null;
        void Add(int a,int n,bool typed=false){Need(a>=0&&a%4==0&&n>0&&a<=g.Size-n&&spans.Count<16384,"Logic allocation extent or limit");spans.Add(new(a,n,typed));}
        void Integer(int expr,int owner,int atom,bool comparison){
            vars??=ReadVariableTable(p,g);int reference=RequiredPtr(g,atom+4);uint op=g.Word(atom+40);
            Need(vars.Rows.Any(v=>v.Offset==reference&&v.Type==0)&&PrivateActionSpan(g,expr,28,owner,0,16)&&g.Ptr(expr)==atom&&g.Word(expr+4)==0&&g.Word(expr+8)==0&&g.Word(expr+12)==3&&g.Ptr(expr+16)==menu+0x50&&g.Word(expr+20)==1&&g.Word(expr+24)==0&&PrivateActionSpan(g,atom,48,expr,4)&&g.Word(atom)==2&&g.Word(atom+8)==0&&g.Word(atom+12)==0&&g.Word(atom+16)==1&&g.Word(atom+24)==0&&g.Word(atom+28)==0&&g.Word(atom+32)==0&&g.Word(atom+36)==0&&(comparison?(op is 13 or 14):op==18)&&g.Word(atom+44)==0,"Unsupported named integer expression");
        }
        void Expression(int item,string scope,bool condition,string? actionName){
            int expr=RequiredPtr(g,item+12),atom=RequiredPtr(g,expr);var r=byId[$"{scope}:0x{item:x}"];int count=r.Atoms.Count;
            Need(r.Private&&r.Pristine&&r.Condition==condition&&count is >=1 and <=32&&g.Ptr(expr+16)==menu+0x50&&g.Word(expr+8)==0&&g.Word(expr+20)==1&&g.Word(expr+24)==0,"Protected command expression");
            Add(expr,28);Add(atom,16*count);
            if(condition||count==3&&r.Atoms[0].Type==2&&r.Atoms[^1].Operator==18){Integer(expr,item+12,atom,condition);return;}
            var call=LiteralCall(r,g);Need(IsTypedEventTemplate(r)&&call!=null&&call.Name is not ("GoBackPage" or "PlayMenuScene" or "ButtonSelect" or "SetCurButtonList"),"Unsupported literal callback dependency");
            var args=call!.Arguments;var json=args.Select(a=>a.Type==7?JsonSerializer.SerializeToElement(a.Text):JsonSerializer.SerializeToElement(unchecked((int)a.Raw))).ToArray();_=PlanTypedCall(p,p,g,call,json,rows);
            if(call.Name=="DoAction"){string target=args[1].Text!;Need(local.Contains(target),"Only page-local DoAction targets can be duplicated");if(actionName!=null)edges[actionName].Add(target);}
            foreach(var a in args.Where(a=>a.Type==7)){string text=a.Text!;Need(a.Reference.HasValue&&text.Length<=120&&text.All(c=>c>=32&&c<127),"Unsupported command literal string");strings.Add(a.Offset+4,text);}
            if(call.Name=="ChangePage"&&args[1].Text==p.Name)self.Add(args[1].Offset+4);
            if(call.Name=="SceneStop"&&args.Length==3&&args[2].Text==p.Name)self.Add(args[2].Offset+4);
            var caches=GraphChain(g,g.Ptr(expr+4),16,20);Need(caches.Count==r.Atoms.Count(a=>a.Operator==19)&&PrivateActionSpan(g,expr,28,item+12,caches.Count>0?new[]{0,4,16}:new[]{0,16})&&PrivateActionSpan(g,atom,count*16,expr,r.Atoms.Where(a=>a.Type is 7 or 10 or 11).Select(a=>a.Offset+4-atom).ToArray()),"Command expression reference profile");
            for(int i=0;i<caches.Count;i++){int c=caches[i];Need(ExactActionSlots(g,c,20,i+1<caches.Count?new[]{16}:Array.Empty<int>()),"Unexpected cache reference");Add(c,20);}
        }
        void Commands(int owner,string scope,string? actionName){
            int h=RequiredPtr(g,owner);Need(PrivateActionSpan(g,h,20,owner,0,12)&&g.Word(h+4)==0&&g.Word(h+8)==0&&g.Ptr(h+12)==menu,"Protected command header");var items=GraphChain(g,g.Ptr(h),4,16);Need(items.Count is >0 and <=256&&items.Count==g.Int(h+16),"Command count mismatch");Add(h,20);
            int iff=-1,jump=-1,falseHead=-1;var nonstandard=items.Where(q=>GraphKind(g,q)!="CExpressionItemStd").ToArray();
            if(nonstandard.Length!=0){Need(nonstandard.Length==2&&nonstandard[0]==items[0]&&GraphKind(g,nonstandard[0])=="CExpressionItemIf"&&GraphKind(g,nonstandard[1])=="CExpressionItemGoto","Unsupported branch shape");iff=nonstandard[0];jump=nonstandard[1];int j=items.IndexOf(jump);Need(j>=2&&j+1<items.Count&&g.Ptr(iff+16)==items[j+1]&&g.Ptr(jump+12)==null&&g.Word(jump+12)==0,"Unsupported branch target");falseHead=items[j+1];}
            for(int i=0;i<items.Count;i++){int q=items[i],n=q==iff?20:16,prev=i==0?h:items[i-1]+4;var expected=new List<int>();if(i+1<items.Count)expected.Add(4);else Need(g.Word(q+4)==0,"Nonzero terminal link");if(q!=jump)expected.Add(12);if(q==iff)expected.Add(16);
                var owners=q==falseHead?new[]{prev,iff+16}:new[]{prev};var incoming=Inbound(g,q,n);
                Need(g.Word(q+8)==0&&RefSlots(g,q,n).Select(s=>s-q).SequenceEqual(expected)&&!Enumerable.Range(q+1,n-1).Any(g.Classes.ContainsKey)&&incoming.All(r=>r.Target==q)&&incoming.Select(r=>r.Slot).Order().SequenceEqual(owners.Order()),"Protected command item ownership");Add(q,n,true);if(q!=jump)Expression(q,scope,q==iff,actionName);
            }
        }
        foreach(int a in actions){Need(ManualActionProfile(g,p,a,actions,true)&&g.Ptr(a+52).HasValue,"Unsupported Manual action profile");int nm=RequiredPtr(g,a),cond=RequiredPtr(g,a+12),at=RequiredPtr(g,cond);string name=g.Name(nm);Need(name.Length is >=1 and <=80&&name.All(c=>c is >= 'A' and <= 'Z' or >= 'a' and <= 'z' or >= '0' and <= '9' or '_'),"Unsupported local action name");Add(a,64);Add(nm,name.Length+1);Add(cond,28);int count=g.Int(cond+12);if(count!=1)Integer(cond,a+12,at,true);Add(at,count*16);Add(RequiredPtr(g,a+16),20);Add(RequiredPtr(g,a+32),1);Add(RequiredPtr(g,a+40),20);Commands(a+52,$"local:{a}",name);}
        var empty=ReadEmptyButtonEvents(p,g).Select(e=>e.Event).ToHashSet();foreach(var r in RegisteredButtons(p,g)){string name=g.Name(RequiredPtr(g,r.Button+4));var chain=GraphChain(g,g.Ptr(r.Button+16),16,24);for(int i=0;i<chain.Count;i++){int ev=chain[i];if(GraphKind(g,ev)!="CbuttonParamCommand"||empty.Contains(ev))continue;Need(g.Ptr(ev+20).HasValue&&SingleOwner(g,ev,24,i==0?r.Button+16:chain[i-1]+16),"Unsupported command event ownership");Commands(ev+20,$"event:{ev}",null);events.Add(new(name,g.Int(ev+8),ev+20));}}
        var visiting=new HashSet<string>(StringComparer.Ordinal);var done=new HashSet<string>(StringComparer.Ordinal);void Walk(string n){if(done.Contains(n))return;Need(visiting.Add(n),"Recursive local action dependency is protected");foreach(string target in edges[n])Walk(target);visiting.Remove(n);done.Add(n);}foreach(string n in edges.Keys)Walk(n);
        var sorted=spans.OrderBy(s=>s.A).ToArray();Need(sorted.Zip(sorted.Skip(1),(a,b)=>a.A+a.N<=b.A).All(v=>v),"Overlapping command allocations");return new(container,actions.ToArray(),spans.ToArray(),strings,self,events.ToArray());
    }

    private byte[] CompletePageLogicTransfer(int sdf,int sourcePage,int destination){
        var g=new AdGraph(this,sdf);var source=Pages.Single(p=>p.Sdf==sdf&&p.Offset==sourcePage);var target=Pages.Single(p=>p.Sdf==sdf&&p.Offset==destination);var plan=PlanPageLogicTransfer(source,g);
        int targetContainer=RequiredPtr(g,destination+0xb0);Need(LocalActions(target,g).Count==0&&g.Word(targetContainer+16)==g.Word(plan.Container+16)&&g.Ptr(sourcePage+0xb8)==g.Ptr(destination+0xb8),"Destination logic container not empty or incompatible");if(plan.Spans.Length==0)return (byte[])data.Clone();
        var b=new PageRebuild(this,g,sdf);var map=new Dictionary<int,int>();foreach(var span in plan.Spans){int q=b.Allocate(b.Raw(span.A,span.N));map.Add(span.A,q);if(span.Typed)b.Type(q);}
        var literalPointers=new Dictionary<int,int>();foreach(var entry in plan.Strings){string value=plan.SelfPageStrings.Contains(entry.Key)?target.Name:entry.Value;literalPointers.Add(entry.Key,b.Allocate(Encoding.ASCII.GetBytes(value+"\0")));}
        int Map(int old)=>old==plan.Container?targetContainer:map.GetValueOrDefault(old,old);
        foreach(var span in plan.Spans)foreach(int slot in RefSlots(g,span.A,span.N)){int to=literalPointers.TryGetValue(slot,out int literal)?literal:Map(RequiredPtr(g,slot));b.Pointer(map[span.A]+slot-span.A,to);}
        if(plan.Actions.Length!=0)b.Pointer(targetContainer+8,map[plan.Actions[0]]);
        var targetEvents=new Dictionary<int,int>();var registered=RegisteredButtons(target,g);var empty=ReadEmptyButtonEvents(target,g);
        foreach(var ev in plan.Events){int button=registered.Single(r=>g.Name(RequiredPtr(g,r.Button+4))==ev.Button).Button;int field=empty.Single(e=>e.Button==button&&e.EventId==ev.Id).Event+20;targetEvents.Add(ev.Owner,field);b.Pointer(field,map[RequiredPtr(g,ev.Owner)]);}
        var bytes=b.Build();var check=Parse(bytes);var cg=new AdGraph(check,sdf);var cp=check.Pages.Single(p=>p.Sdf==sdf&&p.Offset==destination);var original=check.Pages.Single(p=>p.Sdf==sdf&&p.Offset==sourcePage);var after=check.PlanPageLogicTransfer(cp,cg);
        Need(after.Actions.SequenceEqual(plan.Actions.Select(a=>map[a]))&&after.Spans.Select(s=>(s.A,s.N,s.Typed)).SequenceEqual(plan.Spans.Select(s=>(map[s.A],s.N,s.Typed)))&&after.Events.Select(e=>(e.Button,e.Id)).SequenceEqual(plan.Events.Select(e=>(e.Button,e.Id)))&&after.Strings.Count==plan.Strings.Count,"Copied logic registration mismatch");
        Need(targetEvents.All(row=>cg.Ptr(row.Value)==map[RequiredPtr(g,row.Key)]),"Copied command event owner mismatch");
        foreach(var span in plan.Spans){int q=map[span.A];for(int f=0;f+4<=span.N;f+=4){int slot=span.A+f;if(g.Ptr(slot) is int r)Need(cg.Ptr(q+f)==(literalPointers.TryGetValue(slot,out int literal)?literal:Map(r)),"Copied logic relocation mismatch");else Need(!cg.Relocations.Contains(q+f)&&cg.Word(q+f)==g.Word(slot),"Copied logic scalar mismatch");}}
        foreach(var entry in plan.Strings){int ptr=literalPointers[entry.Key];Need(cg.Name(ptr)==(plan.SelfPageStrings.Contains(entry.Key)?target.Name:entry.Value),"Copied literal mismatch");}
        Need(LocalActions(original,cg).SequenceEqual(plan.Actions)&&ReadLogic(source,g).Select(r=>JsonSerializer.Serialize(r)).SequenceEqual(check.ReadLogic(original,cg).Select(r=>JsonSerializer.Serialize(r))),"Original logic changed");ValidateOriginalPageInventory(check);return bytes;
    }
}
