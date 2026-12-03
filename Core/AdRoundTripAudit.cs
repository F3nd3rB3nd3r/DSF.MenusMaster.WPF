namespace DSF.MenusMaster.Core;

public sealed partial class Package {
    /// <summary>Verify an authenticated AD ordinary container without any modification.
    /// Streamed SP containers remain outside the ordinary repacker profile.</summary>
    public int VerifyAdOrdinaryRepack(){
        Need(IsAuthenticatedOriginal&&Blocks.Count>0&&Blocks.All(b=>b.Version==173),"Authenticated AD package required");
        var (rows,tail)=ReadRepackChunk(data,true);
        Need(PackRepackChunk(rows,tail,true).AsSpan().SequenceEqual(data),"Outer no-op repack differs");
        int nested=0;
        foreach(var row in rows.Where(r=>r.Tag=="SDFF")){
            var (inner,innerTail)=ReadRepackChunk(row.Body,false);
            Need(PackRepackChunk(inner,innerTail,false).AsSpan().SequenceEqual(row.Body),"Nested no-op repack differs");
            nested++;
        }
        Need(nested==Blocks.Count,"Ordinary repack block inventory mismatch");return nested;
    }
}
