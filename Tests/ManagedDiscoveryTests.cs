using DSF.MenusMaster.Core;

public static class ManagedDiscoveryTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException(tag);}
    public static void Run(string resources){string root=Path.Combine(Path.GetTempPath(),"DSFDiscoveryTests",Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);try{
        string[] names={"Fonts.fchunk","loc(2).sp","global(2).fchunk","SfxSprite(5).fchunk","SfxMisc(5).fchunk"};foreach(string name in names){var src=Path.Combine(resources,name);if(!File.Exists(src))src=Path.Combine(resources,System.Text.RegularExpressions.Regex.Replace(name,@"\(\d+\)",""));Need(File.Exists(src),"Missing dependency fixture "+name);File.Copy(src,Path.Combine(root,name));}
        var r=DependencyDiscovery.Scan(root);Need(r.Found.Length==5&&r.Ambiguous.Count==0&&r.Missing.Length==0&&r.ShaderDependency.ByPackage.Values.All(x=>x.Length==1),"Unique authenticated discovery");
        string sub=Path.Combine(root,"language");Directory.CreateDirectory(sub);File.Copy(Path.Combine(root,"loc(2).sp"),Path.Combine(sub,"LOC.sp"));var nonrecursive=DependencyDiscovery.Scan(root);Need(nonrecursive.Found.Length==5,"Nonrecursive discovery");var amb=DependencyDiscovery.Scan(root,true);Need(amb.Ambiguous["loc.sp"].Length==2&&amb.Found.Length==4&&!amb.Found.Any(p=>DependencyDiscovery.Canonical(p)=="loc.sp"),"Language ambiguity exclusion");
        File.WriteAllBytes(Path.Combine(sub,"SfxSprite.fchunk"),new byte[69632]);var unauth=DependencyDiscovery.Scan(root,true);Need(unauth.ShaderDependency.Authenticated.Length==1&&unauth.Optional["sfxsprite.fchunk"].Length==2,"Reject same-size unauthenticated shader");
        File.Copy(Path.Combine(root,"SfxSprite(5).fchunk"),Path.Combine(sub,"SfxSprite.fchunk"),true);var dupe=DependencyDiscovery.Scan(root,true);Need(dupe.Ambiguous["sfxsprite.fchunk"].Length==2&&!dupe.Found.Any(p=>DependencyDiscovery.Canonical(p)=="sfxsprite.fchunk"),"Reject duplicate authenticated shader");
        File.Delete(Path.Combine(root,"Fonts.fchunk"));var missing=DependencyDiscovery.Scan(root,true);Need(missing.Missing.Contains("fonts.fchunk"),"Missing required dependency");Need(DependencyDiscovery.Canonical(" LOC (12).SP")==" loc.sp","Suffix normalization");Console.WriteLine("PASS 7 managed dependency discovery cases");
    }finally{Directory.Delete(root,true);}}
}
