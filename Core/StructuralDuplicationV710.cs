namespace DSF.MenusMaster.Core;

public sealed record StructuralDuplicationEligibility(int Object,string Name,string Class,int? Parent,bool Eligible,string? Blocker,GroupDuplicationPlan? Plan,bool? HistoricalEligible,string? HistoricalBlocker);
public sealed partial class Package {
    private static GroupDuplicationPlan DescribeDuplication(AdGraph g,Page p,int root,string name,bool expanded,Dictionary<int,StructuralHierarchyNode>? hierarchy=null,Dictionary<int,MenuObject>? objects=null){
        var plan=PlanGroup(g,p,root,name,out int depth,false,expanded,hierarchy,objects);
        Need(plan[0].Object.Pivot is {Length:8}&&plan[0].Object.Pivot!.All(float.IsFinite),"Private finite root position required");
        return new(p.Sdf,p.Offset,root,plan.Select(m=>m.Object.Offset).ToArray(),plan.Sum(m=>m.Alloc.Count),plan.Sum(m=>m.Scenes.Count),plan.Sum(m=>m.Render.Count),SummarizeGroupAnimation(g,plan),depth,plan[0].Object.Parent);
    }
    public GroupDuplicationPlan InspectStructuralDuplicationV710(int sdf,int page,int root,string name){
        var p=Pages.Single(t=>t.Sdf==sdf&&t.Offset==page&&t.Version==173);
        return DescribeDuplication(new AdGraph(this,sdf),p,root,name,true);
    }
    public byte[] CompileStructuralDuplicationV710(int sdf,int page,int root,string name,string newName,float x,float y)=>CompileGroupDuplicateCore(sdf,page,root,name,newName,x,y,false,true);
    // Exact read-only planner results for a selected page. No compatibility claim
    // for a candidate name, chosen position, package repack or native execution.
    public StructuralDuplicationEligibility[] ReadStructuralDuplicationEligibilityV710(int sdf,int page,bool compareHistorical=false){
        var p=Pages.Single(t=>t.Sdf==sdf&&t.Offset==page&&t.Version==173);var g=new AdGraph(this,sdf);var rows=new List<StructuralDuplicationEligibility>();var hierarchy=ReadStructuralHierarchy(p,g).ToDictionary(x=>x.Object);var objects=p.Objects.ToDictionary(x=>x.Offset);
        foreach(var o in p.Objects.OrderBy(o=>o.Offset)){
            GroupDuplicationPlan? plan=null;string? blocker=null,oldBlocker=null;bool? historical=null;
            try{plan=DescribeDuplication(g,p,o.Offset,o.Name,true,hierarchy,objects);}catch(InvalidDataException ex){blocker=ex.Message;}
            if(compareHistorical){try{_=DescribeDuplication(g,p,o.Offset,o.Name,false,hierarchy,objects);historical=true;}catch(InvalidDataException ex){historical=false;oldBlocker=ex.Message;}}
            rows.Add(new(o.Offset,o.Name,o.Class,o.Parent,plan!=null,blocker,plan,historical,oldBlocker));
        }return rows.ToArray();
    }
}
