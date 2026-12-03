using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class HierarchyReorderV760Tests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("v0.76.0: "+tag);}
    static string S(JsonElement e,string k)=>e.GetProperty(k).GetString()!;
    static int I(JsonElement e,string k)=>e.GetProperty(k).GetInt32();
    static int[] A(JsonElement e,string k)=>e.GetProperty(k).EnumerateArray().Select(q=>q.GetInt32()).ToArray();
    static void Reject(Action a,string tag){try{a();}catch(Exception e) when(e is InvalidDataException or InvalidOperationException or ArgumentException or KeyNotFoundException){return;}throw new InvalidDataException("Accepted "+tag);}
    static string Locate(string dir,string name){string p=Path.Combine(dir,name);return File.Exists(p)?p:Path.Combine(dir,Regex.Replace(name,@"\(\d+\)",""));}
    static string Step(int sdf,int page,int obj,string name,int index)=>JsonSerializer.Serialize(new{structural=new{pid=new{sdf,page},@object=obj,name,options=new{op="reorderHierarchyV760",index}}});
    public static void Run(string resources,string root){
        using var doc=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.76.0-ad-hierarchy-reorder-reference.json")));
        int roots=0,children=0,streamed=0;var files=new HashSet<string>();
        foreach(var r in doc.RootElement.GetProperty("witnesses").EnumerateArray()){
            string fn=S(r,"file"),name=S(r,"name");string path=Locate(resources,fn);var p=Package.Open(path);var bytes=File.ReadAllBytes(path);
            int sdf=I(r,"sdf"),page=I(r,"page"),obj=I(r,"object"),index=I(r,"index"),old=I(r,"oldIndex");int? parent=r.GetProperty("parent").ValueKind==JsonValueKind.Null?null:I(r,"parent");
            Need(p.IsAuthenticatedOriginal&&p.Sha256==S(r,"sourceSha"),"Authenticated stock witness");var info=p.InspectHierarchyReorderV760(sdf,page,obj,name);
            Need(info.Parent==parent&&info.Index==old&&info.Siblings.SequenceEqual(A(r,"oldOrder"))&&index<=info.MaxIndex,"Source sibling profile");
            Reject(()=>p.CompileHierarchyReorderV760(sdf,page,obj,name,old),"No-op reorder");Reject(()=>p.CompileHierarchyReorderV760(sdf,page,obj,name,-1),"Negative index");Reject(()=>p.CompileHierarchyReorderV760(sdf,page,obj,name,info.MaxIndex+1),"Out of range index");Reject(()=>p.CompileHierarchyReorderV760(sdf,page,obj,name+"_bad",index),"Stale source name");
            if(parent.HasValue){var terminal=p.Pages.Single(q=>q.Sdf==sdf&&q.Offset==page).Objects.Single(o=>o.Offset==info.Siblings[^1]);Reject(()=>p.InspectHierarchyReorderV760(sdf,page,terminal.Offset,terminal.Name),"Terminal child");children++;}else roots++;
            var direct=p.CompileHierarchyReorderV760(sdf,page,obj,name,index);var built=p.AppendManagedJournal(Step(sdf,page,obj,name,index));
            Need(direct.AsSpan().SequenceEqual(built.Bytes)&&built.Sha256==S(r,"outputSha")&&built.Bytes.Length==bytes.Length,"Independent output hash");
            int cursor=0;foreach(var change in r.GetProperty("changes").EnumerateArray().OrderBy(q=>I(q,"slot"))){int at=sdf+20+I(change,"slot");Need(at>=cursor&&built.Bytes.AsSpan(cursor,at-cursor).SequenceEqual(bytes.AsSpan(cursor,at-cursor)),"Unexpected changed span");Need(BitConverter.ToInt32(bytes,at)==I(change,"old")&&BitConverter.ToInt32(built.Bytes,at)==I(change,"new"),"Pointer witness");cursor=at+4;}Need(built.Bytes.AsSpan(cursor).SequenceEqual(bytes.AsSpan(cursor)),"Unexpected changed tail");
            var after=Package.Parse(built.Bytes);Need(after.InspectHierarchyReorderV760(sdf,page,obj,name).Siblings.SequenceEqual(A(r,"newOrder")),"Reparsed hierarchy order");
            Need(p.ReplayProjectJournal(built.Journal).Bytes.AsSpan().SequenceEqual(built.Bytes),"Journal replay");var reverted=p.AppendManagedJournal(Step(sdf,page,obj,name,old),built.Journal);Need(reverted.Bytes.AsSpan().SequenceEqual(bytes),"Exact reverse");
            // Exercise the named atomic dispatcher, not only raw address journals.
            if(files.Add(fn)){int block=p.Blocks.FindIndex(b=>b.Sdf==sdf);var pageName=S(r,"pageName");var pageRow=p.Pages.Single(q=>q.Sdf==sdf&&q.Offset==page);if(p.Pages.Count(q=>q.Sdf==sdf&&string.Equals(q.Name,pageName,StringComparison.OrdinalIgnoreCase))==1&&pageRow.Objects.Count(o=>string.Equals(o.Name,name,StringComparison.OrdinalIgnoreCase))==1){var named=JsonSerializer.Serialize(new{sequence=new[]{new{named=new{block,page=pageName,op="reorderHierarchyV760",@object=name,index}}}});Need(p.AppendManagedJournal(named).Bytes.AsSpan().SequenceEqual(built.Bytes),"Named atomic parity");}}
            if(fn.StartsWith("menusmaster",StringComparison.Ordinal))streamed++;Console.WriteLine("PASS AD sibling reorder "+fn+" / "+S(r,"pageName"));
        }
        Need(roots==6&&children==6&&streamed==2&&files.Count==6,"Witness inventory");
    }
}
