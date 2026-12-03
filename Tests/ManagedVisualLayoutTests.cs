using System.Text.Json;
using DSF.MenusMaster.Core;

public static class ManagedVisualLayoutTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException(tag);}
    static void Reject(Action f){try{f();}catch(InvalidDataException){return;}catch(ArgumentOutOfRangeException){return;}throw new InvalidDataException("Expected rejection");}
    public static void Run(string resources,string root){
        Need(LayoutInteraction.UniformScale(-2,.5f,1.25).SequenceEqual(new[]{-2.5f,.625f}),"Signed scale preserved");
        Reject(()=>LayoutInteraction.UniformScale(0,1,1.25));Reject(()=>LayoutInteraction.UniformScale(32,1,2));Reject(()=>LayoutInteraction.UniformScale(1,1,double.NaN));Reject(()=>LayoutInteraction.UniformScale(.0001f,1,.05));
        Need(LayoutInteraction.UniformRatio(40,30,20,15)==1.5,"Uniform resize handle");
        var expected=new Dictionary<string,(double,double)>{{"Left",(-100,0)},{"Center X",(440,0)},{"Right",(980,0)},{"Top",(0,-50)},{"Center Y",(0,260)},{"Bottom",(0,570)}};
        foreach(var (name,delta) in expected)Need(LayoutInteraction.Align(100,50,300,150,1280,720,name)==delta,"Alignment "+name);
        using var oracle=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","managed-visual-layout-oracle.json")));string? currentFile=null;Package? current=null;int count=0;
        foreach(var c in oracle.RootElement.GetProperty("scales").EnumerateArray()){
            string file=c.GetProperty("file").GetString()!;if(currentFile!=file){string path=Path.Combine(resources,file);if(!File.Exists(path))path=Path.Combine(resources,System.Text.RegularExpressions.Regex.Replace(file,@"\(\d+\)",""));current=Package.Open(path);currentFile=file;}
            var p=current!;Need(p.Sha256==c.GetProperty("sha").GetString(),"Scale source hash");int sdf=c.GetProperty("sdf").GetInt32(),page=c.GetProperty("page").GetInt32(),obj=c.GetProperty("object").GetInt32();string name=c.GetProperty("name").GetString()!;var scale=p.ManagedResizeScale(sdf,page,obj,c.GetProperty("ratio").GetDouble());Need(scale.SequenceEqual(c.GetProperty("expected").EnumerateArray().Select(e=>e.GetSingle())),"Scale ratio "+name);
            string step=JsonSerializer.Serialize(new{layout=new[]{new object[]{$"{sdf}:{page}:{obj}",new{sdf,page,@object=obj,name,scale,scene185=c.GetProperty("propagate").GetBoolean()}}}});var result=p.AppendManagedJournal(step);Need(result.Sha256==c.GetProperty("outputSha").GetString(),"Scale output hash "+name);Need(p.ReplayProjectJournal(result.Journal).Bytes.AsSpan().SequenceEqual(result.Bytes),"Scale replay "+name);count++;
        }
        using var alignOracle=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","managed-visual-align-oracle.json")));int aligns=0;
        foreach(var c in alignOracle.RootElement.GetProperty("cases").EnumerateArray()){
            string file=c.GetProperty("file").GetString()!;if(currentFile!=file){string path=Path.Combine(resources,file);if(!File.Exists(path))path=Path.Combine(resources,System.Text.RegularExpressions.Regex.Replace(file,@"\(\d+\)",""));current=Package.Open(path);currentFile=file;}
            var p=current!;Need(p.Sha256==c.GetProperty("sha").GetString(),"Alignment source hash");int sdf=c.GetProperty("sdf").GetInt32(),page=c.GetProperty("page").GetInt32(),obj=c.GetProperty("object").GetInt32();string name=c.GetProperty("name").GetString()!;var b=c.GetProperty("bounds").EnumerateArray().Select(e=>e.GetDouble()).ToArray();var delta=LayoutInteraction.Align(b[0],b[1],b[2],b[3],1280,720,c.GetProperty("alignment").GetString()!);Need(delta==(c.GetProperty("dx").GetDouble(),c.GetProperty("dy").GetDouble()),"Alignment delta "+name);
            var position=p.ManagedDragPosition(sdf,page,obj,delta.Item1,delta.Item2);var exp=c.GetProperty("expected").EnumerateArray().Select(e=>e.GetSingle()).ToArray();Need(position.Zip(exp).All(z=>Math.Abs(z.First-z.Second)<=.00005),"Alignment position "+name);
            // Hash the reference float32 values; actual managed numerical parity is checked separately above.
            string step=JsonSerializer.Serialize(new{layout=new[]{new object[]{$"{sdf}:{page}:{obj}",new{sdf,page,@object=obj,name,position=exp,scene185=false}}}});var result=p.AppendManagedJournal(step);Need(result.Sha256==c.GetProperty("outputSha").GetString(),"Alignment output hash "+name);Need(p.ReplayProjectJournal(result.Journal).Bytes.AsSpan().SequenceEqual(result.Bytes),"Alignment replay "+name);aligns++;
        }
        using var frames=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","framebuffer-comparison-oracle.json")));int frameCount=0;
        foreach(var c in frames.RootElement.GetProperty("cases").EnumerateArray()){
            var a=Convert.FromHexString(c.GetProperty("baseline").GetString()!);var b=Convert.FromHexString(c.GetProperty("candidate").GetString()!);var actual=FramebufferComparison.Compare(a,b,c.GetProperty("width").GetInt32(),c.GetProperty("height").GetInt32());var e=c.GetProperty("expected");int? N(string k)=>e.GetProperty(k).ValueKind==JsonValueKind.Null?null:e.GetProperty(k).GetInt32();
            Need(actual.ChangedPixels==N("changedPixels")&&actual.MaxChannelDelta==N("maxChannelDelta")&&Math.Abs(actual.MeanAbsoluteChannelDelta-e.GetProperty("meanAbsoluteChannelDelta").GetDouble())<1e-12&&actual.Left==N("left")&&actual.Top==N("top")&&actual.Right==N("right")&&actual.Bottom==N("bottom")&&actual.BaselineRgbSha256==e.GetProperty("baselineRgbSha256").GetString()&&actual.CandidateRgbSha256==e.GetProperty("candidateRgbSha256").GetString(),"Framebuffer comparison "+c.GetProperty("name").GetString());frameCount++;
        }
        Reject(()=>FramebufferComparison.Compare(new byte[4],new byte[3],1,1));Reject(()=>FramebufferComparison.Compare(new byte[4],new byte[4],0,1));
        Console.WriteLine($"PASS {count} scale journals, {aligns} alignment journals, 6 synthetic directions, scale math/rejections, {frameCount} synthetic framebuffer comparisons (no GPU or Node.js)");
    }
}
