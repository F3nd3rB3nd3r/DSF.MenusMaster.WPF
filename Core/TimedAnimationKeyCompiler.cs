using System.Buffers.Binary;
namespace DSF.MenusMaster.Core;

public sealed partial class Package {
    // Separate operation preserves historical journal bytes. Only private
    // holders whose original timing already matches the endpoint profile move.
    public byte[] CompileTimedAnimationKeyV482(int sdf,int page,string id,int index,float frame,float value){
        Need(CanCompile,"Authenticated original or replay-verified session required");var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page&&x.Version==173);var g=new AdGraph(this,sdf);var r=ReadCurves(p,g,true).Single(x=>x.Id==id);
        Need(index>=0&&index<r.Keys.Count,"Invalid key index");bool endpoint=(index==0||index==r.Keys.Count-1)&&frame!=r.Keys[index].Frame;
        if(!endpoint)return CompileAnimationKey(sdf,page,id,index,frame,value);
        var proof=PlanGroupScene(g,r.Scene,r.Object).Tracks.Single(x=>x.Track==r.Track);int h=proof.Holder??throw new InvalidDataException("Private holder required");
        Need(r.Keys.Count>=2&&proof.Keys.SequenceEqual(r.Keys.Select(k=>k.Offset))&&SceneFloat(g,h+16)==r.Keys[^1].Frame-r.Keys[0].Frame&&SceneFloat(g,h+20)==r.Keys[0].Frame,"Unsupported holder endpoint timing profile");
        var output=CompileAnimationKey(sdf,page,id,index,frame,value);float first=index==0?frame:r.Keys[0].Frame,last=index==r.Keys.Count-1?frame:r.Keys[^1].Frame;
        BinaryPrimitives.WriteInt32LittleEndian(output.AsSpan(g.Start+h+16,4),BitConverter.SingleToInt32Bits(last-first));BinaryPrimitives.WriteInt32LittleEndian(output.AsSpan(g.Start+h+20,4),BitConverter.SingleToInt32Bits(first));
        var check=Parse(output);var cg=new AdGraph(check,sdf);var after=check.ReadCurves(check.Pages.Single(x=>x.Sdf==sdf&&x.Offset==page),cg,true).Single(x=>x.Id==id);Need(after.Keys[index].Frame==frame&&after.Keys[index].Value==value&&SceneFloat(cg,h+16)==last-first&&SceneFloat(cg,h+20)==first,"Timing reparse mismatch");return output;
    }
}
