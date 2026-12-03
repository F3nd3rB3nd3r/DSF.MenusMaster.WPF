using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using DSF.MenusMaster.Core;

namespace DSF.MenusMaster.Editor;

internal static class LocalizationPicker {
    sealed record Row(string Id,string Value){public string Label=>Id+" · "+Value.Replace('\r',' ').Replace('\n',' ');}
    public static string? Show(Window owner,RenderDependencySet set,string current,BitmapFont? font=null){
        var rows=set.Strings.Where(x=>!set.StringConflicts.Contains(x.Key)&&StoredTextAuthoring.TryLocalizationId("ID:"+x.Key,out _))
            .Select(x=>new Row(x.Key,x.Value)).OrderBy(x=>uint.Parse(x.Id,CultureInfo.InvariantCulture)).ToArray();
        var window=new Window{Owner=owner,Title="Choose existing localization resource",Width=760,Height=580,MinWidth=440,MinHeight=340,WindowStartupLocation=WindowStartupLocation.CenterOwner};
        var root=new DockPanel{Margin=new Thickness(12)};window.Content=root;
        var top=new StackPanel();DockPanel.SetDock(top,Dock.Top);root.Children.Add(top);
        top.Children.Add(new TextBlock{Text=$"{rows.Length:N0} resolved IDs · {set.StringConflicts.Count:N0} conflicting IDs excluded. Uses currently loaded dependencies, not all game languages.",TextWrapping=TextWrapping.Wrap});
        var search=new TextBox{Margin=new Thickness(0,8,0,4),ToolTip="Search numeric ID or translated text"};top.Children.Add(search);
        var count=new TextBlock();top.Children.Add(count);
        var footer=new StackPanel{Margin=new Thickness(0,8,0,0)};DockPanel.SetDock(footer,Dock.Bottom);root.Children.Add(footer);
        var value=new TextBox{IsReadOnly=true,TextWrapping=TextWrapping.Wrap,AcceptsReturn=true,MaxHeight=100,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};footer.Children.Add(value);var glyphNote=new TextBlock{TextWrapping=TextWrapping.Wrap};footer.Children.Add(glyphNote);
        var buttons=new WrapPanel{HorizontalAlignment=HorizontalAlignment.Right};footer.Children.Add(buttons);
        var use=new Button{Content="Use localization ID",IsEnabled=false,IsDefault=true,Margin=new Thickness(0,6,6,0)};buttons.Children.Add(use);buttons.Children.Add(new Button{Content="Cancel",IsCancel=true,Margin=new Thickness(0,6,0,0)});
        var list=new ListBox{DisplayMemberPath="Label"};VirtualizingPanel.SetIsVirtualizing(list,true);VirtualizingPanel.SetVirtualizationMode(list,VirtualizationMode.Recycling);root.Children.Add(list);
        string? result=null;
        void Filter(){var old=list.SelectedItem as Row;var q=search.Text.Trim();var filtered=rows.Where(r=>r.Id.Contains(q,StringComparison.OrdinalIgnoreCase)||r.Value.Contains(q,StringComparison.OrdinalIgnoreCase)).ToArray();list.ItemsSource=filtered;list.SelectedItem=filtered.Contains(old)?old:filtered.FirstOrDefault();count.Text=$"{filtered.Length:N0} matching";}
        list.SelectionChanged+=(_,_)=>{var r=list.SelectedItem as Row;value.Text=r?.Value??"";glyphNote.Text=r==null?"":font==null?"Selected-object font unavailable; glyph coverage not checked.":LocalizationFontCoverage.Describe(font,r.Value);use.IsEnabled=r!=null;};
        search.TextChanged+=(_,_)=>Filter();
        use.Click+=(_,_)=>{if(list.SelectedItem is Row r){result=StoredTextAuthoring.Reference(uint.Parse(r.Id,CultureInfo.InvariantCulture));window.DialogResult=true;}};
        Filter();if(StoredTextAuthoring.TryLocalizationId(current,out uint id)){var r=rows.FirstOrDefault(x=>x.Id==id.ToString(CultureInfo.InvariantCulture));if(r!=null){list.SelectedItem=r;list.ScrollIntoView(r);}}
        window.ShowDialog();return result;
    }
    public static BitmapFont? ObjectFont(Package package,RenderDependencySet set,int sdf,int page,int objectOffset){
        try{string? hash=package.ReadLocalizationFontHash(sdf,page,objectOffset);return hash!=null&&set.Fonts.TryGetValue(hash,out var f)?f.Font:null;}
        catch(Exception ex) when(ex is System.IO.InvalidDataException or InvalidOperationException or ArgumentException or KeyNotFoundException or OverflowException){return null;}
    }
    public static void CheckReference(string text,RenderDependencySet set){
        if(!StoredTextAuthoring.IsSupported(text))throw new System.IO.InvalidDataException("Enter printable ASCII or a canonical ID:<uint32> reference.");
        if(StoredTextAuthoring.TryLocalizationId(text,out uint id)&&!set.Strings.ContainsKey(id.ToString(CultureInfo.InvariantCulture)))throw new System.IO.InvalidDataException("Localization ID is missing or conflicting in loaded dependencies. Load the relevant localization package first.");
    }
}
