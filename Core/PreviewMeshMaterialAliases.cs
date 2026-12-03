using System.Text;

namespace DSF.MenusMaster.Core;

// Preview-only equivalence, NOT permission to author a new material or execute
// additional GPU programs. Reconstruct the entire MACO from an authenticated
// stock donor using the exact fork format. No material state edits are ignored.
public sealed record PreviewMeshMaterialAlias(string Material,string Donor,string ResourceName);
public sealed partial class Package {
    public IReadOnlyList<PreviewMeshMaterialAlias> ReadPreviewMeshMaterialAliases()=>ReadPreviewMeshMaterialAliases(ReadMeshMaterialCandidates());
    private IReadOnlyList<PreviewMeshMaterialAlias> ReadPreviewMeshMaterialAliases(IReadOnlySet<string> stock){
        if(stock.Count==0)return Array.Empty<PreviewMeshMaterialAlias>();
        const string prefix=@"R:\Resources\MenusMaster\Meshes\",suffix=".matxml";
        var materials=ReadMaterialCatalog().GroupBy(m=>m.Uid,StringComparer.Ordinal).Where(g=>g.Count()==1).Select(g=>g.Single()).ToArray();
        var chunks=Directory.Where(e=>e.Tag=="MACO").ToDictionary(e=>e.Offset);
        var donors=materials.Where(m=>stock.Contains(m.Uid)).ToArray();var result=new List<PreviewMeshMaterialAlias>();
        foreach(var m in materials.Where(m=>!stock.Contains(m.Uid)&&m.Name.StartsWith(prefix,StringComparison.Ordinal)&&m.Name.EndsWith(suffix,StringComparison.Ordinal))){
            string name=m.Name[prefix.Length..^suffix.Length];
            if(name.Length is <1 or >80||name.Any(c=>c is not (>= 'A' and <= 'Z' or >= 'a' and <= 'z' or >= '0' and <= '9' or '_')))continue;
            var possible=donors.Where(d=>UidText(ForkUid(Convert.FromHexString(d.Uid),name,"material"))==m.Uid&&chunks[d.Offset].Parent==chunks[m.Offset].Parent).ToArray();
            if(possible.Length!=1)continue;var donor=possible[0];var entry=chunks[donor.Offset];var target=chunks[m.Offset];
            try{
                var original=data.AsSpan(entry.Offset,entry.Length).ToArray();var (rows,tail)=ReadTextureChunk(original,16,new[]{"MAHE","MATX","MARC"});
                if(rows.Count<3||rows[0].Tag!="MAHE"||rows[0].Body.Length!=16||rows[1].Tag!="MATX"||rows.Skip(2).Any(r=>r.Tag!="MARC")||!rows[0].Body.AsSpan(0,8).SequenceEqual(Convert.FromHexString(donor.Uid))||!PackTextureChunk(rows,tail,16).AsSpan().SequenceEqual(original))continue;
                Convert.FromHexString(m.Uid).CopyTo(rows[0].Body,0);rows[1]=rows[1] with{Body=Encoding.ASCII.GetBytes(m.Name)};
                var expected=PackTextureChunk(rows,tail,16);
                if(expected.AsSpan().SequenceEqual(data.AsSpan(target.Offset,target.Length)))result.Add(new(m.Uid,donor.Uid,name));
            }catch(InvalidDataException){/* unsupported layout remains fixed-function */}catch(OverflowException){/* malformed extent remains fixed-function */}
        }
        return result.OrderBy(x=>x.Material,StringComparer.Ordinal).ToArray();
    }
    private IReadOnlySet<string> ReadPreviewMeshMaterialCandidates(){var stock=ReadMeshMaterialCandidates();return stock.Concat(ReadPreviewMeshMaterialAliases(stock).Select(x=>x.Material)).ToHashSet(StringComparer.Ordinal);}
}
