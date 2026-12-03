using System.Text.Json;
using System.Security.Cryptography;
using DSF.MenusMaster.Core;

public static class ManagedInspectorTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException(tag);}
    static void Reject(Action f){try{f();}catch(InvalidDataException){return;}catch(InvalidOperationException){return;}throw new InvalidDataException("Expected rejection");}
    static string Str(JsonElement e,string k)=>e.GetProperty(k).GetString()!;
    static int I(JsonElement e,string k)=>e.GetProperty(k).GetInt32();
    static double D(JsonElement e,string k)=>e.GetProperty(k).GetDouble();
    public static void Run(string resources,string root){
        string? currentFile=null;Package? current=null;Package Load(string file){if(currentFile!=file){string path=Path.Combine(resources,file);if(!File.Exists(path))path=Path.Combine(resources,System.Text.RegularExpressions.Regex.Replace(file,@"\(\d+\)",""));current=Package.Open(path);currentFile=file;}return current!;}
        var history=new ManagedJournalHistory();Need(history.Current==null&&!history.CanRedo&&!history.CanUndo,"Initial history");history.Push("A");history.Push("B");Need(history.Target(-1)=="A"&&history.Current=="B","History target is nonmutating");history.Advance(-1);Need(history.CanRedo&&history.Target(1)=="B","Redo");history.Push("C");Need(!history.CanRedo&&history.Current=="C","Branch discards redo");history.Advance(-1);history.Advance(-1);Need(history.Current==null&&!history.CanUndo,"Undo to original");Reject(()=>history.Advance(-1));history.Reset();Need(!history.CanRedo&&!history.CanUndo,"History reset");
        Reject(()=>ManagedInspectorMath.InvertTranslation(1,2,2,4,1,1));Reject(()=>ManagedInspectorMath.InvertTranslation(double.NaN,0,0,1,1,1));var v=ManagedInspectorMath.InvertTranslation(2,-3,4,1,5,7);Need(Math.Abs(2*v.X-3*v.Y-5)<1e-10&&Math.Abs(4*v.X+v.Y-7)<1e-10,"Inverse translation");
        var bounds=ManagedInspectorMath.DrawBounds(new[]{new PreparedDraw(1,10,null,2,0,0,new[]{new PreparedVertex(2,3,0,0,0),new PreparedVertex(7,-1,0,0,0)},false),new PreparedDraw(1,10,null,2,0,0,new[]{new PreparedVertex(-5,9,0,0,0)},false),new PreparedDraw(1,11,null,2,0,0,new[]{new PreparedVertex(100,100,0,0,0)},false)},10);Need(bounds.Count==1&&bounds[0]==new ManagedObjectBounds(1,-5,-1,7,9),"Page-scoped draw bounds");
        using var oracle=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","managed-inspector-oracle.json")));int moves=0;foreach(var c in oracle.RootElement.GetProperty("cases").EnumerateArray()){var p=Load(Str(c,"file"));Need(p.Sha256==Str(c,"sha"),"Source hash");int sdf=I(c,"sdf"),page=I(c,"page"),obj=I(c,"object");var expected=c.GetProperty("expected").EnumerateArray().Select(e=>e.GetSingle()).ToArray();var actual=p.ManagedDragPosition(sdf,page,obj,D(c,"dx"),D(c,"dy"));Need(actual.Zip(expected).All(z=>Math.Abs(z.First-z.Second)<=.00005),"Managed drag math "+Str(c,"name"));var bytes=p.CompileBasePosition(sdf,page,obj,Str(c,"name"),expected[0],expected[1]);Need(Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant()==Str(c,"outputSha"),"Base position reference hash");moves++;Console.WriteLine("PASS drag "+Str(c,"file")+" / "+Str(c,"name"));}
        using var edits=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"Tests","fixtures","managed-inspector-edits.json")));int count=0;foreach(var c in edits.RootElement.EnumerateArray()){var p=Load(Str(c,"file"));var step=c.GetProperty("step");int sdf=I(c,"sdf"),page=I(c,"page");var type=Str(c,"kind");
            switch(type){case "numeric":case "comparison":Need(p.ReadEditableLogicAtoms(sdf,page).Any(a=>a.Record==Str(c,"record")&&a.Index==I(c,"index")),"Inspector atom eligibility");break;
            case "conditional":Need(p.ReadConditionalPageLinks(sdf,page).Any(a=>a.Record==Str(c,"record")&&a.Index==I(c,"index")&&a.Writable),"Inspector conditional eligibility");break;
            case "call":Need(p.ReadCompatibleLogicCalls(sdf,page,Str(c,"record")).Any(a=>a.Id==Str(c,"donor")),"Inspector call eligibility");break;
            case "key":case "insert":case "tcb":var curve=p.ReadPageAnimationCurves(sdf,page).Single(a=>a.Id==Str(c,"id"));if(type=="tcb")Need(p.ReadKeyTcb(sdf,page,curve.Id,I(c,"index")).Length==3,"TCB read");break;
            case "uv":Need(p.ReadSpriteResources(sdf,page).Any(a=>a.Resource==I(c,"resource")&&a.Writable),"Inspector resource eligibility");break;
            case "rebind":Need(p.ReadSpriteBindings(sdf,page).Any(a=>a.Source.Object==I(c,"object")&&a.Choices.Any(b=>b.Node==I(c,"node"))),"Inspector rebind eligibility");break;}
            var compiled=p.AppendManagedJournal(step.GetRawText());Need(compiled.Sha256==Str(c,"expectedSha"),"Inspector edit hash "+type);var replay=p.ReplayProjectJournal(compiled.Journal);Need(replay.Bytes.AsSpan().SequenceEqual(compiled.Bytes),"Inspector journal replay "+type);count++;Console.WriteLine("PASS inspector edit "+type);}
        Console.WriteLine($"PASS {moves} drag cases, {count} inspector transactions, history/math/bounds tests (no Node.js)");
    }
}
