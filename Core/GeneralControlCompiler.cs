using System.Text;

namespace DSF.MenusMaster.Core;

public sealed record GeneralControlPlan(int Donor,string DonorName,string Class,int List,int ButtonCount,string VisualClass,int[] AvailableVisuals,bool Auxiliary);
public sealed record FirstGeneralControlPlan(string DonorPageName,string Class,FirstNavigationPlan Info);
public sealed partial class Package {
    public GeneralControlPlan InspectGeneralControl(int sdf,int page,int donor){
        var p=Pages.Single(t=>t.Sdf==sdf&&t.Offset==page&&t.Version==173);var g=new AdGraph(this,sdf);var info=PlanNavigationButton(p,g,donor,true).Info;
        return new(donor,info.DonorName,g.Classes[donor],info.List,info.ButtonCount,info.VisualClass,info.AvailableVisuals,info.Auxiliary);
    }
    public GeneralControlPlan[] ReadGeneralControlPlans(int sdf,int page){
        var p=Pages.Single(t=>t.Sdf==sdf&&t.Offset==page&&t.Version==173);var g=new AdGraph(this,sdf);var result=new List<GeneralControlPlan>();
        foreach(var row in RegisteredButtons(p,g).Where(r=>GraphKind(g,r.Button) is "CButton" or "CbuttonBackPage")){
            try{var i=PlanNavigationButton(p,g,row.Button,true).Info;if(i.AvailableVisuals.Length>0)result.Add(new(row.Button,i.DonorName,g.Classes[row.Button],i.List,i.ButtonCount,i.VisualClass,i.AvailableVisuals,i.Auxiliary));}catch(InvalidDataException){}
        }return result.ToArray();
    }
    // Same-page registered list only. No donor callbacks, animation events, colour
    // events or secondary visual binding are inherited. BackPage's observed tail
    // scalar is copied unchanged; native back-stack behaviour is not emulated.
    public byte[] CompileGeneralControl(int sdf,int page,int donor,int visual,string visualName,string newName){
        Need(CanCompile,"Authenticated original or replay-verified session required");var p=Pages.Single(t=>t.Sdf==sdf&&t.Offset==page&&t.Version==173);var g=new AdGraph(this,sdf);var plan=PlanNavigationButton(p,g,donor,true);var info=plan.Info;string kind=g.Classes[donor];int extent=kind=="CButton"?196:200;
        Need(info.AvailableVisuals.Contains(visual)&&p.Objects.Any(o=>o.Offset==visual&&o.Name==visualName),"Visual unavailable or stale");var original=RegisteredButtons(p,g);
        Need(newName.Length is >=1 and <=120&&newName.All(c=>c>=33&&c<=126)&&!original.Any(r=>string.Equals(g.Name(RequiredPtr(g,r.Button+4)),newName,StringComparison.OrdinalIgnoreCase)),"Duplicate or invalid button name");
        var b=new PageRebuild(this,g,sdf);int button=b.Allocate(b.Raw(donor,extent));b.Type(button);b.Pointer(button+4,b.Allocate(Encoding.ASCII.GetBytes(newName+"\0")));b.Scalar(button+8,PagePacked(newName));b.Pointer(button+12,visual);
        foreach(int d in plan.EmptyFields)b.Pointer(button+d,b.Allocate(new byte[4]));b.Pointer(button+0x74,b.Allocate(new byte[4]));b.Pointer(button+0xc0,info.List);b.Scalar(button+0xbc,(uint)info.ButtonCount);
        int prev=button+16;var events=new List<int>();foreach(int e in plan.Commands){int q=b.Allocate(b.Raw(e,24));b.Type(q);b.Pointer(prev,q);b.Pointer(q+12,button);b.Scalar(q+16,0);b.Scalar(q+20,0);prev=q+16;events.Add(q);}
        int ReplaceArray(int old,int count,int owner,IEnumerable<int> values){b.Retire(old,4*count);var v=values.ToArray();int ar=b.Allocate(new byte[4*v.Length]);for(int i=0;i<v.Length;i++)b.Pointer(ar+4*i,v[i]);b.Pointer(owner,ar);return ar;}
        var before=Enumerable.Range(0,info.ButtonCount).Select(i=>RequiredPtr(g,plan.Row.Array+4*i)).ToArray();int array=ReplaceArray(plan.Row.Array,info.ButtonCount,info.List+0x48,before.Append(button));b.Scalar(info.List+0x58,(g.Word(info.List+0x58)&0xffff0000u)|(uint)(info.ButtonCount+1));
        int? aux=null;if(plan.AuxRecord is int a){aux=b.Allocate(b.Raw(a,328));b.Pointer(aux.Value,button);ReplaceArray(plan.AuxArray!.Value,plan.AuxRows.Length,page+0x118,plan.AuxRows.Append(aux.Value));b.Scalar(page+0x114,(uint)(plan.AuxRows.Length+1));}
        byte[] result=b.Build();var check=Parse(result);var cg=new AdGraph(check,sdf);var cp=check.Pages.Single(t=>t.Sdf==sdf&&t.Offset==page);ValidateOriginalPageInventory(check);Need(check.Pages.Count==Pages.Count,"Page inventory changed");
        var rows=RegisteredButtons(cp,cg);var added=rows.Single(x=>x.Button==button);Need(rows.Count==original.Count+1&&rows.Where(x=>x.Button!=button).Select(x=>(x.Button,x.List,x.Index)).SequenceEqual(original.Select(x=>(x.Button,x.List,x.Index)))&&added.List==info.List&&added.Array==array&&added.Index==info.ButtonCount&&Enumerable.Range(0,info.ButtonCount).Select(i=>RequiredPtr(cg,array+4*i)).SequenceEqual(before),"General control registration mismatch");
        Need(GraphKind(cg,button)==kind&&cg.Name(RequiredPtr(cg,button+4))==newName&&cg.Ptr(button+12)==visual&&cg.Word(button+0xbc)==info.ButtonCount&&GraphChain(cg,cg.Ptr(button+16),16,24).SequenceEqual(events)&&ReadEmptyButtonEvents(cp,cg).Where(e=>e.Button==button).Select(e=>e.EventId).Order().SequenceEqual(Enumerable.Range(0,14)),"Fresh control event reparse");
        Need(DirectLinks(cp,cg).SequenceEqual(DirectLinks(p,g)),"Original direct navigation changed");Need(cg.Word(page+0x114)==plan.AuxRows.Length+(aux.HasValue?1:0),"Auxiliary count mismatch");if(aux.HasValue)Need(cg.Ptr(aux.Value)==button&&Enumerable.Range(0,plan.AuxRows.Length+1).Select(i=>RequiredPtr(cg,RequiredPtr(cg,page+0x118)+4*i)).SequenceEqual(plan.AuxRows.Append(aux.Value)),"Auxiliary registration mismatch");
        Need(kind!="CbuttonBackPage"||cg.Word(button+0xc4)==1,"Back-page tail mismatch");return result;
    }
    public FirstGeneralControlPlan InspectFirstGeneralControl(int sdf,int page,int donorPage,int donor){
        var p=Pages.Single(t=>t.Sdf==sdf&&t.Offset==page&&t.Version==173);var d=Pages.Single(t=>t.Sdf==sdf&&t.Offset==donorPage&&t.Version==173);var g=new AdGraph(this,sdf);var info=PlanFirstNavigation(p,d,g,donor,true).Info;return new(d.Name,g.Classes[donor],info);
    }
    public FirstGeneralControlPlan[] ReadFirstGeneralControlPlans(int sdf,int page){
        var p=Pages.Single(t=>t.Sdf==sdf&&t.Offset==page&&t.Version==173);var g=new AdGraph(this,sdf);if(RegisteredButtons(p,g).Count!=0)return Array.Empty<FirstGeneralControlPlan>();var result=new List<FirstGeneralControlPlan>();
        foreach(var d in Pages.Where(t=>t.Sdf==sdf&&t.Version==173&&t.Offset!=page))foreach(var row in RegisteredButtons(d,g).Where(r=>GraphKind(g,r.Button) is "CButton" or "CbuttonBackPage")){
            try{var i=PlanFirstNavigation(p,d,g,row.Button,true).Info;if(i.AvailableVisuals.Length>0)result.Add(new(d.Name,g.Classes[row.Button],i));}catch(InvalidDataException){}
        }return result.ToArray();
    }
    public byte[] CompileFirstGeneralControl(int sdf,int page,int donorPage,int donor,int visual,string visualName,string newName){
        Need(CanCompile,"Authenticated original or replay-verified session required");var p=Pages.Single(t=>t.Sdf==sdf&&t.Offset==page&&t.Version==173);var d=Pages.Single(t=>t.Sdf==sdf&&t.Offset==donorPage&&t.Version==173);var g=new AdGraph(this,sdf);var plan=PlanFirstNavigation(p,d,g,donor,true);var info=plan.Info;string kind=g.Classes[donor];int extent=kind=="CButton"?196:200;
        Need(info.AvailableVisuals.Contains(visual)&&p.Objects.Any(o=>o.Offset==visual&&o.Name==visualName),"Visual unavailable or stale");Need(newName.Length is >=1 and <=120&&newName.All(c=>c>=33&&c<=126),"Invalid button name");
        var b=new PageRebuild(this,g,sdf);int list=b.Allocate(b.Raw(plan.Donor.Info.List,176));b.Pointer(list,b.Allocate(Encoding.ASCII.GetBytes(info.ListName+"\0")));b.Pointer(list+12,b.Allocate(b.Raw(plan.State,16)));b.Pointer(list+28,plan.MenuState);b.Pointer(list+0xa8,plan.Zone);b.Scalar(list+0x58,1);
        int button=b.Allocate(b.Raw(donor,extent));b.Type(button);b.Pointer(button+4,b.Allocate(Encoding.ASCII.GetBytes(newName+"\0")));b.Scalar(button+8,PagePacked(newName));b.Pointer(button+12,visual);
        foreach(int f in plan.Donor.EmptyFields)b.Pointer(button+f,b.Allocate(new byte[4]));b.Pointer(button+0x74,b.Allocate(new byte[4]));b.Pointer(button+0xc0,list);b.Scalar(button+0xbc,0);
        int prev=button+16;var events=new List<int>();foreach(int e in plan.Donor.Commands){int q=b.Allocate(b.Raw(e,24));b.Type(q);b.Pointer(prev,q);b.Pointer(q+12,button);b.Scalar(q+16,0);b.Scalar(q+20,0);prev=q+16;events.Add(q);}
        int buttons=b.Allocate(new byte[4]);b.Pointer(buttons,button);b.Pointer(list+0x48,buttons);int lists=b.Allocate(new byte[4]);b.Pointer(lists,list);b.Pointer(plan.Zone+8,lists);b.Scalar(plan.Zone+4,1);
        int? aux=null;if(plan.Donor.AuxRecord is int a){aux=b.Allocate(b.Raw(a,328));b.Pointer(aux.Value,button);int array=b.Allocate(new byte[4]);b.Pointer(array,aux.Value);b.Pointer(page+0x118,array);b.Scalar(page+0x114,1);}
        var result=b.Build();var check=Parse(result);var cg=new AdGraph(check,sdf);ValidateOriginalPageInventory(check);Need(check.Pages.Count==Pages.Count,"Page inventory changed");var cp=check.Pages.Single(t=>t.Sdf==sdf&&t.Offset==page);var cd=check.Pages.Single(t=>t.Sdf==sdf&&t.Offset==donorPage);
        var row=RegisteredButtons(cp,cg).Single();Need(row.Button==button&&row.List==list&&row.Array==buttons&&row.Index==0&&cg.Ptr(list+0xa8)==plan.Zone&&cg.Ptr(list+28)==plan.MenuState&&cg.Ptr(button+12)==visual&&cg.Word(button+0xbc)==0,"New input registration reparse");
        Need(GraphKind(cg,button)==kind&&cg.Name(RequiredPtr(cg,button+4))==newName&&GraphChain(cg,cg.Ptr(button+16),16,24).SequenceEqual(events)&&ReadEmptyButtonEvents(cp,cg).Where(e=>e.Button==button).Select(e=>e.EventId).Order().SequenceEqual(Enumerable.Range(0,14)),"Fresh control reparse");
        if(aux.HasValue)Need(cg.Word(page+0x114)==1&&cg.Ptr(RequiredPtr(cg,page+0x118))==aux&&cg.Ptr(aux.Value)==button,"New auxiliary registration");else Need(cg.Word(page+0x114)==0&&cg.Ptr(page+0x118)==null,"Unexpected auxiliary registration");
        Need(RegisteredButtons(cd,cg).SequenceEqual(RegisteredButtons(d,g))&&check.DirectLinks(cd,cg).SequenceEqual(DirectLinks(d,g))&&check.DirectLinks(cp,cg).Count==0,"Donor input changed or unexpected navigation link");var reusable=PlanNavigationButton(cp,cg,button,true);Need(reusable.Info.ButtonCount==1&&reusable.Info.Auxiliary==info.Auxiliary,"New control not reusable");return result;
    }

}
