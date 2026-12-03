using DSF.MenusMaster.Core;

internal static class InstalledGameDependenciesTests {
    static void Need(bool condition,string tag){if(!condition)throw new InvalidDataException(tag);}
    public static void Run(Func<string,string> locate){
        string scratch=Path.Combine(Path.GetTempPath(),"DSFInstalledDependencies",Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(scratch);
        try{
            var game=Path.Combine(scratch,"Game");var media=Path.Combine(game,"media");var shared=Path.Combine(media,"shared");var locale=Path.Combine(game,"Locale");
            var en=Path.Combine(locale,"English");var test=Path.Combine(locale,"Synthetic");var incomplete=Path.Combine(locale,"Incomplete");var ambiguous=Path.Combine(locale,"Ambiguous");var loose=Path.Combine(scratch,"Copy");
            foreach(var d in new[]{shared,en,test,incomplete,ambiguous,loose})Directory.CreateDirectory(d);
            string l=locate("loc(2).sp"),g=locate("global(2).fchunk");
            foreach(var d in new[]{en,test,ambiguous}){File.Copy(l,Path.Combine(d,"loc.sp"));File.Copy(g,Path.Combine(d,"global.fchunk"));}
            File.Copy(l,Path.Combine(incomplete,"loc.sp"));File.Copy(l,Path.Combine(ambiguous,"loc (1).sp"));
            File.Copy(locate("Fonts.fchunk"),Path.Combine(shared,"Fonts.fchunk"));
            File.Copy(locate("SfxSprite(5).fchunk"),Path.Combine(media,"SfxSprite.fchunk"));
            File.WriteAllBytes(Path.Combine(media,"SfxMisc.fchunk"),new byte[5111808]); // wrong hash
            var bytes=File.ReadAllBytes(l);var info=Package.InspectLocalizationPackage(bytes);var entry=info.Entries.Single(e=>e.Id==236686);
            File.WriteAllBytes(Path.Combine(test,"loc.sp"),Package.CompileLocalizationReplacements(bytes,info.Sha256,new[]{new LocalizationReplacement(entry.Id,entry.Text,"TEST EXIT")}));
            var d1=InstalledGameDependencies.Discover(media);Need(d1.Root==game,"Installation root from media");
            Need(d1.Languages.Select(x=>x.Name).SequenceEqual(new[]{"English","Synthetic"}),"Incomplete and ambiguous pairs excluded");
            Need(d1.Shared.Any(x=>DependencyDiscovery.Canonical(x)=="fonts.fchunk"&&Path.GetDirectoryName(x)==shared),"Nested media font discovery");
            Need(d1.Shared.Any(x=>DependencyDiscovery.Canonical(x)=="sfxsprite.fchunk")&&!d1.Shared.Any(x=>DependencyDiscovery.Canonical(x)=="sfxmisc.fchunk"),"Authenticated optional shader discovery");
            Need(!d1.Shared.Any(InstalledGameDependencies.IsLocalization),"Shared resources exclude localization");
            Need(InstalledGameDependencies.Preferred(d1.Languages,"Unknown")?.Name=="English"&&InstalledGameDependencies.Preferred(d1.Languages,"synthetic")?.Name=="Synthetic","Language preference and English default");
            var english=d1.Languages.Single(x=>x.Name=="English");var synthetic=d1.Languages.Single(x=>x.Name=="Synthetic");
            Need(InstalledGameDependencies.ReadLanguageCatalog(english)["236686"]=="EXIT"&&InstalledGameDependencies.ReadLanguageCatalog(synthetic)["236686"]=="TEST EXIT","Same ID independent across languages");
            bool rejected=false;try{InstalledGameDependencies.ValidateLanguage(new("Swapped",english.Global,english.Loc));}catch(InvalidDataException){rejected=true;}Need(rejected,"Swapped roles rejected");
            var menu=Package.Open(locate("GUI_FrontEnd(10).fchunk"));var set=new RenderDependencySet(menu,english.Files.Select(f=>Package.Open(f,true)));var raw=set.WithRawLocalizationIds();
            Need(set.ResolveText("ID:236686")=="EXIT"&&raw.ResolveText("ID:236686")=="ID:236686"&&raw.ResolveText("ID:4294967295")=="ID:4294967295"&&raw.ResolveText("Literal")=="Literal"&&set.ResolveText("ID:236686")=="EXIT","Raw view isolated, including unresolved references");
            Need(ReferenceEquals(raw.Fonts,set.Fonts)&&ReferenceEquals(raw.Textures,set.Textures),"Raw view preserves dependency assets");
            Need(InstalledGameDependencies.Discover(loose).Root==null,"Standalone path does not scan sibling installations");
            var explicitResult=InstalledGameDependencies.Discover(loose,game);Need(explicitResult.Root==game&&explicitResult.Languages.Length==2,"Explicit root supports copied GUI packages");
            File.Copy(l,Path.Combine(loose,"loc.sp"));File.Copy(g,Path.Combine(loose,"global.fchunk"));Need(InstalledGameDependencies.Discover(loose).Languages.Single().Name=="Local pair","Flat fixture compatibility");
            Need(InstalledGameDependencies.Preferred(new[]{synthetic with{Name="Other"},synthetic},null)==null,"Do not guess among multiple non-English languages");
            Console.WriteLine("PASS installed dependency and language-profile regression cases");
        }finally{Directory.Delete(scratch,true);}
    }
}
