using System.Text.Json;
using DSF.MenusMaster.Core;

public static class ManagedTransformAuthoringTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException(tag);}
    static void Reject(Action run){try{run();}catch(InvalidDataException){return;}throw new InvalidDataException("Expected transform rejection");}
    static void Matrix(StoredTransform? t,JsonElement e,string tag){if(e.ValueKind==JsonValueKind.Null){Need(t==null,tag+" expected absent transform");return;}Need(t!=null,tag+" missing transform");var expected=e.EnumerateArray().Select(v=>v.GetDouble()).ToArray();Need(t!.World.Length==expected.Length&&t.World.Zip(expected).All(z=>Math.Abs(z.First-z.Second)<=Math.Max(.0003,Math.Abs(z.Second)*.000002)),tag+" world matrix");}
    public static void Run(string resources,string root){
        using var oracle=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","managed-transform-authoring-oracle.json")));var data=oracle.RootElement;string? file=null;Package? p=null;int count=0;var byFile=data.GetProperty("inventory").EnumerateArray().ToDictionary(v=>v.GetProperty("file").GetString()!);var inventories=new HashSet<string>();
        foreach(var c in data.GetProperty("cases").EnumerateArray()){
            string n=c.GetProperty("file").GetString()!;if(n!=file){string path=Path.Combine(resources,n);if(!File.Exists(path))path=Path.Combine(resources,System.Text.RegularExpressions.Regex.Replace(n,@"\(\d+\)",""));p=Package.Open(path);file=n;}
            var pkg=p!;Need(pkg.Sha256==c.GetProperty("sha").GetString(),"Transform original hash");var e=c.GetProperty("edit");int sdf=e.GetProperty("sdf").GetInt32(),page=e.GetProperty("page").GetInt32(),obj=e.GetProperty("object").GetInt32();string name=e.GetProperty("name").GetString()!;bool prop=e.GetProperty("propagate").GetBoolean();
            // Inventory for the bounded source profile, not a claim that every row can be propagated.
            if(inventories.Add(n)){var rows=pkg.ReadAllEditableTransforms2D().ToArray();int rotations=rows.Count(x=>x.RotationWritable),anchors=rows.Count(x=>x.AnchorWritable);var row=byFile[n];Need(rotations==row.GetProperty("rotation").GetInt32()&&anchors==row.GetProperty("anchor").GetInt32(),"Transform inventory "+n);}
            var info=pkg.ReadEditableTransforms2D(sdf,page).Single(t=>t.Object==obj);Need(info.RotationRadians==c.GetProperty("oldRotation").GetSingle(),"Original angle "+name);var rotation=e.TryGetProperty("rotation",out var rot)?rot.GetSingle():(float?)null;var anchor=e.TryGetProperty("anchor",out var a)?a.EnumerateArray().Select(v=>v.GetSingle()).ToArray():null;
            Need(rotation==null||info.RotationWritable,"Rotation profile "+name);Need(anchor==null||info.AnchorWritable,"Anchor profile "+name);
            Matrix(pkg.ReadStoredTransforms(sdf,page).SingleOrDefault(t=>t.Object==obj),c.GetProperty("beforeWorld"),name+" before");
            string step=JsonSerializer.Serialize(new{transform2D=e});var journal=pkg.AppendManagedJournal(step);Need(journal.Sha256==c.GetProperty("outputSha").GetString(),"Transform output hash "+name);Need(pkg.ReplayProjectJournal(journal.Journal).Bytes.AsSpan().SequenceEqual(journal.Bytes),"Transform replay "+name);
            var after=Package.Parse(journal.Bytes);var ai=after.ReadEditableTransforms2D(sdf,page).Single(t=>t.Object==obj);Need(rotation==null||ai.RotationRadians==rotation.Value,"Reparsed angle "+name);Need(anchor==null||ai.Anchor!.SequenceEqual(anchor),"Reparsed anchor "+name);
            Matrix(after.ReadStoredTransforms(sdf,page).SingleOrDefault(t=>t.Object==obj),c.GetProperty("afterWorld"),name+" after");
            Reject(()=>pkg.CompileTransform2D(sdf,page,obj,name,float.NaN,null,false));Reject(()=>pkg.CompileTransform2D(sdf,page,obj,name,33,null,false));Reject(()=>pkg.CompileTransform2D(sdf,page,obj,name,null,new[]{0f,33f},false));Reject(()=>pkg.CompileTransform2D(sdf,page,obj,name,null,null,false));Reject(()=>after.CompileTransform2D(sdf,page,obj,name,.125f,null,false));
            count++;
        }
        int rejects=0;foreach(var c in data.GetProperty("rejections").EnumerateArray()){
            string n=c.GetProperty("file").GetString()!;string path=Path.Combine(resources,n);if(!File.Exists(path))path=Path.Combine(resources,System.Text.RegularExpressions.Regex.Replace(n,@"\(\d+\)",""));var pkg=Package.Open(path);Need(pkg.Sha256==c.GetProperty("sha").GetString(),"Rejection source hash");int sdf=c.GetProperty("sdf").GetInt32(),page=c.GetProperty("page").GetInt32(),obj=c.GetProperty("object").GetInt32();string name=c.GetProperty("name").GetString()!;float rotation=c.GetProperty("rotation").GetSingle();
            Need(pkg.ReadEditableTransforms2D(sdf,page).Single(t=>t.Object==obj).RotationWritable,"Animated base edit eligibility");Reject(()=>pkg.CompileTransform2D(sdf,page,obj,name,rotation,null,true));Need(Package.Parse(pkg.CompileTransform2D(sdf,page,obj,name,rotation,null,false)).ReadEditableTransforms2D(sdf,page).Single(t=>t.Object==obj).RotationRadians==rotation,"Animated base-only edit");rejects++;
        }
        Need(rejects==3,"Animated rejection coverage");
        Need(count==24&&inventories.Count==6,"Transform case coverage");Console.WriteLine($"PASS {count} transform journals, reference matrices, 6 package inventories and invalid/unauthenticated edit rejections (no Node.js or GPU)");
    }
}
