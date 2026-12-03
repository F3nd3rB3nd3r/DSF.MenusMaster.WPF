using System.Buffers.Binary;
namespace DSF.MenusMaster.Core;
/// <summary>Independent port of the Stage 81 base-position exporter. Not yet enabled in the desktop compiler.</summary>
public sealed partial class Package {
    private static readonly HashSet<string> OriginalHashes=new(StringComparer.Ordinal){
        "ccd5f0e459bf34260172916e2062d7479dde404e114e06359c53477e97e4e8b2",
        "f122dea701d468424bdb07a44262aed5c2da11f34ed1688b97418853be279d28",
        "8d33fcb803934b962b393e049ae1b65caa611e88ee57d883d4370f239f06e7a3",
        "77eb34d3c66acc9d240b00546dc797ab159bb86dc6f5104a31c695fe482cf3e9",
        "3be7fc3c08c85b607881e557f3a41e7c1756a4f9e72e597c36cd6285e08bf527",
        "8e2e8295345882f709a61345c7acac7ca8345525c3a1227f5c38404c1ef40786"
    };
    public byte[] CompileBasePosition(int sdf,int page,int obj,string name,float x,float y) {
        Need(CanCompile,"Authenticated original or replay-verified session required");
        Need(float.IsFinite(x)&&float.IsFinite(y)&&Math.Abs(x)<=32&&Math.Abs(y)<=32,"Position bounds");
        var p=Pages.Single(t=>t.Sdf==sdf&&t.Offset==page);var o=p.Objects.Single(t=>t.Offset==obj&&t.Name==name);
        Need(p.Version==173&&o.PrivatePosition&&o.PositionMatrix.HasValue&&o.Pivot is {Length:8},"Private AD matrix required");
        int a=checked(sdf+20+o.PositionMatrix!.Value);Extent(a,40);
        var pivot=o.Pivot!;uint old=U(a+36);Need((old==5||old==7)&&((old&2)!=0)==(pivot[6]==0&&pivot[7]==0),"Unexpected matrix flags");
        Need(U(a+28)==unchecked((uint)BitConverter.SingleToInt32Bits(pivot[6]))&&U(a+32)==unchecked((uint)BitConverter.SingleToInt32Bits(pivot[7])),"Stale source position");
        var copy=(byte[])data.Clone();
        BinaryPrimitives.WriteInt32LittleEndian(copy.AsSpan(a+28,4),BitConverter.SingleToInt32Bits(x));
        BinaryPrimitives.WriteInt32LittleEndian(copy.AsSpan(a+32,4),BitConverter.SingleToInt32Bits(y));
        BinaryPrimitives.WriteUInt32LittleEndian(copy.AsSpan(a+36,4),(old&~2u)|(x==0&&y==0?2u:0u));
        var check=Parse(copy);var after=check.Pages.Single(t=>t.Sdf==sdf&&t.Offset==page).Objects.Single(t=>t.Offset==obj&&t.Name==name);
        Need(check.Pages.Count==Pages.Count&&check.Blocks.Count==Blocks.Count&&after.Pivot is {Length:8}&&BitConverter.SingleToInt32Bits(after.Pivot[6])==BitConverter.SingleToInt32Bits(x)&&BitConverter.SingleToInt32Bits(after.Pivot[7])==BitConverter.SingleToInt32Bits(y),"Reparse mismatch");
        return copy;
    }
}
