using System.Buffers.Binary;
using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class RenderPreparationCacheTests {
    static void Need(bool condition,string context){if(!condition)throw new InvalidDataException("v0.63.0: "+context);}
    static string Locate(string dir,string name){string p=Path.Combine(dir,name);return File.Exists(p)?p:Path.Combine(dir,Regex.Replace(name,@"\(\d+\)",""));}
    static byte[] Packet(StoredDrawAudit audit)=>JsonSerializer.SerializeToUtf8Bytes(audit);
    static void Equal(StoredDrawAudit a,StoredDrawAudit b,string tag)=>Need(Packet(a).AsSpan().SequenceEqual(Packet(b)),tag+" exact prepared audit (geometry, flags, order, omissions, shader inputs)");
    // Valid dependency-only CHNK with one unknown four-byte leaf. A payload
    // change preserves size and can preserve modification time.
    static byte[] Fixture(byte value){var bytes=new byte[36];"CHNK"u8.CopyTo(bytes);BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(4),36);BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(8),1);BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(12),3);"TEST"u8.CopyTo(bytes.AsSpan(16));BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(20),32);BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(28),4);bytes[32]=value;return bytes;}
    static void DependencyTests(Package main){
        string dir=Path.Combine(Path.GetTempPath(),"dsf-render-cache-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);
        try{
            string a=Path.Combine(dir,"a.sp"),b=Path.Combine(dir,"b.sp");var raw=Fixture(1);File.WriteAllBytes(a,raw);File.WriteAllBytes(b,Fixture(2));
            var parsed=Package.Parse(raw,true);raw[32]=9;Need(parsed.Sha256==Package.Open(a,true).Sha256,"caller-owned Parse bytes not aliased");
            var cache=new PreviewDependencyCache();var first=cache.Read(main,new[]{a,b});var second=cache.Read(main,new[]{a,b});
            Need(ReferenceEquals(first.Dependencies,second.Dependencies)&&ReferenceEquals(first.Packages[0],second.Packages[0])&&cache.Statistics.PackageParses==2&&cache.Statistics.PackageHits==2&&cache.Statistics.SetBuilds==1&&cache.Statistics.SetHits==1,"warm dependency reuse");
            var stamp=File.GetLastWriteTimeUtc(a);File.WriteAllBytes(a,Fixture(3));File.SetLastWriteTimeUtc(a,stamp);var changed=cache.Read(main,new[]{a,b});
            Need(!ReferenceEquals(second.Dependencies,changed.Dependencies)&&changed.Packages[0].Sha256!=second.Packages[0].Sha256&&ReferenceEquals(second.Packages[1],changed.Packages[1]),"same-size same-timestamp replacement detected");
            var reversed=cache.Read(main,new[]{b,a});Need(reversed.Packages[0].Sha256==changed.Packages[1].Sha256&&!ReferenceEquals(changed.Dependencies,reversed.Dependencies),"ordered dependency identities");
            var newMain=Package.Parse(Fixture(4),true);var revision=cache.Read(newMain,new[]{b,a});Need(!ReferenceEquals(reversed.Dependencies,revision.Dependencies),"new main revision invalidates merged set");
            var large=cache.Read(newMain,Enumerable.Repeat(a,33));Need(large.Packages.Count==33&&cache.Statistics.RetainedPackages==0,"retention count budget bypass");
            cache.Enabled=false;var cold1=cache.Read(main,new[]{a});var cold2=cache.Read(main,new[]{a});Need(!ReferenceEquals(cold1.Dependencies,cold2.Dependencies)&&!ReferenceEquals(cold1.Packages[0],cold2.Packages[0]),"dependency cache disabled");
            cache.Enabled=true;_=cache.Read(main,new[]{a});File.Delete(a);bool failed=false;try{_=cache.Read(main,new[]{a});}catch(IOException){failed=true;}Need(failed,"missing source must fail, not serve stale snapshot");cache.Clear();Need(cache.Statistics.RetainedPackages==0,"explicit dependency clear");
        }finally{Directory.Delete(dir,true);}
    }
    public static void Run(string resources,string root,bool adOnly=false){
        var path=Locate(resources,"GUI_FrontEnd(10).fchunk");var cold=Package.Open(path);var warm=Package.Open(path);
        Need(cold.Sha256=="f122dea701d468424bdb07a44262aed5c2da11f34ed1688b97418853be279d28"&&warm.Sha256==cold.Sha256,"retail FrontEnd identity");
        cold.RenderCachingEnabled=false;var names=new[]{"Fonts.fchunk","loc(2).sp","global(2).fchunk"}.Select(n=>Locate(resources,n)).ToArray();var deps=names.Select(n=>Package.Open(n,true)).ToArray();var coldDeps=new RenderDependencySet(cold,deps);var cache=new PreviewDependencyCache();var warmDeps=cache.Read(warm,names).Dependencies;
        const int sdf=20029472,video=5740332,chapter=5744440,scene=5934608;
        var stored=cold.PrepareStoredDrawAudit(sdf,video,dependencies:coldDeps);Need(stored.Draws.Any(d=>d.Texture==null&&d.Vertices.Length>6),"mesh-bearing fixture");
        var scheduled=cold.PrepareScheduledDrawAudit(sdf,chapter,dependencies:coldDeps,scene:scene,frame:40,layers:true,camera:true,captureObjectQuads:true,textScale:true);
        var next=cold.PrepareScheduledDrawAudit(sdf,chapter,dependencies:coldDeps,scene:scene,frame:41,layers:true,camera:true,captureObjectQuads:true,textScale:true);
        
        for(int i=0;i<2;i++)Equal(stored,warm.PrepareStoredDrawAudit(sdf,video,dependencies:warmDeps),"stored mesh pass "+i);
        Equal(scheduled,warm.PrepareScheduledDrawAudit(sdf,chapter,dependencies:warmDeps,scene:scene,frame:40,layers:true,camera:true,captureObjectQuads:true,textScale:true),"first sampled pose");
        var before=warm.ReadRenderCacheStatistics();
        Equal(next,warm.PrepareScheduledDrawAudit(sdf,chapter,dependencies:warmDeps,scene:scene,frame:41,layers:true,camera:true,captureObjectQuads:true,textScale:true),"different sampled frame");
        Equal(scheduled,warm.PrepareScheduledDrawAudit(sdf,chapter,dependencies:warmDeps,scene:scene,frame:40,layers:true,camera:true,captureObjectQuads:true,textScale:true),"revisited sampled frame");
        var after=warm.ReadRenderCacheStatistics();Need(after.GraphHits>0&&after.CatalogHits>0&&after.OrdinaryHits>0&&after.StencilHits>0&&after.MeshHits>0&&after.SceneHits>before.SceneHits&&after.SceneBuilds==before.SceneBuilds,"real cache hits without resampling stale poses");
        Need(after.RetainedMeshes<=256&&after.EstimatedMeshBytes<=16L*1024*1024,"mesh retention bounds");
        // Profile keys must include the sampling policy and the viewport stays fresh.
        Equal(cold.PrepareScheduledDrawAudit(sdf,chapter,1024,768,coldDeps,scene,40,camera:false),warm.PrepareScheduledDrawAudit(sdf,chapter,1024,768,warmDeps,scene,40,camera:false),"viewport / camera / text-scale change");
        var isolated=warm.ReadMeshCatalog().Values.Where(m=>m?.Supported==true).Select(m=>warm.ReadMesh(m!.Uid)).FirstOrDefault(m=>m!=null);Need(isolated!=null,"public mesh read fixture");isolated!.Vertices[0][0]=123456;
        Equal(stored,warm.PrepareStoredDrawAudit(sdf,video,dependencies:warmDeps),"public mesh mutation cannot poison private cache");
        var prior=warm.ReadRenderCacheStatistics();warm.ClearRenderCaches();Equal(stored,warm.PrepareStoredDrawAudit(sdf,video,dependencies:warmDeps),"explicit clear");Need(warm.ReadRenderCacheStatistics().GraphBuilds>prior.GraphBuilds,"graph rebuilt after clear");
        // Recovered and protected paths must retain their exact prior behavior.
        var oldPage=warm.Pages.Single(p=>p.Name=="ChallengeBrowser_OLD"&&p.Sdf==sdf);
        Equal(cold.PrepareCameraDrawAudit(sdf,oldPage.Offset,recoverStockOrder:true),warm.PrepareCameraDrawAudit(sdf,oldPage.Offset,recoverStockOrder:true),"opt-in stock camera recovery");
        if(!adOnly){var abPath=Locate(resources,"GUI_SplitScreen(4).fchunk");var ab=Package.Open(abPath);var abPage=ab.Pages.First(p=>p.Version==171);var abOn=ab.PrepareLegacySplitScreenAudit(abPage.Sdf,abPage.Offset);ab.RenderCachingEnabled=false;Equal(abOn,ab.PrepareLegacySplitScreenAudit(abPage.Sdf,abPage.Offset),"legacy SDF 171");}
        DependencyTests(warm);
        Console.WriteLine("PASS cached/uncached prepared audit parity, private cache isolation, profile keys, dependency invalidation and bounds");
        Console.WriteLine($"Warm cache counts: {JsonSerializer.Serialize(after)}");
    }
}
