namespace DSF.MenusMaster.Core;

public sealed record RetailHostFixture(bool Applied,string Version,int VersionResource,int HiddenObject,string DisabledButton,string Variable,int Value,string ExeSha256,string Scope,ActionEffects Effects);
public sealed partial class Package {
    /// <summary>Exact original retail Main Menu fixture, not a live game callback or full initialization.</summary>
    public RetailHostFixture ReadVerifiedRetailHostFixture(int sdf,int page){
        Need(Sha256=="f122dea701d468424bdb07a44262aed5c2da11f34ed1688b97418853be279d28"&&sdf==20029472&&page==5720740,"Retail host fixture requires exact original PC FrontEnd / Main Menu");
        var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page&&x.Version==173&&x.Name=="Main Menu");var cat=ReadManagedActions(sdf,page);var text=cat.Resources.Where(r=>r.Name=="Txt.PC_VersionNumber"&&r.Class=="CResText").ToArray();Need(text.Length==1&&text[0].Offset==5837116,"Version resource identity mismatch");var consumers=cat.Objects.Where(o=>o.Class=="CObjectText"&&o.TextResource==text[0].Offset).ToArray();Need(consumers.Length==1&&consumers[0].Offset==5423904&&p.Objects.Single(o=>o.Offset==5423904).StoredText=="Versdfsdfsdfsdfasdfasgdfgsdfgsdfg","Version text identity mismatch");
        var dev=cat.Objects.Where(o=>o.Name=="Text.dev_menu").ToArray();Need(dev.Length==1&&dev[0].Offset==5423588&&dev[0].Class=="CObjectText","Dev label identity mismatch");var flag=cat.Variables.Where(v=>v.Name=="enableDevMenu").ToArray();Need(flag.Length==1&&flag[0].Offset==6400960&&flag[0].Type==0,"Dev flag identity mismatch");var starts=cat.Entries.Where(a=>a.Kind=="local"&&a.Name=="start").ToArray();Need(starts.Length==1&&starts[0].Offset==22236&&starts[0].Condition.Count==1&&starts[0].Condition[0].Operator==0&&Equals(starts[0].Condition[0].Value,1d),"Start action identity mismatch");
        ActionAtom[] Compact(int offset){var cmd=starts[0].Commands.Single(x=>x.Offset==offset);Need(cmd.Class=="CExpressionItemStd","Host fixture command class mismatch");return cmd.Atoms.Where(a=>a.Operator!=19).ToArray();}
        bool Lit(ActionAtom a,int t,object value)=>a.Operator==0&&a.Type==t&&Equals(a.Value,value);bool Ref(ActionAtom a)=>a.Operator==0&&a.Type==2&&a.Reference==6400960;bool Fn(ActionAtom a,string name,int n)=>a.Operator==1&&a.Function==name&&a.Arity==n;
        var v=Compact(1626420);Need(v.Length==4&&Lit(v[0],1,1d)&&Lit(v[1],7,"Text.dev_menu")&&Ref(v[2])&&Fn(v[3],"SetObjectVisible",3),"Dev visibility expression mismatch");var b=Compact(1626436);Need(b.Length==7&&Lit(b[0],1,1d)&&Lit(b[1],1,0d)&&Lit(b[2],1,1d)&&Lit(b[3],7,"Button list")&&Lit(b[4],7,"Button9")&&Ref(b[5])&&Fn(b[6],"ButtonEnable",6),"Dev enable expression mismatch");
        var buttons=cat.Buttons.Where(l=>l.Name=="Button list").SelectMany(l=>l.Buttons).Where(x=>x.Name=="button9").ToArray();Need(buttons.Length==1&&buttons[0].Offset==210540&&buttons[0].Target==dev[0].Offset,"Dev button identity mismatch");
        const string version="1.04.1114";var effects=new ActionEffects(new[]{new ActionButtonState(buttons[0].Offset,"button9","Button list",false)},new[]{new ActionVisibility(dev[0].Offset,dev[0].Name,false)},new[]{new ActionText(text[0].Offset,version)},Array.Empty<ActionResourceWrite>(),Array.Empty<ActionChannelWrite>(),new[]{new ActionVariableWrite("enableDevMenu",0d)});return new(true,version,text[0].Offset,dev[0].Offset,"button9","enableDevMenu",0,"c79987b0548f7130337c3f295c8fe269e120ceddad55c1159e6f5cbc6aa26616","Explicit partial retail host fixture; version setter and authored dev visibility/enable expression only. Not full start action or live host state.",effects);
    }
    /// <summary>Apply the authenticated partial host fixture only to a combined authored Main pose.
    /// Raw scene and stored previews intentionally remain untouched, matching the retired editor.</summary>
    public ManagedActionResult? ProjectRetailHostFixture(int sdf,int page,IReadOnlyList<SceneRequest>? timing){
        var host=ReadVerifiedRetailHostFixture(sdf,page);
        if(timing==null)return null;
        var plan=ReadAuthoredTiming(sdf,page);
        Need(plan.MainError==null&&plan.ButtonError==null&&plan.Main.Count>0,"Unsupported retail host pose");
        Need(timing.Select(x=>x.Scene).Distinct().Count()==timing.Count,"Duplicate host pose scene");
        var mainIds=plan.Main.Select(x=>x.Scene).ToHashSet();
        Need(mainIds.All(id=>timing.Any(x=>x.Scene==id)),"Host fixture requires combined authored Main");
        foreach(var request in timing){
            Need(double.IsFinite(request.Frame),"Invalid host pose frame");
            if(mainIds.Contains(request.Scene)){
                var node=plan.Main.Single(x=>x.Scene==request.Scene);
                Need(request.Frame>=node.First&&request.Frame<=node.Last,"Main host pose frame outside authored bounds");
                continue;
            }
            var choices=plan.Selections.Where(x=>x.Scene==request.Scene).ToArray();
            Need(choices.Length>0,"Unknown host selection scene");
            Need(!choices.Any(x=>string.Equals(x.ButtonName,host.DisabledButton,StringComparison.OrdinalIgnoreCase)),"Retail host fixture disables "+host.DisabledButton);
            Need(choices.Any(x=>request.Frame>=x.First&&request.Frame<=x.Last),"Host selection frame outside authored bounds");
        }
        Need(timing.Count<=mainIds.Count+1,"Host fixture supports one additional selection scene");
        return new ManagedActionResult(true,null,0,Array.Empty<ActionCall>(),Array.Empty<int>(),Array.Empty<object>(),false,host.Effects);
    }

}
