using System.Text.Json;
namespace DSF.MenusMaster.Core;

public sealed partial class Package {
    private sealed record TypedLiteral(uint Raw,string? Text);
    // These are observed argument layouts, not inferred native prototypes.
    private static bool TypedSignature(string name,int[] types)=>name switch {
        "PlaySoundEvent" or "DoAction" => types.SequenceEqual(new[]{1,7}),
        "SceneStart" => types.SequenceEqual(new[]{1,7}),
        "GoBackPage" => types.SequenceEqual(new[]{1,1,1}),
        "PlayMenuScene" => types.SequenceEqual(new[]{1,7})||types.SequenceEqual(new[]{1,7,7}),
        "ButtonSelect" => types.SequenceEqual(new[]{1,1,1,7,7}),
        "SetCurButtonList" => types.SequenceEqual(new[]{1,1,1,7}),
        "SceneStop" => types.SequenceEqual(new[]{1,7})||types.SequenceEqual(new[]{1,7,7}),
        "SetObjectVisible" => types.SequenceEqual(new[]{1,7,1})||types.SequenceEqual(new[]{1,7,1,1}),
        "ChangePage" => types.SequenceEqual(new[]{1,7})||types.SequenceEqual(new[]{1,7,7,1})||types.SequenceEqual(new[]{1,7,7,1,1}),
        _=>false
    };
    public static bool IsTypedEventTemplate(LogicExpression row)=>row.Private&&row.Pristine&&!row.Condition&&!row.Scope.StartsWith("global:",StringComparison.Ordinal)&&row.Atoms.Count>0&&row.Atoms[0].Type==1&&row.Atoms[0].Raw==1&&row.Atoms[^1].Arity==row.Atoms.Take(row.Atoms.Count-1).Count(a=>a.Operator!=19)&&row.Atoms[^1].Function is string f&&row.Atoms[^1].Operator==1&&row.Atoms[^1].Type==10&&row.Atoms.Take(row.Atoms.Count-1).Where(a=>a.Operator!=19).All(a=>a.Operator==0&&(a.Type==1||a.Type==7&&a.Text!=null))&&TypedSignature(f,row.Atoms.Take(row.Atoms.Count-1).Where(a=>a.Operator!=19).Select(a=>a.Type).ToArray());
    private Dictionary<int,TypedLiteral> PlanTypedCall(Page p,Page dp,AdGraph g,LiteralLogicCall call,JsonElement[] input,List<LogicExpression> donorRows){
        Need(g.Ptr(p.Offset+0xb8)==g.Ptr(dp.Offset+0xb8)&&TypedSignature(call.Name,call.Signature)&&input.Length==call.Arguments.Length,"Unsupported typed signature or menu context");
        var args=call.Arguments;var result=new Dictionary<int,TypedLiteral>();
        for(int i=0;i<args.Length;i++){
            var a=args[i];var v=input[i];if(a.Type==1){Need(v.ValueKind==JsonValueKind.Number&&v.TryGetInt32(out _),"Expected signed integer argument");result.Add(a.Offset,new(unchecked((uint)v.GetInt32()),null));}
            else {Need(a.Type==7&&v.ValueKind==JsonValueKind.String,"Expected string argument");string text=v.GetString()!;Need(text.Length<=120&&text.All(c=>c>=32&&c<127),"Expected bounded printable ASCII argument");result.Add(a.Offset,new(a.Raw,text));}
        }
        uint N(int i)=>result[args[i].Offset].Raw;string T(int i)=>result[args[i].Offset].Text!;
        Need(N(0)==1&&args[0].Raw==1,"Only observed context mode 1 is supported");
        // Flags not explicitly understood are immutable. Do not treat integer
        // arity as semantic type information from the native descriptor.
        for(int i=2;i<args.Length;i++)if(args[i].Type==1&&!(call.Name=="SetObjectVisible"&&i==2))Need(N(i)==args[i].Raw,"Opaque integer flag must retain template value");
        // A back request is not a named page link. Keep both observed tuples
        // intact; no interpretation of the native stack flags is assumed.
        if(call.Name=="GoBackPage"){
            Need(args.Select(a=>a.Raw).SequenceEqual(new uint[]{1,1,0})||args.Select(a=>a.Raw).SequenceEqual(new uint[]{1,1,1}),"Unsupported back-page tuple");
            Need(Enumerable.Range(0,args.Length).All(i=>N(i)==args[i].Raw),"Back-page arguments must exactly match the donor");return result;
        }
        if(call.Name is "ButtonSelect" or "SetCurButtonList"){
            Need(N(1)==0&&args[1].Raw==0&&N(2)<=3,"Only observed input zero and a fixed donor zone are supported");
            Need(T(3).Length>0,"Button-list name required");
            // Use registered lists rather than searching arbitrary strings or visual names.
            var lists=ReadManagedActions(p,g).Buttons.Where(l=>l.Input==0&&l.Zone==N(2)&&string.Equals(l.Name,T(3),StringComparison.OrdinalIgnoreCase)).ToArray();
            Need(lists.Length==1&&lists[0].Name==T(3),"Destination button list missing or ambiguous");
            if(call.Name=="ButtonSelect"){
                var buttons=lists[0].Buttons.Where(b=>string.Equals(b.Name,T(4),StringComparison.OrdinalIgnoreCase)).ToArray();
                Need(T(4).Length>0&&buttons.Length==1&&buttons[0].Name==T(4),"Destination registered button missing or ambiguous");
            }
            return result;
        }
        string name=T(1);Need(name.Length>0,"Target name required");
        switch(call.Name){
            case "PlaySoundEvent": Need(donorRows.Any(r=>LiteralCall(r,g) is { } c&&c.Name==call.Name&&c.Signature.SequenceEqual(call.Signature)&&c.Arguments[0].Raw==1&&c.Arguments[1].Text==name),"Sound name must be observed on template page");break;
            case "SceneStart":case "SceneStop":Need((args.Length==2||T(2)==""||T(2)==p.Name)&&UniqueSceneTarget(p,g,1,name),"Scene must resolve uniquely on destination page");break;
            case "PlayMenuScene":Need((args.Length==2||T(2)==""||T(2)==p.Name)&&UniqueSceneTarget(p,g,2,name),"Menu scene wrapper must resolve uniquely on destination page");break;
            case "SetObjectVisible":Need(N(2)<=1&&p.Objects.Count(o=>o.Name==name)==1,"Visibility requires a unique local object and 0/1 value");break;
            case "DoAction": {
                int menu=RequiredPtr(g,p.Offset+0xb8);int count=0;
                foreach(int field in new[]{p.Offset+0xb0,menu+0x22c})if(g.Ptr(field) is int c)foreach(int a in GraphChain(g,g.Ptr(c+8),0x3c,0x40))if(g.Ptr(a) is int n&&g.Name(n)==name)count++;
                Need(count==1,"Action name must resolve uniquely in local/global scope");break;
            }
            case "ChangePage":Need((args.Length==2||T(2)=="")&&Pages.Count(q=>q.Sdf==p.Sdf&&string.Equals(q.Name,name,StringComparison.OrdinalIgnoreCase))==1&&Pages.Any(q=>q.Sdf==p.Sdf&&q.Name==name),"Navigation requires a unique exact same-SDF page and empty optional menu name");break;
            default:throw new InvalidDataException("Unsupported typed callback");
        }
        return result;
    }
    public void ValidateTypedCallbackArguments(int sdf,int page,int donorPage,string donor,JsonElement[] arguments){
        var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page&&x.Version==173);var dp=Pages.Single(x=>x.Sdf==sdf&&x.Offset==donorPage&&x.Version==173);var g=new AdGraph(this,sdf);
        var rows=ReadLogic(dp,g);var row=rows.Single(x=>x.Id==donor);var call=LiteralCall(row,g);
        Need(IsTypedEventTemplate(row)&&call!=null,"Unsupported literal callback template");_=PlanTypedCall(p,dp,g,call!,arguments,rows);
    }
    public byte[] CompileTypedButtonEvent(int sdf,int page,int button,int eventId,int donorPage,string donor,JsonElement[] arguments){
        Need(CanCompile,"Authenticated original or replay-verified session required");Need(eventId is >=0 and <=13&&arguments.Length is >=2 and <=5,"Typed event argument/ID limit");
        var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page&&x.Version==173);var g=new AdGraph(this,sdf);Need(RegisteredButtons(p,g).Count(b=>b.Button==button)==1,"Button is not registered on destination page");
        var ev=GraphChain(g,g.Ptr(button+16),16,24).Where(q=>GraphKind(g,q)=="CbuttonParamCommand"&&g.Word(q+4)==9&&g.Word(q+8)==eventId&&g.Ptr(q+12)==button).ToArray();Need(ev.Length==1,"Missing or ambiguous command event");int e=ev[0];bool empty=g.Ptr(e+20)==null;
        if(empty)Need(ReadEmptyButtonEvents(p,g).Any(q=>q.Event==e&&q.Button==button),"Protected empty event");
        return CompileActionInsertCore(sdf,page,$"event:{e}",donor,empty?e:null,donorPage==page?null:donorPage,arguments);
    }
}
