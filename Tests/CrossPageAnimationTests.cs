using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class CrossPageAnimationTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("v0.38.0: "+tag);}
    static int I(JsonElement e,string k)=>e.GetProperty(k).GetInt32();
    static string S(JsonElement e,string k)=>e.GetProperty(k).GetString()!;
    static float F(JsonElement e,string k)=>e.GetProperty(k).GetSingle();
    static string Locate(string dir,string name){string p=Path.Combine(dir,name);return File.Exists(p)?p:Path.Combine(dir,Regex.Replace(name,@"\(\d+\)",""));}
    static string Hash(byte[] bytes)=>Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    static string Sequence(IEnumerable<JsonElement> steps)=>JsonSerializer.Serialize(new{sequence=steps.ToArray()});
    static void Reject(Action f,string tag){try{f();}catch(Exception e) when(e is InvalidDataException or InvalidOperationException or ArgumentException){return;}throw new InvalidDataException("Unexpected acceptance: "+tag);}
    public static void Run(string resources,string root){
        using var fixtures=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.38.0-cross-page-animation-reference.json")));
        using var editDoc=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.38.0-cross-page-animation-edit.json")));
        var edit=editDoc.RootElement;int copyCount=0,keyCount=0;
        foreach(var c in fixtures.RootElement.EnumerateArray()){
            var original=Package.Open(Locate(resources,S(c,"file")));Need(original.IsAuthenticatedOriginal&&original.Sha256==S(c,"sourceSha"),"source authentication");int block=I(c,"block");var rows=c.GetProperty("rows").EnumerateArray().ToArray();var steps=rows.Select(r=>r.GetProperty("step")).ToArray();var draft=new ManagedPendingEdits(original,null);var current=original;
            for(int i=0;i<rows.Length;i++){
                var row=rows[i];int sdf=current.Blocks[block].Sdf;var named=steps[i].GetProperty("named");bool copies=row.TryGetProperty("members",out _);var source=current.Pages.Single(p=>p.Sdf==sdf&&p.Name==S(named,"page"));
                if(copies){
                    var dest=current.Pages.Single(p=>p.Sdf==sdf&&p.Name==S(named,"destination"));var obj=source.Objects.Single(o=>o.Name==S(named,"object"));var plan=current.InspectCrossPageCopy(sdf,source.Offset,obj.Offset,obj.Name,dest.Offset);
                    Need(plan.DestinationObjects==I(row,"previousObjects")&&plan.Members==I(row,"members")&&plan.TextObjects==I(row,"textObjects")&&plan.ConstantTracks==I(row,"constantTracks")&&plan.FloatTracks==I(row,"floatTracks")&&plan.Keyframes==I(row,"keys")&&plan.SceneMemberships==I(row,"sceneMemberships")&&plan.RenderMemberships==I(row,"renderMemberships")&&plan.FirstFrame==F(row,"first")&&plan.LastFrame==F(row,"last")&&plan.AdoptSceneBounds==row.GetProperty("timingAdopted").GetBoolean(),"copy plan inventory");copyCount++;keyCount+=plan.Keyframes;
                }else Need(current.InspectBlankPageCreation(sdf,source.Offset).Allocations==41,"reusable shell ownership");
                var built=draft.StageAtomic(steps[i].GetRawText());Need(built.Transactions==1&&built.Sha256==S(row,"outputSha")&&built.Bytes.Length==I(row,"outputBytes"),"exact prefix "+S(c,"name")+" / "+(i+1));var next=Package.Parse(built.Bytes);int nextSdf=next.Blocks[block].Sdf;
                if(copies){
                    var old=current.Pages.Single(p=>p.Sdf==sdf&&p.Name==S(named,"destination"));var dest=next.Pages.Single(p=>p.Sdf==nextSdf&&p.Offset==old.Offset);Need(dest.Objects.Count==old.Objects.Count+I(row,"members")&&dest.Objects.Count(o=>o.Class=="CObjectText")==old.Objects.Count(o=>o.Class=="CObjectText")+I(row,"textObjects"),"destination counts");
                    Need(dest.Objects.Take(old.Objects.Count).Select(o=>(o.Offset,o.Name,o.Class,o.Uid,o.Parent,o.StoredText)).SequenceEqual(old.Objects.Select(o=>(o.Offset,o.Name,o.Class,o.Uid,o.Parent,o.StoredText))),"existing destination identities");Need(dest.Objects.Single(o=>o.Offset==I(row,"newObject")).Name==S(row,"name"),"new root identity");
                    var unchanged=next.Pages.Single(p=>p.Sdf==nextSdf&&p.Offset==source.Offset);Need(unchanged.Objects.Select(o=>(o.Offset,o.Name,o.Class,o.Uid,o.Parent,o.StoredText)).SequenceEqual(source.Objects.Select(o=>(o.Offset,o.Name,o.Class,o.Uid,o.Parent,o.StoredText))),"source preservation");
                    var beforeScene=current.ReadRenderScenes(sdf,old.Offset).Single();var scene=next.ReadRenderScenes(nextSdf,dest.Offset).Single();Need(scene.Name=="Main"&&scene.First==F(row,"first")&&scene.Last==F(row,"last"),"authored timing");
                    // The existing sampled tracks must remain identical; compare arrays structurally.
                    static string TrackSignature(RenderTrack t)=>JsonSerializer.Serialize(t);
                    Need(scene.Tracks.Take(beforeScene.Tracks.Count).Select(TrackSignature).SequenceEqual(beforeScene.Tracks.Select(TrackSignature)),"destination existing sampled tracks changed");
                }else Need(next.Pages.Single(p=>p.Sdf==nextSdf&&p.Name==S(row,"name")).Offset==I(row,"newPage"),"new shell identity");
                current=next;
            }
            var candidate=draft.Candidate!;var replay=original.ReplayProjectJournal(candidate.Journal);Need(replay.Bytes.AsSpan().SequenceEqual(candidate.Bytes),"journal replay");var oneShot=original.AppendManagedJournal(Sequence(steps));Need(oneShot.Transactions==1&&oneShot.Bytes.AsSpan().SequenceEqual(candidate.Bytes),"one-shot sequence replay");
            Reject(()=>draft.StageAtomic(steps[^1].GetRawText()),"duplicate copy name rollback");Need(ReferenceEquals(candidate,draft.Candidate)&&draft.Steps.Count==steps.Length,"failed suffix changed draft");
            if(S(c,"name")=="animated-new-page-and-recopy"){
                int sdf=I(edit,"sdf"),page=I(edit,"page");string id=S(edit,"id");Need(candidate.Sha256==S(edit,"sourceSha"),"edit baseline hash");var curve=current.ReadPageAnimationCurves(sdf,page).Single(t=>t.Id==id);Need(curve.Channel==0&&curve.Keys[0].Offset==I(edit,"key")&&curve.Keys[0].Value==F(edit,"oldValue"),"first animator editable proof");
                string bad=JsonSerializer.Serialize(new{named=new{block,page="ChallengeSelect",op="copyToPage",@object="new_star_pos4",destination="V038_First",name="V038_BadTiming"}});Reject(()=>draft.StageAtomic(bad),"incompatible timing");Need(ReferenceEquals(candidate,draft.Candidate)&&draft.Steps.Count==steps.Length,"timing rejection changed candidate");
                string keyStep=JsonSerializer.Serialize(new{keyframes=new[]{new{sdf,page,id,index=0,value=F(edit,"value")}}});var edited=draft.StageAtomic(keyStep);Need(edited.Transactions==1&&edited.Sha256==S(edit,"outputSha"),"managed key edit hash");
                var expected=(byte[])candidate.Bytes.Clone();int at=sdf+20+I(edit,"key")+24;BinaryPrimitives.WriteInt32LittleEndian(expected.AsSpan(at,4),BitConverter.SingleToInt32Bits(F(edit,"value")));Need(Hash(expected)==S(edit,"outputSha")&&edited.Bytes.AsSpan().SequenceEqual(expected),"exact isolated edit bytes");
                foreach(string field in new[]{"sourceKey","secondGenerationKey"}){int off=sdf+20+I(edit,field);Need(edited.Bytes.AsSpan(off,44).SequenceEqual(candidate.Bytes.AsSpan(off,44)),"original or second-generation key changed");}
                var after=Package.Parse(edited.Bytes).ReadPageAnimationCurves(sdf,page).Single(t=>t.Id==id);Need(after.Keys[0].Value==F(edit,"value")&&after.Keys[0].Frame==curve.Keys[0].Frame,"edited curve reparse");Need(original.ReplayProjectJournal(edited.Journal).Bytes.AsSpan().SequenceEqual(edited.Bytes),"edited journal replay");
            }
            Console.WriteLine("PASS v0.38.0 "+S(c,"name")+": "+candidate.Sha256);
        }
        Need(copyCount==15&&keyCount==277,"reference inventory");
    }
}
