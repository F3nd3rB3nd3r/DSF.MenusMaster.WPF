using System.Globalization;
using System.Windows.Data;

namespace DSF.MenusMaster.Editor;

// Presentation only: keep full text in the source control and tooltip.
internal sealed class WorkspaceSingleLine : IValueConverter {
    public static WorkspaceSingleLine Instance { get; }=new();
    public object Convert(object value,Type targetType,object parameter,CultureInfo culture)=>
        value is string text?text.Replace("\r\n"," · ").Replace("\n"," · ").Replace("\r"," · "):string.Empty;
    public object ConvertBack(object value,Type targetType,object parameter,CultureInfo culture)=>throw new NotSupportedException();
}
