using System.IO;
using System.Windows;
using System.Windows.Controls;
using DSF.MenusMaster.Core;

namespace DSF.MenusMaster.Editor;

internal static class WorkspaceLanguageComparison {
    sealed record Catalog(string Name,IReadOnlyDictionary<string,string>? Values,string? Error);
    sealed record Row(string Language,string Translation,string Status);
    internal static async Task Show(Window owner,GameLanguageProfile[] profiles,IReadOnlyDictionary<string,string> active,uint? initial){
        var catalogs=await Task.Run(()=>{
            var list=new List<Catalog>{new("Active dependencies",active,null)};
            foreach(var profile in profiles){try{list.Add(new(profile.Name,InstalledGameDependencies.ReadLanguageCatalog(profile),null));}
                catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or InvalidDataException or System.Text.DecoderFallbackException){list.Add(new(profile.Name,null,ex.Message));}}
            return list.ToArray();
        });
        var w=new Window{Owner=owner,Title="Compare installed localization languages",Width=860,Height=510,MinWidth=500,MinHeight=300,WindowStartupLocation=WindowStartupLocation.CenterOwner};
        var dock=new DockPanel{Margin=new Thickness(12)};w.Content=dock;
        var header=new StackPanel();DockPanel.SetDock(header,Dock.Top);dock.Children.Add(header);
        header.Children.Add(new TextBlock{Text="Read-only comparison of one numeric ID across independent language pairs. Missing IDs are not replaced with another language.",TextWrapping=TextWrapping.Wrap});
        var query=new TextBox{Margin=new Thickness(0,8,0,8),Text=initial is uint id?StoredTextAuthoring.Reference(id):"ID:236686"};header.Children.Add(query);
        var grid=new DataGrid{AutoGenerateColumns=false,IsReadOnly=true,CanUserAddRows=false,CanUserDeleteRows=false,HeadersVisibility=DataGridHeadersVisibility.Column};
        grid.Columns.Add(new DataGridTextColumn{Header="Language",Binding=new System.Windows.Data.Binding(nameof(Row.Language)),Width=new DataGridLength(180)});
        grid.Columns.Add(new DataGridTextColumn{Header="Translation",Binding=new System.Windows.Data.Binding(nameof(Row.Translation)),Width=new DataGridLength(1,DataGridLengthUnitType.Star)});
        grid.Columns.Add(new DataGridTextColumn{Header="Status",Binding=new System.Windows.Data.Binding(nameof(Row.Status)),Width=new DataGridLength(200)});
        var close=new Button{Content="Close",IsCancel=true,HorizontalAlignment=HorizontalAlignment.Right};DockPanel.SetDock(close,Dock.Bottom);dock.Children.Add(close);dock.Children.Add(grid);
        void Refresh(){string value=query.Text.Trim();value=value.StartsWith("ID:",StringComparison.OrdinalIgnoreCase)?"ID:"+value[3..]:"ID:"+value;if(!StoredTextAuthoring.TryLocalizationId(value,out uint id)){grid.ItemsSource=Array.Empty<Row>();return;}string key=id.ToString(System.Globalization.CultureInfo.InvariantCulture);grid.ItemsSource=catalogs.Select(c=>c.Values==null?new Row(c.Name,"",c.Error??"Unavailable"):c.Values.TryGetValue(key,out var text)?new Row(c.Name,text,"Present"):new Row(c.Name,"","Missing ID")).ToArray();}
        query.TextChanged+=(_,_)=>Refresh();Refresh();w.ShowDialog();
    }
}
