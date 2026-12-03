namespace DSF.MenusMaster.Core;

public sealed record LocalBranchTarget(int Action,string Name,int CommandCount);
public sealed partial class Package {
    // Only a terminal if/else shape: If -> true Std... -> Goto(end) -> false Std...
    // The branch target is a member of the serialized linked list, not a second list.
    private static (int If,int Goto)? TerminalBranchDonor(Page p,AdGraph g,List<int> rows){
        foreach(int a in rows){
            if(g.Ptr(a+52) is not int header)continue;
            var items=GraphChain(g,g.Ptr(header),4,16);if(items.Count!=g.Int(header+16))continue;
            for(int i=0;i<items.Count;i++){
                int q=items[i];if(GraphKind(g,q)!="CExpressionItemIf"||q>g.Size-20||g.Ptr(q+16) is not int dest)continue;
                int j=items.IndexOf(dest);if(j<i+3||j>=items.Count)continue;int jump=items[j-1];
                if(GraphKind(g,jump)!="CExpressionItemGoto"||g.Ptr(jump+12)!=null||g.Word(jump+12)!=0||g.Word(q+8)!=0||g.Word(jump+8)!=0||!RefSlots(g,q,20).Select(v=>v-q).SequenceEqual(new[]{4,12,16})||!RefSlots(g,jump,16).Select(v=>v-jump).SequenceEqual(new[]{4})||g.Ptr(jump+4)!=dest||!items.Skip(i+1).Take(j-i-2).Concat(items.Skip(j)).All(v=>GraphKind(g,v)=="CExpressionItemStd")||Enumerable.Range(q+1,19).Any(g.Classes.ContainsKey)||Enumerable.Range(jump+1,15).Any(g.Classes.ContainsKey))continue;
                return (q,jump);
            }
        }
        return null;
    }
    private static List<int>? LinearManualCommands(Page p,AdGraph g,int action,List<int> rows,int minimum=2){
        if(!ManualActionProfile(g,p,action,rows)||g.Ptr(action+52) is not int h||!PrivateActionSpan(g,h,20,action+52,0,12)||g.Word(h+4)!=0||g.Word(h+8)!=0||g.Ptr(h+12)!=RequiredPtr(g,p.Offset+0xb8))return null;
        var items=GraphChain(g,g.Ptr(h),4,16);if(items.Count<minimum||items.Count>254||items.Count!=g.Int(h+16))return null;
        for(int i=0;i<items.Count;i++){
            int q=items[i];if(GraphKind(g,q)!="CExpressionItemStd"||g.Word(q+8)!=0||!SingleOwner(g,q,16,i==0?h:items[i-1]+4)||!RefSlots(g,q,16).Select(v=>v-q).SequenceEqual(i+1<items.Count?new[]{4,12}:new[]{12})||Enumerable.Range(q+1,15).Any(g.Classes.ContainsKey)||i+1==items.Count&&g.Word(q+4)!=0)return null;
        }
        return items;
    }
    public IReadOnlyList<LocalBranchTarget> ReadLocalBranchTargets(int sdf,int page){
        var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page&&x.Version==173);var g=new AdGraph(this,sdf);var rows=LocalActions(p,g);if(TerminalBranchDonor(p,g,rows)==null||!rows.Any(a=>ConditionTemplate(p,g,a,rows)!=null))return Array.Empty<LocalBranchTarget>();
        return rows.Select(a=>(a,items:LinearManualCommands(p,g,a,rows))).Where(x=>x.items!=null).Select(x=>new LocalBranchTarget(x.a,g.Name(RequiredPtr(g,x.a)),x.items!.Count)).ToArray();
    }
    public byte[] CompileBranchLocalAction(int sdf,int page,string name,int donor,int literal,int comparison,int trueCount){
        Need(CanCompile,"Authenticated original or replay-verified session required");Need(comparison is 13 or 14,"Only observed comparison opcodes 13 and 14 are supported");
        var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page&&x.Version==173);var g=new AdGraph(this,sdf);var rows=LocalActions(p,g);int action=FindLocalAction(p,g,name);
        var items=LinearManualCommands(p,g,action,rows)??throw new InvalidDataException("Target must have a private linear Manual command list");Need(trueCount>0&&trueCount<items.Count,"Both branches require commands");
        var branch=TerminalBranchDonor(p,g,rows)??throw new InvalidDataException("No observed same-page terminal branch layout");var template=ConditionTemplate(p,g,donor,rows)??throw new InvalidDataException("Protected or missing same-page condition template");
        int h=RequiredPtr(g,action+52),de=RequiredPtr(g,donor+12),da=RequiredPtr(g,de),falseHead=items[trueCount];var b=new PageRebuild(this,g,sdf);
        int iff=b.Allocate(b.Raw(branch.If,20)),jump=b.Allocate(b.Raw(branch.Goto,16)),expr=b.Allocate(b.Raw(de,28)),atoms=b.Allocate(b.Raw(da,48));
        b.Type(iff);b.Type(jump);b.Pointer(h,iff);b.Scalar(h+16,(uint)(items.Count+2));b.Pointer(iff+4,items[0]);b.Pointer(iff+12,expr);b.Pointer(iff+16,falseHead);b.Pointer(items[trueCount-1]+4,jump);b.Pointer(jump+4,falseHead);b.Pointer(expr,atoms);b.Pointer(expr+16,RequiredPtr(g,de+16));b.Pointer(atoms+4,template.Reference);b.Scalar(atoms+20,unchecked((uint)literal));b.Scalar(atoms+40,(uint)comparison);
        var result=b.Build();var check=Parse(result);var cg=new AdGraph(check,sdf);var cp=check.Pages.Single(x=>x.Sdf==sdf&&x.Offset==page);var after=LocalActions(cp,cg);
        var expected=new[]{iff}.Concat(items.Take(trueCount)).Append(jump).Concat(items.Skip(trueCount));Need(GraphChain(cg,cg.Ptr(h),4,16).SequenceEqual(expected)&&cg.Int(h+16)==items.Count+2&&cg.Ptr(iff+16)==falseHead&&cg.Ptr(jump+12)==null&&cg.Word(jump+12)==0&&GraphKind(cg,iff)=="CExpressionItemIf"&&GraphKind(cg,jump)=="CExpressionItemGoto"&&ManualActionProfile(cg,cp,action,after)&&ConditionTemplate(cp,cg,donor,after)==template,"Branch structure reparse mismatch");
        var old=ReadLogic(p,g);var newer=check.ReadLogic(cp,cg);var condition=newer.Single(r=>r.Id==$"local:{action}:0x{iff:x}");Need(condition.Condition&&condition.Private&&condition.Pristine&&condition.Atoms.Count==3&&condition.Atoms[0].Reference==template.Reference&&condition.Atoms[1].Raw==unchecked((uint)literal)&&condition.Atoms[2].Operator==comparison&&newer.Count==old.Count+1,"Branch condition reparse mismatch");
        var by=newer.ToDictionary(r=>r.Id);Need(old.All(r=>by.TryGetValue(r.Id,out var kept)&&kept.Offset==r.Offset&&kept.Atoms.SequenceEqual(r.Atoms)),"Original expressions changed");ValidateOriginalPageInventory(check);return result;
    }
}
