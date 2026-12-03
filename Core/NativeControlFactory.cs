using System.Text;

namespace DSF.MenusMaster.Core;

public sealed record NativeControlProfile(string Kind,int DonorPage,int Donor,int List,int Category,bool Auxiliary,int[] Visuals,int TargetRepresentative=-1);
public sealed record NativeControlSoundPreset(int DonorPage,string Donor,int EventId,string Sound);
public sealed partial class Package {
    private static string NativeControlClass(string kind)=>kind switch {"button"=>"CButton","page"=>"CbuttonPage","back"=>"CbuttonBackPage",_=>throw new InvalidDataException("Unknown native control kind")};
    private static bool StandardControl(string? kind)=>kind is "CButton" or "CbuttonPage" or "CbuttonBackPage";
    private static bool IndexedList(AdGraph g,IEnumerable<RegisteredButtonRow> rows,int list)=>rows.Where(x=>x.List==list).All(x=>g.Word(x.Button+0xbc)==(uint)x.Index&&!g.Relocations.Contains(x.Button+0xbc)&&!g.Classes.ContainsKey(x.Button+0xbc));
    private static int[] NativeAvailableVisuals(Page p,AdGraph g,string cls)=>p.Objects.Where(o=>o.Class==cls&&g.Ptr(o.Offset+0x10)==p.Offset&&g.Ptr(o.Offset+0x7c).HasValue&&g.Ptr(o.Offset+0x94).HasValue&&!g.Incoming.GetValueOrDefault(o.Offset,new List<int>()).Any(q=>(GraphKind(g,q-12)?.StartsWith("Cbutton",StringComparison.OrdinalIgnoreCase)??false)||(GraphKind(g,q-0x78)?.StartsWith("Cbutton",StringComparison.OrdinalIgnoreCase)??false))).Select(o=>o.Offset).Order().ToArray();
    // The donor is a verified layout template, not user-authored behavior. A
    // revision-scoped deterministic resolver is shared by preview and compilation.
    public NativeControlProfile[] ReadNativeControlProfiles(int sdf,int page,string kind){
        string cls=NativeControlClass(kind);bool general=kind!="page";
        var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page&&x.Version==173);var g=new AdGraph(this,sdf);var existing=RegisteredButtons(p,g);var profiles=new List<NativeControlProfile>();
        if(existing.Count>0){
            var target=new List<(NavigationButtonProfile Plan,int Category)>();
            foreach(var r in existing.Where(x=>StandardControl(GraphKind(g,x.Button))))try{
                if(!IndexedList(g,existing,r.List))continue;
                var d=PlanNavigationButton(p,g,r.Button,GraphKind(g,r.Button)!="CbuttonPage");
                if(GraphKind(g,r.Button)==cls&&d.Info.AvailableVisuals.Length>0)profiles.Add(new(kind,page,r.Button,r.List,-1,d.Info.Auxiliary,d.Info.AvailableVisuals));
                try{var l=CheckIndependentNavigationList(p,g,d);if(!target.Any(t=>t.Plan.Info.List==r.List&&t.Plan.Info.Auxiliary==d.Info.Auxiliary))target.Add((d,l.Category));}catch(InvalidDataException){}
            }catch(InvalidDataException){}
            // Permit a different class on an already initialized compatible list.
            // Foreign profiles never supply the destination's registration array.
            if(target.Count>0){var visualByClass=new Dictionary<string,int[]>();
                foreach(var dp in Pages.Where(x=>x.Sdf==sdf&&x.Version==173))foreach(var r in RegisteredButtons(dp,g).Where(x=>GraphKind(g,x.Button)==cls))try{
                    var d=PlanNavigationButton(dp,g,r.Button,general);var src=CheckIndependentNavigationList(dp,g,d);if(!visualByClass.TryGetValue(d.Info.VisualClass,out var v))visualByClass[d.Info.VisualClass]=v=NativeAvailableVisuals(p,g,d.Info.VisualClass);if(v.Length==0)continue;
                    foreach(var t in target.Where(t=>t.Category==src.Category&&t.Plan.Info.Auxiliary==d.Info.Auxiliary&&!(dp.Offset==page&&r.List==t.Plan.Info.List))){
                        int[] available=v.Where(id=>!profiles.Any(x=>x.List==t.Plan.Info.List&&x.DonorPage==page&&x.TargetRepresentative<0&&x.Visuals.Contains(id))).ToArray();
                        if(available.Length>0&&!profiles.Any(x=>x.TargetRepresentative>=0&&x.List==t.Plan.Info.List&&x.Auxiliary==d.Info.Auxiliary&&x.Visuals.SequenceEqual(available)))profiles.Add(new(kind,dp.Offset,r.Button,t.Plan.Info.List,-1,d.Info.Auxiliary,available,t.Plan.Info.Donor));
                    }
                }catch(InvalidDataException){}
            }
        }else{
            foreach(var dp in Pages.Where(x=>x.Sdf==sdf&&x.Version==173&&x.Offset!=page))foreach(var r in RegisteredButtons(dp,g).Where(x=>GraphKind(g,x.Button)==cls))try{
                var d=PlanFirstNavigation(p,dp,g,r.Button,general).Info;if(d.AvailableVisuals.Length>0)profiles.Add(new(kind,dp.Offset,r.Button,r.List,d.ZoneCategory,d.Auxiliary,d.AvailableVisuals));
            }catch(InvalidDataException){}
        }
        return profiles.OrderBy(x=>x.TargetRepresentative>=0).ThenBy(x=>x.DonorPage).ThenBy(x=>x.Donor).ToArray();
    }
    public NativeControlProfile ResolveNativeControl(int sdf,int page,string kind,int visual,int list=-1){
        var choices=ReadNativeControlProfiles(sdf,page,kind).Where(x=>x.Visuals.Contains(visual)&&(list<0||x.Category<0&&x.List==list)).ToArray();
        Need(choices.Length>0,"No verified native profile for this control and visual");
        if(choices[0].Category<0){
            Need(choices.Select(x=>x.List).Distinct().Count()==1,"Choose the destination input list");
            // Prefer a same-list template. An existing list can mix modes; use the
            // most frequently observed compatible mode, without interpreting flags.
            var local=choices.Where(x=>x.TargetRepresentative<0).ToArray();if(local.Length>0)choices=local;
        }else Need(list<0,"Empty page has no destination list");
        // For a new list, use the most frequent eligible (category,mode) pair
        // for the selected class and visual in the same SDF. Tie breaks are stable.
        return choices.GroupBy(x=>(x.Category,x.Auxiliary)).OrderByDescending(x=>x.Count()).ThenBy(x=>x.Key.Category).ThenBy(x=>x.Key.Auxiliary).First().First();
    }
    public byte[] CompileNativeControl(int sdf,int page,string kind,int visual,string visualName,string name,int destination=-1,int list=-1,bool sound=false){
        Need(CanCompile,"Authenticated original or replay-verified session required");Need((kind=="page")==(destination>=0)&&list>=-1&&destination>=-1,"Only page navigation requires a destination");
        var d=ResolveNativeControl(sdf,page,kind,visual,list);bool first=d.Category>=0;
        var preset=sound?ReadNativeControlSoundPreset(sdf,kind):null;Need(!sound||preset!=null,"No verified same-SDF native sound preset for this control type");
        byte[] result=d.TargetRepresentative>=0?CompileMixedNativeControl(sdf,page,d,visual,visualName,name,destination):kind=="page"?(first?CompileFirstNavigationButton(sdf,page,d.DonorPage,d.Donor,visual,visualName,name,destination,true):CompileNavigationButton(sdf,page,d.Donor,visual,visualName,name,destination,true)):
            (first?CompileFirstGeneralControl(sdf,page,d.DonorPage,d.Donor,visual,visualName,name):CompileGeneralControl(sdf,page,d.Donor,visual,visualName,name));
        if(preset==null)return result;
        // Only bytes constructed above are trusted; failure rolls back the entire
        // operation. A sound preset cannot inject navigation or arbitrary logic.
        var candidate=Parse(result);candidate.journalVerified=true;candidate.journalButtonProofName=journalButtonProofName;
        var added=candidate.ReadWorkspaceLogic(sdf,page).Buttons.Single(b=>b.Name==name);
        return preset.DonorPage==page?candidate.CompileEmptyButtonEvent(sdf,page,added.Offset,preset.EventId,preset.Donor):candidate.CompilePageSoundEvent(sdf,page,added.Offset,preset.EventId,preset.DonorPage,preset.Donor);
    }
    public NativeControlSoundPreset? ReadNativeControlSoundPreset(int sdf,string kind){
        string cls=NativeControlClass(kind),wanted=kind=="back"?"Menu_back":"Menu_select";var g=new AdGraph(this,sdf);
        foreach(var p in Pages.Where(x=>x.Sdf==sdf&&x.Version==173).OrderBy(x=>x.Offset)){
            List<LogicExpression>? logic=null;
            foreach(var r in RegisteredButtons(p,g).Where(x=>GraphKind(g,x.Button)==cls).OrderBy(x=>x.Button)){
                foreach(int e in GraphChain(g,g.Ptr(r.Button+16),16,24).Where(e=>GraphKind(g,e)=="CbuttonParamCommand"&&g.Word(e+4)==9&&g.Word(e+8)==2&&g.Ptr(e+12)==r.Button)){
                    if(g.Ptr(e+20) is not int h||g.Ptr(h) is not int item||g.Word(h+16)!=1||GraphKind(g,item)!="CExpressionItemStd"||g.Ptr(item+4)!=null||g.Word(item+4)!=0||g.Word(item+8)!=0||g.Ptr(item+12) is not int expr||g.Int(expr+12)!=3||g.Ptr(expr) is not int atom)continue;
                    if(!NavigationShape(g,h,20,null,new[]{0,12})||!SingleOwner(g,h,20,e+20)||g.Word(h+4)!=0||g.Word(h+8)!=0||g.Ptr(h+12)!=g.Ptr(p.Offset+0xb8)||!NavigationShape(g,item,16,"CExpressionItemStd",new[]{12})||!SingleOwner(g,item,16,h)||!NavigationShape(g,expr,28,null,new[]{0,16})||!SingleOwner(g,expr,28,item+12)||g.Ptr(expr+16)!=RequiredPtr(g,p.Offset+0xb8)+0x50||g.Word(expr+4)!=0||!NavigationShape(g,atom,48,null,new[]{20,36})||!SingleOwner(g,atom,48,expr))continue;
                    if(g.Word(atom)!=1||g.Word(atom+4)!=1||g.Word(atom+8)!=0||g.Word(atom+16)!=7||g.Word(atom+24)!=0||g.Word(atom+32)!=10||g.Word(atom+40)!=1||g.Word(atom+44)!=2||g.Ptr(atom+20) is not int str||!string.Equals(g.Name(str),wanted,StringComparison.OrdinalIgnoreCase)||g.Ptr(atom+36) is not int fn||g.Ptr(fn) is not int fnName||g.Name(fnName)!="PlaySoundEvent")continue;
                    logic??=ReadLogic(p,g);var row=logic.SingleOrDefault(x=>x.Id==$"event:{e}:0x{item:x}");if(row==null||!row.Private||!row.Pristine||row.Condition||LiteralCall(row,g) is not { } call||call.Name!="PlaySoundEvent"||!call.Signature.SequenceEqual(new[]{1,7}))continue;
                    return new(p.Offset,row.Id,2,g.Name(str));
                }
            }
        }return null;
    }
    private byte[] CompileMixedNativeControl(int sdf,int page,NativeControlProfile choice,int visual,string visualName,string name,int destination){
        var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page&&x.Version==173);var dp=Pages.Single(x=>x.Sdf==sdf&&x.Offset==choice.DonorPage&&x.Version==173);var g=new AdGraph(this,sdf);var rows=RegisteredButtons(p,g);bool nav=choice.Kind=="page";
        var source=PlanNavigationButton(dp,g,choice.Donor,!nav);var target=PlanNavigationButton(p,g,choice.TargetRepresentative,GraphKind(g,choice.TargetRepresentative)!="CbuttonPage");
        Need(source.Info.Auxiliary==target.Info.Auxiliary&&target.Info.List==choice.List&&IndexedList(g,rows,choice.List)&&CheckIndependentNavigationList(p,g,target).Category==CheckIndependentNavigationList(dp,g,source).Category,"Incompatible native list profile");
        Need(NativeAvailableVisuals(p,g,source.Info.VisualClass).Contains(visual)&&p.Objects.Any(o=>o.Offset==visual&&o.Name==visualName),"Visual unavailable or stale");Need(name.Length is >=1 and <=120&&name.All(c=>c>=33&&c<=126)&&!rows.Any(r=>string.Equals(g.Name(RequiredPtr(g,r.Button+4)),name,StringComparison.OrdinalIgnoreCase)),"Duplicate or invalid control name");
        string? dest=null;if(nav){var dst=Pages.Single(t=>t.Sdf==sdf&&t.Offset==destination&&t.Version==173);Need(Pages.Count(t=>t.Sdf==sdf&&string.Equals(t.Name,dst.Name,StringComparison.OrdinalIgnoreCase))==1&&dst.Name.Length is >0 and <=510&&dst.Name.All(c=>c>=32&&c<=126),"Destination must be unique same-SDF page");dest=dst.Name;}
        var b=new PageRebuild(this,g,sdf);int extent=nav?212:choice.Kind=="back"?200:196;int button=b.Allocate(b.Raw(choice.Donor,extent));b.Type(button);b.Pointer(button+4,b.Allocate(Encoding.ASCII.GetBytes(name+"\0")));b.Scalar(button+8,PagePacked(name));b.Pointer(button+12,visual);
        foreach(int f in source.EmptyFields)b.Pointer(button+f,b.Allocate(new byte[4]));b.Pointer(button+0x74,b.Allocate(new byte[4]));b.Pointer(button+0xc0,target.Info.List);b.Scalar(button+0xbc,(uint)target.Info.ButtonCount);
        if(dest!=null){b.Pointer(button+0xc4,b.Allocate(Encoding.ASCII.GetBytes(dest+"\0")));b.Scalar(button+0xc8,PagePacked(dest));}
        int prev=button+16;var events=new List<int>();foreach(int e in source.Commands){int q=b.Allocate(b.Raw(e,24));b.Type(q);b.Pointer(prev,q);b.Pointer(q+12,button);b.Scalar(q+16,0);b.Scalar(q+20,0);prev=q+16;events.Add(q);}
        int Replace(int old,int count,int owner,IEnumerable<int> values){b.Retire(old,4*count);var v=values.ToArray();int ar=b.Allocate(new byte[4*v.Length]);for(int i=0;i<v.Length;i++)b.Pointer(ar+4*i,v[i]);b.Pointer(owner,ar);return ar;}
        int n=target.Info.ButtonCount,li=target.Info.List;var before=Enumerable.Range(0,n).Select(i=>RequiredPtr(g,target.Row.Array+4*i)).ToArray();int array=Replace(target.Row.Array,n,li+0x48,before.Append(button));b.Scalar(li+0x58,(g.Word(li+0x58)&0xffff0000u)|(uint)(n+1));
        int? aux=null;if(source.AuxRecord is int a){Need(target.AuxArray.HasValue&&target.AuxRecord.HasValue,"Missing destination auxiliary registration");aux=b.Allocate(b.Raw(a,328));b.Pointer(aux.Value,button);Replace(target.AuxArray!.Value,target.AuxRows.Length,page+0x118,target.AuxRows.Append(aux.Value));b.Scalar(page+0x114,(uint)(target.AuxRows.Length+1));}
        var result=b.Build();var check=Parse(result);var cg=new AdGraph(check,sdf);var cp=check.Pages.Single(x=>x.Sdf==sdf&&x.Offset==page);ValidateOriginalPageInventory(check);Need(check.Pages.Count==Pages.Count,"Page inventory changed");var rr=RegisteredButtons(cp,cg);var added=rr.Single(x=>x.Button==button);Need(rr.Count==rows.Count+1&&rr.Where(x=>x.Button!=button).Select(x=>(x.Button,x.List,x.Index)).SequenceEqual(rows.Select(x=>(x.Button,x.List,x.Index)))&&added.List==li&&added.Array==array&&added.Index==n&&cg.Word(button+0xbc)==(uint)n&&Enumerable.Range(0,n).Select(i=>RequiredPtr(cg,array+4*i)).SequenceEqual(before),"Mixed control registration mismatch");
        Need(GraphKind(cg,button)==NativeControlClass(choice.Kind)&&cg.Name(RequiredPtr(cg,button+4))==name&&cg.Ptr(button+12)==visual&&GraphChain(cg,cg.Ptr(button+16),16,24).SequenceEqual(events)&&ReadEmptyButtonEvents(cp,cg).Where(e=>e.Button==button).Select(e=>e.EventId).Order().SequenceEqual(Enumerable.Range(0,14)),"Mixed control identity/event mismatch");
        var links=check.DirectLinks(cp,cg);Need(links.Where(x=>x.Button!=button).SequenceEqual(DirectLinks(p,g))&&(!nav?links.All(x=>x.Button!=button):links.Count(x=>x.Button==button&&x.Name==name&&x.Destination==dest&&x.Writable)==1),"Native navigation mismatch");
        Need(cg.Word(page+0x114)==target.AuxRows.Length+(aux.HasValue?1:0)&&(!aux.HasValue||cg.Ptr(aux.Value)==button&&Enumerable.Range(0,target.AuxRows.Length+1).Select(i=>RequiredPtr(cg,RequiredPtr(cg,page+0x118)+4*i)).SequenceEqual(target.AuxRows.Append(aux.Value))),"Auxiliary registration mismatch");
        if(choice.Kind=="back")Need(cg.Word(button+0xc4)==1,"Native back profile mismatch");return result;
    }
}
