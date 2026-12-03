using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using DSF.MenusMaster.Core;

namespace DSF.MenusMaster.Editor;

internal static class WorkspaceLocalizationManager {
    internal sealed record Catalog(string Path,LocalizationInspection Inspection){public string Role=>DependencyDiscovery.Canonical(Path);}
    internal sealed record Choice(string Action,Catalog? Source,uint? Id,string? Path=null);
    sealed record Row(Catalog Source,LocalizationEntry Entry,int Uses,bool Conflict){public string Label=>$"{Entry.Id} · {Source.Role} · {Entry.Text.Replace('\n',' ').Replace('\r',' ')}{(Conflict?" [CONFLICT]":"")} · {Uses} uses";}
    public static async Task<Catalog[]> Read(string[] paths)=>await Task.Run(()=>paths.Where(p=>DependencyDiscovery.Canonical(p) is "loc.sp" or "global.fchunk").Select(p=>new Catalog(p,Package.InspectLocalizationPackage(LocalizationPackageWindow.ReadBounded(p)))).ToArray());
    public static Choice? Choose(Window owner,Package package,Catalog[] catalogs,RenderDependencySet dependencies,MenuObject? selection,BitmapFont? font,uint? initialId){
        Choice? result=null;var refs=package.Pages.SelectMany(p=>p.Objects.Select(o=>(Page:p,Object:o))).Where(x=>StoredTextAuthoring.TryLocalizationId(x.Object.StoredText,out _)).ToLookup(x=>x.Object.StoredText![3..],StringComparer.Ordinal);
        var duplicateIds=catalogs.SelectMany(c=>c.Inspection.Entries).GroupBy(e=>e.Id).Where(g=>g.Count()>1).Select(g=>g.Key).ToHashSet();
        var rows=catalogs.SelectMany(c=>c.Inspection.Entries.Select(e=>new Row(c,e,refs[e.Id.ToString(System.Globalization.CultureInfo.InvariantCulture)].Count(),duplicateIds.Contains(e.Id)||dependencies.StringConflicts.Contains(e.Id.ToString(System.Globalization.CultureInfo.InvariantCulture))||!dependencies.Strings.TryGetValue(e.Id.ToString(System.Globalization.CultureInfo.InvariantCulture),out var resolved)||resolved!=e.Text))).OrderBy(r=>r.Entry.Id).ToArray();
        var w=new Window{Owner=owner,Title="Localization workspace · active package pair",Width=980,Height=690,MinWidth=650,MinHeight=450,WindowStartupLocation=WindowStartupLocation.CenterOwner};
        var root=new DockPanel{Margin=new Thickness(12)};w.Content=root;var top=new StackPanel();DockPanel.SetDock(top,Dock.Top);root.Children.Add(top);
        top.Children.Add(new TextBlock{Text="One active localization variant per role. Switch installed languages using the toolbar, or choose individual copies here. Exports are separate files and are not part of GUI undo/redo.",TextWrapping=TextWrapping.Wrap});
        foreach(string role in new[]{"loc.sp","global.fchunk"}){
            var cat=catalogs.SingleOrDefault(x=>x.Role==role);var line=new WrapPanel{Margin=new Thickness(0,4,0,0)};top.Children.Add(line);
            line.Children.Add(new TextBlock{Text=cat==null?role+" · missing":$"{role} · {cat.Path} · {cat.Inspection.Entries.Count:N0} IDs",TextWrapping=TextWrapping.Wrap,MaxWidth=650});
            var change=new Button{Content="Choose active copy…"};line.Children.Add(change);change.Click+=(_,_)=>{var dlg=new OpenFileDialog{Title="Choose active "+role,Filter="Localization package|*"+System.IO.Path.GetExtension(role)};if(dlg.ShowDialog(w)!=true)return;if(DependencyDiscovery.Canonical(dlg.FileName)!=role){MessageBox.Show(w,"Choose the canonical dependency name or a numbered copy (e.g. loc (1).sp).");return;}result=new("switch",cat,null,dlg.FileName);w.DialogResult=true;};
        }
        var search=new TextBox{Margin=new Thickness(0,8,0,4),ToolTip="Search IDs, translations or package role"};top.Children.Add(search);var count=new TextBlock();top.Children.Add(count);
        var footer=new StackPanel{Margin=new Thickness(0,8,0,0)};DockPanel.SetDock(footer,Dock.Bottom);root.Children.Add(footer);var value=new TextBox{IsReadOnly=true,TextWrapping=TextWrapping.Wrap,AcceptsReturn=true,MaxHeight=85,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};footer.Children.Add(value);var detail=new TextBlock{TextWrapping=TextWrapping.Wrap};footer.Children.Add(detail);
        var actions=new WrapPanel();footer.Children.Add(actions);var edit=new Button{Content="Edit source / add ID…",IsEnabled=false};var use=new Button{Content="Assign ID to selected text…",IsEnabled=false};actions.Children.Add(edit);actions.Children.Add(use);var compare=new Button{Content="Compare languages…"};actions.Children.Add(compare);actions.Children.Add(new Button{Content="Close",IsCancel=true});
        var list=new ListBox{DisplayMemberPath="Label"};VirtualizingPanel.SetIsVirtualizing(list,true);VirtualizingPanel.SetVirtualizationMode(list,VirtualizationMode.Recycling);root.Children.Add(list);compare.Click+=(_,_)=>{result=new("compare",null,(list.SelectedItem as Row)?.Entry.Id);w.DialogResult=true;};
        void Filter(uint? keep=null){var old=keep??(list.SelectedItem as Row)?.Entry.Id;var q=search.Text.Trim();if(q.StartsWith("ID:",StringComparison.OrdinalIgnoreCase))q=q[3..];var matches=rows.Where(r=>r.Entry.Id.ToString().Contains(q,StringComparison.Ordinal)||r.Entry.Text.Contains(q,StringComparison.OrdinalIgnoreCase)||r.Source.Role.Contains(q,StringComparison.OrdinalIgnoreCase)).ToArray();list.ItemsSource=matches;list.SelectedItem=matches.FirstOrDefault(r=>r.Entry.Id==old)??matches.FirstOrDefault();count.Text=$"{matches.Length:N0} / {rows.Length:N0} entries · {rows.Where(r=>r.Conflict).Select(r=>r.Entry.Id).Distinct().Count()} catalog conflicts";}
        list.SelectionChanged+=(_,_)=>{var r=list.SelectedItem as Row;value.Text=r?.Entry.Text??"";edit.IsEnabled=r!=null;use.IsEnabled=r!=null&&!r.Conflict&&selection is {Class:"CObjectText",ResourceClass:"CResText"};if(r==null){detail.Text="No entry selected.";return;}var table=r.Source.Inspection.Tables.Single(t=>t.Offset==r.Entry.TableOffset);var names=refs[r.Entry.Id.ToString(System.Globalization.CultureInfo.InvariantCulture)].Take(8).Select(x=>x.Page.Name+" / "+x.Object.Name);detail.Text=$"SLRR 0x{table.Offset:X} · {table.GrowthBytes:N0} bytes pool growth budget · {r.Uses} stored references (not runtime callbacks)\n"+string.Join("; ",names)+"\n"+(font==null?"Selected-object font unavailable.":LocalizationFontCoverage.Describe(font,r.Entry.Text));};
        edit.Click+=(_,_)=>{if(list.SelectedItem is Row r){result=new("edit",r.Source,r.Entry.Id);w.DialogResult=true;}};
        use.Click+=(_,_)=>{if(list.SelectedItem is Row r&&!r.Conflict){result=new("assign",r.Source,r.Entry.Id);w.DialogResult=true;}};
        search.TextChanged+=(_,_)=>Filter();Filter(initialId);if(list.SelectedItem!=null)list.ScrollIntoView(list.SelectedItem);w.ShowDialog();return result;
    }
}
