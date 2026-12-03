namespace DSF.MenusMaster.Core;

public sealed record PreviewDependencyStatistics(long PackageHits,long PackageParses,long SetHits,long SetBuilds,int RetainedPackages,long RetainedSourceBytes);
public sealed record PreviewDependencySnapshot(IReadOnlyList<Package> Packages,RenderDependencySet Dependencies);

/// <summary>One read-only preview dependency snapshot. Each request rereads and
/// compares file bytes (not timestamps or paths alone). Do not mutate returned
/// packages or dependency dictionaries; use the compiler's new parsed revision.
/// No GPU resources or on-disk files are owned here.</summary>
public sealed class PreviewDependencyCache {
    readonly object gate=new();
    const long SourceBudget=128L*1024*1024;
    const int PackageLimit=32;
    sealed record Metadata(Entry[] Directory,Texture[] Textures){
        public static Metadata Capture(Package p)=>new(p.Directory.ToArray(),p.Textures.ToArray());
        public bool Matches(Package p)=>p.Directory.SequenceEqual(Directory)&&p.Textures.SequenceEqual(Textures);
    }
    sealed record Retained(Package Main,Metadata MainMetadata,string[] Paths,Package[] Packages,Metadata[] Metadata,RenderDependencySet Set,long Bytes);
    Retained? retained;
    long packageHits,packageParses,setHits,setBuilds;
    public bool Enabled{get{lock(gate)return enabled;}set{lock(gate){enabled=value;if(!value)retained=null;}}}
    bool enabled=true;
    public void Clear(){lock(gate)retained=null;}
    public PreviewDependencyStatistics Statistics{get{lock(gate)return new(packageHits,packageParses,setHits,setBuilds,retained?.Packages.Length??0,retained?.Bytes??0);}}
    public PreviewDependencySnapshot Read(Package main,IEnumerable<string> paths){lock(gate){
        var names=paths.ToArray();if(names.Length>127)throw new InvalidDataException("Dependency count budget");
        var old=enabled?retained:null;var packages=new Package[names.Length];
        for(int i=0;i<names.Length;i++){
            Package? prior=old!=null&&i<old.Paths.Length&&StringComparer.Ordinal.Equals(names[i],old.Paths[i])&&old.Metadata[i].Matches(old.Packages[i])?old.Packages[i]:null;
            var p=Package.ReadMatchingDependency(names[i],prior);packages[i]=p;
            if(ReferenceEquals(prior,p))packageHits++;else packageParses++;
        }
        if(old!=null&&ReferenceEquals(old.Main,main)&&old.MainMetadata.Matches(main)&&names.SequenceEqual(old.Paths,StringComparer.Ordinal)&&packages.SequenceEqual(old.Packages)){
            setHits++;return new(Array.AsReadOnly(packages),old.Set);
        }
        var set=new RenderDependencySet(main,packages);setBuilds++;
        long bytes=main.Bytes+packages.Sum(p=>(long)p.Bytes);
        // Bypass retention for large inputs; correctness does not depend on fitting the cache.
        retained=enabled&&names.Length<=PackageLimit&&bytes<=SourceBudget?new(main,Metadata.Capture(main),names,packages,packages.Select(Metadata.Capture).ToArray(),set,bytes):null;
        return new(Array.AsReadOnly(packages),set);
    }}
}
