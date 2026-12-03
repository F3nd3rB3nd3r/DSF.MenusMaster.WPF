using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace DSF.MenusMaster.Core;

public sealed record DependencyDiscoveryResult(string[] Found,Dictionary<string,string[]> Ambiguous,string[] Missing,DiscoveryShaderDependency ShaderDependency,Dictionary<string,string[]> Optional,int Visited,bool Truncated);
public sealed record DiscoveryShaderDependency(string[] Authenticated,Dictionary<string,string[]> ByPackage);

/// <summary>Bounded search of an explicitly chosen resource directory. Does not follow reparse points or select ambiguous language packages.</summary>
public static class DependencyDiscovery {
    static readonly string[] Required={"fonts.fchunk","loc.sp","global.fchunk"};
    static readonly string[] Optional={"gui.sp","eboard.sp","sfxsprite.fchunk","sfxmisc.fchunk"};
    public static string Canonical(string name)=>Regex.Replace(Path.GetFileName(name).ToLowerInvariant(),@"\s*\(\d+\)(?=\.[^.]+$)","");
    public static DependencyDiscoveryResult Scan(string root,bool recursive=false){
        string basePath=Path.GetFullPath(root);if(!System.IO.Directory.Exists(basePath))throw new DirectoryNotFoundException(basePath);
        var matches=Required.Concat(Optional).ToDictionary(n=>n,n=>new List<string>(),StringComparer.Ordinal);var queue=new Queue<(string Path,int Depth)>();queue.Enqueue((basePath,0));int visited=0,totalEntries=0;bool truncated=false;
        while(queue.Count>0){var (dir,depth)=queue.Dequeue();if(++visited>2048){truncated=true;break;}FileSystemInfo[] entries;try{entries=new DirectoryInfo(dir).EnumerateFileSystemInfos().Take(4097).ToArray();if(entries.Length>4096||(totalEntries+=entries.Length)>65536){truncated=true;break;}}catch(IOException){continue;}catch(UnauthorizedAccessException){continue;}
            foreach(var entry in entries.OrderBy(e=>e.Name,StringComparer.Ordinal)){FileAttributes attr;try{attr=entry.Attributes;}catch(IOException){continue;}catch(UnauthorizedAccessException){continue;}if((attr&FileAttributes.ReparsePoint)!=0)continue;string f=entry.FullName;if((attr&FileAttributes.Directory)!=0){if(recursive&&depth<8){if(queue.Count<4096)queue.Enqueue((f,depth+1));else truncated=true;}continue;}if(matches.TryGetValue(Canonical(entry.Name),out var list))list.Add(f);}
        }
        var found=new List<string>();var ambiguous=new Dictionary<string,string[]>();var missing=new List<string>();foreach(var name in Required){var rows=matches[name].ToArray();if(rows.Length==1&&!truncated)found.Add(rows[0]);else if(rows.Length>1)ambiguous[name]=rows;else missing.Add(name);}
        var authenticated=new Dictionary<string,string[]>();foreach(var (name,size,hash) in new[]{("sfxsprite.fchunk",69632,"1688e2c7865f7f5a399970b12340723413eea8fa51ea1f4a0249bb414265c651"),("sfxmisc.fchunk",5111808,"aec519cfabde5d625d4dfe4fe859021b7bbf6e1bcec427d21cc8a11a41621111")}){
            bool Verify(string f){try{using var stream=File.OpenRead(f);return stream.Length==size&&Convert.ToHexString(SHA256.HashData(stream)).Equals(hash,StringComparison.OrdinalIgnoreCase);}catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}}
            var rows=matches[name].Where(Verify).ToArray();authenticated[name]=rows;if(rows.Length==1&&!truncated)found.Add(rows[0]);else if(rows.Length>1)ambiguous[name]=rows;
        }
        // Browser artwork is optional and may be large. Only the exact audited retail image package is auto-selected.
        bool IsRetailGui(string f){try{using var stream=File.OpenRead(f);return stream.Length==79419392&&Convert.ToHexString(SHA256.HashData(stream)).Equals(ManagedBrowser.GuiSha,StringComparison.OrdinalIgnoreCase);}catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}}
        var gui=matches["gui.sp"].Where(IsRetailGui).ToArray();if(gui.Length==1&&!truncated)found.Add(gui[0]);else if(gui.Length>1)ambiguous["gui.sp"]=gui;
        return new(found.ToArray(),ambiguous,missing.ToArray(),new(authenticated["sfxsprite.fchunk"],authenticated),Optional.ToDictionary(n=>n,n=>matches[n].ToArray()),visited,truncated);
    }
}
