using DSF.MenusMaster.Core;

public static class ManagedWorkspaceParityTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException(tag);}
    static MenuObject Obj(int id,int? parent)=>new(id,"CObjectEmpty2D",$"Object{id}",parent,0,0,0,null,null,false,false,null,null,null,null,null);
    public static void Run(string resources){
        var root=Obj(1,null);var child=Obj(2,1);var orphan=Obj(3,999);var cycleA=Obj(4,5);var cycleB=Obj(5,4);var duplicate=Obj(6,null);var duplicateChild=Obj(7,6);
        var map=ManagedWorkspaceSelection.ParentMap(new[]{root,child,orphan,cycleA,cycleB,duplicate,duplicate,duplicateChild});
        Need(map.Count==6&&map[1]==null&&map[2]==1&&map[3]==null&&map[4]==null&&map[5]==null&&!map.ContainsKey(6)&&map[7]==null,"Safe unique hierarchy");
        var p=new Page(10,20,173,"Test","","","",new(){root,child});var same=p with{Objects=new(){root}};
        Need(object.ReferenceEquals(ManagedWorkspaceSelection.FindPage(new[]{same},p),same),"Same page identity");
        Need(ManagedWorkspaceSelection.FindPage(new[]{p with{Name="Other"}},p)==null,"Reused offset identity");
        Need(ManagedWorkspaceSelection.FindPage(new[]{p with{Version=171}},p)==null,"Version mismatch");
        Need(ManagedWorkspaceSelection.FindPage(new[]{p,same},p)==null,"Ambiguous page identity");
        var bounds=new[]{new ManagedObjectBounds(1,0,0,100,100),new ManagedObjectBounds(2,10,10,20,20),new ManagedObjectBounds(3,15,15,15,20)};
        Need(ManagedWorkspaceSelection.HitBounds(bounds,15,15)==2&&ManagedWorkspaceSelection.HitBounds(bounds,50,50)==1&&ManagedWorkspaceSelection.HitBounds(bounds,101,101)==null&&ManagedWorkspaceSelection.HitBounds(bounds,double.NaN,10)==null,"Bounded object hit test");
        string path=Path.Combine(resources,"GUI_FrontEnd(10).fchunk");if(!File.Exists(path))path=Path.Combine(resources,"GUI_FrontEnd.fchunk");var package=Package.Open(path);
        var expected=package.ReadVerifiedFrontEndShaders();var actual=ManagedShaderProbeCatalog.Read(package,new[]{package});
        Need(expected.Count==4&&actual.Count==4&&actual.Select(s=>(s.EffectUid,s.Stage,s.Sha256)).SequenceEqual(expected.Select(s=>(s.EffectUid,s.Stage,s.Sha256))),"Legacy FrontEnd full probe and duplicate removal");
        var extras=System.IO.Directory.EnumerateFiles(resources).Where(f=>DependencyDiscovery.Canonical(f) is "sfxsprite.fchunk" or "sfxmisc.fchunk").Select(f=>Package.Open(f,true)).Where(p=>p.Sha256 is "1688e2c7865f7f5a399970b12340723413eea8fa51ea1f4a0249bb414265c651" or "aec519cfabde5d625d4dfe4fe859021b7bbf6e1bcec427d21cc8a11a41621111").ToArray();
        var legacy=expected.Concat(extras.SelectMany(x=>x.Sha256=="1688e2c7865f7f5a399970b12340723413eea8fa51ea1f4a0249bb414265c651"?x.ReadVerifiedSpriteShaders():x.ReadVerifiedMiscShaders())).Select(s=>(s.EffectUid,s.Stage,s.Sha256)).ToHashSet();
        Need(ManagedShaderProbeCatalog.Read(package,extras).Select(s=>(s.EffectUid,s.Stage,s.Sha256)).ToHashSet().SetEquals(legacy),"Available dependency probe parity");
        Console.WriteLine($"PASS hierarchy, page identity, bounds and {legacy.Count} authenticated shader stages ({extras.Length} optional dependencies)");
    }
}
