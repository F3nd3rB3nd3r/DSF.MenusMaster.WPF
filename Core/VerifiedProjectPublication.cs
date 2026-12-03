using System.Text;

namespace DSF.MenusMaster.Core;

/// <summary>Replay before publication; stage all outputs before touching their destinations.
/// Each replacement uses a same-directory rename/replace. A failed second replacement
/// rolls back completed replacements where possible. This is not a crash-atomic two-file commit.
/// The workspace is responsible for protecting its original and dependency paths.</summary>
public static class VerifiedProjectPublication {
    private sealed class Output(string path, byte[] bytes) {
        public string Path {get;}=path;
        public byte[] Bytes {get;}=bytes;
        public string Temp {get;}=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(path)!,".dsf-publish-"+Guid.NewGuid().ToString("N")+".tmp");
        public string Backup {get;}=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(path)!,".dsf-backup-"+Guid.NewGuid().ToString("N")+".bak");
        public bool Replaced, Published, Staged;
    }
    public static void Publish(Package source,string journal,byte[] expectedBytes,string? packagePath,string? journalPath){
        if(packagePath==null&&journalPath==null)throw new ArgumentException("No publication destinations.");
        var outputs=new List<Output>();
        void Add(string path,byte[] bytes){
            path=Path.GetFullPath(path);
            if(outputs.Any(o=>string.Equals(o.Path,path,StringComparison.OrdinalIgnoreCase)))throw new InvalidDataException("Publication paths must be distinct.");
            if(Directory.Exists(path)||!Directory.Exists(Path.GetDirectoryName(path)!))throw new IOException("Invalid publication destination: "+path);
            if(Package.IsCrossPackageDonorPath(journal,path))throw new InvalidDataException("Do not overwrite a journal donor.");
            outputs.Add(new Output(path,bytes));
        }
        var verified=source.ReplayProjectJournal(journal);
        if(!verified.Bytes.AsSpan().SequenceEqual(expectedBytes))throw new InvalidDataException("Package replay mismatch before publication.");
        if(packagePath!=null){if(!new[]{".fchunk",".sp"}.Contains(Path.GetExtension(packagePath),StringComparer.OrdinalIgnoreCase))throw new InvalidDataException("Expected FCHUNK or SP destination.");Add(packagePath,verified.Bytes);}
        if(journalPath!=null){if(!string.Equals(Path.GetExtension(journalPath),".json",StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Expected JSON journal destination.");Add(journalPath,new UTF8Encoding(false).GetBytes(journal));}
        try{
            foreach(var o in outputs){
                using(var stream=new FileStream(o.Temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){o.Staged=true;stream.Write(o.Bytes);stream.Flush(true);}
                if(!File.ReadAllBytes(o.Temp).AsSpan().SequenceEqual(o.Bytes))throw new IOException("Staged output verification failed: "+o.Path);
            }
            foreach(var o in outputs){
                if(File.Exists(o.Path)){File.Replace(o.Temp,o.Path,o.Backup);o.Replaced=true;}
                else File.Move(o.Temp,o.Path,false);
                o.Published=true;o.Staged=false;
            }
        }catch(Exception publicationError){
            var rollbackErrors=new List<Exception>();
            foreach(var o in outputs.AsEnumerable().Reverse().Where(o=>o.Published)){
                try{if(o.Replaced)File.Move(o.Backup,o.Path,true);else File.Delete(o.Path);o.Published=false;}
                catch(Exception rollbackError){rollbackErrors.Add(new IOException("Rollback failed for "+o.Path+"; recovery backup (if present): "+o.Backup,rollbackError));}
            }
            if(rollbackErrors.Count!=0)throw new AggregateException("Publication failed and rollback was incomplete.",new[]{publicationError}.Concat(rollbackErrors));
            throw;
        }finally{
            foreach(var o in outputs){if(o.Staged)TryDelete(o.Temp);}
        }
        // Do not remove recovery backups when publication or rollback threw.
        foreach(var o in outputs.Where(o=>o.Replaced))TryDelete(o.Backup);
    }
    private static void TryDelete(string path){try{File.Delete(path);}catch(IOException){}catch(UnauthorizedAccessException){}}
}
