using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace DSF.MenusMaster.Core;

public sealed record ActionCall(string Name,object[] Args);
public sealed record ActionVisibility(int Object,string Name,bool Visible);
public sealed record ActionText(int Resource,string Text);
public sealed record ActionResourceWrite(int Object,int Resource,string Name);
public sealed record ActionChannelWrite(int Object,Dictionary<int,double> Channels);
public sealed record ActionButtonState(int Button,string? Name,string? List,bool Enabled);
public sealed record ActionVariableWrite(string Name,object Value);
public sealed record ActionEffects(ActionButtonState[] ButtonStates,ActionVisibility[] Visibility,ActionText[] Texts,ActionResourceWrite[] Resources,ActionChannelWrite[] Channels,ActionVariableWrite[] Variables);
public sealed record ManagedActionResult(bool Completed,string? Error,int Steps,IReadOnlyList<ActionCall> Calls,IReadOnlyList<int> Commands,IReadOnlyList<object> Requests,bool Committed,ActionEffects? Effects);
public sealed record ManagedActionStep(string Id,IReadOnlyList<object>? Args=null);
public sealed record ManagedActionSequenceResult(int CompletedEntries,int RequestedEntries,ManagedActionResult Result);
public sealed record ManagedActionText(int Offset,string Raw,string? Resolved);
public sealed class ManagedActionFixture {
    public Dictionary<string,object> Variables {get;}=new(StringComparer.Ordinal);
    public List<object> Args {get;}=new();
    public Dictionary<string,object[]> ListOverrides {get;}=new(StringComparer.Ordinal);
    public int? Index {get;set;}
    public int Direction {get;set;}
    public Dictionary<string,double> SceneFrames {get;}=new(StringComparer.Ordinal);
    public static ManagedActionFixture Parse(string text){if(text.Length>65536)throw new InvalidDataException("Fixture length limit");using var doc=JsonDocument.Parse(text);var root=doc.RootElement;if(root.ValueKind!=JsonValueKind.Object)throw new InvalidDataException("Invalid explicit action fixture");var f=new ManagedActionFixture();var seen=new HashSet<string>();foreach(var p in root.EnumerateObject()){if(!seen.Add(p.Name))throw new InvalidDataException("Duplicate fixture property");switch(p.Name){case "variables":foreach(var x in p.Value.EnumerateObject())f.Variables.Add(x.Name,Scalar(x.Value));break;case "args":f.Args.AddRange(p.Value.EnumerateArray().Select(Scalar));break;case "listOverrides":foreach(var x in p.Value.EnumerateObject())f.ListOverrides.Add(x.Name,x.Value.EnumerateArray().Select(Scalar).ToArray());break;case "index":f.Index=p.Value.GetInt32();break;case "direction":f.Direction=p.Value.GetInt32();break;case "sceneFrames":foreach(var x in p.Value.EnumerateObject())f.SceneFrames.Add(x.Name,x.Value.GetDouble());break;default:throw new InvalidDataException("Invalid explicit action fixture");}}return f;}
    static object Scalar(JsonElement v)=>v.ValueKind switch{JsonValueKind.Number=>v.GetDouble(),JsonValueKind.String=>v.GetString()!,JsonValueKind.True=>true,JsonValueKind.False=>false,_=>throw new InvalidDataException("Non-scalar fixture")};
}

