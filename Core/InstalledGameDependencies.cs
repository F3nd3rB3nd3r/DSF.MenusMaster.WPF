namespace DSF.MenusMaster.Core;

public sealed record GameLanguageProfile(string Name,string Loc,string Global){
    public string[] Files=>new[]{Loc,Global};
}
public sealed record InstalledGameAssets(string? Root,string[] Shared,GameLanguageProfile[] Languages,string[] Diagnostics);

/// <summary>Bounded, installation-aware discovery. Never mix localization roles across language directories.</summary>
public static class InstalledGameDependencies {
    static readonly string[] SharedRoles={"fonts.fchunk","sfxsprite.fchunk","sfxmisc.fchunk","gui.sp"};
    static bool SafeDirectory(string path){try{return Directory.Exists(path)&&(File.GetAttributes(path)&FileAttributes.ReparsePoint)==0;}catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}}
    static string? Child(string dir,string name){
        if(!SafeDirectory(dir))return null;
        try{var dirs=new DirectoryInfo(dir).EnumerateDirectories().Take(513).ToArray();if(dirs.Length>512)return null;return dirs.Where(d=>d.Name.Equals(name,StringComparison.OrdinalIgnoreCase)&&SafeDirectory(d.FullName)).Select(d=>d.FullName).SingleOrDefault();}
        catch(IOException){return null;}catch(UnauthorizedAccessException){return null;}catch(InvalidOperationException){return null;}
    }
    public static bool IsLocalization(string path)=>DependencyDiscovery.Canonical(path) is "loc.sp" or "global.fchunk";
    public static GameLanguageProfile? Preferred(IEnumerable<GameLanguageProfile> profiles,string? preferred){
        var all=profiles.ToArray();return all.FirstOrDefault(x=>x.Name.Equals(preferred,StringComparison.OrdinalIgnoreCase))??all.FirstOrDefault(x=>x.Name.Equals("English",StringComparison.OrdinalIgnoreCase))??(all.Length==1?all[0]:null);
    }
    public static InstalledGameAssets Discover(string directory,string? explicitRoot=null){
        string start=Path.GetFullPath(directory);var notes=new List<string>();string? root=null;
        if(explicitRoot!=null){root=Path.GetFullPath(explicitRoot);if(!SafeDirectory(root))throw new DirectoryNotFoundException(root);if(Child(root,"Locale")==null)throw new InvalidDataException("Choose the installation directory containing Locale, not an individual language folder.");}
        else{
            DirectoryInfo? current=new DirectoryInfo(start);
            for(int i=0;i<5&&current!=null;i++,current=current.Parent){
                if(!SafeDirectory(current.FullName))break;
                if(Child(current.FullName,"Locale")!=null&&(Child(current.FullName,"media")!=null||File.Exists(Path.Combine(current.FullName,"Driver.exe")))){root=current.FullName;break;}
            }
        }
        var candidates=new List<string>();
        // Explicit installations take precedence over a copied package directory.
        if(explicitRoot==null)candidates.Add(start);
        if(root!=null){var media=Child(root,"media");if(media!=null)candidates.Add(media);candidates.Add(root);}
        if(explicitRoot!=null)candidates.Add(start);
        var scans=candidates.Distinct(StringComparer.OrdinalIgnoreCase).Where(SafeDirectory).Select(d=>(Dir:d,Result:DependencyDiscovery.Scan(d))).ToArray();
        var shared=new List<string>();var blocked=new HashSet<string>(StringComparer.Ordinal);
        foreach(string role in SharedRoles){
            foreach(var scan in scans){
                if(scan.Result.Truncated){notes.Add("Discovery truncated: "+scan.Dir);blocked.Add(role);break;}
                if(scan.Result.Ambiguous.ContainsKey(role)){notes.Add($"Ambiguous {role} in {scan.Dir}; select manually.");blocked.Add(role);break;}
                var f=scan.Result.Found.FirstOrDefault(x=>DependencyDiscovery.Canonical(x)==role);if(f==null)continue;
                shared.Add(f);break;
            }
        }
        // Missing roles may be under media subdirectories. Search only that known tree,
        // not arbitrary ancestors, drives or Locale. Never resolve a prior ambiguity by guessing.
        var missing=SharedRoles.Where(r=>!blocked.Contains(r)&&!shared.Any(x=>DependencyDiscovery.Canonical(x)==r)).ToArray();
        if(missing.Length>0&&root!=null&&Child(root,"media") is string mediaTree){
            var nested=DependencyDiscovery.Scan(mediaTree,true);
            foreach(var role in missing){
                if(nested.Truncated||nested.Ambiguous.ContainsKey(role)){notes.Add("Nested media discovery incomplete or ambiguous: "+role);continue;}
                var f=nested.Found.FirstOrDefault(x=>DependencyDiscovery.Canonical(x)==role);if(f!=null)shared.Add(f);
            }
        }
        foreach(var role in SharedRoles.Where(r=>!shared.Any(x=>DependencyDiscovery.Canonical(x)==r)))notes.Add("Not selected: "+role);
        var profiles=new List<GameLanguageProfile>();
        void Pair(string dir,string name){
            if(!SafeDirectory(dir))return;
            try{
                var files=new DirectoryInfo(dir).EnumerateFiles().Take(4097).ToArray();if(files.Length>4096){notes.Add("Directory entry budget: "+dir);return;}
                string[] Role(string role)=>files.Where(f=>(f.Attributes&FileAttributes.ReparsePoint)==0&&DependencyDiscovery.Canonical(f.Name)==role).Select(f=>f.FullName).ToArray();
                var loc=Role("loc.sp");var global=Role("global.fchunk");
                if(loc.Length==1&&global.Length==1)profiles.Add(new(name,loc[0],global[0]));
                else if(loc.Length+global.Length>0)notes.Add($"{name}: incomplete or ambiguous localization pair; skipped.");
            }catch(IOException ex){notes.Add(ex.Message);}catch(UnauthorizedAccessException ex){notes.Add(ex.Message);}
        }
        if(root!=null&&Child(root,"Locale") is string locale){
            try{
                var dirs=new DirectoryInfo(locale).EnumerateDirectories().Take(65).ToArray();
                if(dirs.Length>64)notes.Add("Language directory budget exceeded; automatic profiles not selected.");
                else foreach(var dir in dirs.OrderBy(d=>d.Name,StringComparer.OrdinalIgnoreCase))Pair(dir.FullName,dir.Name);
            }catch(IOException ex){notes.Add(ex.Message);}catch(UnauthorizedAccessException ex){notes.Add(ex.Message);}
        }
        if(root==null)Pair(start,"Local pair");
        var unique=profiles.GroupBy(p=>p.Name,StringComparer.OrdinalIgnoreCase).Where(g=>g.Count()==1).Select(g=>g.Single()).ToArray();
        if(unique.Length!=profiles.Count)notes.Add("Ambiguous language directory names skipped.");
        return new(root,shared.ToArray(),unique,notes.ToArray());
    }
    /// <summary>Validate both files as one candidate before publishing any dependency change.</summary>
    public static void ValidateLanguage(GameLanguageProfile profile)=>ReadLanguageCatalog(profile);
    public static IReadOnlyDictionary<string,string> ReadLanguageCatalog(GameLanguageProfile profile)=>ReadLanguageCatalog(Package.Open(profile.Loc,true),Package.Open(profile.Global,true),profile.Name);
    public static IReadOnlyDictionary<string,string> ReadLanguageCatalog(Package loc,Package global,string name){
        var a=loc.ReadDependencyCatalog();var b=global.ReadDependencyCatalog();
        if(a.Strings.Count==0||b.Strings.Count==0||a.Conflicts.Count>0||b.Conflicts.Count>0||a.Strings.Keys.Intersect(b.Strings.Keys,StringComparer.Ordinal).Any())throw new InvalidDataException("Invalid or conflicting localization pair: "+name);
        if(!loc.Directory.Any(e=>e.Parent==0&&e.Tag=="SSIC")||global.Directory.Any(e=>e.Parent==0&&e.Tag=="SSIC"))throw new InvalidDataException("Localization role mismatch: "+name);
        return a.Strings.Concat(b.Strings).ToDictionary(x=>x.Key,x=>x.Value,StringComparer.Ordinal);
    }
}
