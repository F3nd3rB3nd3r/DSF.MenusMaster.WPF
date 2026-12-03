using System.Text;

namespace DSF.MenusMaster.Core;

public sealed record FirstNavigationPlan(int DonorPage,int Donor,string DonorName,int ZoneCategory,string ListName,string VisualClass,int[] AvailableVisuals,bool Auxiliary);
public sealed partial class Package {
    private sealed record FirstNavigationProfile(FirstNavigationPlan Info,NavigationButtonProfile Donor,int Zone,int ListName,int State,int MenuState);
    // Observed 176-byte list profile. Name, array, owner, and packed count are
    // separately validated. All remaining scalar words must match the audit.
    private static readonly uint[] FirstListScalars={
        0xffffffff,0x0,0x0,0x1,0x1,0x0,0x100,0x0,0x1a,0x6401f4,
        0xa0002,0xffff001e,0x0,0x0,0x0,0x0,0x0,0x0,0x0,0xffffffff,
        0x0,0x0,0x0,0xffffffff,0x0,0x0,0x0,0x0,0xffffffff,0xc922d770,
        0x0,0xc922d770,0xc922d770,0x0,0xc922d770,0x0,0x0
    };
    private static (int Category,int Name,int State,int Shared,string ListName) CheckIndependentNavigationList(Page donorPage,AdGraph g,NavigationButtonProfile dp){
        int li=dp.Info.List,menu=RequiredPtr(g,donorPage.Offset+0xb8);
        Need(NavigationShape(g,li,176,null,new[]{0,12,28,72,168})&&(g.Classes.ContainsKey(li+176)||g.Incoming.ContainsKey(li+176)),"Unverified button-list extent");
        Need(Enumerable.Range(0,44).Select(i=>4*i).Where(d=>d is not (0 or 4 or 12 or 28 or 72 or 88 or 168)).Select(d=>g.Word(li+d)).SequenceEqual(FirstListScalars),"Unsupported list scalar profile");
        int name=RequiredPtr(g,li),state=RequiredPtr(g,li+12),shared=RequiredPtr(g,li+28);string listName=g.Name(name);int nameBytes=AlignTo(listName.Length+1,4);
        Need(listName.Length is >0 and <=120&&listName.All(c=>c>=32&&c<=126)&&g.Word(li+4)==PagePacked(listName)&&NavigationShape(g,name,nameBytes,null,Array.Empty<int>())&&SingleOwner(g,name,nameBytes,li),"List name ownership");
        Need(NavigationShape(g,state,16,null,Array.Empty<int>())&&SingleOwner(g,state,16,li+12)&&Enumerable.Range(0,4).Select(i=>g.Word(state+4*i)).SequenceEqual(new uint[]{1,0,0,0}),"Private list state profile");
        Need(shared==menu+0x50,"List shared menu state");
        int dl=RequiredPtr(g,li+0xa8),dt=RequiredPtr(g,donorPage.Offset+0x24),dz=RequiredPtr(g,dt+16);int category=(dl-dz)/20;
        Need(g.Word(donorPage.Offset+0x1c)==1&&dl>=dz&&dl-dz==20*category&&category is >=0 and <4&&g.Ptr(dl+16)==donorPage.Offset,"Donor zone category");
        int da=RequiredPtr(g,dl+8),dc=g.Int(dl+4);Need(dc is >0 and <=100&&g.ArrayOk(da,dc,4),"Donor zone list extent");var owners=Enumerable.Range(0,dc).Where(i=>g.Ptr(da+4*i)==li).Select(i=>da+4*i).ToArray();Need(owners.Length==1,"Donor list registration");
        var expected=RegisteredButtons(donorPage,g).Where(r=>r.List==li).Select(r=>r.Button+0xc0).Concat(owners).Order();Need(Inbound(g,li,176).All(r=>r.Target==li)&&Inbound(g,li,176).Select(r=>r.Slot).Order().SequenceEqual(expected),"Donor list has additional owners");
        return (category,name,state,shared,listName);
    }
    // Copying content does not touch input storage. Accept only the independently
    // reconstructed single-list profile, not arbitrary pre-existing controls.
    private static void ValidateCopyInput(Page p,AdGraph g,bool toolbox=false){
        var rows=RegisteredButtons(p,g);
        if(rows.Count==0){Need(g.Word(p.Offset+0x114)==0&&g.Word(p.Offset+0x118)==0&&!g.Relocations.Contains(p.Offset+0x118),"Destination auxiliary input unsupported");return;}
        Need(rows.Count<=64&&rows.Select(r=>r.List).Distinct().Count()==1&&rows.All(r=>toolbox?StandardControl(GraphKind(g,r.Button)):GraphKind(g,r.Button)=="CbuttonPage"),"Destination requires one supported native input list");
        var first=PlanNavigationButton(p,g,rows[0].Button,toolbox&&GraphKind(g,rows[0].Button)!="CbuttonPage");var profile=CheckIndependentNavigationList(p,g,first);int li=first.Info.List;
        Need(g.Word(li+0x58)==rows.Count,"Destination list packed count/state");int t=RequiredPtr(g,p.Offset+0x24),z=RequiredPtr(g,t+16),l=z+20*profile.Category;
        Need(NavigationShape(g,t,24,null,new[]{0,8,16})&&SingleOwner(g,t,24,p.Offset+0x24)&&g.Ptr(t+8)==p.Offset&&g.Name(RequiredPtr(g,t))=="Input Zone 1"&&g.Word(t+4)==PagePacked("Input Zone 1")&&g.Word(t+12)==1&&g.Word(t+20)==0,"Destination input-zone header");
        Need(NavigationShape(g,z,80,null,new[]{16,36,56,76,l+8-z})&&Inbound(g,z,80).Select(r=>(r.Slot,r.Target)).OrderBy(r=>r.Slot).SequenceEqual(new[]{(t+16,z),(li+0xa8,l)}.OrderBy(r=>r.Item1))&&Enumerable.Range(0,4).All(i=>g.Ptr(z+20*i+16)==p.Offset&&g.Word(z+20*i)==0&&g.Word(z+20*i+12)==0&&(i==profile.Category?g.Word(z+20*i+4)==1:g.Word(z+20*i+4)==0&&g.Word(z+20*i+8)==0)),"Destination single-list zone profile");
        int ar=RequiredPtr(g,l+8);Need(NavigationShape(g,ar,4,null,new[]{0})&&SingleOwner(g,ar,4,l+8)&&g.Ptr(ar)==li,"Destination list-array ownership");
        if(toolbox)Need(IndexedList(g,rows,li),"Destination native list index mismatch");var visuals=new HashSet<int>();foreach(var row in rows){var dp=PlanNavigationButton(p,g,row.Button,toolbox&&GraphKind(g,row.Button)!="CbuttonPage");Need(dp.Info.List==li&&visuals.Add(RequiredPtr(g,row.Button+12)),"Repeated destination visual");}
    }
    private FirstNavigationProfile PlanFirstNavigation(Page p,Page donorPage,AdGraph g,int donor,bool general=false){
        Need(p.Offset!=donorPage.Offset&&p.Sdf==donorPage.Sdf,"Requires distinct same-SDF donor page");
        var dp=PlanNavigationButton(donorPage,g,donor,general);
        int menu=RequiredPtr(g,p.Offset+0xb8);Need(GraphKind(g,menu)=="CMenu"&&g.Ptr(donorPage.Offset+0xb8)==menu,"Menu ownership mismatch");
        var listProfile=CheckIndependentNavigationList(donorPage,g,dp);int category=listProfile.Category,name=listProfile.Name,state=listProfile.State,shared=listProfile.Shared;string listName=listProfile.ListName;
        Need(g.Word(p.Offset+0x1c)==1&&g.Word(p.Offset+0x114)==0&&g.Word(p.Offset+0x118)==0&&g.Ptr(p.Offset+0x118)==null,"Destination already has auxiliary input or multiple zones");
        int t=RequiredPtr(g,p.Offset+0x24),z=RequiredPtr(g,t+16);Need(NavigationShape(g,t,24,null,new[]{0,8,16})&&SingleOwner(g,t,24,p.Offset+0x24)&&g.Ptr(t+8)==p.Offset&&g.Name(RequiredPtr(g,t))=="Input Zone 1"&&g.Word(t+4)==PagePacked("Input Zone 1")&&g.Word(t+12)==1&&g.Word(t+20)==0,"Destination input-zone header");
        Need(NavigationShape(g,z,80,null,new[]{16,36,56,76})&&SingleOwner(g,z,80,t+16)&&Enumerable.Range(0,4).All(i=>g.Ptr(z+20*i+16)==p.Offset&&Enumerable.Range(0,4).All(j=>g.Word(z+20*i+4*j)==0)),"Destination input zones must all be empty");
        Need(RegisteredButtons(p,g).Count==0,"Destination already has buttons");
        var visuals=p.Objects.Where(o=>o.Class==dp.Info.VisualClass&&g.Ptr(o.Offset+0x10)==p.Offset&&g.Ptr(o.Offset+0x7c).HasValue&&g.Ptr(o.Offset+0x94).HasValue&&!g.Incoming.GetValueOrDefault(o.Offset,new List<int>()).Any(q=>(GraphKind(g,q-12)?.StartsWith("Cbutton",StringComparison.OrdinalIgnoreCase)??false)||(GraphKind(g,q-0x78)?.StartsWith("Cbutton",StringComparison.OrdinalIgnoreCase)??false))).Select(o=>o.Offset).Order().ToArray();
        return new(new(donorPage.Offset,donor,dp.Info.DonorName,category,listName,dp.Info.VisualClass,visuals,dp.Info.Auxiliary),dp,z+20*category,name,state,shared);
    }
    public FirstNavigationPlan InspectFirstNavigationButton(int sdf,int page,int donorPage,int donor){var p=Pages.Single(t=>t.Sdf==sdf&&t.Offset==page&&t.Version==173);var d=Pages.Single(t=>t.Sdf==sdf&&t.Offset==donorPage&&t.Version==173);return PlanFirstNavigation(p,d,new AdGraph(this,sdf),donor).Info;}
    public byte[] CompileFirstNavigationButton(int sdf,int page,int donorPage,int donor,int visual,string visualName,string newName,int destination,bool correctIndex=false){
        Need(CanCompile,"Authenticated original or replay-verified session required");var p=Pages.Single(t=>t.Sdf==sdf&&t.Offset==page&&t.Version==173);var d=Pages.Single(t=>t.Sdf==sdf&&t.Offset==donorPage&&t.Version==173);var g=new AdGraph(this,sdf);var plan=PlanFirstNavigation(p,d,g,donor);var info=plan.Info;
        Need(info.AvailableVisuals.Contains(visual)&&p.Objects.Any(o=>o.Offset==visual&&o.Name==visualName),"Visual unavailable or stale");Need(newName.Length is >=1 and <=120&&newName.All(c=>c>=33&&c<=126),"Invalid button name");
        var dst=Pages.Single(t=>t.Sdf==sdf&&t.Offset==destination&&t.Version==173);Need(Pages.Count(t=>t.Sdf==sdf&&string.Equals(t.Name,dst.Name,StringComparison.OrdinalIgnoreCase))==1&&dst.Name.Length is >0 and <=510&&dst.Name.All(c=>c>=32&&c<=126),"Destination must be unique same-SDF page");
        var b=new PageRebuild(this,g,sdf);int list=b.Allocate(b.Raw(plan.Donor.Info.List,176));b.Pointer(list,b.Allocate(Encoding.ASCII.GetBytes(info.ListName+"\0")));b.Pointer(list+12,b.Allocate(b.Raw(plan.State,16)));b.Pointer(list+28,plan.MenuState);b.Pointer(list+0xa8,plan.Zone);b.Scalar(list+0x58,1);
        int button=b.Allocate(b.Raw(donor,212));b.Type(button);int nm=b.Allocate(Encoding.ASCII.GetBytes(newName+"\0")),dn=b.Allocate(Encoding.ASCII.GetBytes(dst.Name+"\0"));b.Pointer(button+4,nm);b.Scalar(button+8,PagePacked(newName));b.Pointer(button+12,visual);
        foreach(int f in plan.Donor.EmptyFields)b.Pointer(button+f,b.Allocate(new byte[4]));b.Pointer(button+0x74,b.Allocate(new byte[4]));b.Pointer(button+0xc0,list);b.Pointer(button+0xc4,dn);b.Scalar(button+0xc8,PagePacked(dst.Name));
        if(correctIndex)b.Scalar(button+0xbc,0);
        int prev=button+16;var events=new List<int>();foreach(int e in plan.Donor.Commands){int q=b.Allocate(b.Raw(e,24));b.Type(q);b.Pointer(prev,q);b.Pointer(q+12,button);b.Scalar(q+16,0);b.Scalar(q+20,0);prev=q+16;events.Add(q);}
        int buttons=b.Allocate(new byte[4]);b.Pointer(buttons,button);b.Pointer(list+0x48,buttons);int lists=b.Allocate(new byte[4]);b.Pointer(lists,list);b.Pointer(plan.Zone+8,lists);b.Scalar(plan.Zone+4,1);
        int? aux=null;if(plan.Donor.AuxRecord is int a){aux=b.Allocate(b.Raw(a,328));b.Pointer(aux.Value,button);int array=b.Allocate(new byte[4]);b.Pointer(array,aux.Value);b.Pointer(page+0x118,array);b.Scalar(page+0x114,1);}
        var result=b.Build();var check=Parse(result);var cg=new AdGraph(check,sdf);ValidateOriginalPageInventory(check);Need(check.Pages.Count==Pages.Count,"Page inventory changed");var cp=check.Pages.Single(t=>t.Sdf==sdf&&t.Offset==page);var cd=check.Pages.Single(t=>t.Sdf==sdf&&t.Offset==donorPage);
        var row=RegisteredButtons(cp,cg).Single();Need(row.Button==button&&row.List==list&&row.Array==buttons&&row.Index==0&&cg.Ptr(list+0xa8)==plan.Zone&&cg.Ptr(list+28)==plan.MenuState&&cg.Ptr(button+12)==visual,"New input registration reparse");
        var link=check.DirectLinks(cp,cg).Single();Need(link.Name==newName&&link.Destination==dst.Name&&link.Writable,"New navigation link reparse");Need(GraphChain(cg,cg.Ptr(button+16),16,24).SequenceEqual(events)&&ReadEmptyButtonEvents(cp,cg).Where(e=>e.Button==button).Select(e=>e.EventId).Order().SequenceEqual(Enumerable.Range(0,14)),"Fresh event reparse");
        if(aux.HasValue)Need(cg.Word(page+0x114)==1&&cg.Ptr(RequiredPtr(cg,page+0x118))==aux&&cg.Ptr(aux.Value)==button,"New auxiliary registration");else Need(cg.Word(page+0x114)==0&&cg.Ptr(page+0x118)==null,"Unexpected auxiliary registration");
        Need(!correctIndex||cg.Word(button+0xbc)==0,"Stored navigation index");
        Need(check.DirectLinks(cd,cg).SequenceEqual(DirectLinks(d,g)),"Donor navigation changed");var reusable=PlanNavigationButton(cp,cg,button);Need(reusable.Info.ButtonCount==1&&reusable.Info.Auxiliary==info.Auxiliary,"New button not reusable");return result;
    }
}
