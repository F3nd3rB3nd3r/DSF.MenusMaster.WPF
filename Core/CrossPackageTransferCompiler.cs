using System.Text.Json;

namespace DSF.MenusMaster.Core;

public sealed partial class Package {
    // External dependency is explicit and hash-bound on every replay. The donor
    // is never written, and arbitrary modified or untrusted donor images are refused.
    private static Package OpenCrossPackageDonor(string path,string sha){
        Need(HashText(sha)&&OriginalHashes.Contains(sha),"Unrecognized donor package digest");
        Need(path.Length is >0 and <=1024&&Path.IsPathFullyQualified(path)&&(Path.GetExtension(path).Equals(".fchunk",StringComparison.OrdinalIgnoreCase)||Path.GetExtension(path).Equals(".sp",StringComparison.OrdinalIgnoreCase)),"Expected absolute donor package path");
        Need(File.Exists(path),"Donor package missing; restore the original at its journal path");
        var donor=Open(path);Need(donor.IsAuthenticatedOriginal&&donor.Sha256==sha,"Donor package authentication mismatch");return donor;
    }
    public static bool IsCrossPackageDonorPath(string journal,string path){
        string full=Path.GetFullPath(path);using var doc=JsonDocument.Parse(journal,new JsonDocumentOptions{MaxDepth=48});
        bool IsDonor(JsonElement step){
            if(TryGetCrossPackageDonorStep(step,out var op))return string.Equals(Path.GetFullPath(Str(op,"donorPath")),full,StringComparison.OrdinalIgnoreCase);
            return step.TryGetProperty("sequence",out var rows)&&rows.EnumerateArray().Any(IsDonor);
        }
        return doc.RootElement.GetProperty("steps").EnumerateArray().Any(row=>IsDonor(row.GetProperty("step")));
    }
    private static bool TryGetCrossPackageDonorStep(JsonElement step,out JsonElement fields){
        if(step.TryGetProperty("named",out fields)&&fields.TryGetProperty("op",out var op)&&
            op.GetString() is "crossPackageTransferV550" or "crossPackageMergeV552")return true;
        return step.TryGetProperty("crossPackageTransferV550",out fields)||step.TryGetProperty("crossPackageImportV551",out fields)||
            step.TryGetProperty("crossPackageMergeV552",out fields);
    }
    private void CheckExternalDonor(Package donor){Need(donor.IsAuthenticatedOriginal&&donor.Sha256!=Sha256,"Requires a distinct authenticated original donor");}
    public CrossSdfTransferPlan InspectCrossPackageTransfer(Package donor,int sourceSdf,int sourcePage,int root,string name,int destinationSdf,int destinationPage){
        CheckExternalDonor(donor);var source=donor.Pages.Single(p=>p.Sdf==sourceSdf&&p.Offset==sourcePage&&p.Version==173);var target=Pages.Single(p=>p.Sdf==destinationSdf&&p.Offset==destinationPage&&p.Version==173);
        var plan=PlanCrossSdf(donor,new AdGraph(donor,sourceSdf),new AdGraph(this,destinationSdf),source,target,root,name);
        return new(sourceSdf,sourcePage,root,destinationSdf,destinationPage,plan.Members.Length,plan.Members.Count(m=>m.Object.Class=="CObjectSprite"),plan.Members.Sum(m=>m.Scenes.Sum(s=>s.Tracks.Length)),plan.Resources.Count);
    }
    public byte[] CompileCrossPackageTransfer(Package donor,int sourceSdf,int sourcePage,int root,string name,int destinationSdf,int destinationPage,string newName){
        CheckExternalDonor(donor);return CompileCrossAddressSpace(donor,sourceSdf,sourcePage,root,name,destinationSdf,destinationPage,newName);
    }
    public byte[] CompileCrossPackageTransfer(string donorPath,string donorSha,int sourceSdf,int sourcePage,int root,string name,int destinationSdf,int destinationPage,string newName)=>CompileCrossPackageTransfer(OpenCrossPackageDonor(donorPath,donorSha),sourceSdf,sourcePage,root,name,destinationSdf,destinationPage,newName);
}
