using System.Windows;
using System.Windows.Controls;
using DSF.MenusMaster.Core;
using MenuPage=DSF.MenusMaster.Core.Page;

namespace DSF.MenusMaster.Editor;
internal sealed record WorkspaceArrangement(IReadOnlyList<MenuObject> Objects,WorkspaceDelta[] Deltas,bool Propagate);
internal static class WorkspaceArrangeDialog {
    public static WorkspaceArrangement? Show(Window owner,MenuPage page,IReadOnlyList<ManagedObjectBounds> bounds,int? selected,IReadOnlyList<int>? group=null){
        var window=new Window{Owner=owner,Title="Arrange drawn objects",Width=640,Height=550,WindowStartupLocation=WindowStartupLocation.CenterOwner};
        var dock=new DockPanel{Margin=new Thickness(10)};window.Content=dock;
        var header=new StackPanel();DockPanel.SetDock(header,Dock.Top);dock.Children.Add(header);
        header.Children.Add(new TextBlock{Text="Select up to 16 independent objects (Ctrl/Shift). Align to their combined drawn bounds, distribute with equal gaps, or move the entire selection to a viewport edge. Parent/child pairs are rejected. Only stored-pose bounds are used. The pinned viewport group is preselected when present. Objects without eligible bounds cannot be arranged.",TextWrapping=TextWrapping.Wrap});
        var operation=new ComboBox{ItemsSource=new[]{"Align left","Align center X","Align right","Align top","Align center Y","Align bottom","Distribute X","Distribute Y","Viewport Left","Viewport Center X","Viewport Right","Viewport Top","Viewport Center Y","Viewport Bottom"},SelectedIndex=0,Margin=new Thickness(0,5,0,5)};header.Children.Add(operation);
        var propagate=new CheckBox{Content="Propagate compatible scene/reset",IsChecked=true};header.Children.Add(propagate);
        var bottom=new StackPanel();DockPanel.SetDock(bottom,Dock.Bottom);dock.Children.Add(bottom);var note=new TextBlock{TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,5,0,5)};bottom.Children.Add(note);var apply=new Button{Content="Compile and preview arrangement",IsEnabled=false};bottom.Children.Add(apply);
        var list=new ListBox{SelectionMode=SelectionMode.Extended};dock.Children.Add(list);
        foreach(var o in page.Objects.Where(o=>WorkspaceAuthoring.VisualClass(o)&&WorkspaceAuthoring.PositionEditable(o)&&bounds.Any(b=>b.Object==o.Offset&&b.Right>b.Left&&b.Bottom>b.Top))){var item=new ListBoxItem{Content=$"{o.Name} · {o.Class} [0x{o.Offset:X}]",Tag=o};list.Items.Add(item);if(group is {Count:>0}?group.Contains(o.Offset):o.Offset==selected)item.IsSelected=true;}
        if(group is {Count:>0}&&list.SelectedItems.Count!=group.Count)throw new InvalidOperationException("Some pinned group members lack editable stored-pose bounds. Remove them from the group before arranging.");
        WorkspaceArrangement? proposal=null,result=null;
        void Update(){proposal=null;apply.IsEnabled=false;try{var objects=list.SelectedItems.Cast<ListBoxItem>().Select(i=>(MenuObject)i.Tag).ToArray();var deltas=WorkspaceTransforms.Arrange(page,objects,bounds,(string)operation.SelectedItem);proposal=new(objects,deltas,propagate.IsChecked==true);int moved=deltas.Count(d=>Math.Abs(d.X)+Math.Abs(d.Y)>.001);note.Text=$"{objects.Length} selected; {moved} proposed moves. Exact compiled candidate will be rendered before acceptance.";apply.IsEnabled=moved>0;}catch(Exception e){note.Text=e.Message;}}
        list.SelectionChanged+=(_,_)=>Update();operation.SelectionChanged+=(_,_)=>Update();propagate.Click+=(_,_)=>Update();apply.Click+=(_,_)=>{result=proposal;window.DialogResult=true;};Update();window.ShowDialog();return result;
    }
}
