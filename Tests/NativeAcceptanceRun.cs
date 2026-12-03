using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

// A strict aggregate runner. Failure in one independent suite must not conceal
// the other suite results. Diagnostic-only commands remain separate.
public sealed class NativeAcceptanceRun {
    public sealed record Result(string Name,string Status,long Milliseconds,string? Error);
    readonly List<(string Name,Action Run)> suites=new();
    public void Check(string name,Action run){
        if(string.IsNullOrWhiteSpace(name)||suites.Any(r=>r.Name==name))throw new InvalidOperationException("Invalid or duplicate acceptance suite "+name);
        suites.Add((name,run));
    }
    public int Finish(string? reportPath,IReadOnlyCollection<string>? selected=null,bool listOnly=false,bool aggregate=false,bool adOnly=false){
        var deferred=new HashSet<string>(StringComparer.Ordinal){"SDF 171 strict packet parity","SplitScreen SDF 171 bounded authoring"};
        var names=suites.Select(s=>s.Name).Where(n=>!adOnly||!deferred.Contains(n)).ToHashSet(StringComparer.Ordinal);
        if(names.Count==0||(selected!=null&&(selected.Count==0||selected.Distinct(StringComparer.Ordinal).Count()!=selected.Count||selected.Any(n=>!names.Contains(n))))){
            Console.Error.WriteLine("Empty, duplicate or unknown acceptance group selection. Use --acceptance-list.");return 2;
        }
        if(listOnly){foreach(var suite in suites.Where(s=>names.Contains(s.Name)))Console.WriteLine(suite.Name);return 0;}
        var chosen=selected==null?names:selected.ToHashSet(StringComparer.Ordinal);
        var results=suites.Select(s=>new Result(s.Name,chosen.Contains(s.Name)?"notRun":"notSelected",0,null)).ToList();
        var started=DateTimeOffset.UtcNow;
        string? path=reportPath==null?null:Path.GetFullPath(reportPath);
        void Snapshot(bool complete){
            if(path==null)return;
            int passed=results.Count(r=>r.Status=="passed"),failed=results.Count(r=>r.Status=="failed");
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
            try{
                File.WriteAllText(temp,JsonSerializer.Serialize(new{schema=2,scope="managed offline tests; not Windows UI/GPU or in-game certification",catalog=adOnly?"ad":aggregate?"aggregate":"subset",scopeVersion=adOnly?173:(int?)null,scopeRegistered=names.Count,scopePass=complete&&chosen.Count==names.Count&&passed==names.Count,version=typeof(NativeAcceptanceRun).Assembly.GetName().Version?.ToString(),startedUtc=started,utc=DateTimeOffset.UtcNow,complete,registered=suites.Count,selected=chosen.Count,passed,failed,fullPass=!adOnly&&aggregate&&complete&&chosen.Count==suites.Count&&passed==suites.Count,results},new JsonSerializerOptions{WriteIndented=true,PropertyNamingPolicy=JsonNamingPolicy.CamelCase}));
                File.Move(temp,path,true);
            }finally{if(File.Exists(temp))File.Delete(temp);}
        }
        Snapshot(false);
        for(int i=0;i<suites.Count;i++){
            var suite=suites[i];if(!chosen.Contains(suite.Name))continue;
            results[i]=new(suite.Name,"running",0,null);Snapshot(false);
            var watch=Stopwatch.StartNew();Console.WriteLine("\n=== "+suite.Name+" ===");
            try{suite.Run();results[i]=new(suite.Name,"passed",watch.ElapsedMilliseconds,null);}
            catch(Exception ex){results[i]=new(suite.Name,"failed",watch.ElapsedMilliseconds,ex.ToString());Console.Error.WriteLine($"FAIL {suite.Name}: {ex}");}
            Snapshot(false);
        }
        Snapshot(true);
        int ok=results.Count(r=>r.Status=="passed"),bad=results.Count(r=>r.Status=="failed");
        foreach(var result in results.Where(r=>r.Status!="notSelected"))Console.WriteLine($"{result.Status.ToUpperInvariant()} {result.Name} ({result.Milliseconds} ms)");
        Console.WriteLine($"Acceptance: {ok} passed, {bad} failed, {chosen.Count}/{suites.Count} selected groups. WPF/GPU and in-game validation are not included.");
        return bad==0&&ok==chosen.Count&&ok>0?0:1;
    }
    public static void CheckResources(string resources,string root,bool adOnly=false){
        using var doc=JsonDocument.Parse(File.ReadAllBytes(Path.Combine(root,"evidence","np5-required-resources.json")));
        var errors=new List<string>();int count=0;
        foreach(var r in doc.RootElement.GetProperty("files").EnumerateArray()){
            if(adOnly&&r.GetProperty("file").GetString()=="GUI_SplitScreen(4).fchunk")continue;
            string name=r.GetProperty("file").GetString()!,exact=Path.Combine(resources,name),canonical=Path.Combine(resources,Regex.Replace(name,@"\(\d+\)",""));
            // Mirror all existing fixture lookups; prefer exact upload filename over canonical.
            string path=File.Exists(exact)?exact:canonical;
            if(!File.Exists(path)){errors.Add("Missing: "+name+" (or "+Path.GetFileName(canonical)+")");continue;}
            using var stream=File.OpenRead(path);string hash=Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
            if(stream.Length!=r.GetProperty("bytes").GetInt64()||hash!=r.GetProperty("sha").GetString()){errors.Add("Wrong version: "+Path.GetFileName(path)+" SHA256 "+hash);continue;}
            count++;Console.WriteLine("PASS resource "+Path.GetFileName(path)+" "+hash);
        }
        if(errors.Count>0)throw new InvalidDataException(string.Join(Environment.NewLine,errors));
        if(count!=(adOnly?12:13))throw new InvalidDataException("Resource manifest coverage");
    }
}
