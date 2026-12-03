using System.Text;

namespace DSF.MenusMaster.Core;

public sealed record NamedMenuVariable(string Name,int Offset,int Type,uint Raw);
public sealed partial class Package {
    private sealed record VariableTable(int Menu,int Values,int Metadata,NamedMenuVariable[] Rows,(int Slot,int Target)[] ValueRefs,(int Slot,int Target)[] MetadataRefs,int[] ValueSlots,int[] MetaSlots);
    private static VariableTable ReadVariableTable(Page p,AdGraph g){
        int m=RequiredPtr(g,p.Offset+0xb8),n=g.Int(m+100),v=RequiredPtr(g,m+104),t=RequiredPtr(g,m+108);
        Need(GraphKind(g,m)=="CMenu"&&n is >0 and <10000&&g.ArrayOk(v,n,4)&&g.ArrayOk(t,n,20)&&(v+4*n<=t||t+20*n<=v)&&g.Word(m+96)==1&&g.Word(m+112)==0,"Unsupported menu variable header");
        var rows=new NamedMenuVariable[n];var vs=new List<int>();var ts=new List<int>();var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for(int i=0;i<n;i++){
            int q=t+20*i,a=v+4*i,ty=g.Int(q+12);string name=g.Name(RequiredPtr(g,q));
            Need(name.Length>0&&names.Add(name)&&g.Word(q+4)==PagePacked(name)&&g.Word(q+8)==1&&ExactActionSlots(g,q,20,0)&&((ty is 0 or 2)&&g.Word(q+16)==0||ty==1&&g.Word(q+16) is >0 and <=400),"Protected variable metadata profile");
            Need(ExactActionSlots(g,a,4,ty==1?new[]{0}:Array.Empty<int>()),"Protected variable value profile");
            if(ty==1){RequiredPtr(g,a);vs.Add(a);}ts.Add(q);rows[i]=new(name,a,ty,g.Word(a));
        }
        var refs=Inbound(g,v,4*n);Need(refs.Contains((m+104,v))&&refs.All(r=>(r.Target-v)%4==0&&(r.Slot<v||r.Slot>=v+4*n)&&(r.Slot<t||r.Slot>=t+20*n)),"Unresolved interior or internal value references");
        // Retail Main FrontEnd has one opaque byte-interior alias into the packed
        // length of PC_current_list_type. Preserve its displacement, not an
        // inferred field meaning. The fingerprint remains stable after expansion.
        var metaRefs=Inbound(g,t,20*n);
        Need(metaRefs.Contains((m+108,t))&&metaRefs.All(r=>r==(m+108,t)||
            r.Slot==0x90cf4&&n>345&&r.Target==t+20*345+6&&rows[345].Name=="PC_current_list_type"&&rows[345].Type==0&&
            GraphKind(g,0x90ca4)=="CChannelAnimatorString"&&g.Ptr(r.Slot+4) is int marker&&g.Name(marker)=="(not a channel)"&&
            g.Word(r.Slot+8)==0x00100001&&g.Word(r.Slot+12)==uint.MaxValue),"Unresolved metadata references");
        Need(ts.Concat(vs).All(q=>{int a=RequiredPtr(g,q);return (a<v||a>=v+4*n)&&(a<t||a>=t+20*n);}),"Variable table contains internal references");
        return new(m,v,t,rows,refs,metaRefs,vs.ToArray(),ts.ToArray());
    }
    public IReadOnlyList<NamedMenuVariable> ReadNamedMenuVariables(int sdf,int page){var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page&&x.Version==173);return ReadVariableTable(p,new AdGraph(this,sdf)).Rows;}
    private static NamedMenuVariable FindIntegerVariable(VariableTable table,string name){var r=table.Rows.SingleOrDefault(x=>x.Name==name);Need(r!=null&&r.Type==0,"Missing exact named integer variable");return r!;}
    public byte[] CompileCreateMenuInteger(int sdf,int page,string name,int initial){
        Need(CanCompile,"Authenticated original or replay-verified session required");Need(name.Length is >=1 and <=80&&name.All(c=>c is >= 'A' and <= 'Z' or >= 'a' and <= 'z' or >= '0' and <= '9' or '_'),"Variable name requires 1–80 ASCII letters, digits or underscores");
        var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page&&x.Version==173);var g=new AdGraph(this,sdf);var old=ReadVariableTable(p,g);int n=old.Rows.Length;Need(n<9999&&!old.Rows.Any(x=>string.Equals(x.Name,name,StringComparison.OrdinalIgnoreCase)),"Duplicate variable name or table limit");
        var b=new PageRebuild(this,g,sdf);int v=b.Allocate(b.Raw(old.Values,4*n).Concat(new byte[4]).ToArray()),t=b.Allocate(b.Raw(old.Metadata,20*n).Concat(new byte[20]).ToArray()),nm=b.Allocate(Encoding.ASCII.GetBytes(name+"\0"));
        b.Retire(old.Values,4*n);b.Retire(old.Metadata,20*n);
        foreach(int slot in old.ValueSlots)b.Pointer(v+slot-old.Values,RequiredPtr(g,slot));foreach(int slot in old.MetaSlots)b.Pointer(t+slot-old.Metadata,RequiredPtr(g,slot));
        b.Scalar(v+4*n,unchecked((uint)initial));b.Pointer(t+20*n,nm);b.Scalar(t+20*n+4,PagePacked(name));b.Scalar(t+20*n+8,1);
        foreach(var r in old.ValueRefs)b.Pointer(r.Slot,v+r.Target-old.Values);foreach(var r in old.MetadataRefs)b.Pointer(r.Slot,t+r.Target-old.Metadata);b.Scalar(old.Menu+100,(uint)(n+1));b.CheckRetired(new[]{new SpriteAlloc(old.Values,4*n,false),new SpriteAlloc(old.Metadata,20*n,false)});
        var result=b.Build();var check=Parse(result);var cg=new AdGraph(check,sdf);var cp=check.Pages.Single(x=>x.Sdf==sdf&&x.Offset==page);var after=ReadVariableTable(cp,cg);
        Need(after.Values==v&&after.Metadata==t&&after.Rows.SequenceEqual(old.Rows.Select(r=>r with{Offset=v+r.Offset-old.Values}).Append(new NamedMenuVariable(name,v+4*n,0,unchecked((uint)initial))))&&old.ValueRefs.All(r=>cg.Ptr(r.Slot)==v+r.Target-old.Values)&&after.ValueRefs.Length==old.ValueRefs.Length&&old.MetadataRefs.All(r=>cg.Ptr(r.Slot)==t+r.Target-old.Metadata)&&after.MetadataRefs.Length==old.MetadataRefs.Length,"Variable table reparse mismatch");ValidateOriginalPageInventory(check);return result;
    }
    // The original Manual condition and assignment expressions share this
    // observed three-atom postfix layout; references are always resolved by name.
    private static int IntegerExpressionAtoms(PageRebuild b,int variable,int value,int op){int a=b.Allocate(new byte[48]);b.Scalar(a,2);b.Pointer(a+4,variable);b.Scalar(a+16,1);b.Scalar(a+20,unchecked((uint)value));b.Scalar(a+40,(uint)op);return a;}
    public byte[] CompileSetNamedIntegerCondition(int sdf,int page,string name,string variable,int literal,int comparison){
        Need(CanCompile,"Authenticated original or replay-verified session required");Need(comparison is 13 or 14,"Unsupported comparison opcode");var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page&&x.Version==173);var g=new AdGraph(this,sdf);var rows=LocalActions(p,g);int action=FindLocalAction(p,g,name);var v=FindIntegerVariable(ReadVariableTable(p,g),variable);
        Need(ManualActionProfile(g,p,action,rows)&&g.Ptr(action+52).HasValue,"Target must be a supported literal-true manual action with commands");int e=RequiredPtr(g,action+12),old=RequiredPtr(g,e);var b=new PageRebuild(this,g,sdf);int a=IntegerExpressionAtoms(b,v.Offset,literal,comparison);b.Pointer(e,a);b.Scalar(e+12,3);b.CheckRetired(new[]{new SpriteAlloc(old,16,false)});
        var result=b.Build();var check=Parse(result);var cg=new AdGraph(check,sdf);var cp=check.Pages.Single(x=>x.Sdf==sdf&&x.Offset==page);Need(ConditionTemplate(cp,cg,action,LocalActions(cp,cg))==new LocalConditionTemplate(action,name,v.Offset,literal,comparison)&&cg.Ptr(action+52)==g.Ptr(action+52),"Named condition reparse mismatch");ValidateOriginalPageInventory(check);return result;
    }
    public byte[] CompileAppendIntegerAssignment(int sdf,int page,string name,string variable,int value){
        Need(CanCompile,"Authenticated original or replay-verified session required");var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page&&x.Version==173);var g=new AdGraph(this,sdf);var rows=LocalActions(p,g);int action=FindLocalAction(p,g,name);var v=FindIntegerVariable(ReadVariableTable(p,g),variable);var items=LinearManualCommands(p,g,action,rows,1)??throw new InvalidDataException("Target must have a private linear Manual command list");Need(items.Count<254,"Assignment command count limit");int h=RequiredPtr(g,action+52);var b=new PageRebuild(this,g,sdf);
        int item=b.Allocate(b.Raw(items[^1],16)),expr=b.Allocate(b.Raw(RequiredPtr(g,action+12),28)),atoms=IntegerExpressionAtoms(b,v.Offset,value,18);b.Type(item);b.Pointer(items[^1]+4,item);b.Pointer(item+12,expr);b.Pointer(expr,atoms);b.Scalar(expr+12,3);b.Pointer(expr+16,RequiredPtr(g,p.Offset+0xb8)+0x50);b.Scalar(h+16,(uint)(items.Count+1));
        var result=b.Build();var check=Parse(result);var cg=new AdGraph(check,sdf);var cp=check.Pages.Single(x=>x.Sdf==sdf&&x.Offset==page);var after=LinearManualCommands(cp,cg,action,LocalActions(cp,cg),1);Need(after!=null&&after.SequenceEqual(items.Append(item)),"Assignment command reparse mismatch");var r=check.ReadLogic(cp,cg).Single(x=>x.Id==$"local:{action}:0x{item:x}");Need(r.Private&&r.Pristine&&!r.Condition&&r.Atoms.Count==3&&r.Atoms[0].Type==2&&r.Atoms[0].Reference==v.Offset&&r.Atoms[1].Type==1&&r.Atoms[1].Raw==unchecked((uint)value)&&r.Atoms[2].Operator==18,"Assignment expression reparse mismatch");ValidateOriginalPageInventory(check);return result;
    }
    // Same-SDF class IDs are taken from an observed terminal If/Goto pair;
    // no variable or expression donor is required on the target page.
    private (int If,int Goto)? NamedBranchDonor(int sdf,Page p,AdGraph g){
        foreach(var candidate in Pages.Where(x=>x.Sdf==sdf&&x.Version==173).OrderBy(x=>x.Offset==p.Offset?0:1)){
            var donor=TerminalBranchDonor(candidate,g,LocalActions(candidate,g));if(donor.HasValue)return donor;
        }return null;
    }
    public IReadOnlyList<LocalBranchTarget> ReadNamedBranchTargets(int sdf,int page){
        var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page&&x.Version==173);var g=new AdGraph(this,sdf);var rows=LocalActions(p,g);if(NamedBranchDonor(sdf,p,g)==null)return Array.Empty<LocalBranchTarget>();return rows.Select(a=>(a,items:LinearManualCommands(p,g,a,rows))).Where(x=>x.items!=null).Select(x=>new LocalBranchTarget(x.a,g.Name(RequiredPtr(g,x.a)),x.items!.Count)).ToArray();
    }
    public byte[] CompileBranchNamedInteger(int sdf,int page,string name,string variable,int literal,int comparison,int trueCount){
        Need(CanCompile,"Authenticated original or replay-verified session required");Need(comparison is 13 or 14,"Unsupported comparison opcode");var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page&&x.Version==173);var g=new AdGraph(this,sdf);var rows=LocalActions(p,g);int action=FindLocalAction(p,g,name);var v=FindIntegerVariable(ReadVariableTable(p,g),variable);
        var items=LinearManualCommands(p,g,action,rows)??throw new InvalidDataException("Target must have a private linear Manual command list");Need(trueCount>0&&trueCount<items.Count,"Both branches require commands");var donor=NamedBranchDonor(sdf,p,g)??throw new InvalidDataException("Missing observed same-SDF terminal branch layout");int h=RequiredPtr(g,action+52),falseHead=items[trueCount];var b=new PageRebuild(this,g,sdf);
        int iff=b.Allocate(b.Raw(donor.If,20)),jump=b.Allocate(b.Raw(donor.Goto,16)),expr=b.Allocate(b.Raw(RequiredPtr(g,action+12),28)),atoms=IntegerExpressionAtoms(b,v.Offset,literal,comparison);
        b.Type(iff);b.Type(jump);b.Pointer(h,iff);b.Scalar(h+16,(uint)(items.Count+2));b.Pointer(iff+4,items[0]);b.Pointer(iff+12,expr);b.Pointer(iff+16,falseHead);b.Pointer(items[trueCount-1]+4,jump);b.Pointer(jump+4,falseHead);b.Pointer(expr,atoms);b.Scalar(expr+12,3);b.Pointer(expr+16,RequiredPtr(g,p.Offset+0xb8)+0x50);
        var result=b.Build();var check=Parse(result);var cg=new AdGraph(check,sdf);var cp=check.Pages.Single(x=>x.Sdf==sdf&&x.Offset==page);var after=LocalActions(cp,cg);var expected=new[]{iff}.Concat(items.Take(trueCount)).Append(jump).Concat(items.Skip(trueCount));
        Need(GraphChain(cg,cg.Ptr(h),4,16).SequenceEqual(expected)&&cg.Int(h+16)==items.Count+2&&cg.Ptr(iff+16)==falseHead&&cg.Ptr(jump+12)==null&&cg.Word(jump+12)==0&&GraphKind(cg,iff)=="CExpressionItemIf"&&GraphKind(cg,jump)=="CExpressionItemGoto"&&ManualActionProfile(cg,cp,action,after),"Named branch structure reparse mismatch");
        var before=ReadLogic(p,g);var newer=check.ReadLogic(cp,cg);var c=newer.Single(r=>r.Id==$"local:{action}:0x{iff:x}");Need(c.Condition&&c.Private&&c.Pristine&&c.Atoms.Count==3&&c.Atoms[0].Reference==v.Offset&&c.Atoms[1].Raw==unchecked((uint)literal)&&c.Atoms[2].Operator==comparison&&newer.Count==before.Count+1,"Named branch condition reparse mismatch");var by=newer.ToDictionary(r=>r.Id);Need(before.All(r=>by.TryGetValue(r.Id,out var kept)&&kept.Offset==r.Offset&&kept.Atoms.SequenceEqual(r.Atoms)),"Original expressions changed");ValidateOriginalPageInventory(check);return result;
    }

}
