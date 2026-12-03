using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DSF.MenusMaster.Core;

internal static class LocalizationPackageTests {
    static void Need(bool condition,string message){if(!condition)throw new InvalidDataException(message);}
    static string Hash(byte[] bytes)=>Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    static void Reject(Action action){try{action();}catch(InvalidDataException){return;}catch(EncoderFallbackException){return;}throw new InvalidDataException("Invalid localization edit was accepted");}
    public static void Run(Func<string,string> locate,string root){
        using var oracle=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","localization-v0931-oracle.json")));
        foreach(var fixture in oracle.RootElement.GetProperty("packages").EnumerateArray()){
            string file=fixture.GetProperty("file").GetString()!;var source=File.ReadAllBytes(locate(file));string sha=fixture.GetProperty("sha256").GetString()!;var info=Package.InspectLocalizationPackage(source);
            Need(info.Sha256==sha&&source.Length==fixture.GetProperty("bytes").GetInt32(),"Localization source identity");
            var tables=fixture.GetProperty("tables").EnumerateArray().ToArray();Need(info.Tables.Count==tables.Length,"Localization table count");
            foreach(var t in tables){var actual=info.Tables.Single(x=>x.Offset==t.GetProperty("offset").GetInt32());Need(actual.Entries==t.GetProperty("entries").GetInt32()&&actual.GrowthBytes==t.GetProperty("growth_bytes").GetInt32(),"Localization table inventory or capacity");}
            var original=Package.Parse(source,true);
            foreach(var test in fixture.GetProperty("cases").EnumerateArray()){
                var edits=test.GetProperty("changes").EnumerateArray().Select(c=>new LocalizationReplacement(c.GetProperty("id").GetUInt32(),c.GetProperty("expected").GetString()!,c.GetProperty("text").GetString()!)).ToArray();
                var output=Package.CompileLocalizationReplacements(source,sha,edits);Need(output.Length==source.Length&&Hash(output)==test.GetProperty("sha256").GetString(),"Localization oracle parity: "+file+" / "+test.GetProperty("name").GetString());
                var parsed=Package.Parse(output,true);Need(original.Directory.Where(x=>x.Parent==0).SequenceEqual(parsed.Directory.Where(x=>x.Parent==0)),"Outer directory changed");
                Need(Package.InspectLocalizationPackage(output).Entries.Count==info.Entries.Count,"Edited package can be reopened");
                Need(Hash(source)==sha,"Source bytes mutated");
                var inverse=edits.Select(e=>new LocalizationReplacement(e.Id,e.Text,e.ExpectedText)).ToArray();Need(Package.CompileLocalizationReplacements(output,Hash(output),inverse).AsSpan().SequenceEqual(source),"Localization inverse round trip");
                Console.WriteLine("PASS localization oracle "+file+" / "+test.GetProperty("name").GetString());
            }
            var first=info.Entries[0];var unknown=uint.MaxValue;while(info.Entries.Any(e=>e.Id==unknown))unknown--;
            Reject(()=>Package.CompileLocalizationReplacements(source,new string('0',64),Array.Empty<LocalizationReplacement>()));
            Reject(()=>Package.CompileLocalizationReplacements(source,sha,new[]{new LocalizationReplacement(unknown,"","X")}));
            Reject(()=>Package.CompileLocalizationReplacements(source,sha,new[]{new LocalizationReplacement(first.Id,first.Text+"!","X")}));
            Reject(()=>Package.CompileLocalizationReplacements(source,sha,new[]{new LocalizationReplacement(first.Id,first.Text,"X"),new LocalizationReplacement(first.Id,first.Text,"Y")}));
            Reject(()=>Package.CompileLocalizationReplacements(source,sha,new[]{new LocalizationReplacement(first.Id,first.Text,"X\0Y")}));
            Reject(()=>Package.CompileLocalizationReplacements(source,sha,new[]{new LocalizationReplacement(first.Id,first.Text,"\ud800")}));
            Reject(()=>Package.CompileLocalizationReplacements(source,sha,new[]{new LocalizationReplacement(first.Id,first.Text,new string('X',32000))}));
            var tampered=(byte[])source.Clone();tampered[0]^=1;Reject(()=>Package.CompileLocalizationReplacements(tampered,sha,Array.Empty<LocalizationReplacement>()));
            Console.WriteLine("PASS localization refusal cases "+file);
        }
    }
    public static void RunWorkspace(Func<string,string> locate,string root){
        using var oracle=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","localization-v0933-font-oracle.json")));
        var fontPackage=Package.Open(locate("Fonts.fchunk"),true);Need(fontPackage.Sha256==oracle.RootElement.GetProperty("sha256").GetString(),"Font source identity");
        var fonts=fontPackage.ReadDependencyCatalog().Fonts;
        foreach(var fixture in oracle.RootElement.GetProperty("fonts").EnumerateArray()){
            var font=fonts[fixture.GetProperty("hash").GetString()!];Need(font.Glyphs.Count==fixture.GetProperty("glyph_count").GetInt32(),"FNTD glyph count");
            foreach(var test in fixture.GetProperty("cases").EnumerateArray()){
                var coverage=LocalizationFontCoverage.Inspect(font,test.GetProperty("text").GetString()!);
                Need(coverage.Missing.SequenceEqual(test.GetProperty("missing").EnumerateArray().Select(v=>v.GetInt32()))&&coverage.Unsupported.SequenceEqual(test.GetProperty("unsupported").EnumerateArray().Select(v=>v.GetInt32())),"Font coverage parity");
            }
        }
        var menu=Package.Open(locate("GUI_FrontEnd(10).fchunk"));var loc=File.ReadAllBytes(locate("loc(2).sp"));var global=File.ReadAllBytes(locate("global(2).fchunk"));
        var original=Package.InspectLocalizationPackage(loc);var other=Package.InspectLocalizationPackage(global);var old=Package.Parse(loc,true);var companion=Package.Parse(global,true);
        const uint id=250000;string text="Küldetésválasztó";
        var after=Package.CompileLocalizationEdits(loc,original.Sha256,Array.Empty<LocalizationReplacement>(),new[]{new LocalizationAddition(id,original.Tables[0].Offset,text)},global,other.Sha256);
        using var workspaceOracle=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","localization-v0933-workspace-oracle.json")));
        Need(Hash(after)==workspaceOracle.RootElement.GetProperty("inserted_loc_sha256").GetString(),"Workspace insertion oracle parity");
        var oldSet=new RenderDependencySet(menu,new[]{old,companion,fontPackage});var newSet=new RenderDependencySet(menu,new[]{Package.Parse(after,true),companion,fontPackage});
        Need(oldSet.ResolveText(StoredTextAuthoring.Reference(id))==null&&newSet.ResolveText(StoredTextAuthoring.Reference(id))==text&&newSet.StringConflicts.Count==0,"New localization ID becomes visible after dependency switch");
        var entry=original.Entries.Single(e=>e.Id==236686);var changed=Package.Parse(Package.CompileLocalizationReplacements(loc,original.Sha256,new[]{new LocalizationReplacement(entry.Id,entry.Text,"KILÉPÉS")}),true);
        var conflicted=new RenderDependencySet(menu,new[]{old,changed,companion});var replaced=new RenderDependencySet(menu,new[]{changed,companion});
        Need(conflicted.StringConflicts.Contains("236686")&&conflicted.ResolveText("ID:236686")==null&&replaced.ResolveText("ID:236686")=="KILÉPÉS","Old variant must be replaced, not added alongside new variant");
        var page=menu.Pages.Single(p=>p.Name=="Main Menu"&&p.Version==173);var hashes=page.Objects.Where(o=>o.Class=="CObjectText").Select(o=>menu.ReadLocalizationFontHash(page.Sdf,page.Offset,o.Offset)).Where(h=>h!=null).ToArray();
        Need(hashes.Any(h=>newSet.Fonts.ContainsKey(h!)),"Main Menu font resolves against stock dependency");
        Need(Hash(loc)==original.Sha256&&Hash(global)==other.Sha256,"Localization source bytes unchanged");
        Console.WriteLine("PASS localization workspace resolver and font diagnostics");
    }
    public static void RunAdditions(Func<string,string> locate,string root){
        using var oracle=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","localization-v0932-oracle.json")));
        foreach(var fixture in oracle.RootElement.GetProperty("packages").EnumerateArray()){
            string file=fixture.GetProperty("file").GetString()!,otherFile=fixture.GetProperty("companion").GetString()!;
            var source=File.ReadAllBytes(locate(file));var other=File.ReadAllBytes(locate(otherFile));
            string sha=fixture.GetProperty("sha256").GetString()!,otherSha=fixture.GetProperty("companion_sha256").GetString()!;
            Need(Hash(source)==sha&&Hash(other)==otherSha,"Localization pair identity");
            var original=Package.InspectLocalizationPackage(source);var companion=Package.InspectLocalizationPackage(other);
            foreach(var test in fixture.GetProperty("cases").EnumerateArray()){
                var edits=test.GetProperty("changes").EnumerateArray().Select(c=>new LocalizationReplacement(c.GetProperty("id").GetUInt32(),c.GetProperty("expected").GetString()!,c.GetProperty("text").GetString()!)).ToArray();
                var adds=test.GetProperty("additions").EnumerateArray().Select(c=>new LocalizationAddition(c.GetProperty("id").GetUInt32(),c.GetProperty("table_offset").GetInt32(),c.GetProperty("text").GetString()!)).ToArray();
                var output=Package.CompileLocalizationEdits(source,sha,edits,adds,other,otherSha);
                Need(output.Length==source.Length&&Hash(output)==test.GetProperty("sha256").GetString(),"New ID independent oracle parity");
                var after=Package.InspectLocalizationPackage(output);Need(after.Entries.Count==original.Entries.Count+adds.Length,"New localization inventory");
                foreach(var a in adds)Need(after.Entries.Single(e=>e.Id==a.Id)==new LocalizationEntry(a.Id,a.Text,a.TableOffset),"New ID identity");
                var resolved=new RenderDependencySet(Package.Parse(output,true),new[]{Package.Parse(other,true)});
                foreach(var a in adds)Need(resolved.ResolveText(StoredTextAuthoring.Reference(a.Id))==a.Text,"New ID preview resolver parity");
                Need(Hash(source)==sha&&Hash(other)==otherSha,"Localization input mutated");
                // A subsequent edit can use the previously exported package as its source.
                var first=adds[0];var next=Package.CompileLocalizationReplacements(output,Hash(output),new[]{new LocalizationReplacement(first.Id,first.Text,first.Text)});Need(next.AsSpan().SequenceEqual(output),"New package reopens and round trips");
                Console.WriteLine("PASS localization insertion oracle "+file+" / "+test.GetProperty("name").GetString());
            }
            var empty=Array.Empty<LocalizationReplacement>();int table=original.Tables[0].Offset;uint id=250000;var good=new[]{new LocalizationAddition(id,table,"New")};
            void Refuse(params LocalizationAddition[] a)=>Reject(()=>Package.CompileLocalizationEdits(source,sha,empty,a,other,otherSha));
            Refuse(new LocalizationAddition(original.Entries[0].Id,table,"X"));
            Refuse(new LocalizationAddition(companion.Entries[0].Id,table,"X"));
            Refuse(good[0],good[0]);Refuse(new LocalizationAddition(id,table+1,"X"));
            Refuse(new LocalizationAddition(id,table,new string('X',32000)));Refuse(new LocalizationAddition(0,table,"X"));
            Refuse(new LocalizationAddition(id,table,"X\0Y"));Refuse(new LocalizationAddition(id,table,"\ud800"));
            Reject(()=>Package.CompileLocalizationEdits(source,sha,empty,good));
            Reject(()=>Package.CompileLocalizationEdits(source,sha,empty,good,other,new string('0',64)));
            Reject(()=>Package.CompileLocalizationEdits(source,sha,empty,good,source,sha));
            Console.WriteLine("PASS localization insertion refusal cases "+file);
        }
    }
}
