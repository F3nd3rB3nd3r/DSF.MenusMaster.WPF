using System.Globalization;
namespace DSF.MenusMaster.Core;

/// <summary>Bounded stored label syntax. Numeric references preserve the native ID: representation;
/// dependency resolution is a separate concern from deterministic binary replay.</summary>
public static class StoredTextAuthoring {
    public static bool TryLocalizationId(string? text,out uint id){
        id=0;
        if(text==null||!text.StartsWith("ID:",StringComparison.Ordinal))return false;
        var digits=text.AsSpan(3);
        if(digits.Length is <1 or >10||!uint.TryParse(digits,NumberStyles.None,CultureInfo.InvariantCulture,out id))return false;
        return digits.SequenceEqual(id.ToString(CultureInfo.InvariantCulture).AsSpan());
    }
    public static bool IsSupported(string? text)=>text!=null&&text.Length is >=1 and <=512&&
        (text.StartsWith("ID:",StringComparison.Ordinal)?TryLocalizationId(text,out _):text.All(c=>c>=32&&c<=126));
    public static string Reference(uint id)=>"ID:"+id.ToString(CultureInfo.InvariantCulture);
}
