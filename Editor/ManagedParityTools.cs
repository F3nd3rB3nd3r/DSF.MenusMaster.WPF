using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using DSF.MenusMaster.Core;
using MenuPage=DSF.MenusMaster.Core.Page;

namespace DSF.MenusMaster.Editor;
internal static class ManagedParityTools {
    static Window Dialog(Window owner,string title,object content)=>new(){Owner=owner,Title=title,Width=850,Height=550,WindowStartupLocation=WindowStartupLocation.CenterOwner,Content=content};
    public sealed record CallbackRow(string Name,string Registry,string Address,string Min,string Max,string Entry);
    public static void ShowCatalog(Window owner){
        using var stream=typeof(ManagedParityTools).Assembly.GetManifestResourceStream("DSF.MenusMaster.Editor.NativeCatalog.json")??throw new InvalidDataException("Missing callback catalog");using var doc=JsonDocument.Parse(stream);
        string Hex(JsonElement e,string k)=>e.TryGetProperty(k,out var v)&&v.TryGetInt32(out int n)?$"0x{n:X8}":"—";
        string Text(JsonElement e,string k)=>e.TryGetProperty(k,out var v)?v.ToString():"—";
        var rows=doc.RootElement.EnumerateArray().Select(e=>new CallbackRow(Text(e,"name"),Hex(e,"registry"),Hex(e,"address"),Text(e,"min"),Text(e,"max"),Text(e,"entry"))).ToArray();
        var panel=new DockPanel{Margin=new Thickness(12)};var header=new StackPanel();header.Children.Add(new TextBlock{Text=$"Retail PC native callback registrations ({rows.Length} rows; duplicate names retained). Read-only, no execution."});var filter=new TextBox{Margin=new Thickness(0,6,0,6)};header.Children.Add(filter);DockPanel.SetDock(header,Dock.Top);panel.Children.Add(header);var table=new DataGrid{IsReadOnly=true,AutoGenerateColumns=true,ItemsSource=rows};panel.Children.Add(table);filter.TextChanged+=(_,_)=>table.ItemsSource=rows.Where(r=>r.Name.Contains(filter.Text,StringComparison.OrdinalIgnoreCase)||r.Address.Contains(filter.Text,StringComparison.OrdinalIgnoreCase)||r.Registry.Contains(filter.Text,StringComparison.OrdinalIgnoreCase)).ToArray();Dialog(owner,"Native callback catalog",panel).ShowDialog();
    }
    public static int? ChoosePending(Window owner,IReadOnlyList<string> steps){var panel=new DockPanel{Margin=new Thickness(12)};var header=new TextBlock{Text="Draft steps are already validated and visible in the working package. Remove a row to rebuild remaining steps; structural edits may require removing later rows first.",TextWrapping=TextWrapping.Wrap};DockPanel.SetDock(header,Dock.Top);panel.Children.Add(header);var button=new Button{Content="Remove selected step",Margin=new Thickness(0,6,0,0)};DockPanel.SetDock(button,Dock.Bottom);panel.Children.Add(button);var list=new ListBox{ItemsSource=steps.Select((s,i)=>$"{i+1}: {s}").ToArray(),HorizontalContentAlignment=HorizontalAlignment.Stretch};panel.Children.Add(list);var w=Dialog(owner,"Pending edits",panel);int? index=null;button.Click+=(_,_)=>{if(list.SelectedIndex>=0){index=list.SelectedIndex;w.DialogResult=true;}};w.ShowDialog();return index;}
    sealed record Destination(string Label,MenuPage Page){public override string ToString()=>Label;}
    public static MenuPage? ChooseDestination(Window owner,Package package,MenuPage page){
        var destinations=package.Pages.Where(p=>p.Sdf==page.Sdf&&p.Version==page.Version).GroupBy(p=>p.Name,StringComparer.OrdinalIgnoreCase).Where(g=>g.Count()==1).ToDictionary(g=>g.Key,g=>g.Single(),StringComparer.OrdinalIgnoreCase);
        var links=package.ReadDirectPageLinks(page.Sdf,page.Offset).Select(l=>(Label:l.Name,Name:l.Destination)).Concat(package.ReadConditionalPageLinks(page.Sdf,page.Offset).Select(l=>(Label:l.Record+":"+l.Index,Name:l.Destination)));
        var rows=links.Where(l=>destinations.ContainsKey(l.Name)).Select(l=>new Destination(l.Label+" → "+l.Name,destinations[l.Name])).ToArray();if(rows.Length==0)throw new InvalidDataException("No unambiguous same-SDF navigation destinations on this page.");
        var panel=new DockPanel{Margin=new Thickness(12)};var open=new Button{Content="Follow selected destination",Margin=new Thickness(0,6,0,0)};DockPanel.SetDock(open,Dock.Bottom);panel.Children.Add(open);var list=new ListBox{ItemsSource=rows,SelectedIndex=0};panel.Children.Add(list);var w=Dialog(owner,"Follow authored navigation (no game callback execution)",panel);MenuPage? result=null;open.Click+=(_,_)=>{if(list.SelectedItem is Destination row){result=row.Page;w.DialogResult=true;}};w.ShowDialog();return result;
    }
}
