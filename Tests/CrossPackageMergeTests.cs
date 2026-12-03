using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

static class CrossPackageMergeTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException(tag);}
    static int I(JsonElement x,string k)=>x.GetProperty(k).GetInt32();
    static string S(JsonElement x,string k)=>x.GetProperty(k).GetString()!;
    static string Digest(byte[] b)=>Convert.ToHexString(SHA256.HashData(b)).ToLowerInvariant();
    static void Reject(Action a){try{a();}catch(InvalidDataException){return;}catch(InvalidOperationException){return;}throw new InvalidDataException("Expected protected merge rejection");}
    static void Reject(Action action, string reason)
    {
        try { action(); }
        catch (InvalidDataException ex) when (ex.Message.Contains(reason, StringComparison.Ordinal)) { return; }
        throw new InvalidDataException("Expected batch import rejection: " + reason);
    }

    public static void RunBatch(Func<string, string> locate, string root)
    {
        var target = Package.Open(locate("GUI_FrontEnd(10).fchunk"));
        var shell = target.Pages.Single(p => p.Version == 173 && p.Name == "PC_Reset" && p.Sdf == 0x131A020);
        const string pageName = "Batch_Import";
        var prefix = target.AppendManagedJournal(target.BuildMenuPageStep(shell.Sdf, shell.Offset, pageName, null, null, null));
        var working = Package.Parse(prefix.Bytes);
        var page = working.Pages.Single(p => p.Name == pageName);
        string directory = Directory.CreateDirectory(Path.Combine(root, "build", "batch-import-check", Guid.NewGuid().ToString("N"))).FullName;
        string donorPath = Path.Combine(directory, "GUI_Online.fchunk");
        string movedPath = Path.Combine(directory, "moved.fchunk");
        File.Copy(locate("GUI_Online(3).fchunk"), donorPath);
        try
        {
            var donor = Package.Open(donorPath);
            var donorPage = donor.Pages.Single(p => p.Sdf == 14471200 && p.Offset == 3897744);
            var sprite = donorPage.Objects.Single(o => o.Name == "Spr.locked_player_icon_1");
            var first = new CrossPackageRootChoice(donorPage.Sdf, donorPage.Offset, sprite.Offset, sprite.Name, "Imported_First");
            var second = first with { NewName = "Imported_Second" };
            Reject(() => working.BuildCrossPackageBatchStep(donor, donorPath, page.Sdf, page.Offset,
                [first, second with { NewName = "imported_first" }], true), "distinct printable ASCII");

            string step = working.BuildCrossPackageBatchStep(donor, donorPath, page.Sdf, page.Offset, [first, second], true);
            var result = target.AppendManagedJournal(step, prefix.Journal);
            var final = Package.Parse(result.Bytes);
            var finalPage = final.Pages.Single(p => p.Name == pageName);
            var review = working.ReviewCrossPackageBatch(final, page.Sdf, page.Offset);
            Need(result.Transactions == prefix.Transactions + 1 && finalPage.Sdf != page.Sdf &&
                finalPage.Objects.Select(o => o.Name).ToHashSet().SetEquals([first.NewName, second.NewName]),
                "Both roots import into the same page after SDF relocation");
            Need(review.ImportedObjects == 2 && review.AddedSprites == 1 && review.AddedImages == 1 && review.ReusedSprites == 0 &&
                review.AddedTextures.SequenceEqual(new[] { sprite.TextureUid }) && final.Textures.Count == working.Textures.Count + 1,
                "The review reports one dependency closure shared by both imported roots");
            var resource = final.ReadSpriteResources(finalPage.Sdf, finalPage.Offset).Single();
            Need(resource.Users.Count(u => u.Page == finalPage.Offset) == 2 &&
                final.ReadTexture(final.Textures.Single(t => t.Uid == sprite.TextureUid)).SequenceEqual(donor.ReadTexture(donor.Textures.Single(t => t.Uid == sprite.TextureUid))),
                "Both roots share exact sprite and DDS dependencies");
            Need(Package.IsCrossPackageDonorPath(result.Journal, donorPath) &&
                target.ReplayProjectJournal(result.Journal).Bytes.AsSpan().SequenceEqual(result.Bytes),
                "Named donors are protected from overwrite and independently replay");

            var third = first with { NewName = "Imported_Exact" };
            var exact = target.AppendManagedJournal(final.BuildCrossPackageBatchStep(donor, donorPath, finalPage.Sdf, finalPage.Offset, [third], false), result.Journal);
            var exactReview = final.ReviewCrossPackageBatch(Package.Parse(exact.Bytes), finalPage.Sdf, finalPage.Offset);
            Need(exactReview.ImportedObjects == 1 && exactReview.ReusedSprites == 1 && exactReview.ReusedImages == 1 &&
                exactReview.ReusedTextures == 1 && exactReview.AddedTextures.Count == 0, "Exact-match mode reports reused dependencies only");

            File.Move(donorPath, movedPath);
            Reject(() => target.RestoreManagedHistory(exact.Journal), "Donor package missing");
            Reject(() => target.AppendManagedJournal(step, exact.Journal), "Donor package missing");
            File.Move(movedPath, donorPath);
            Need(target.RestoreManagedHistory(exact.Journal).Bytes.AsSpan().SequenceEqual(exact.Bytes), "Restored donor reauthenticates cached history");

            using var doc = JsonDocument.Parse(step);
            var rows = doc.RootElement.GetProperty("sequence").EnumerateArray().ToArray();
            var invalid = rows[1].GetProperty("named").EnumerateObject().ToDictionary(p => p.Name, p => p.Value);
            invalid["newName"] = JsonSerializer.SerializeToElement(first.NewName);
            rows[1] = JsonSerializer.SerializeToElement(new { named = invalid });
            var draft = new ManagedPendingEdits(target, prefix.Journal);
            Reject(() => draft.StageAtomicSequence(JsonSerializer.Serialize(new { sequence = rows })), "Atomic operation 2/2 rejected");
            Need(draft.Candidate == null && draft.Steps.Count == 0 && working.Pages.Single(p => p.Name == pageName).Objects.Count == 0,
                "A late batch failure stages none of its roots or dependencies");
            Console.WriteLine($"PASS cross-package batch after prior edits, dependency review and reuse, rollback, replay, and donor reauthentication ({result.Sha256})");
        }
        finally
        {
            File.Delete(donorPath);
            File.Delete(movedPath);
            Directory.Delete(directory);
        }
    }

    public static void Run(string resources,string root){
        using var doc=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.55.2-cross-package-merge-reference.json")));
        string Resource(string name){string p=Path.Combine(resources,name);return Path.GetFullPath(File.Exists(p)?p:Path.Combine(resources,Regex.Replace(name,@"\(\d+\)","")));}
        var rows=doc.RootElement.GetProperty("steps").EnumerateArray().ToArray();string targetPath=Resource(S(doc.RootElement,"file"));var target=Package.Open(targetPath);
        var donors=rows.Select(c=>Resource(S(c,"sourceFile"))).Distinct().ToDictionary(p=>p,p=>Package.Open(p));
        object Step(JsonElement c,string? newName=null,string? sha=null){string donorPath=Resource(S(c,"sourceFile"));return new{crossPackageMergeV552=new{donorPath,donorSha=sha??S(c,"sourceSha"),sourceSdf=I(c,"sourceSdf"),sourcePage=I(c,"sourcePage"),@object=I(c,"object"),name=S(c,"name"),destinationSdf=I(c,"destinationSdf"),destinationPage=I(c,"destinationPage"),newName=newName??S(c,"newName")}};}
        var steps=rows.Select(c=>Step(c)).ToArray();var result=target.AppendManagedJournal(JsonSerializer.Serialize(new{sequence=steps}));var last=rows[^1];Need(result.Sha256==S(last,"outputSha")&&result.Bytes.Length==I(last,"outputBytes"),"Independent merged sequence digest: "+result.Sha256);
        var final=Package.Parse(result.Bytes);int sdf=I(last,"finalSdf"),page=I(last,"destinationPage");var objects=final.Pages.Single(p=>p.Sdf==sdf&&p.Offset==page).Objects;var original=target.Pages.Single(p=>p.Sdf==I(rows[0],"destinationSdf")&&p.Offset==page);
        Need(objects.Count==original.Objects.Count+rows.Length,"Merged root count");Need(final.Textures.Count==target.Textures.Count+1,"Only one texture imported");
        var inventory=final.ReadAllSpriteResources(sdf);Need(inventory.Count==target.ReadAllSpriteResources(I(rows[0],"destinationSdf")).Count+3,"Only three sprite resources imported");
        foreach(var c in rows){string path=Resource(S(c,"sourceFile"));var donor=donors[path];Need(donor.Sha256==S(c,"sourceSha"),"Donor authentication");var copied=objects.Single(o=>o.Name==S(c,"newName"));Need(copied.Offset==I(c,"newObject")&&copied.Uid==c.GetProperty("uid").GetUInt32()&&copied.TextureUid==S(c,"textureUid"),"Copied object identity");
            var from=donor.ReadSpriteResources(I(c,"sourceSdf"),I(c,"sourcePage")).Single(r=>r.Users.Any(u=>u.Object==I(c,"object")));var to=inventory.Single(r=>r.Users.Any(u=>u.Page==page&&u.Object==copied.Offset));Need(from.UV.SequenceEqual(to.UV),"UV parity");var uid=S(c,"textureUid");Need(final.ReadTexture(final.Textures.Single(t=>t.Uid==uid)).SequenceEqual(donor.ReadTexture(donor.Textures.Single(t=>t.Uid==uid))),"Exact stock texture payload");Need(Package.IsCrossPackageDonorPath(result.Journal,path)&&Digest(File.ReadAllBytes(path))==donor.Sha256,"Donor overwrite guard and preservation");}
        var a=objects.Single(o=>o.Name==S(rows[^2],"newName"));var b=objects.Single(o=>o.Name==S(last,"newName"));Need(inventory.Single(r=>r.Users.Any(u=>u.Page==page&&u.Object==a.Offset)).Users.Any(u=>u.Page==page&&u.Object==b.Offset),"Repeated sprite shares original registration");
        Need(!Package.IsCrossPackageDonorPath(result.Journal,targetPath)&&Digest(File.ReadAllBytes(targetPath))==target.Sha256,"Original target preserved");
        Reject(()=>target.AppendManagedJournal(JsonSerializer.Serialize(Step(rows[0],sha:target.Sha256))));
        Reject(()=>target.AppendManagedJournal(JsonSerializer.Serialize(Step(rows[0],newName:""))));
        Console.WriteLine("PASS four merged roots, three sprite registrations, one imported texture, exact DDS/UV and repeat reuse: "+result.Sha256);
    }
}
