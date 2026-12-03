using System.Text.Json;

namespace DSF.MenusMaster.Core;

// A bounded postfix profile: one or two integer comparisons, no dynamic
// calls, no coercion, no short-circuit semantics claimed for the game.
public sealed record IntegerConditionClause(string Variable,int Comparison,string? RightVariable,int? Literal);
public sealed partial class Package {
    private sealed record ResolvedIntegerClause(int Left,int Comparison,int? Right,int? Literal);
    public static bool SupportsIntegerExpression(IReadOnlyList<IntegerConditionClause> clauses,int join,bool branch){
        if(clauses.Count is <1 or >2||clauses.Any(c=>string.IsNullOrEmpty(c.Variable)||(c.RightVariable is null)==(!c.Literal.HasValue)||c.RightVariable==""||c.Comparison is not (13 or 14)||c.RightVariable!=null&&c.Comparison!=13))return false;
        if(clauses.Count==1)return join==0;
        var a=clauses[0];var b=clauses[1];bool av=a.RightVariable!=null,bv=b.RightVariable!=null;
        if(!av&&!bv)return join==15&&(branch||a.Comparison!=13||b.Comparison!=13)||join==16&&a.Comparison==14&&b.Comparison==14;
        // Mixed forms observed in original local-action conditions only.
        return !branch&&(av&&!bv&&join==15&&b.Comparison==14||!av&&bv&&join==16&&a.Comparison==13);
    }
    private static IntegerConditionClause[] ParseIntegerClauses(JsonElement json,int join,bool branch){
        Need(json.ValueKind==JsonValueKind.Array&&json.GetArrayLength() is >=1 and <=2,"One or two comparison clauses required");
        var result=new List<IntegerConditionClause>();foreach(var c in json.EnumerateArray()){
            Fields(c,"variable","comparison","right");Need(c.TryGetProperty("variable",out var v)&&v.ValueKind==JsonValueKind.String&&c.TryGetProperty("comparison",out var op)&&op.ValueKind==JsonValueKind.Number&&op.TryGetInt32(out _)&&c.TryGetProperty("right",out var r),"Invalid comparison clause");
            var right=c.GetProperty("right");Need(right.ValueKind==JsonValueKind.String||right.ValueKind==JsonValueKind.Number&&right.TryGetInt32(out _),"Right operand must be a named integer or signed literal");
            result.Add(new(Str(c,"variable"),Num(c,"comparison"),right.ValueKind==JsonValueKind.String?right.GetString():null,right.ValueKind==JsonValueKind.Number?right.GetInt32():null));
        }
        Need(SupportsIntegerExpression(result,join,branch),"Unsupported observed integer expression shape");return result.ToArray();
    }
    private static ResolvedIntegerClause[] ResolveIntegerClauses(VariableTable table,IReadOnlyList<IntegerConditionClause> clauses)=>clauses.Select(c=>new ResolvedIntegerClause(FindIntegerVariable(table,c.Variable).Offset,c.Comparison,c.RightVariable==null?null:FindIntegerVariable(table,c.RightVariable).Offset,c.Literal)).ToArray();
    private static int AllocateIntegerExpression(PageRebuild b,ResolvedIntegerClause[] clauses,int join){
        int a=b.Allocate(new byte[16*(clauses.Length==1?3:7)]);for(int i=0;i<clauses.Length;i++){
            int q=a+48*i;var c=clauses[i];b.Scalar(q,2);b.Pointer(q+4,c.Left);
            if(c.Right is int r){b.Scalar(q+16,2);b.Pointer(q+20,r);}else{b.Scalar(q+16,1);b.Scalar(q+20,unchecked((uint)c.Literal!.Value));}
            b.Scalar(q+40,(uint)c.Comparison);
        }if(clauses.Length==2)b.Scalar(a+104,(uint)join);return a;
    }
    private static void VerifyIntegerExpression(AdGraph g,int expr,int owner,int atom,ResolvedIntegerClause[] clauses,int join){
        int count=clauses.Length==1?3:7;var slots=new List<int>();var expected=new uint[count*4];for(int i=0;i<clauses.Length;i++){
            var c=clauses[i];int q=i*12;expected[q]=2;expected[q+1]=(uint)c.Left;slots.Add(i*48+4);
            expected[q+4]=c.Right.HasValue?2u:1u;expected[q+5]=c.Right is int r?(uint)r:unchecked((uint)c.Literal!.Value);if(c.Right.HasValue)slots.Add(i*48+20);expected[q+10]=(uint)c.Comparison;
        }if(clauses.Length==2)expected[26]=(uint)join;
        Need(PrivateActionSpan(g,expr,28,owner,0,16)&&g.Ptr(expr)==atom&&g.Int(expr+12)==count&&g.Word(expr+4)==0&&g.Word(expr+8)==0&&g.Word(expr+20)==1&&g.Word(expr+24)==0&&PrivateActionSpan(g,atom,count*16,expr,slots.ToArray())&&expected.Select((v,i)=>g.Word(atom+4*i)==v).All(x=>x),"Integer expression reparse mismatch");
    }
    public byte[] CompileSetIntegerExpressionCondition(int sdf,int page,string name,JsonElement json,int join){
        Need(CanCompile,"Authenticated original or replay-verified session required");var clauses=ParseIntegerClauses(json,join,false);var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page&&x.Version==173);var g=new AdGraph(this,sdf);var rows=LocalActions(p,g);int action=FindLocalAction(p,g,name);var resolved=ResolveIntegerClauses(ReadVariableTable(p,g),clauses);
        Need(ManualActionProfile(g,p,action,rows)&&g.Ptr(action+52).HasValue,"Target must be a supported literal-true Manual action with commands");
        int e=RequiredPtr(g,action+12),old=RequiredPtr(g,e);var b=new PageRebuild(this,g,sdf);int a=AllocateIntegerExpression(b,resolved,join);b.Pointer(e,a);b.Scalar(e+12,(uint)(clauses.Length==1?3:7));b.CheckRetired(new[]{new SpriteAlloc(old,16,false)});
        var result=b.Build();var check=Parse(result);var cg=new AdGraph(check,sdf);var cp=check.Pages.Single(x=>x.Sdf==sdf&&x.Offset==page);VerifyIntegerExpression(cg,e,action+12,a,resolved,join);
        Need(cg.Ptr(e+16)==g.Ptr(e+16)&&cg.Ptr(action+52)==g.Ptr(action+52)&&LocalActions(cp,cg).SequenceEqual(rows),"Original action context or registration changed");ValidateOriginalPageInventory(check);return result;
    }
    public byte[] CompileBranchIntegerExpression(int sdf,int page,string name,JsonElement json,int join,int trueCount){
        Need(CanCompile,"Authenticated original or replay-verified session required");var clauses=ParseIntegerClauses(json,join,true);var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page&&x.Version==173);var g=new AdGraph(this,sdf);var rows=LocalActions(p,g);int action=FindLocalAction(p,g,name);var resolved=ResolveIntegerClauses(ReadVariableTable(p,g),clauses);
        var items=LinearManualCommands(p,g,action,rows)??throw new InvalidDataException("Target must have a private linear Manual command list");Need(trueCount>0&&trueCount<items.Count,"Both branches require commands");var donor=NamedBranchDonor(sdf,p,g)??throw new InvalidDataException("Missing observed same-SDF terminal branch layout");int h=RequiredPtr(g,action+52),falseHead=items[trueCount];var b=new PageRebuild(this,g,sdf);
        int iff=b.Allocate(b.Raw(donor.If,20)),jump=b.Allocate(b.Raw(donor.Goto,16)),expr=b.Allocate(b.Raw(RequiredPtr(g,action+12),28)),atoms=AllocateIntegerExpression(b,resolved,join);
        b.Type(iff);b.Type(jump);b.Pointer(h,iff);b.Scalar(h+16,(uint)(items.Count+2));b.Pointer(iff+4,items[0]);b.Pointer(iff+12,expr);b.Pointer(iff+16,falseHead);b.Pointer(items[trueCount-1]+4,jump);b.Pointer(jump+4,falseHead);b.Pointer(expr,atoms);b.Scalar(expr+12,(uint)(clauses.Length==1?3:7));b.Pointer(expr+16,RequiredPtr(g,p.Offset+0xb8)+0x50);
        var result=b.Build();var check=Parse(result);var cg=new AdGraph(check,sdf);var cp=check.Pages.Single(x=>x.Sdf==sdf&&x.Offset==page);var after=LocalActions(cp,cg);var expected=new[]{iff}.Concat(items.Take(trueCount)).Append(jump).Concat(items.Skip(trueCount));
        Need(GraphChain(cg,cg.Ptr(h),4,16).SequenceEqual(expected)&&cg.Int(h+16)==items.Count+2&&cg.Ptr(iff+16)==falseHead&&cg.Ptr(jump+12)==null&&cg.Word(jump+12)==0&&GraphKind(cg,iff)=="CExpressionItemIf"&&GraphKind(cg,jump)=="CExpressionItemGoto"&&ManualActionProfile(cg,cp,action,after)&&cg.Ptr(expr+16)==RequiredPtr(cg,cp.Offset+0xb8)+0x50,"Integer branch structure reparse mismatch");
        VerifyIntegerExpression(cg,expr,iff+12,atoms,resolved,join);var before=ReadLogic(p,g);var newer=check.ReadLogic(cp,cg);Need(newer.Count==before.Count+1&&newer.Any(r=>r.Id==$"local:{action}:0x{iff:x}"&&r.Condition&&r.Private&&r.Pristine),"Branch condition catalog mismatch");var by=newer.ToDictionary(r=>r.Id);Need(before.All(r=>by.TryGetValue(r.Id,out var kept)&&kept.Offset==r.Offset&&kept.Atoms.SequenceEqual(r.Atoms)),"Original expressions changed");ValidateOriginalPageInventory(check);return result;
    }
}
