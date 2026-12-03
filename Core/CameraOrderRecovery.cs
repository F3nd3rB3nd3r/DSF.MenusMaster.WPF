using System.Security.Cryptography;
namespace DSF.MenusMaster.Core;

// v0.62.0: exact original page, existing camera profile with two absent sprite references.
// This does not authorize appending missing references or using the 2D mesh renderer for CObject3D.
public sealed partial class Package {
    bool IsRecoveredCameraOrder(Page p,int zone,int camera,int[] order,int objectCount,int[] missing){
        if(Sha256!="f122dea701d468424bdb07a44262aed5c2da11f34ed1688b97418853be279d28"||p.Sdf!=20029472||p.Offset!=5743176||p.Name!="ChallengeBrowser_OLD"||zone!=5710544||camera!=3606256||objectCount!=511||order.Length!=508||!missing.SequenceEqual(new[]{5223728,5223996}))return false;
        using var buffer=new MemoryStream();using(var writer=new BinaryWriter(buffer,System.Text.Encoding.UTF8,true)){foreach(int id in order)writer.Write(id);}
        return Convert.ToHexString(SHA256.HashData(buffer.ToArray())).Equals("71d475b1499ca5d0f044e89bcfe1354459348cb6c6cb383c894269ebc01fd659",StringComparison.OrdinalIgnoreCase);
    }
}
