namespace DSF.MenusMaster.Core;

public sealed partial class Package {
    /// <summary>Legacy DDS export requires all occurrences of the UID to be byte-identical, including local and dependency copies.</summary>
    public byte[] ReadReferencedDds(string uid,IEnumerable<Package> dependencies){
        Need(uid.Length==16&&uid.All(Uri.IsHexDigit),"Invalid texture UID");byte[]? result=null;
        foreach(var p in new[]{this}.Concat(dependencies))foreach(var t in p.Textures.Where(t=>string.Equals(t.Uid,uid,StringComparison.OrdinalIgnoreCase))){var bytes=p.ReadTexture(t);Need(result==null||result.AsSpan().SequenceEqual(bytes),"Conflicting texture UID in loaded packages");result=bytes;}
        return result??throw new InvalidDataException("Texture is not available in the loaded packages");
    }
}
