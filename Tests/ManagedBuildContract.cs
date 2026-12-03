using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Buffers.Binary;
using System.Text;
using System.Text.RegularExpressions;

public static class ManagedBuildContract {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException(tag);}
    static readonly HashSet<string> ScriptExtensions=new(StringComparer.OrdinalIgnoreCase){".js",".mjs",".cjs",".jsx",".ts",".tsx",".html",".htm",".py",".pyc"};
    static readonly HashSet<string> DependencyFiles=new(StringComparer.OrdinalIgnoreCase){"package.json","package-lock.json","npm-shrinkwrap.json","yarn.lock","pnpm-lock.yaml","node.exe","node.dll","libnode.dll"};
    // Frozen offline research tools are not application or build dependencies.
    // Only the exact source path and content are exempt; publication stays script-free.
    static readonly Dictionary<string,string> OfflineTools=new(StringComparer.Ordinal){
        ["tools/audit_graph.py"]="2b88520e816949dd9987cf3d846f3f09b4b6983d35d90cbf223f26c85cbd6d90",
        ["tools/audit_resource_composition.py"]="b733a324978ea5e8f2f591b6d35ff27d46e679fab39109d6e8e760d7c151f46e",
        ["Research/MenusMasterStudio/audit_channel_values.py"]="798a48229eef32970a0ebb2c5e8f6e4d6a41e93ec04131fbdf9581158a326098",
        ["Research/MenusMasterStudio/recover_ad_channels.py"]="d071011d48c1f3ac56e53e1ab096719288c726317403193c609f29b37fea7486",
        ["Research/MenusMasterStudio/trace_ad.py"]="f668071b7d1e7597b26e289cc46bf0c9d0b9ee975e88718a491355fb0a93094c",
        ["Research/MenusMasterStudio/verify_v015.py"]="5a0670b920cdaad015274d927befa105bb1d655503f96c0268330eb3b191addc"
    };
    static void CheckFiles(string root,bool skipBuild){
        foreach(var file in Directory.EnumerateFiles(root,"*",SearchOption.AllDirectories)){
            var relative=Path.GetRelativePath(root,file);var parts=relative.Split(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar);
            if(skipBuild&&(parts[0]=="build"||parts[0]==".git"||parts.Take(parts.Length-1).Any(x=>x=="obj"||x=="bin")))continue;
            if(skipBuild&&OfflineTools.TryGetValue(relative.Replace('\\','/'),out var digest)){
                Need(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(file))).Equals(digest,StringComparison.OrdinalIgnoreCase),"Unexpected offline research tool content: "+relative);continue;
            }
            Need(!ScriptExtensions.Contains(Path.GetExtension(file))&&!DependencyFiles.Contains(Path.GetFileName(file))&&!parts.Any(x=>x.Equals("node_modules",StringComparison.OrdinalIgnoreCase)),"Unexpected script/runtime dependency: "+relative);
        }
    }
    public static void CheckSource(string root){
        string editor=Path.Combine(root,"Editor");
        Need(!Directory.Exists(Path.Combine(root,"Reference")),"Retired reference backend present; extract into a clean directory");
        foreach(string name in new[]{"MainWindow.xaml","MainWindow.xaml.cs","ReferenceWorker.cs"})Need(!File.Exists(Path.Combine(editor,name)),"Retired source present: "+name);
        CheckFiles(root,true);
        string startup=File.ReadAllText(Path.Combine(editor,"App.xaml.cs"));Need(startup.Contains("new ManagedWorkspace()")&&!startup.Contains("new MainWindow()")&&!startup.Contains("#if"),"Startup must directly instantiate the WPF workspace");
        string project=File.ReadAllText(Path.Combine(editor,"DSF.MenusMaster.Editor.csproj"));Need(!project.Contains("ManagedOnlyBuild")&&!project.Contains("../Reference")&&!project.Contains("WebView",StringComparison.OrdinalIgnoreCase),"Legacy build branch or web runtime present");
        foreach(string dir in new[]{"Core","Editor","Tests"})foreach(var file in Directory.EnumerateFiles(Path.Combine(root,dir),"*.cs",SearchOption.TopDirectoryOnly)){
            if(Path.GetFileName(file)=="ManagedBuildContract.cs")continue;
            string text=File.ReadAllText(file);Need(!Regex.IsMatch(text,@"\b(?:ProcessStartInfo|Process\.Start\s*\(|DSF_NODE|new\s+ReferenceWorker|worker\.RunAsync\s*\()"),"External worker invocation in "+Path.GetRelativePath(root,file));
        }
        // A successful compilation alone cannot detect an initializer that reads a
        // not-yet-initialized field in another partial declaration of Package.
        System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(typeof(DSF.MenusMaster.Core.Package).TypeHandle);
        Console.WriteLine("PASS Package static initialization");
        Console.WriteLine("PASS source dependency contract: single WPF startup, no script backend or executable worker calls");
    }
    public static string[] Required(string root){var cs=File.ReadAllText(Path.Combine(root,"Editor","D3DViewport.cs"));var cpp=File.ReadAllText(Path.Combine(root,"Native","renderer.cpp"));var imports=Regex.Matches(cs,@"\bstatic extern\s+\w+\s+(mm_\w+)\s*\(").Select(m=>m.Groups[1].Value).ToArray();var exports=Regex.Matches(cpp,@"^API\s+[^\n(]+?\b(mm_\w+)\s*\(",RegexOptions.Multiline).Select(m=>m.Groups[1].Value).ToHashSet(StringComparer.Ordinal);Need(imports.Length>=20&&imports.Distinct().Count()==imports.Length,"Native import set");var names=imports.Append("mm_abi_version").Distinct().OrderBy(n=>n,StringComparer.Ordinal).ToArray();foreach(var n in names)Need(exports.Contains(n),"Missing C++ export "+n);return names;}
    public static string[] Exports(byte[] b){
        void Bounds(long a,long n)=>Need(a>=0&&n>=0&&a<=b.LongLength-n,"Truncated PE");
        ushort U16(long a){Bounds(a,2);return BinaryPrimitives.ReadUInt16LittleEndian(b.AsSpan((int)a,2));}uint U32(long a){Bounds(a,4);return BinaryPrimitives.ReadUInt32LittleEndian(b.AsSpan((int)a,4));}
        Need(U16(0)==0x5a4d,"Not MZ");long pe=U32(0x3c);Need(U32(pe)==0x4550&&U16(pe+4)==0x8664&&(U16(pe+22)&0x2000)!=0,"Expected x64 PE DLL");int n=U16(pe+6),size=U16(pe+20);long opt=pe+24;Need(n>0&&n<=96&&size>=120&&U16(opt)==0x20b&&U32(opt+108)>0,"Invalid PE32+ optional header");Bounds(opt,size);var sections=new List<(uint Rva,uint RawSize,uint Raw)>();for(int i=0;i<n;i++){long a=opt+size+40L*i;Bounds(a,40);sections.Add((U32(a+12),U32(a+16),U32(a+20)));}
        long Off(uint rva,long len=1){foreach(var s in sections)if(rva>=s.Rva&&(long)rva-s.Rva<=s.RawSize-len){long a=s.Raw+(long)rva-s.Rva;Bounds(a,len);return a;}throw new InvalidDataException("RVA outside file-backed section");}
        uint er=U32(opt+112),es=U32(opt+116);Need(er!=0&&es>=40,"Missing export directory");long e=Off(er,40);uint nf=U32(e+20),nn=U32(e+24);Need(nn<=10000&&nf<=10000&&nn<=nf,"Export count bounds");long f=Off(U32(e+28),nf*4L),arr=Off(U32(e+32),nn*4L),ord=Off(U32(e+36),nn*2L);var names=new List<string>();for(int i=0;i<nn;i++){long p=Off(U32(arr+i*4L)),start=p;while(p<b.LongLength&&p-start<512&&b[(int)p]!=0)p++;Need(p<b.LongLength&&p-start<512,"Unterminated export name");ushort index=U16(ord+i*2L);Need(index<nf,"Invalid export ordinal");uint target=U32(f+index*4L);Need(target>0,"Null export target");string name=Encoding.ASCII.GetString(b,(int)start,(int)(p-start));if(name.StartsWith("mm_",StringComparison.Ordinal)){Need(!(target>=er&&(long)target<er+(long)es),"Forwarded renderer export");_=Off(target);}names.Add(name);}return names.ToArray();
    }
    public static void CheckPublished(string directory){var file=Path.Combine(directory,"DSF.MenusMaster.Editor.dll");using var stream=File.OpenRead(file);using var pe=new PEReader(stream);Need(pe.HasMetadata,"Managed assembly metadata missing");var md=pe.GetMetadataReader();var types=md.TypeDefinitions.Select(h=>md.GetString(md.GetTypeDefinition(h).Name)).ToHashSet(StringComparer.Ordinal);Need(types.Contains("ManagedWorkspace")&&types.Contains("ManagedAuthoringDialog")&&types.Contains("ManagedInspectorWindow")&&types.Contains("ManagedVisualMove")&&types.Contains("ManagedFramebufferWindow")&&!types.Contains("MainWindow")&&!types.Contains("ReferenceWorker"),"Published assembly contains legacy editor/worker or misses managed workspace");Need(!Directory.Exists(Path.Combine(directory,"Reference")),"Reference directory present");CheckFiles(directory,false);Console.WriteLine("PASS published managed-only type and file audit");}
    public static void Run(string root,string dll){CheckSource(root);var required=Required(root);var actual=Exports(File.ReadAllBytes(dll));Need(required.All(n=>actual.Contains(n)),"Missing renderer exports: "+string.Join(", ",required.Except(actual)));Console.WriteLine($"PASS managed PE ABI: {required.Length} required exports, {actual.Length} total");}
}