/// <summary>Bounded offline evaluator. Never calls Driver.exe, never modifies a package,
/// and never exposes partial state as a successful projection.</summary>
public static class ManagedActionInterpreter {
    sealed record Ref(int Offset);
    static void Need(bool b,string msg){if(!b)throw new InvalidDataException(msg);}
    static bool Scalar(object? v)=>v is string s&&s.Length<=8192||v is double n&&double.IsFinite(n)||v is bool;
    static bool Truth(object v)=>v switch{bool b=>b,double n=>n!=0&&!double.IsNaN(n),string s=>s.Length>0,_=>false};
    static string Str(object v)=>v switch{string s=>s,bool b=>b?"true":"false",double n=>n==0?"0":n.ToString("G",CultureInfo.InvariantCulture),_=>throw new InvalidDataException("Unsupported scalar")};
    static double Num(object v)=>v switch{double n=>n,bool b=>b?1:0,string s=>string.IsNullOrWhiteSpace(s)?0:double.TryParse(s,NumberStyles.Float,CultureInfo.InvariantCulture,out var n)?n:double.NaN,_=>double.NaN};
    static bool Integer(object? v)=>v is double n&&double.IsFinite(n)&&Math.Truncate(n)==n;
    static bool Eq(object a,object b)=>a.GetType()==b.GetType()&&a.Equals(b);
    static bool Less(object a,object b)=>a is string x&&b is string y?string.CompareOrdinal(x,y)<0:Num(a)<Num(b);
    static bool Le(object a,object b)=>a is string x&&b is string y?string.CompareOrdinal(x,y)<=0:Num(a)<=Num(b);
    static double B(bool b)=>b?1d:0d;
    public static ManagedActionResult Run(ManagedActionCatalog cat,string id,ManagedActionFixture? fixture=null)=>RunSequence(cat,new[]{new ManagedActionStep(id)},fixture).Result;
    // One page, explicit ordered entries, a single transactional state. No native dispatch.
    public static ManagedActionSequenceResult RunSequence(ManagedActionCatalog cat,IReadOnlyList<ManagedActionStep> entries,ManagedActionFixture? fixture=null,IReadOnlyDictionary<int,ManagedActionText>? textResources=null,bool recordLifecycleRequests=false){
        fixture??=new();int completedEntries=0;var calls=new List<ActionCall>();var trace=new List<int>();var requests=new List<object>();int steps=0,totalCommands=0;
        var vars=cat.Variables.ToDictionary(v=>v.Offset,v=>v.Value);var names=new Dictionary<string,int>(StringComparer.Ordinal);foreach(var v in cat.Variables)if(!string.IsNullOrEmpty(v.Name))names[v.Name]=v.Offset;
        var actions=new Dictionary<string,ActionEntry>(StringComparer.Ordinal);foreach(var e in cat.Entries.Where(x=>x.Kind!="event"&&x.Name!=null))actions[e.Name!]=e;
        var lists=new Dictionary<string,ActionDataList>(StringComparer.OrdinalIgnoreCase);foreach(var l in cat.Lists)lists[l.Name]=l;
        var visible=new Dictionary<int,bool>();var texts=new Dictionary<int,string>();var resources=new Dictionary<int,ActionResource>();var channels=new Dictionary<int,Dictionary<int,double>>();var buttonStates=new Dictionary<int,ActionButtonState>();
        object Val(object x){if(x is not Ref r)return x;Need(vars.ContainsKey(r.Offset),"Unresolved variable "+r.Offset);return vars[r.Offset];}
        object Write(object? x,object v){Need(x is Ref r&&vars.ContainsKey(r.Offset)&&Scalar(v),"Invalid variable write");vars[((Ref)x!).Offset]=v;return v;}
        int Var(string n){Need(names.ContainsKey(n),"Unknown variable "+n);return names[n];}
        ActionObject Obj(object n){var a=cat.Objects.Where(x=>string.Equals(x.Name,Str(n),StringComparison.OrdinalIgnoreCase)).ToArray();Need(a.Length==1,"Object missing/ambiguous: "+Str(n));return a[0];}
        ActionResource Resource(object n,string? k){var a=cat.Resources.Where(x=>string.Equals(x.Name,Str(n),StringComparison.OrdinalIgnoreCase)&&(string.IsNullOrEmpty(k)||x.Class==k)).ToArray();Need(a.Length==1,"Resource missing/ambiguous: "+Str(n));return a[0];}
        ActionDataList List(object n){Need(lists.TryGetValue(Str(n),out var l)&&l.Values!=null,"Unavailable data list: "+Str(n));return l!;}
        object Param(object[] a,object i){Need(Integer(i)&&Num(i)>=1&&Num(i)<=a.Length,"Missing action argument "+Str(i));return a[(int)Num(i)-1];}
        (ActionButtonList List,ActionButton Button) Button(string fn,object[] a){Need(a.Length>=5&&Eq(a[1],0d)&&Integer(a[2])&&Num(a[2])>=0&&Num(a[2])<=3&&a[3] is string&&a[4] is string,"Unsupported "+fn+" input/zone");var ls=cat.Buttons.Where(l=>l.Input==0&&l.Zone==Num(a[2])&&string.Equals(l.Name,Str(a[3]),StringComparison.OrdinalIgnoreCase)).ToArray();Need(ls.Length==1,fn+" list missing/ambiguous");var bs=ls[0].Buttons.Where(b=>string.Equals(b.Name,Str(a[4]),StringComparison.OrdinalIgnoreCase)).ToArray();Need(bs.Length==1,fn+" target missing/ambiguous");return(ls[0],bs[0]);}
        object Call(string fn,object[] a,object[] refs,object[] args,int depth){Need(calls.Count<10000,"Callback budget");calls.Add(new(fn,a));void Count(int n)=>Need(a.Length==n,"Invalid callback arity: "+fn);switch(fn){
            case "GetTextResource":{
                Need(textResources!=null,"Unsupported callback GetTextResource");Count(2);
                Need(refs[0] is Ref dest&&cat.Variables.Any(v=>v.Offset==dest.Offset&&v.Type==1)&&a[1] is string,"Text getter requires writable string variable and resource name");
                var r=Resource(a[1],"CResText");string? value=texts.GetValueOrDefault(r.Offset);
                if(value==null&&textResources!.TryGetValue(r.Offset,out var entry)&&entry.Offset==r.Offset)value=entry.Resolved;
                Need(value!=null&&Scalar(value),"Unresolved localized text resource: "+r.Name);
                Write(refs[0],value!);return 1d;
            }
            // Observed authored shapes only. Requests do not mutate a native selection,
            // dispatch events, change the page, or claim a native success return value.
            case "ButtonSelect" when recordLifecycleRequests:{Count(5);if(!Truth(a[0]))return 0d;var (_,b)=Button(fn,a);requests.Add(new{type=fn,button=b.Offset,args=a,nativeEventsNotDispatched=true});return 1d;}
            case "ButtonSetCarouselRange" when recordLifecycleRequests:{Count(7);if(!Truth(a[0]))return 0d;var (_,b)=Button(fn,a);Need(b.CarouselSteps.HasValue&&Integer(a[5])&&Integer(a[6])&&Num(a[5])>=0&&Num(a[5])<=Num(a[6])&&Num(a[6])<=b.CarouselSteps.Value,"Unsupported carousel range");requests.Add(new{type=fn,button=b.Offset,args=a,nativeEventsNotDispatched=true});return 1d;}
            case "ButtonSetAnimationIndex" when recordLifecycleRequests:{Count(9);if(!Truth(a[0]))return 0d;var (_,b)=Button(fn,a);Need(b.CarouselSteps.HasValue&&Integer(a[5])&&Num(a[5])>=0&&Num(a[5])<=b.CarouselSteps.Value&&Eq(a[6],1d)&&Eq(a[7],0d)&&(Eq(a[8],1d)||Eq(a[8],2d)),"Unsupported animation index request");requests.Add(new{type=fn,button=b.Offset,args=a,nativeEventsNotDispatched=true});return 1d;}
            case "ChangePage" when recordLifecycleRequests:{Count(5);if(!Truth(a[0]))return 0d;Need(a[1] is string&&Eq(a[2],"")&&Eq(a[3],1d)&&Eq(a[4],0d),"Unsupported page transition shape");var pages=cat.PageTargets?.Where(p=>p.Name==Str(a[1])).ToArray();Need(pages is {Length:1},"Page destination missing/ambiguous");requests.Add(new{type=fn,page=pages![0].Offset,name=pages[0].Name,args=a,nativeEventsNotDispatched=true});return 1d;}
            case "GetActionParamInteger":{Count(1);var v=Param(args,a[0]);Need(Integer(v),"Integer argument required");return v;}
            case "GetActionParamString":Count(1);return Str(Param(args,a[0]));
            case "GetVariableValue":Count(1);return vars[Var(Str(a[0]))];
            case "SetVariableValue":Count(2);return Write(new Ref(Var(Str(a[0]))),a[1]);
            case "ContextGetPage":return cat.PageName;
            case "ContextGetButtonParamDirection":return (double)fixture.Direction;
            case "GetDataListSize":Need(a.Length>=1,"Missing list name");return (double)List(a[0]).Values!.Count;
            case "GetDataListItem":case "GetDataListInt":case "GetDataListString":{Need(a.Length==2||a.Length==3&&Eq(a[2],""),"Unsupported data-list qualifier");var l=List(a[0]);Need(Integer(a[1])&&Num(a[1])>=0&&Num(a[1])<l.Values!.Count,"List index out of bounds: "+Str(a[0])+" "+Str(a[1]));Need(fn=="GetDataListItem"||fn=="GetDataListInt"&&l.Type==12||fn=="GetDataListString"&&(l.Type is 2 or 5 or 15 or 16),"List type mismatch");return l.Values![(int)Num(a[1])];}
            case "StrCompare":{Need(a.Length>=2,"Missing comparison arguments");string x=Str(a[0]),y=Str(a[1]);if(a.Length>2&&Truth(a[2])){x=x.ToLowerInvariant();y=y.ToLowerInvariant();}return (double)Math.Sign(string.CompareOrdinal(x,y));}
            case "UpdateStringVariable":{Need(a.Length>=2,"Missing format arguments");int i=2;string fmt=Str(a[1]);Need(!Regex.IsMatch(fmt,"%(?![%sdi])"),"Unsupported format");string s=Regex.Replace(fmt,"%%|%[sdi]",m=>{if(m.Value=="%%")return "%";Need(i<a.Length,"Missing format argument");var v=a[i++];Need(m.Value=="%s"||Integer(v),"Noninteger format argument");return Str(v);});Need(i==a.Length,"Extra format argument");Write(refs[0],s);return 1d;}
            case "SetObjectVisible":{Need(a.Length>=1,"Visibility arity");if(!Truth(a[0]))return 0d;Need(a.Length==3||a.Length==4,"Visibility arity");var o=Obj(a[1]);visible[o.Offset]=Truth(a[2]);if(a.Length==4&&Truth(a[3])){var pending=new Stack<int>();var seen=new HashSet<int>();pending.Push(o.Offset);while(pending.Count>0){int p=pending.Pop();Need(seen.Add(p),"Parent cycle");foreach(var q in cat.Objects.Where(x=>x.Parent==p)){visible[q.Offset]=Truth(a[2]);pending.Push(q.Offset);}}}return 1d;}
            case "IsObjectVisible":{Count(1);var o=Obj(a[0]);return B(visible.GetValueOrDefault(o.Offset,(o.Flags&1)!=0));}
            case "UpdateTextResource":case "UpdateObjectTextResource":{Count(3);if(!Truth(a[0]))return 0d;int? r=fn=="UpdateObjectTextResource"?Obj(a[1]).TextResource:Resource(a[1],"CResText").Offset;Need(r.HasValue,"Unresolved object text resource");Need(a[2] is string,"Text value required");texts[r!.Value]=(string)a[2];return 1d;}
            case "SetObjectResource":{Need(a.Length>=3,"Resource arity");if(!Truth(a[0]))return 0d;var o=Obj(a[1]);var r=Resource(a[2],o.ResourceClass);Need(r.Class=="CResSprite","Only sprite resource assignment modeled");resources[o.Offset]=r;return 1d;}
            case "UpdateObjectChannel":{Count(3);var o=Obj(a[0]);Need(Integer(a[1])&&Num(a[1])>=int.MinValue&&Num(a[1])<=int.MaxValue&&a[2] is double n&&double.IsFinite(n)&&float.IsFinite((float)n),"Invalid channel");if(!channels.TryGetValue(o.Offset,out var ch))channels[o.Offset]=ch=new();ch[(int)Num(a[1])]=(float)Num(a[2]);return 1d;}
            case "DoAction":{Need(a.Length>=2,"Action arity");if(Truth(a[0])){Need(a.Length==2||Eq(a[2],"")||Eq(a[2],cat.PageName),"Cross-page action");Execute(Str(a[1]),a.Skip(3).ToArray(),depth+1);}return 1d;}
            case "ButtonEnable":{Need(a.Length==5||a.Length==6,"ButtonEnable arity");if(!Truth(a[0]))return 0d;var (l,b)=Button(fn,a);var enable=a.Length==5?1d:a[5];Need(enable is bool||Integer(enable),"Invalid ButtonEnable flag");buttonStates[b.Offset]=new(b.Offset,b.Name,l.Name,Truth(enable));requests.Add(new{type=fn,button=b.Offset,args=a,nativeEventsNotDispatched=true});return 1d;}
            case "ButtonGetObject":{Count(5);if(!Truth(a[0]))return "";var (_,b)=Button(fn,a);var os=cat.Objects.Where(o=>o.Offset==b.Target).ToArray();Need(os.Length==1,"ButtonGetObject unresolved visual target");return os[0].Name;}
            case "GetCurrentButtonIndex":{Need(a.Length==3&&Eq(a[2],0d)&&a[0] is string&&Integer(a[1]),"Unsupported button-index scope");var ls=cat.Buttons.Where(l=>l.Input==0&&l.Zone==Num(a[1])&&string.Equals(l.Name,Str(a[0]),StringComparison.OrdinalIgnoreCase)).ToArray();Need(ls.Length==1,"Button-index list missing/ambiguous");Need(fixture.Index.HasValue&&fixture.Index.Value<ls[0].Buttons.Count,"Explicit current-button index required");return (double)fixture.Index!.Value;}
            case "ButtonGetAnimationIndex":Need(a.Length==5&&Eq(a[3],"blist")&&Eq(a[4],"button"),"Unknown animation index query");if(recordLifecycleRequests){var (_,b)=Button(fn,a);Need(b.CarouselSteps.HasValue&&fixture.Index.HasValue&&fixture.Index.Value<=b.CarouselSteps.Value,"Explicit carousel index required");}return (double)(fixture.Index??0);
            case "SceneStart":case "SceneStop":case "PlayMenuScene":case "StopMenuScene":{Need(a.Length>=2,"Scene wrapper arity");if(!Truth(a[0]))return 0d;Need(cat.Wrappers.Any(w=>w.Name==Str(a[1])),"Unknown scene wrapper "+Str(a[1]));requests.Add(new{type=fn,name=Str(a[1]),args=a.Skip(2).ToArray()});return 1d;}
            case "SceneGetCurrentFrame":{Need(a.Length>=1,"Scene frame arity");Need(fixture.SceneFrames.TryGetValue(Str(a[0]),out var frame)&&double.IsFinite(frame),"Explicit scene frame required");return frame;}
            case "SceneGetDefaultLastFrame":{Need(a.Length>=1,"Scene frame arity");var w=cat.Wrappers.FirstOrDefault(x=>x.Name==Str(a[0]));Need(w?.DefaultLastFrame!=null,"Unresolved wrapper");return w!.DefaultLastFrame!.Value;}
            case "UserMessage":case "PlaySoundEvent":requests.Add(new{type=fn,args=a});return 1d;
            default:throw new InvalidDataException("Unsupported callback "+fn);
        }}
        object Expr(IReadOnlyList<ActionAtom> atoms,object[] args,int depth,bool allowGetter=false){var stack=new List<object>();object Pop(){Need(stack.Count>0,"Stack underflow");var v=stack[^1];stack.RemoveAt(stack.Count-1);return v;}foreach(var x in atoms){Need(++steps<=20000,"Expression budget");int op=x.Operator;if(op==19){Need(stack.Count>0,"Empty cache marker");continue;}if(op==0){if(x.Type is 2 or 4 or 6 or 8 or 9){stack.Add(new Ref(x.Reference??unchecked((int)x.Raw)));}else{Need(Scalar(x.Value),"Unsupported literal");stack.Add(x.Value!);}continue;}if(op==1){Need(x.Arity>=0&&stack.Count>=x.Arity,"Call stack underflow");var rr=stack.GetRange(stack.Count-x.Arity,x.Arity).ToArray();stack.RemoveRange(stack.Count-x.Arity,x.Arity);// Getter return value is not verified for use as a predicate or intermediate operand.
                    if(textResources!=null&&x.Function=="GetTextResource")Need(allowGetter&&ReferenceEquals(atoms[^1],x)&&stack.Count==0,"Unsupported text getter expression use");if(recordLifecycleRequests&&(x.Function is "ButtonSelect" or "ButtonSetCarouselRange" or "ButtonSetAnimationIndex" or "ChangePage"))Need(allowGetter&&ReferenceEquals(atoms[^1],x)&&stack.Count==0,"Unsupported lifecycle request expression use");stack.Add(Call(x.Function??"null",rr.Select(Val).ToArray(),rr,args,depth));continue;}if(op==18){var v=Val(Pop());stack.Add(Write(Pop(),v));continue;}if(op==2||op==3){var v=Val(Pop());stack.Add(op==2?-Num(v):B(!Truth(v)));continue;}var b=Val(Pop());var a=Val(Pop());object value=op switch{4=>Num(a)*Num(b),5=>Num(a)/Num(b),6=>Num(a)%Num(b),7=>Num(a)-Num(b),8=>a is string||b is string?Str(a)+Str(b):Num(a)+Num(b),9=>B(Less(a,b)),10=>B(Less(b,a)),11=>B(Le(a,b)),12=>B(Le(b,a)),13=>B(!Eq(a,b)),14=>B(Eq(a,b)),15=>B(Truth(a)&&Truth(b)),16=>B(Truth(a)||Truth(b)),_=>throw new InvalidDataException("Unsupported operator "+op)};Need(Scalar(value),"Nonfinite expression");stack.Add(value);}Need(stack.Count==1,"Invalid final stack");return Val(stack[0]);}
        void Commands(IReadOnlyList<ActionCommand> a,object[] args,int depth){var ids=a.Select((x,i)=>(x.Offset,i)).ToDictionary(x=>x.Offset,x=>x.i);int pc=0,n=0;while(pc<a.Count){Need(++n<=2000&&++totalCommands<=20000,"Command budget");var x=a[pc];trace.Add(x.Offset);try{int Jump()=>x.Branch is int q?ids.GetValueOrDefault(q,a.Count):a.Count;switch(x.Class){case "CExpressionItemStd":Expr(x.Atoms,args,depth,true);pc++;break;case "CExpressionItemIf":pc=Truth(Expr(x.Atoms,args,depth))?pc+1:Jump();break;case "CExpressionItemGoto":pc=Jump();break;default:throw new InvalidDataException("Unsupported command "+x.Class);}}catch(InvalidDataException e){throw new InvalidDataException($"0x{x.Offset:x}: {e.Message}");}}}
        // Exact entry IDs identify a serialized action even when its name shadows a global action.
        // Internal DoAction remains name-based and retains the established last-registration rule.
        void ExecuteEntry(ActionEntry row,object[] args,int depth){Need(depth<=12,"Recursion budget");if(row.Condition.Count==0||Truth(Expr(row.Condition,args,depth)))Commands(row.Commands,args,depth);}
        void Execute(string name,object[] args,int depth){Need(depth<=12,"Recursion budget");Need(actions.TryGetValue(name,out var a),"Unknown action "+name);ExecuteEntry(a!,args,depth);}
        try{Need((fixture.Index??0)>=0&&(fixture.Index??0)<=1000&&fixture.Direction is -1 or 0 or 1,"Invalid explicit input context");Need(fixture.Variables.Count<=64&&fixture.Args.Count<=32&&fixture.Args.All(Scalar),"Invalid fixture");Need(fixture.ListOverrides.Count<=32,"Invalid list fixture");Need(fixture.SceneFrames.Count<=64&&fixture.SceneFrames.Values.All(double.IsFinite),"Invalid scene frame fixture");foreach(var (k,v) in fixture.ListOverrides){var l=List(k);Need(v.Length==l.Values!.Count&&v.All(x=>l.Type==12?Integer(x)&&Num(x)>=int.MinValue&&Num(x)<=int.MaxValue:l.Type==13?x is double n&&double.IsFinite(n):(l.Type is 2 or 5 or 15 or 16)&&x is string s&&s.Length<=8192),"List fixture must preserve serialized count and type: "+k);lists[k]=l with{Values=v.ToArray()};}foreach(var (k,v) in fixture.Variables){var m=cat.Variables.FirstOrDefault(x=>x.Name==k);Need(m!=null&&Scalar(v)&&(m.Type==0?Integer(v):m.Type==1?v is string:m.Type==2?v is double:false),"Unknown/invalid variable "+k);Write(new Ref(Var(k)),v);}Need(entries.Count is >=1 and <=32,"Action sequence length limit");foreach(var entry in entries){var args=entry.Args??fixture.Args;Need(args.Count<=32&&args.All(Scalar),"Invalid step arguments");var matches=cat.Entries.Where(x=>x.Id==entry.Id).Take(2).ToArray();Need(matches.Length==1,"Unknown or ambiguous action/event");var row=matches[0];if(row.Kind=="event")Commands(row.Commands,args.ToArray(),0);else{Need((row.Kind is "local" or "global")&&row.Name!=null,"Unknown or ambiguous action/event");ExecuteEntry(row,args.ToArray(),0);}completedEntries++;}
            var effects=new ActionEffects(buttonStates.Values.ToArray(),visible.Select(x=>new ActionVisibility(x.Key,cat.Objects.Single(o=>o.Offset==x.Key).Name,x.Value)).ToArray(),texts.Select(x=>new ActionText(x.Key,x.Value)).ToArray(),resources.Select(x=>new ActionResourceWrite(x.Key,x.Value.Offset,x.Value.Name)).ToArray(),channels.Select(x=>new ActionChannelWrite(x.Key,x.Value)).ToArray(),names.Where(x=>!Eq(cat.Variables.Single(v=>v.Offset==x.Value).Value,vars[x.Value])).Select(x=>new ActionVariableWrite(x.Key,vars[x.Value])).ToArray());return new(completedEntries,entries.Count,new(true,null,steps,calls,trace,requests,false,effects));
        }catch(InvalidDataException e){return new(completedEntries,entries.Count,new(false,e.Message,steps,calls,trace,requests,false,null));}
    }
}
