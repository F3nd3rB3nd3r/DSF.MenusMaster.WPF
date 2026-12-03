using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class HierarchyReparentV763Tests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("v0.76.3: "+tag);}
    static string S(JsonElement e,string k)=>e.GetProperty(k).GetString()!;
    static int I(JsonElement e,string k)=>e.GetProperty(k).GetInt32();
    static int[] A(JsonElement e,string k)=>e.GetProperty(k).EnumerateArray().Select(q=>q.GetInt32()).ToArray();
    static void Reject(Action a,string tag){try{a();}catch(Exception e) when(e is InvalidDataException or InvalidOperationException or ArgumentException or KeyNotFoundException){return;}throw new InvalidDataException("Accepted "+tag);}
    static string Locate(string dir,string name){string p=Path.Combine(dir,name);return File.Exists(p)?p:Path.Combine(dir,Regex.Replace(name,@"\(\d+\)",""));}
    static string Step(int sdf,int page,int obj,string name,int parent,int index)=>JsonSerializer.Serialize(new{structural=new{pid=new{sdf,page},@object=obj,name,options=new{op="reparentV763",parent,index}}});
    public static void Run(string resources,string root){
        using var doc=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.76.3-ad-balanced-reparent-reference.json")));
        int count=0,streamed=0,namedCount=0;var files=new HashSet<string>();var kinds=new HashSet<string>();
        foreach(var r in doc.RootElement.GetProperty("witnesses").EnumerateArray()){
            string fn=S(r,"file"),name=S(r,"name");string path=Locate(resources,fn);var p=Package.Open(path);var bytes=File.ReadAllBytes(path);
            int sdf=I(r,"sdf"),page=I(r,"page"),obj=I(r,"object"),parent=I(r,"parent"),oldParent=I(r,"oldParent"),index=I(r,"index"),old=I(r,"oldIndex");
            Need(p.IsAuthenticatedOriginal&&p.Sha256==S(r,"sourceSha"),"Authenticated stock witness");var info=p.InspectHierarchyReparentV763(sdf,page,obj,name);var target=info.Targets.Single(t=>t.Parent==parent);
            var members=A(r,"members");Need(members.Contains(obj)&&info.Targets.All(t=>!members.Contains(t.Parent)),"Subtree targets excluded");
            Need(info.Parent==oldParent&&info.Index==old&&target.Children.SequenceEqual(A(r,"oldDestinationOrder"))&&target.Indices.Contains(index),"Source and destination profile");
            Reject(()=>p.CompileHierarchyReparentV763(sdf,page,obj,name,oldParent,old),"Same parent");Reject(()=>p.CompileHierarchyReparentV763(sdf,page,obj,name,obj,0),"Self parenting");Reject(()=>p.CompileHierarchyReparentV763(sdf,page,obj,name,parent,-1),"Negative index");Reject(()=>p.CompileHierarchyReparentV763(sdf,page,obj,name,parent,target.Children.Length+1),"Out-of-range index");Reject(()=>p.CompileHierarchyReparentV763(sdf,page,obj,name+"_bad",parent,index),"Stale source name");
            foreach(int member in members.Where(q=>q!=obj).Take(1))Reject(()=>p.CompileHierarchyReparentV763(sdf,page,obj,name,member,0),"Descendant destination");
            var direct=p.CompileHierarchyReparentV763(sdf,page,obj,name,parent,index);var built=p.AppendManagedJournal(Step(sdf,page,obj,name,parent,index));
            Need(direct.AsSpan().SequenceEqual(built.Bytes)&&built.Sha256==S(r,"outputSha")&&built.Bytes.Length==bytes.Length,"Independent output hash");
            var changes=r.GetProperty("changes").EnumerateArray().Select(q=>(At:sdf+20+I(q,"slot"),Old:I(q,"old"),New:I(q,"new"))).ToList();var relocation=r.GetProperty("relocation");changes.Add((I(relocation,"fileOffset"),I(relocation,"old"),I(relocation,"new")));
            int cursor=0;foreach(var change in changes.OrderBy(q=>q.At)){int at=change.At;Need(at>=cursor&&built.Bytes.AsSpan(cursor,at-cursor).SequenceEqual(bytes.AsSpan(cursor,at-cursor)),"Unexpected changed span");Need(BitConverter.ToInt32(bytes,at)==change.Old&&BitConverter.ToInt32(built.Bytes,at)==change.New,"Pointer or relocation witness");cursor=at+4;}Need(built.Bytes.AsSpan(cursor).SequenceEqual(bytes.AsSpan(cursor)),"Unexpected changed tail");
            var after=Package.Parse(built.Bytes);var h=after.ReadStructuralHierarchy(sdf,page).ToDictionary(q=>q.Object);Need(h[oldParent].Children.SequenceEqual(A(r,"newSourceOrder"))&&h[parent].Children.SequenceEqual(A(r,"newDestinationOrder")),"Reparsed hierarchy order");
            var beforeHierarchy=p.ReadStructuralHierarchy(sdf,page).ToDictionary(q=>q.Object);Need(members.All(q=>h[q].Children.SequenceEqual(beforeHierarchy[q].Children)&&h[q].Node==beforeHierarchy[q].Node),"Subtree children and node identities");
            Need(p.ReplayProjectJournal(built.Journal).Bytes.AsSpan().SequenceEqual(built.Bytes),"Journal replay");var reverted=p.AppendManagedJournal(Step(sdf,page,obj,name,oldParent,old),built.Journal);Need(reverted.Bytes.AsSpan().SequenceEqual(bytes),"Exact reverse");
            int block=p.Blocks.FindIndex(b=>b.Sdf==sdf);string pageName=S(r,"pageName");var pageRow=p.Pages.Single(q=>q.Sdf==sdf&&q.Offset==page);string parentName=pageRow.Objects.Single(o=>o.Offset==parent).Name;
            if(p.Pages.Count(q=>q.Sdf==sdf&&string.Equals(q.Name,pageName,StringComparison.OrdinalIgnoreCase))==1&&pageRow.Objects.Count(o=>string.Equals(o.Name,name,StringComparison.OrdinalIgnoreCase))==1&&pageRow.Objects.Count(o=>string.Equals(o.Name,parentName,StringComparison.OrdinalIgnoreCase))==1){var named=JsonSerializer.Serialize(new{sequence=new[]{new{named=new{block,page=pageName,op="reparentV763",@object=name,parent=parentName,index}}}});Need(p.AppendManagedJournal(named).Bytes.AsSpan().SequenceEqual(built.Bytes),"Named atomic parity");namedCount++;}
            count++;files.Add(fn);kinds.Add(S(r,"kind"));if(fn.StartsWith("menusmaster",StringComparison.Ordinal))streamed++;Console.WriteLine("PASS AD balanced relocation reparent "+fn+" / "+pageName);
        }
        Need(count==19&&streamed==2&&files.Count==6&&kinds.Count==4&&namedCount>0,"Witness inventory");
    }
}
