using System.Security.Cryptography;
namespace DSF.MenusMaster.Core;

// v0.60.0: exact-stock experimental schedule recovery. Does not claim native mask lifetime.
public sealed record PartialScheduleResult(RenderSchedule Schedule,RenderScheduleEntry[] Suppressed,int RepeatedProducerOccurrences);
public sealed partial class Package {
    sealed record PartialScheduleProfile(string Sha,int Sdf,int Page,int Suppressed,int Repeated,string EventHash);
    static readonly PartialScheduleProfile[] PartialSchedules={
        new("ccd5f0e459bf34260172916e2062d7479dde404e114e06359c53477e97e4e8b2",5906464,4105020,2,0,"25fa4b4754bae6d3e4bd71b1cdff7723974c10b42ba14d6b825e38be73ceaa3b"),
        new("ccd5f0e459bf34260172916e2062d7479dde404e114e06359c53477e97e4e8b2",5906464,4105336,2,0,"b6325418ec050524bcd8c52f3e4a5009f8eb66473c0a3e8deafd77db411d7a07"),
        new("f122dea701d468424bdb07a44262aed5c2da11f34ed1688b97418853be279d28",20029472,5735592,1,0,"f1fab935ea6b3822def16dcb0be319c30506f1becb9e12fe8ebcb6ab9ad6255c"),
        new("8d33fcb803934b962b393e049ae1b65caa611e88ee57d883d4370f239f06e7a3",8441888,4103048,2,0,"b619c14a7d1a71954979ecdd127e7ced4fde5b7b830937cd1c0fd2deadf97615"),
        new("8d33fcb803934b962b393e049ae1b65caa611e88ee57d883d4370f239f06e7a3",8441888,4103364,2,0,"eee42698a9c639031e259cee47898268d8516d9c0de9f4361b6971dbf9d6b987"),
        new("8d33fcb803934b962b393e049ae1b65caa611e88ee57d883d4370f239f06e7a3",20705312,3657856,0,5,"5e12f24e53c197470187660da896004c254b0fe8fb311d2ca2e75e8130100b7a"),
        new("77eb34d3c66acc9d240b00546dc797ab159bb86dc6f5104a31c695fe482cf3e9",2949152,814252,1,0,"56ce3d928007e97a551508e69aeed450b4b7ab903371772f6f7734f30f490aa8"),
        new("3be7fc3c08c85b607881e557f3a41e7c1756a4f9e72e597c36cd6285e08bf527",7712800,4103048,2,0,"b619c14a7d1a71954979ecdd127e7ced4fde5b7b830937cd1c0fd2deadf97615"),
        new("3be7fc3c08c85b607881e557f3a41e7c1756a4f9e72e597c36cd6285e08bf527",7712800,4103364,2,0,"eee42698a9c639031e259cee47898268d8516d9c0de9f4361b6971dbf9d6b987"),
    };
    public PartialScheduleResult? ReadPartialRenderSchedule(int sdf,int page){
        var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page&&x.Version==173);
        return RecoverPartialSchedule(p,new AdGraph(this,sdf));
    }
    PartialScheduleResult? RecoverPartialSchedule(Page p,AdGraph g){
        var profile=PartialSchedules.SingleOrDefault(x=>x.Sha==Sha256&&x.Sdf==p.Sdf&&x.Page==p.Offset);
        if(profile==null)return null;
        var strict=ReadRenderSchedule(p,g);
        if(strict.Supported&&strict.Unmatched.Count==0)return null;
        var expanded=profile.Repeated>0?ReadRenderSchedule(p,g,true):strict;
        if(!expanded.Supported||expanded.Unmatched.Count!=profile.Suppressed||expanded.Events.Count-strict.Events.Count!=profile.Repeated)return null;
        var missing=expanded.Unmatched.ToArray();var skip=missing.Select(e=>e.Offset).ToHashSet();
        var events=expanded.Events.Where(e=>e.Kind!="draw"||!skip.Contains(e.Offset)).ToArray();
        if(expanded.Events.Count-events.Length!=missing.Length)return null;
        var candidate=expanded with{Events=events,Unmatched=Array.Empty<RenderScheduleEntry>()};
        if(PartialScheduleEventHash(candidate)!=profile.EventHash)return null;
        return new(candidate,missing,profile.Repeated);
    }
    public static string PartialScheduleEventHash(RenderSchedule schedule){
        using var buffer=new MemoryStream();using(var writer=new BinaryWriter(buffer,System.Text.Encoding.UTF8,true)){
            foreach(var e in schedule.Events){writer.Write(e.Offset);writer.Write(e.Drawing);writer.Write(e.Applied);writer.Write(e.Zone??-1);writer.Write(e.Kind=="camera"?1:0);}
        }
        return Convert.ToHexString(SHA256.HashData(buffer.ToArray())).ToLowerInvariant();
    }
}

public static class PartialStencilPreparation {
    // Schedule-level producer existence does not guarantee a packet survives visibility,
    // geometry, or texture checks. Never render an unresolved read unmasked. The caller
    // must isolate page-layer stencil state when composing these experimental packets.
    public static PreparedDraw[] KeepWithPreparedProducers(IReadOnlyList<PreparedDraw> draws,int page,out int[] suppressed){
        var kept=new List<PreparedDraw>();var skipped=new List<int>();int bits=0;
        foreach(var d in draws){
            if(d.Page!=page)throw new InvalidDataException("Partial stencil layer identity");
            if(d.Drawing!=0&&(!StencilShaderPolicy.IsBit(d.Drawing)||d.Applied!=0)||d.Applied!=0&&!StencilShaderPolicy.IsBit(d.Applied))throw new InvalidDataException("Partial stencil role");
            if(d.Vertices.Length==0){kept.Add(d);continue;}
            if(d.Applied!=0&&(bits&d.Applied)==0){skipped.Add(d.Object);continue;}
            if(d.Drawing!=0)bits|=d.Drawing;
            kept.Add(d);
        }
        suppressed=skipped.ToArray();return kept.ToArray();
    }
}
