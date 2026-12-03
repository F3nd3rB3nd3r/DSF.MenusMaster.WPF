namespace DSF.MenusMaster.Core;

public sealed partial class Package {
    // Candidate editor policy, not the native SetObjectResource sizing algorithm.
    // Derive geometry only from unambiguous positive native sizes of existing 2D
    // consumers of the destination resource, in the same serialized SDF.
    Page ProjectActionSprites(Page p,AdGraph g,RenderSchedule? schedule,SceneSample? sample,
        IReadOnlyDictionary<int,int> writes,Func<string,bool> hasTexture,List<string> diagnostics,
        out Dictionary<int,int> accepted){
        accepted=new();
        if(p.Version!=173||schedule==null)return p;
        var producers=schedule.Events.Where(e=>e.Drawing!=0).Select(e=>e.Offset).ToHashSet();
        var children=p.Objects.Where(o=>o.Parent.HasValue).Select(o=>o.Parent!.Value).ToHashSet();
        var ordinary=schedule.Events.Where(e=>e.Kind=="draw"&&e.Drawing==0&&e.Applied==0).Select(e=>e.Offset).ToHashSet();
        var donorSizes=new Dictionary<int,List<float[]>>();
        foreach(var donor in Pages.Where(q=>q.Sdf==p.Sdf&&q.Version==173).SelectMany(q=>q.Objects)){
            if(donor.Class!="CObjectSprite"||donor.NativeSize is not {Length:2} size||size.Any(v=>!float.IsFinite(v)||v<=0||v>16384)||RenderResource(g,donor.Offset+0xbc) is not int r)continue;
            if(!donorSizes.TryGetValue(r,out var sizes))donorSizes.Add(r,sizes=new());sizes.Add(size);
        }
        var objects=new List<MenuObject>(p.Objects.Count);
        foreach(var o in p.Objects){
            objects.Add(o);if(o.Class!="CObjectSprite"||!writes.TryGetValue(o.Offset,out int r))continue;
            void Reject(string reason)=>diagnostics.Add($"{o.Offset}:action 2D sprite resource retained original ({reason})");
            if(!ordinary.Contains(o.Offset)||producers.Contains(o.Offset)||children.Contains(o.Offset)||o.MaskBits!=0||g.Word(o.Offset+0xac)!=0||g.Word(o.Offset+0x6c)>5||!RenderProfile(g,o.Offset)||o.Pivot is not {Length:8}||o.Scale is not {Length:2}){Reject("outside normal leaf sprite profile");continue;}
            if(sample!=null&&(sample.Conflicts!=0||sample.Unresolved!=0||sample.Values.GetValueOrDefault(o.Offset)?.Keys.Any(k=>k is 2 or 3 or 34 or 35)==true)){Reject("scene geometry conflict");continue;}
            if(r<0||r>g.Size-0x60||g.Classes.GetValueOrDefault(r)!="CResSprite"||!donorSizes.TryGetValue(r,out var sizes)||sizes.Any(s=>!s.SequenceEqual(sizes[0]))){Reject("missing or conflicting destination geometry");continue;}
            int? im=RenderResource(g,r+0x2c);if(im is not int image||g.Classes.GetValueOrDefault(image)!="CResStillImage"||g.Ptr(image+0x10) is not int uid||uid>g.Size-8){Reject("destination image unresolved");continue;}
            string texture=Hex(g.Start+uid,8);var uv=RenderFloats(g,r+0x30,8);
            if(!hasTexture(texture)||uv==null||!ValidSpriteUv(uv.Select(v=>(float)v).ToArray())){Reject("destination texture or UV unresolved");continue;}
            objects[^1]=o with{NativeSize=(float[])sizes[0].Clone(),TextureUid=texture,ResourceClass="CResSprite"};
            accepted.Add(o.Offset,r);diagnostics.Add($"{o.Offset}:action 2D sprite destination geometry projected");
        }
        return p with{Objects=objects};
    }
}
