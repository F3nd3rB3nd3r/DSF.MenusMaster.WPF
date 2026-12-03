using System.Text;
using System.Text.Json;

namespace DSF.MenusMaster.Core;

public sealed record ManualActionTemplate(int Page,int Offset,string Name);
public sealed partial class Package {
    private static bool ExactActionSlots(AdGraph g,int a,int n,params int[] offsets)=>RefSlots(g,a,n).Select(s=>s-a).SequenceEqual(offsets)&&Enumerable.Range(a,n).All(q=>!g.Classes.ContainsKey(q));
    private static bool PrivateActionSpan(AdGraph g,int a,int n,int owner,params int[] offsets)=>ExactActionSlots(g,a,n,offsets)&&SingleOwner(g,a,n,owner);
    private static List<int> LocalActions(Page p,AdGraph g){
        int menu=RequiredPtr(g,p.Offset+0xb8),c=RequiredPtr(g,p.Offset+0xb0);var rows=GraphChain(g,g.Ptr(c+8),60,64);
        Need(rows.Count<4096&&g.Ptr(c)==menu&&g.Ptr(c+4)==p.Offset&&g.Ptr(c+12)==g.Ptr(p.Offset+0x28)&&g.Word(c+16)<=1&&ExactActionSlots(g,c,20,rows.Count==0?new[]{0,4,12}:new[]{0,4,8,12})&&(rows.Count!=0||g.Word(c+8)==0),"Protected local action container");
        var inbound=Inbound(g,c,20);Need(inbound.All(r=>r.Target==c)&&inbound.Select(r=>r.Slot).Order().SequenceEqual(rows.Select(a=>a+56).Append(p.Offset+0xb0).Order()),"Unexpected local action container owners");
        for(int i=0;i<rows.Count;i++){int a=rows[i];Need(g.Ptr(a+56)==c&&SingleOwner(g,a,64,i==0?c+8:rows[i-1]+60)&&!Enumerable.Range(a,64).Any(g.Classes.ContainsKey)&&(i+1<rows.Count||g.Word(a+60)==0),"Protected local action chain");}
        return rows;
    }
    private static bool ManualActionProfile(AdGraph g,Page p,int a,List<int>? validated=null,bool namedCondition=false){
        try{
            if(!(validated??LocalActions(p,g)).Contains(a)||!ExactActionSlots(g,a,64,new[]{0,8,12,16,32,40,56}.Concat(g.Ptr(a+52).HasValue?new[]{52}:Array.Empty<int>()).Concat(g.Ptr(a+60).HasValue?new[]{60}:Array.Empty<int>()).Order().ToArray()))return false;
            int menu=RequiredPtr(g,p.Offset+0xb8),nm=RequiredPtr(g,a),desc=RequiredPtr(g,a+8),cond=RequiredPtr(g,a+12),cache1=RequiredPtr(g,a+16),empty=RequiredPtr(g,a+32),cache2=RequiredPtr(g,a+40),atom=RequiredPtr(g,cond);
            string name=g.Name(nm);if(name.Length==0||g.Word(a+4)!=PagePacked(name)||!PrivateActionSpan(g,nm,name.Length+1,a)||g.Word(a+20)!=0||g.Word(a+24)!=12||g.Word(a+28)!=0||g.Word(a+36)!=0x10001||g.Word(a+44)!=0||g.Word(a+48)!=0)return false;
            if(g.Word(desc)!=0x1000000b||!ExactActionSlots(g,desc,12,4,8)||g.Name(RequiredPtr(g,desc+4))!="Manual"||g.Name(RequiredPtr(g,desc+8))!="Manual")return false;
            if(!PrivateActionSpan(g,cond,28,a+12,0,16)||g.Word(cond+4)!=0||g.Word(cond+8)!=0||g.Ptr(cond+16)!=menu+0x50||g.Word(cond+20)!=1||g.Word(cond+24)!=0)return false;
            bool literalTrue=g.Word(cond+12)==1&&PrivateActionSpan(g,atom,16,cond)&&Enumerable.Range(0,4).Select(i=>g.Word(atom+4*i)).SequenceEqual(new uint[]{1,1,0,0});
            if(!literalTrue&&(!namedCondition||ConditionTemplate(p,g,a,validated??LocalActions(p,g))==null))return false;
            if(!PrivateActionSpan(g,empty,1,a+32)||g.Name(empty)!="")return false;
            foreach(var (cache,owner) in new[]{(cache1,a+16),(cache2,a+40)})if(!PrivateActionSpan(g,cache,20,owner)||!Enumerable.Range(0,5).Select(i=>g.Word(cache+4*i)).SequenceEqual(new uint[]{uint.MaxValue,0,0,0,0}))return false;
            return true;
        }catch(InvalidDataException){return false;}
    }
    public IReadOnlyList<ManualActionTemplate> ReadManualActionTemplates(int sdf,int page){
        var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page&&x.Version==173);var g=new AdGraph(this,sdf);var rows=LocalActions(p,g);return rows.Where(a=>ManualActionProfile(g,p,a,rows)).Select(a=>new ManualActionTemplate(page,a,g.Name(RequiredPtr(g,a)))).ToArray();
    }
    private static int FindLocalAction(Page p,AdGraph g,string name){var matches=LocalActions(p,g).Where(a=>string.Equals(g.Name(RequiredPtr(g,a)),name,StringComparison.OrdinalIgnoreCase)).ToArray();Need(matches.Length==1&&g.Name(RequiredPtr(g,matches[0]))==name,"Missing or ambiguous exact local action");return matches[0];}
    private static bool NameAvailable(Page p,AdGraph g,string name){int menu=RequiredPtr(g,p.Offset+0xb8);return new[]{p.Offset+0xb0,menu+0x22c}.Where(f=>g.Ptr(f).HasValue).SelectMany(f=>GraphChain(g,g.Ptr(RequiredPtr(g,f)+8),60,64)).All(a=>!string.Equals(g.Name(RequiredPtr(g,a)),name,StringComparison.OrdinalIgnoreCase));}
    private static void RejectSelfCall(LogicExpression donor,JsonElement[] args,string name){if(donor.Atoms.LastOrDefault()?.Function=="DoAction"&&args.Length>=2&&args[1].ValueKind==JsonValueKind.String)Need(!string.Equals(args[1].GetString(),name,StringComparison.OrdinalIgnoreCase),"Direct recursive action invocation is not supported");}
    public byte[] CompileCreateLocalAction(int sdf,int page,string name,int templatePage,int template,int donorPage,string donor,JsonElement[] arguments){
        Need(CanCompile,"Authenticated original or replay-verified session required");Need(arguments.Length is >=2 and <=5,"Typed argument limit");Need(name.Length is >=1 and <=80&&name.All(c=>c is >= 'A' and <= 'Z' or >= 'a' and <= 'z' or >= '0' and <= '9' or '_'),"Action name requires 1–80 ASCII letters, digits or underscores");
        var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page&&x.Version==173);var tp=Pages.Single(x=>x.Sdf==sdf&&x.Offset==templatePage&&x.Version==173);var dp=Pages.Single(x=>x.Sdf==sdf&&x.Offset==donorPage&&x.Version==173);var g=new AdGraph(this,sdf);var existing=LocalActions(p,g);Need(NameAvailable(p,g,name),"Duplicate local/global action name");Need(g.Ptr(p.Offset+0xb8)==g.Ptr(tp.Offset+0xb8)&&ManualActionProfile(g,tp,template),"Unsupported manual action template");
        var dr=ReadLogic(dp,g).Single(x=>x.Id==donor);Need(IsTypedEventTemplate(dr),"Unsupported typed callback template");RejectSelfCall(dr,arguments,name);
        int c=RequiredPtr(g,p.Offset+0xb0),cond=RequiredPtr(g,template+12);var b=new PageRebuild(this,g,sdf);
        int action=b.Allocate(b.Raw(template,64)),nm=b.Allocate(Encoding.ASCII.GetBytes(name+"\0")),ce=b.Allocate(b.Raw(cond,28)),atom=b.Allocate(b.Raw(RequiredPtr(g,cond),16)),cache1=b.Allocate(b.Raw(RequiredPtr(g,template+16),20)),empty=b.Allocate(new byte[4]),cache2=b.Allocate(b.Raw(RequiredPtr(g,template+40),20));
        b.Pointer(action,nm);b.Scalar(action+4,PagePacked(name));b.Pointer(action+8,RequiredPtr(g,template+8));b.Pointer(action+12,ce);b.Pointer(action+16,cache1);b.Pointer(action+32,empty);b.Pointer(action+40,cache2);b.Scalar(action+52,0);b.Pointer(action+56,c);b.Scalar(action+60,0);b.Pointer(ce,atom);b.Pointer(ce+16,RequiredPtr(g,cond+16));b.Pointer(existing.Count==0?c+8:existing[^1]+60,action);
        // The intermediate shell is never exposed or trusted from an external caller.
        var shell=Parse(b.Build());var sg=new AdGraph(shell,sdf);var sp=shell.Pages.Single(x=>x.Sdf==sdf&&x.Offset==page);Need(ManualActionProfile(sg,sp,action)&&LocalActions(sp,sg).SequenceEqual(existing.Append(action))&&sg.Ptr(action+52)==null,"New action shell reparse mismatch");shell.journalVerified=true;shell.journalButtonProofName=journalButtonProofName;
        var result=shell.CompileActionInsertCore(sdf,page,$"local:{action}",donor,null,donorPage==page?null:donorPage,arguments,action);
        var check=Parse(result);var cg=new AdGraph(check,sdf);var cp=check.Pages.Single(x=>x.Sdf==sdf&&x.Offset==page);Need(ManualActionProfile(cg,cp,action)&&LocalActions(cp,cg).SequenceEqual(existing.Append(action))&&cg.Ptr(action+52).HasValue,"New action reparse mismatch");ValidateOriginalPageInventory(check);return result;
    }
    public byte[] CompileAppendTypedLocalAction(int sdf,int page,string name,int donorPage,string donor,JsonElement[] arguments){
        Need(CanCompile,"Authenticated original or replay-verified session required");Need(arguments.Length is >=2 and <=5,"Typed argument limit");var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page&&x.Version==173);var dp=Pages.Single(x=>x.Sdf==sdf&&x.Offset==donorPage&&x.Version==173);var g=new AdGraph(this,sdf);int a=FindLocalAction(p,g,name);Need(ManualActionProfile(g,p,a)&&g.Ptr(a+52).HasValue,"Protected manual action");var dr=ReadLogic(dp,g).Single(x=>x.Id==donor);Need(IsTypedEventTemplate(dr),"Unsupported typed callback template");RejectSelfCall(dr,arguments,name);return CompileActionInsertCore(sdf,page,$"local:{a}",donor,null,donorPage==page?null:donorPage,arguments);
    }
}
