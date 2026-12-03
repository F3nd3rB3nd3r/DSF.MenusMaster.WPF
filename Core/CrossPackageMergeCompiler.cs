namespace DSF.MenusMaster.Core;

public sealed partial class Package {
    // Resolve each distinct sprite dependency before invoking the existing full
    // hierarchy compiler. Each intermediate package is private to this operation.
    private (Package Ready,int Sdf) PrepareCrossPackageMergeV552(Package donor,int sourceSdf,int sourcePage,int root,string name,int destinationSdf,int destinationPage){
        Need(CanCompile,"Authenticated or replay-verified destination required");CheckExternalDonor(donor);
        var source=donor.Pages.Single(p=>p.Sdf==sourceSdf&&p.Offset==sourcePage&&p.Version==173);
        var src=new AdGraph(donor,sourceSdf);var hierarchy=ReadStructuralHierarchy(source,src).ToDictionary(h=>h.Object);var objects=source.Objects.ToDictionary(o=>o.Offset);
        Need(objects.TryGetValue(root,out var ro)&&ro.Parent==null&&ro.Name==name,"Exact root identity required");
        var visited=new HashSet<int>();var dependencies=new Dictionary<int,MenuObject>();
        void Walk(int a,int depth){
            Need(depth<=GroupMaxDepth&&visited.Count<GroupMaxMembers&&visited.Add(a)&&objects.ContainsKey(a)&&(objects[a].Class is "CObjectEmpty2D" or "CObjectSprite"),"Unsupported static hierarchy");
            var o=objects[a];var h=hierarchy[a];Need(h.Children.Length<=GroupMaxChildren,"Child bound");
            if(o.Class=="CObjectSprite")dependencies.TryAdd(RequiredPtr(src,a+0xbc),o);
            foreach(int q in h.Children)Walk(q,depth+1);
        }
        Walk(root,0);Need(dependencies.Count<=32,"Merge dependency limit (32 distinct sprites)");
        Package ready=this;int sdf=destinationSdf;
        foreach(var o in dependencies.Values){
            // Exact existing matches do not require the stricter missing-resource
            // allocation profile. Never recover from a conflicting existing name.
            var g=new AdGraph(ready,sdf);var target=ready.Pages.Single(p=>p.Sdf==sdf&&p.Offset==destinationPage&&p.Version==173);int menu=RequiredPtr(g,target.Offset+0xb8);
            string n=src.Name(RequiredPtr(src,RequiredPtr(src,o.Offset+0xbc)+4));
            var matches=g.Classes.Where(k=>k.Value=="IResNode"&&g.Name(RequiredPtr(g,k.Key+4)).Equals(n,StringComparison.OrdinalIgnoreCase)).Select(k=>k.Key).Take(2).ToArray();
            if(matches.Length!=0){Need(matches.Length==1&&g.Name(RequiredPtr(g,matches[0]+4))==n,"Conflicting existing sprite name");_=ready.MatchCrossSdfSprite(donor,src,g,source,o,menu);continue;}
            (ready,sdf)=ready.PrepareCrossPackageImportV551(donor,sourceSdf,sourcePage,o.Offset,o.Name,sdf,destinationPage,true);
        }
        return (ready,sdf);
    }
    public CrossSdfTransferPlan InspectCrossPackageMergeV552(Package donor,int sourceSdf,int sourcePage,int root,string name,int destinationSdf,int destinationPage){var (ready,sdf)=PrepareCrossPackageMergeV552(donor,sourceSdf,sourcePage,root,name,destinationSdf,destinationPage);return ready.InspectCrossPackageTransfer(donor,sourceSdf,sourcePage,root,name,sdf,destinationPage);}
    public byte[] CompileCrossPackageMergeV552(Package donor,int sourceSdf,int sourcePage,int root,string name,int destinationSdf,int destinationPage,string newName){var (ready,sdf)=PrepareCrossPackageMergeV552(donor,sourceSdf,sourcePage,root,name,destinationSdf,destinationPage);return ready.CompileCrossPackageTransfer(donor,sourceSdf,sourcePage,root,name,sdf,destinationPage,newName);}
    public byte[] CompileCrossPackageMergeV552(string donorPath,string donorSha,int sourceSdf,int sourcePage,int root,string name,int destinationSdf,int destinationPage,string newName)=>CompileCrossPackageMergeV552(OpenCrossPackageDonor(donorPath,donorSha),sourceSdf,sourcePage,root,name,destinationSdf,destinationPage,newName);
}
