namespace DSF.MenusMaster.Core;

public sealed record LocalConditionTemplate(int Action,string Name,int Reference,int Literal,int Operator);
public sealed partial class Package {
    // Only the observed cache-free Manual variable/int postfix expression. The
    // variable address is intentionally not an editable integer or cross-page reference.
    private static LocalConditionTemplate? ConditionTemplate(Page p,AdGraph g,int action,List<int> rows){
        if(!rows.Contains(action)||g.Ptr(action+8) is not int desc||g.Word(desc)!=0x1000000b||g.Ptr(desc+4) is not int dn||g.Name(dn)!="Manual"||g.Ptr(desc+8) is not int dn2||g.Name(dn2)!="Manual"||g.Ptr(action+12) is not int e||!PrivateActionSpan(g,e,28,action+12,0,16))return null;
        if(g.Word(e+4)!=0||g.Word(e+8)!=0||g.Word(e+12)!=3||g.Ptr(e+16)!=RequiredPtr(g,p.Offset+0xb8)+0x50||g.Word(e+20)!=1||g.Word(e+24)!=0||g.Ptr(e) is not int atoms||!PrivateActionSpan(g,atoms,48,e,4))return null;
        if(g.Word(atoms)!=2||g.Ptr(atoms+4) is not int reference||reference%4!=0||reference>g.Size-4||g.Classes.ContainsKey(reference)||g.Relocations.Contains(reference)||g.Word(atoms+8)!=0||g.Word(atoms+12)!=0||g.Word(atoms+16)!=1||g.Word(atoms+24)!=0||g.Word(atoms+28)!=0||g.Word(atoms+32)!=0||g.Word(atoms+36)!=0||g.Word(atoms+40) is not (13 or 14)||g.Word(atoms+44)!=0)return null;
        return new(action,g.Name(RequiredPtr(g,action)),reference,unchecked((int)g.Word(atoms+20)),g.Int(atoms+40));
    }
    public IReadOnlyList<LocalConditionTemplate> ReadLocalConditionTemplates(int sdf,int page){
        var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page&&x.Version==173);var g=new AdGraph(this,sdf);var rows=LocalActions(p,g);return rows.Select(a=>ConditionTemplate(p,g,a,rows)).OfType<LocalConditionTemplate>().ToArray();
    }
    public byte[] CompileSetLocalCondition(int sdf,int page,string name,int donor,int literal,int comparison){
        Need(CanCompile,"Authenticated original or replay-verified session required");Need(comparison is 13 or 14,"Only observed comparison opcodes 13 and 14 are supported");
        var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page&&x.Version==173);var g=new AdGraph(this,sdf);var rows=LocalActions(p,g);int action=FindLocalAction(p,g,name);
        Need(ManualActionProfile(g,p,action,rows)&&g.Ptr(action+52).HasValue,"Target must be a supported literal-true manual action with commands");
        var template=ConditionTemplate(p,g,donor,rows)??throw new InvalidDataException("Protected or missing same-page condition template");
        int e=RequiredPtr(g,action+12),old=RequiredPtr(g,e),de=RequiredPtr(g,donor+12),da=RequiredPtr(g,de);var b=new PageRebuild(this,g,sdf);
        int atoms=b.Allocate(b.Raw(da,48));b.Pointer(atoms+4,template.Reference);b.Scalar(atoms+20,unchecked((uint)literal));b.Scalar(atoms+40,(uint)comparison);b.Pointer(e,atoms);b.Scalar(e+12,3);
        // The old private 16-byte scalar atom has no relocation metadata. Leave its
        // bytes intact as retired space, but prove there is no remaining reference.
        b.CheckRetired(new[]{new SpriteAlloc(old,16,false)});
        var result=b.Build();var check=Parse(result);var cg=new AdGraph(check,sdf);var cp=check.Pages.Single(x=>x.Sdf==sdf&&x.Offset==page);var after=LocalActions(cp,cg);
        var got=ConditionTemplate(cp,cg,action,after);Need(got==new LocalConditionTemplate(action,name,template.Reference,literal,comparison)&&ConditionTemplate(cp,cg,donor,after)==template&&after.SequenceEqual(rows)&&cg.Ptr(action+52)==g.Ptr(action+52)&&cg.Ptr(e)==atoms,"Conditional action reparse mismatch");
        ValidateOriginalPageInventory(check);return result;
    }
}
