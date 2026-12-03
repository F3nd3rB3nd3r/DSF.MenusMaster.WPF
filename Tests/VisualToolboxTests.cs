using System.Buffers.Binary;
using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class VisualToolboxTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("v0.49.0: "+tag);}
    static void Reject(Action a){try{a();}catch(InvalidDataException){return;}throw new InvalidDataException("Expected toolbox rejection");}
    static int I(JsonElement x,string k)=>x.GetProperty(k).GetInt32();
    static string S(JsonElement x,string k)=>x.GetProperty(k).GetString()!;
    static uint Word(byte[] b,int sdf,int a)=>BinaryPrimitives.ReadUInt32LittleEndian(b.AsSpan(sdf+20+a,4));
    public static void Run(string resources,string root){
        using var doc=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.49.0-visual-toolbox-reference.json")));
        int count=0;
        foreach(var r in doc.RootElement.EnumerateArray()){
            string file=S(r,"file"),path=Path.Combine(resources,file);var original=Package.Open(File.Exists(path)?path:Path.Combine(resources,Regex.Replace(file,@"\(\d+\)","")));Need(original.IsAuthenticatedOriginal&&original.Sha256==S(r,"sourceSha"),"original digest");
            var op=r.GetProperty("step").GetProperty("placeVisualV490");int sdf=I(op,"sdf"),page=I(op,"page");var pg=original.Pages.Single(x=>x.Sdf==sdf&&x.Offset==page);var before=original.ReadWorkspaceLogic(sdf,page);
            var place=new VisualToolboxPlacement(S(op,"kind"),I(op,"sourcePage"),I(op,"sourceObject"),S(op,"sourceName"),S(op,"name"),op.GetProperty("x").GetSingle(),op.GetProperty("y").GetSingle(),S(op,"text"),I(op,"destination"),I(op,"list"),op.GetProperty("sound").GetBoolean(),op.GetProperty("feedbackOffset").GetSingle());
            Need(original.ReadVisualToolboxStyles(sdf,page,place.SourcePage,place.Kind).Any(x=>x.Object==place.SourceObject&&x.Name==place.SourceName),"source style discovery");
            string step=WorkspaceVisualToolbox.Step(original,pg,place,original.Sha256,true);Reject(()=>WorkspaceVisualToolbox.Step(original,pg,place,"stale",true));Reject(()=>WorkspaceVisualToolbox.Step(original,pg,place,original.Sha256,false));Reject(()=>WorkspaceVisualToolbox.Step(original,pg,place with{X=float.NaN},original.Sha256,true));
            var draft=new ManagedPendingEdits(original,null);var result=draft.StageAtomic(step);Need(result.Sha256==S(r,"outputSha"),"independent complete placement reference");var final=Package.Parse(result.Bytes);var target=final.Pages.Single(x=>x.Sdf==sdf&&x.Offset==page);var added=target.Objects.Single(x=>x.Name==place.Name);Need(added.Offset==I(r,"object")&&added.Parent==null&&added.StoredText==place.Text&&added.Pivot!.Skip(6).SequenceEqual(new[]{place.X,place.Y})&&target.Objects.Count==pg.Objects.Count+1,"visual identity and position");
            var resource=final.InspectResourceFork(sdf,page,added.Offset,added.Name);Need(resource.Resource==I(r,"resource")&&resource.ResourceName==WorkspaceVisualToolbox.ResourceName(place.Name)&&resource.AuthoredConsumers==1,"private text resource");
            Need(pg.Objects.All(x=>target.Objects.Any(y=>y.Offset==x.Offset&&y.Name==x.Name&&y.Class==x.Class&&y.Uid==x.Uid&&y.StoredText==x.StoredText&&(y.Pivot??Array.Empty<float>()).SequenceEqual(x.Pivot??Array.Empty<float>()))),"existing visual identities, text and base positions preserved");
            var after=final.ReadWorkspaceLogic(sdf,page);bool control=WorkspaceVisualToolbox.IsControl(place.Kind);Need(after.Buttons.Count==before.Buttons.Count+(control?1:0),"button count");
            if(control){var b=after.Buttons.Single(x=>x.Offset==I(r,"button"));Need(b.Visual==added.Offset&&b.Name==WorkspaceVisualToolbox.ControlName(place.Name)&&b.Class==(place.Kind=="back"?"CbuttonBackPage":place.Kind=="page"?"CbuttonPage":"CButton")&&Word(result.Bytes,sdf,b.Offset+0xbc)==(uint)I(r,"index"),"native class, visual and index");
                Need(b.Events.Select(e=>e.EventId).Order().SequenceEqual(Enumerable.Range(0,14)),"fresh command events");
                if(place.Kind=="page")Need(after.Edges.Any(e=>e.Button==b.Offset&&e.Destination==place.Destination),"page link");
                if(place.Kind=="back")Need(Word(result.Bytes,sdf,b.Offset+0xc4)==1,"native back scalar");
                if(place.Sound){var e=b.Events.Single(x=>x.EventId==2);Need(e.Expressions.Count==1&&e.Expressions[0].Atoms.Any(a=>a.Text==S(r,"sound"))&&e.Expressions[0].Atoms.Last().Function=="PlaySoundEvent","sound preset");}
                else Need(b.Events.All(e=>e.Expressions.Count==0),"no inherited callback commands");
                if(place.FeedbackOffset!=0){foreach(int action in new[]{0,1}){bool sel=action==0;var scene=final.ReadRenderScenes(sdf,page).Single(s=>s.Name==WorkspaceVisualToolbox.SceneName(place.Name,sel));Need(scene.First==0&&scene.Last==10,"feedback range");var track=scene.Tracks.Single(t=>t.Object==added.Offset&&t.Channel==0);double a=sel?place.X:place.X+place.FeedbackOffset,z=sel?place.X+place.FeedbackOffset:place.X;Need(track.Keys.Count==2&&track.Keys[0].Frame==0&&track.Keys[1].Frame==10&&track.Keys[0].Value==a&&track.Keys[1].Value==z,"reciprocal private feedback keys");Need(final.ReadAuthoredTiming(sdf,page).Selections.Any(s=>s.Button==b.Offset&&s.Action==action&&s.Scene==scene.Offset),"feedback native binding");}}
            }
            if(count==0|| (count==3&&control)){
                var localized=place with{Text="ID:236686"};string localizedStep=WorkspaceVisualToolbox.Step(original,pg,localized,original.Sha256,true);
                var lr=original.AppendManagedJournal(localizedStep);var lp=Package.Parse(lr.Bytes);var lo=lp.Pages.Single(x=>x.Sdf==sdf&&x.Offset==page).Objects.Single(x=>x.Name==localized.Name);
                Need(lo.StoredText==localized.Text,"localized placement label");Need(lp.InspectResourceFork(sdf,page,lo.Offset,lo.Name).AuthoredConsumers==1,"localized private resource");
                Need(original.ReplayProjectJournal(lr.Journal).Bytes.AsSpan().SequenceEqual(lr.Bytes),"localized placement replay");
                Reject(()=>WorkspaceVisualToolbox.Step(original,pg,localized with{Text="ID:not-a-number"},original.Sha256,true));
            }
            Need(original.ReplayProjectJournal(result.Journal).Bytes.AsSpan().SequenceEqual(result.Bytes),"journal replay");Reject(()=>draft.StageAtomic(step));Need(ReferenceEquals(draft.Candidate,result)&&draft.Steps.Count==1,"duplicate placement rollback");count++;
        }
        Need(count==6,"reference count");Console.WriteLine("PASS six integrated visual toolbox references, replay and rollback (managed)");
    }
}
