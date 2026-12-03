using System.Text.Json;

namespace DSF.MenusMaster.Core;

public sealed record WorkspaceNavigationEdge(int Sdf,int Source,string SourceName,int Button,string ButtonName,string DestinationName,int? Destination,bool Writable);
public sealed record WorkspaceCommandEvent(int Button,int Offset,int EventId,bool EmptyWritable,IReadOnlyList<LogicExpression> Expressions);
public sealed record WorkspaceButton(int Offset,string Name,string Class,int List,int? Visual,IReadOnlyList<WorkspaceCommandEvent> Events);
public sealed record WorkspaceCallback(string Name,int? Address,int? Min,int? Max,int Uses);
public sealed record WorkspaceLogicData(string Sha,int Sdf,int Page,IReadOnlyList<WorkspaceNavigationEdge> Edges,IReadOnlyList<Page> Destinations,IReadOnlyList<WorkspaceButton> Buttons,IReadOnlyList<LogicExpression> Expressions,IReadOnlyList<WorkspaceCallback> Callbacks);
public sealed record LogicBookmark(int? Button,string? ButtonName,int? Event,string? Expression);

public sealed partial class Package {
    // Uses the same registered input traversal as the structural compiler, not
    // button names inferred from visual objects or arbitrary pointer scans.
    public WorkspaceLogicData ReadWorkspaceLogic(int sdf,int page){
        var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page&&x.Version==173);var g=new AdGraph(this,sdf);
        var scope=Pages.Where(x=>x.Sdf==sdf&&x.Version==173).ToArray();
        var destinations=scope.GroupBy(x=>x.Name,StringComparer.OrdinalIgnoreCase).Where(x=>x.Count()==1).Select(x=>x.Single()).OrderBy(x=>x.Name).ToArray();
        var edges=scope.SelectMany(x=>DirectLinks(x,g).Select(l=>{var matches=destinations.Where(d=>d.Name==l.Destination).ToArray();return new WorkspaceNavigationEdge(sdf,x.Offset,x.Name,l.Button,l.Name,l.Destination,matches.Length==1?matches[0].Offset:null,l.Writable);})).ToArray();
        var expressions=ReadLogic(p,g);var empty=ReadEmptyButtonEvents(p,g).Select(e=>e.Event).ToHashSet();
        var buttons=RegisteredButtons(p,g).Select(b=>{
            var events=GraphChain(g,g.Ptr(b.Button+16),16,24).Where(e=>GraphKind(g,e)=="CbuttonParamCommand"&&g.Word(e+4)==9&&g.Ptr(e+12)==b.Button).Select(e=>new WorkspaceCommandEvent(b.Button,e,g.Int(e+8),empty.Contains(e),expressions.Where(r=>r.Scope==$"event:{e}").ToArray())).ToArray();
            return new WorkspaceButton(b.Button,g.Name(RequiredPtr(g,b.Button+4)),g.Classes[b.Button],b.List,g.Ptr(b.Button+12),events);
        }).ToArray();
        var callbacks=expressions.SelectMany(r=>r.Atoms).Where(a=>a.Function!=null).GroupBy(a=>a.Function!,StringComparer.Ordinal).OrderBy(a=>a.Key).Select(a=>{var d=NativeLogicCatalog.Entries.GetValueOrDefault(a.Key);return new WorkspaceCallback(a.Key,d?.Address,d?.Min,d?.Max,a.Count());}).ToArray();
        return new(Sha256,sdf,page,edges,destinations,buttons,expressions,callbacks);
    }
}
public static class WorkspaceLogic {
    public static bool Donor(LogicExpression r)=>r.Private&&r.Pristine&&!r.Condition&&!r.Scope.StartsWith("global:",StringComparison.Ordinal)&&r.Atoms.LastOrDefault()?.Function is ("PlaySoundEvent" or "SceneStart" or "SceneStop" or "SetObjectVisible");
    static void Need(bool b,string m){if(!b)throw new InvalidDataException(m);}
    static void Guard(Package p,WorkspaceLogicData d,bool authenticated){Need(authenticated&&p.Sha256==d.Sha,"Protected or stale logic revision.");}
    public static string BindButtonAnimationStep(Package p,WorkspaceLogicData d,int button,int action,string sceneName,bool authenticated){
        Guard(p,d,authenticated);var b=d.Buttons.Single(x=>x.Offset==button);Need(action is 0 or 1 or 6 or 7&&b.Events.Count(e=>e.EventId==action)==1,"Unsupported native event ID");Need(p.ReadRenderScenes(d.Sdf,d.Page).Count(s=>s.Name==sceneName&&s.Name!="Main")==1,"Unique local scene required");return JsonSerializer.Serialize(new{bindButtonAnimationV482=new{sdf=d.Sdf,page=d.Page,button,buttonName=b.Name,action,sceneName}});
    }
    public static string NativeControlStep(Package p,WorkspaceLogicData d,string kind,int visual,string name,int destination,int list,bool authenticated,bool sound=false){
        Guard(p,d,authenticated);Need(list>=-1&&destination>=-1&&(kind=="page")== (destination>=0)&&(destination<0||d.Destinations.Count(x=>x.Offset==destination)==1),"Invalid native destination or list");_=p.ResolveNativeControl(d.Sdf,d.Page,kind,visual,list);Need(!sound||p.ReadNativeControlSoundPreset(d.Sdf,kind)!=null,"No verified sound preset for this type");
        var obj=p.Pages.Single(x=>x.Sdf==d.Sdf&&x.Offset==d.Page).Objects.Single(o=>o.Offset==visual);Need(name.Length is >=1 and <=120&&name.All(c=>c>=33&&c<=126)&&!d.Buttons.Any(b=>string.Equals(b.Name,name,StringComparison.OrdinalIgnoreCase)),"Duplicate or invalid control name");
        return JsonSerializer.Serialize(new{nativeControlV476=new{sdf=d.Sdf,page=d.Page,kind,visual,visualName=obj.Name,name,destination,list,sound}});
    }
    public static string FirstGeneralControlStep(Package p,WorkspaceLogicData d,int donorPage,int donor,int visual,string name,bool authenticated){
        Guard(p,d,authenticated);Need(d.Buttons.Count==0,"Destination must have no registered buttons");var plan=p.InspectFirstGeneralControl(d.Sdf,d.Page,donorPage,donor).Info;Need(plan.AvailableVisuals.Contains(visual),"Unsupported visual");var obj=p.Pages.Single(x=>x.Sdf==d.Sdf&&x.Offset==d.Page).Objects.Single(o=>o.Offset==visual);Need(name.Length is >=1 and <=120&&name.All(c=>c>=33&&c<=126),"Invalid button name");return JsonSerializer.Serialize(new{firstGeneralControl=new{sdf=d.Sdf,page=d.Page,donorPage,donor,visual,visualName=obj.Name,name}});
    }
    public static string GeneralControlStep(Package p,WorkspaceLogicData d,int donor,int visual,string name,bool authenticated){
        Guard(p,d,authenticated);var plan=p.InspectGeneralControl(d.Sdf,d.Page,donor);Need(plan.AvailableVisuals.Contains(visual),"Unsupported or already bound visual");var obj=p.Pages.Single(x=>x.Sdf==d.Sdf&&x.Offset==d.Page).Objects.Single(o=>o.Offset==visual);Need(name.Length is >=1 and <=120&&name.All(c=>c>=33&&c<=126)&&!d.Buttons.Any(b=>string.Equals(b.Name,name,StringComparison.OrdinalIgnoreCase)),"Duplicate or invalid button name");return JsonSerializer.Serialize(new{generalControl=new{sdf=d.Sdf,page=d.Page,donor,visual,visualName=obj.Name,name}});
    }
    public static string? Retarget(Package p,WorkspaceLogicData d,int button,int destination,bool authenticated){
        Guard(p,d,authenticated);var e=d.Edges.SingleOrDefault(x=>x.Source==d.Page&&x.Button==button);Need(e!=null&&e.Writable,"Protected or missing direct button.");Need(d.Destinations.Count(x=>x.Offset==destination)==1,"Destination is missing or ambiguous.");
        if(e!.Destination==destination)return null;return JsonSerializer.Serialize(new{retargetNavigation=new{sdf=d.Sdf,page=d.Page,button,destination}});
    }
    public static string TypedEventStep(Package p,WorkspaceLogicData d,int button,int ev,int donorPage,string donor,JsonElement arguments,bool authenticated){
        Guard(p,d,authenticated);var e=d.Buttons.SingleOrDefault(x=>x.Offset==button)?.Events.SingleOrDefault(x=>x.Offset==ev);Need(e!=null&&(e.EmptyWritable||e.Expressions.Count>0),"Missing or protected command event");Need(p.Pages.Count(x=>x.Sdf==d.Sdf&&x.Offset==donorPage&&x.Version==173)==1,"Invalid template page");Need(arguments.ValueKind==JsonValueKind.Array&&arguments.GetArrayLength() is >=2 and <=5,"Expected 2–5 typed arguments");
        Need(p.ReadLogicExpressions(d.Sdf,donorPage).Count(x=>x.Id==donor&&Package.IsTypedEventTemplate(x))==1,"Unsupported template candidate");
        return JsonSerializer.Serialize(new{typedButtonEvent=new{sdf=d.Sdf,page=d.Page,button,eventId=e!.EventId,donorPage,donor,arguments}});
    }
    public static string CreateMenuIntegerStep(Package p,WorkspaceLogicData d,string name,int initial,bool authenticated){
        Guard(p,d,authenticated);Need(name.Length is >=1 and <=80&&name.All(c=>c is >= 'A' and <= 'Z' or >= 'a' and <= 'z' or >= '0' and <= '9' or '_'),"Invalid variable name");Need(!p.ReadNamedMenuVariables(d.Sdf,d.Page).Any(x=>string.Equals(x.Name,name,StringComparison.OrdinalIgnoreCase)),"Duplicate variable name");return JsonSerializer.Serialize(new{createMenuInteger=new{sdf=d.Sdf,page=d.Page,name,initial}});
    }
    public static string NamedIntegerStep(Package p,WorkspaceLogicData d,string name,string variable,int value,int? comparison,bool authenticated){
        Guard(p,d,authenticated);Need(p.ReadNamedMenuVariables(d.Sdf,d.Page).Count(x=>x.Name==variable&&x.Type==0)==1,"Unknown named integer variable");Need(p.ReadManualActionTemplates(d.Sdf,d.Page).Count(x=>x.Name==name&&d.Expressions.Any(r=>r.Scope==$"local:{x.Offset}"&&!r.Condition))==1,"Select a supported Manual action with commands");
        if(comparison.HasValue){Need(comparison.Value is 13 or 14,"Unsupported comparison opcode");return JsonSerializer.Serialize(new{setNamedIntegerCondition=new{sdf=d.Sdf,page=d.Page,name,variable,literal=value,comparison=comparison.Value}});}
        return JsonSerializer.Serialize(new{appendIntegerAssignment=new{sdf=d.Sdf,page=d.Page,name,variable,value}});
    }
    public static string NamedIntegerBranchStep(Package p,WorkspaceLogicData d,string name,string variable,int literal,int comparison,int trueCount,bool authenticated){
        Guard(p,d,authenticated);Need(comparison is 13 or 14,"Unsupported comparison opcode");Need(p.ReadNamedMenuVariables(d.Sdf,d.Page).Count(x=>x.Name==variable&&x.Type==0)==1,"Unknown named integer variable");var t=p.ReadNamedBranchTargets(d.Sdf,d.Page).SingleOrDefault(x=>x.Name==name);Need(t!=null&&trueCount>0&&trueCount<t.CommandCount,"Protected target or invalid branch split");return JsonSerializer.Serialize(new{branchNamedInteger=new{sdf=d.Sdf,page=d.Page,name,variable,literal,comparison,trueCount}});
    }
    public static string IntegerExpressionStep(Package p,WorkspaceLogicData d,string name,IReadOnlyList<IntegerConditionClause> clauses,int join,int? trueCount,bool authenticated){
        Guard(p,d,authenticated);Need(Package.SupportsIntegerExpression(clauses,join,trueCount.HasValue),"Unsupported observed integer expression shape");var variables=p.ReadNamedMenuVariables(d.Sdf,d.Page).Where(x=>x.Type==0).Select(x=>x.Name).ToHashSet(StringComparer.Ordinal);Need(clauses.All(c=>variables.Contains(c.Variable)&&(c.RightVariable==null||variables.Contains(c.RightVariable))),"Unknown named integer operand");
        var args=clauses.Select(c=>new{variable=c.Variable,comparison=c.Comparison,right=c.RightVariable!=null?(object)c.RightVariable:c.Literal!.Value}).ToArray();
        if(trueCount is int count){var t=p.ReadNamedBranchTargets(d.Sdf,d.Page).SingleOrDefault(x=>x.Name==name);Need(t!=null&&count>0&&count<t.CommandCount,"Protected target or invalid branch split");return JsonSerializer.Serialize(new{branchIntegerExpression=new{sdf=d.Sdf,page=d.Page,name,clauses=args,join,trueCount=count}});}
        Need(p.ReadManualActionTemplates(d.Sdf,d.Page).Count(x=>x.Name==name&&d.Expressions.Any(r=>r.Scope==$"local:{x.Offset}"&&!r.Condition))==1,"Select a supported Manual action with commands");return JsonSerializer.Serialize(new{setIntegerExpressionCondition=new{sdf=d.Sdf,page=d.Page,name,clauses=args,join}});
    }
    public static string LocalBranchStep(Package p,WorkspaceLogicData d,string name,int donor,int literal,int comparison,int trueCount,bool authenticated){
        Guard(p,d,authenticated);Need(comparison is 13 or 14,"Unsupported comparison opcode");var t=p.ReadLocalBranchTargets(d.Sdf,d.Page).SingleOrDefault(a=>a.Name==name);Need(t!=null&&trueCount>0&&trueCount<t.CommandCount,"Protected target or invalid branch split");Need(p.ReadLocalConditionTemplates(d.Sdf,d.Page).Count(a=>a.Action==donor)==1,"Unsupported same-page condition donor");return JsonSerializer.Serialize(new{branchLocalAction=new{sdf=d.Sdf,page=d.Page,name,donor,literal,comparison,trueCount}});
    }
    public static string LocalConditionStep(Package p,WorkspaceLogicData d,string name,int donor,int literal,int comparison,bool authenticated){
        Guard(p,d,authenticated);Need(comparison is 13 or 14,"Unsupported comparison opcode");Need(p.ReadManualActionTemplates(d.Sdf,d.Page).Count(a=>a.Name==name)==1,"Target must be a supported literal-true Manual action");Need(p.ReadLocalConditionTemplates(d.Sdf,d.Page).Count(a=>a.Action==donor)==1,"Unsupported same-page condition donor");return JsonSerializer.Serialize(new{setLocalCondition=new{sdf=d.Sdf,page=d.Page,name,donor,literal,comparison}});
    }
    public static string LocalActionStep(Package p,WorkspaceLogicData d,string name,int? templatePage,int? template,int donorPage,string donor,JsonElement arguments,bool authenticated){
        Guard(p,d,authenticated);Need(arguments.ValueKind==JsonValueKind.Array&&arguments.GetArrayLength() is >=2 and <=5,"Expected 2–5 typed arguments");Need(name.Length is >=1 and <=80&&name.All(c=>c is >= 'A' and <= 'Z' or >= 'a' and <= 'z' or >= '0' and <= '9' or '_'),"Invalid local action name");
        Need(p.Pages.Count(q=>q.Sdf==d.Sdf&&q.Offset==donorPage&&q.Version==173)==1,"Invalid callback template page");Need(p.ReadLogicExpressions(d.Sdf,donorPage).Count(x=>x.Id==donor&&Package.IsTypedEventTemplate(x))==1,"Unsupported callback template");
        if(templatePage.HasValue&&template.HasValue){Need(p.ReadManualActionTemplates(d.Sdf,templatePage.Value).Count(x=>x.Offset==template.Value)==1,"Invalid manual action template");return JsonSerializer.Serialize(new{createLocalAction=new{sdf=d.Sdf,page=d.Page,name,templatePage=templatePage.Value,template=template.Value,donorPage,donor,arguments}});}
        Need(templatePage==null&&template==null,"Incomplete manual action template");Need(p.ReadManualActionTemplates(d.Sdf,d.Page).Count(x=>x.Name==name)==1,"Missing or ambiguous local action");return JsonSerializer.Serialize(new{appendTypedLocalAction=new{sdf=d.Sdf,page=d.Page,name,donorPage,donor,arguments}});
    }
    public static string EventStep(Package p,WorkspaceLogicData d,int button,int ev,string donor,bool authenticated){
        Guard(p,d,authenticated);var b=d.Buttons.SingleOrDefault(x=>x.Offset==button);var e=b?.Events.SingleOrDefault(x=>x.Offset==ev);Need(e!=null,"Missing button event.");Need(d.Expressions.Count(x=>x.Id==donor&&Donor(x))==1,"Unsupported donor candidate.");
        if(e!.EmptyWritable)return JsonSerializer.Serialize(new{seedButtonEvent=new{sdf=d.Sdf,page=d.Page,button,eventId=e.EventId,donor}});
        Need(e.Expressions.Count>0,"Protected or undecoded event.");return JsonSerializer.Serialize(new{actionInsert=new{sdf=d.Sdf,page=d.Page,target=$"event:{ev}",donor}});
    }
}
