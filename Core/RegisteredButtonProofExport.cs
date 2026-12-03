using System.Text.Json;
namespace DSF.MenusMaster.Core;

public sealed partial class Package {
    /// <summary>Compile a standalone registered-button proof from the original, without modifying an open journal.
    /// A same-directory temporary file is moved without overwrite; existing destination files remain untouched.</summary>
    public ManagedJournalBuildResult ExportStandaloneRegisteredButtonProof(string stepJson,string output){
        Need(stepJson.Length<=1024*1024,"Transaction size limit");
        using var doc=JsonDocument.Parse(stepJson);var step=doc.RootElement;
        Need(step.ValueKind==JsonValueKind.Object&&step.EnumerateObject().Count()==1&&step.TryGetProperty("buttonProof",out _),"Standalone export requires exactly one registered button proof");
        var path=Path.GetFullPath(output);Need(string.Equals(Path.GetExtension(path),".fchunk",StringComparison.OrdinalIgnoreCase),"Proof output must be a separate FCHUNK path");
        if(File.Exists(path))throw new IOException("Output already exists; proof export will not overwrite it.");
        var result=AppendManagedJournal(stepJson);var temp=Path.Combine(Path.GetDirectoryName(path)!,".dsf-proof-"+Guid.NewGuid().ToString("N")+".tmp");bool created=false;
        try{using(var stream=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){created=true;stream.Write(result.Bytes);stream.Flush(true);}File.Move(temp,path,false);created=false;}
        finally{if(created)File.Delete(temp);}
        return result;
    }
}
