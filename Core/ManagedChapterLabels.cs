namespace DSF.MenusMaster.Core;

public sealed record ChapterLabelSlot(int Slot,int Object,int Resource,string Text,double Alpha);
public sealed record ChapterLabelPlan(int FirstChapter,int ChaptersUnlocked,int SerializedSelectedValue,IReadOnlyList<ChapterLabelSlot> Slots,ManagedActionResult Action);

public sealed partial class Package {
    // Two AD pages share the name ChapterSelect; only this exact retail page
    // is the verified five-label profile. This is not a progression/save reader.
    public bool SupportsChapterLabels(int sdf,int page)=>Sha256=="f122dea701d468424bdb07a44262aed5c2da11f34ed1688b97418853be279d28"&&sdf==0x131a020&&page==0x57a738&&Pages.Any(p=>p.Sdf==sdf&&p.Offset==page&&p.Version==173&&p.Name=="ChapterSelect");
    public ChapterLabelPlan PrepareChapterLabels(int sdf,int page,int firstChapter,int chaptersUnlocked,RenderDependencySet dependencies){
        Need(SupportsChapterLabels(sdf,page),"Authenticated primary ChapterSelect profile required");Need(firstChapter is >=1 and <=5&&chaptersUnlocked is >=1 and <=9,"Chapter fixture range");
        var cat=ReadManagedActions(sdf,page);var state=cat.Variables.Single(v=>v.Name=="currentChapterState"&&v.Type==0);var unlocked=cat.Variables.Single(v=>v.Name=="chaptersUnlocked"&&v.Type==0);var selected=cat.Variables.Single(v=>v.Name=="chapterSelected"&&v.Type==0);
        Need(state.Offset==6400324&&unlocked.Offset==6400536&&selected.Offset==6400320&&selected.Value is double selectedValue&&selectedValue==1,"Chapter variable identity");
        var action=cat.Entries.Single(e=>e.Id=="local:8412"&&e.Kind=="local"&&e.Offset==8412&&e.Name=="populateItems");var fixture=new ManagedActionFixture();fixture.Variables.Add(state.Name!,(double)(firstChapter-1));fixture.Variables.Add(unlocked.Name!,(double)chaptersUnlocked);fixture.Variables.Add(selected.Name!,selected.Value);
        var result=ManagedActionInterpreter.RunSequence(cat,new[]{new ManagedActionStep(action.Id)},fixture,ReadManagedActionTexts(cat,dependencies)).Result;
        Need(result.Completed&&result.Effects!=null,"Chapter population stopped: "+result.Error);var effects=result.Effects!;Need(effects.Texts.Length==5&&effects.Channels.Length==5,"Chapter population profile mismatch");var slots=new List<ChapterLabelSlot>();
        for(int i=1;i<=5;i++){var r=cat.Resources.Single(x=>x.Name=="ChapterSelect_item"+i&&x.Class=="CResText");var o=cat.Objects.Single(x=>x.Name=="item"+i+"Field"&&x.Class=="CObjectText"&&x.TextResource==r.Offset);string text=effects.Texts.Single(x=>x.Resource==r.Offset).Text;var ch=effects.Channels.Single(x=>x.Object==o.Offset).Channels;Need(ch.Count==1&&ch.TryGetValue(58,out double alpha)&&alpha==(firstChapter+i-1<=chaptersUnlocked?1d:(double)(float).4),"Chapter alpha profile mismatch");slots.Add(new(i,o.Offset,r.Offset,text,ch[58]));}
        return new(firstChapter,chaptersUnlocked,1,slots,result);
    }
}
