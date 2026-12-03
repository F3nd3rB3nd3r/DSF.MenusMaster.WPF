using System.Text;
namespace DSF.MenusMaster.Core;

public sealed partial class Package {
    // Decode the stored resource, not the name of its consumer. Missing/conflicting
    // localized IDs intentionally remain unresolved. Never invoke game code.
    public IReadOnlyDictionary<int,ManagedActionText> ReadManagedActionTexts(ManagedActionCatalog catalog,RenderDependencySet dependencies){
        _=Pages.Single(p=>p.Sdf==catalog.Sdf&&p.Offset==catalog.Page&&p.Version==173&&p.Name==catalog.PageName);
        var g=new AdGraph(this,catalog.Sdf);var result=new Dictionary<int,ManagedActionText>();
        int[] c1={0x20ac,0x81,0x201a,0x192,0x201e,0x2026,0x2020,0x2021,0x2c6,0x2030,0x160,0x2039,0x152,0x8d,0x17d,0x8f,0x90,0x2018,0x2019,0x201c,0x201d,0x2022,0x2013,0x2014,0x2dc,0x2122,0x161,0x203a,0x153,0x9d,0x17e,0x178};
        foreach(var r in catalog.Resources.Where(r=>r.Class=="CResText")){
            Need(g.Classes.GetValueOrDefault(r.Node)=="IResNode"&&g.Ptr(r.Node+28)==r.Offset&&g.Classes.GetValueOrDefault(r.Offset)=="CResText"&&g.Name(RequiredPtr(g,r.Node+4))==r.Name,"Action text resource identity");
            if(result.ContainsKey(r.Offset))continue;
            try{int enc=g.Int(r.Offset+44),cap=g.Int(r.Offset+48);if(enc is not (0 or 1)||cap<1||cap>8192||g.Ptr(r.Offset+52) is not int at)continue;
                int stride=enc==1?2:1,limit=Math.Min(cap,(g.Size-at)/stride),n=0;
                while(n<limit&&(data[g.Start+at+n*stride]!=0||(enc==1&&data[g.Start+at+n*stride+1]!=0)))n++;
                if(n==limit)continue;
                string raw=enc==1?new UnicodeEncoding(false,false,true).GetString(data,g.Start+at,n*2):new string(data.AsSpan(g.Start+at,n).ToArray().Select(v=>(char)(v>=128&&v<=159?c1[v-128]:v)).ToArray());
                result.Add(r.Offset,new(r.Offset,raw,dependencies.ResolveText(raw)));
            }catch(InvalidDataException){}catch(DecoderFallbackException){}
        }return result;
    }
}
