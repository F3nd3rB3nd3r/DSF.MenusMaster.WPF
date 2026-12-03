using System.IO;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using DSF.MenusMaster.Core;

namespace DSF.MenusMaster.Editor;
internal static class ManagedBrowserWindow {
    internal static (string Json,int Index)? Choose(Window owner,string page){
        bool garage=page=="ItemBrowser";var w=new Window{Owner=owner,Title=$"Offline dynamic fixture — {page}",Width=720,Height=590,MinWidth=500,MinHeight=420,WindowStartupLocation=WindowStartupLocation.CenterOwner};var dock=new DockPanel{Margin=new Thickness(12)};w.Content=dock;
        var top=new StackPanel();DockPanel.SetDock(top,Dock.Top);dock.Children.Add(top);top.Children.Add(new TextBlock{Text="Read-only preview using explicit item state, original data lists, authenticated gui.sp artwork, and authored carousel timing. Add the retail gui.sp, Fonts.fchunk, loc.sp and global.fchunk first. This is not a save parser or native progression simulation.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,8)});
        var row=new WrapPanel();top.Children.Add(row);row.Children.Add(new TextBlock{Text="Selection (zero-based): ",VerticalAlignment=VerticalAlignment.Center});var index=new TextBox{Text="0",Width=64,Margin=new Thickness(0,0,8,0)};row.Children.Add(index);var example=new Button{Content="Load example",Padding=new Thickness(8,3,8,3)};row.Children.Add(example);
        top.Children.Add(new TextBlock{Text=garage?"JSON array: vehicle IDs or {id, state, new, price, title, detail}. Choose 1–20.":"JSON array: exact challenge names or {mission, state, new, price, title, detail}. Choose 1–20. Missing catalog prices require explicit values.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,8,0,8)});
        var bottom=new StackPanel();DockPanel.SetDock(bottom,Dock.Bottom);dock.Children.Add(bottom);var note=new TextBlock{TextWrapping=TextWrapping.Wrap};bottom.Children.Add(note);var open=new Button{Content="Preview explicit fixture",IsDefault=true,Padding=new Thickness(10,5,10,5)};bottom.Children.Add(open);var items=new TextBox{AcceptsReturn=true,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,FontFamily=new System.Windows.Media.FontFamily("Consolas")};dock.Children.Add(items);
        void Example(){items.Text=garage?"[\n  {\"id\":124,\"new\":true},\n  {\"id\":125,\"state\":\"owned\"},\n  {\"id\":126,\"state\":\"locked\"},\n  127\n]":"[\n  {\"mission\":\"DowntownSprint\",\"new\":true},\n  \"GoldenGateCircuit\",\n  {\"mission\":\"Offroad\",\"state\":\"locked\"},\n  \"FreewayFaceoff\"\n]";index.Text="0";note.Text="Example state is illustrative, not your actual game progress.";}example.Click+=(_,_)=>Example();Example();
        (string Json,int Index)? result=null;open.Click+=(_,_)=>{try{if(!int.TryParse(index.Text,NumberStyles.None,CultureInfo.InvariantCulture,out int i))throw new InvalidDataException("Invalid zero-based selection");using var d=System.Text.Json.JsonDocument.Parse(items.Text);if(d.RootElement.ValueKind!=System.Text.Json.JsonValueKind.Array)throw new InvalidDataException("Expected JSON array");ManagedBrowser.Window(d.RootElement.GetArrayLength(),i);result=(items.Text,i);w.DialogResult=true;}catch(Exception ex){note.Text=ex.Message;}};w.ShowDialog();return result;
    }
}
