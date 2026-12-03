using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace DSF.MenusMaster.Editor;

/// <summary>One bottom workspace at a time; sizing affects presentation only.</summary>
internal sealed class WorkspaceBottomDock : Grid {
    readonly WrapPanel tabs=new(){Margin=new Thickness(4,2,4,2)};
    readonly Thumb splitter=new(){Height=7,Cursor=Cursors.SizeNS,ToolTip="Drag to resize the bottom workspace. Double-click to reset its height."};
    readonly Grid body=new(){Visibility=Visibility.Collapsed,ClipToBounds=true};
    readonly Dictionary<string,(ToggleButton Button,ScrollViewer Host)> panes=new();
    readonly Button close=new(){Content="Hide panel",ToolTip="Return space to the viewport",Visibility=Visibility.Collapsed,Margin=new Thickness(6,0,0,0)};
    string? active;
    public string? ActivePane=>active;
    double available,preferred=310;
    bool syncing;
    public event Action<string?,string?>? Changed;
    public event Action<double>? BodyHeightChanged;
    public WorkspaceBottomDock(){
        splitter.SetResourceReference(Control.BackgroundProperty,"WorkspaceBorderBrush");
        RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        splitter.Visibility=Visibility.Collapsed;Children.Add(splitter);
        var bar=new DockPanel{LastChildFill=true};DockPanel.SetDock(close,Dock.Right);bar.Children.Add(close);bar.Children.Add(tabs);Grid.SetRow(bar,1);Children.Add(bar);
        Grid.SetRow(body,2);Children.Add(body);
        close.Click+=(_,_)=>Hide();
        splitter.DragDelta+=(_,e)=>{preferred=Math.Clamp(body.Height-e.VerticalChange,110,Math.Max(110,available));ResizeBody();};
        splitter.PreviewMouseDown+=(_,e)=>{if(e.ClickCount==2){preferred=310;ResizeBody();e.Handled=true;}};
    }
    public void AddPane(string id,string label,FrameworkElement content,bool visible=true){
        var button=new ToggleButton{Content=label,Margin=new Thickness(0,0,4,0),Padding=new Thickness(9,4,9,4),Visibility=visible?Visibility.Visible:Visibility.Collapsed,ToolTip="Show or hide "+label};
        var host=new ScrollViewer{Content=content,Visibility=Visibility.Collapsed,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
        panes.Add(id,(button,host));tabs.Children.Add(button);body.Children.Add(host);
        button.Click+=(_,_)=>{if(!syncing)Toggle(id);};
    }
    public void SetAvailableHeight(double value){if(!double.IsFinite(value)||value<0)return;available=value;ResizeBody();}
    public void SetAvailable(string id,bool value){var pane=panes[id];if(!value&&active==id)Hide();pane.Button.Visibility=value?Visibility.Visible:Visibility.Collapsed;}
    public void Show(string id){if(!panes.TryGetValue(id,out var pane)||pane.Button.Visibility!=Visibility.Visible)return;SetActive(id);}
    public void Toggle(string id){if(active==id)Hide();else Show(id);}
    public void Hide()=>SetActive(null);
    void SetActive(string? next){
        var previous=active;active=next;syncing=true;
        try{foreach(var entry in panes){bool selected=entry.Key==active;entry.Value.Button.IsChecked=selected;entry.Value.Host.Visibility=selected?Visibility.Visible:Visibility.Collapsed;}body.Visibility=splitter.Visibility=close.Visibility=active==null?Visibility.Collapsed:Visibility.Visible;ResizeBody();}
        finally{syncing=false;}
        if(previous!=active)Changed?.Invoke(previous,active);
    }
    void ResizeBody(){
        // Reserve the upper workspace and allow the bottom pane to scroll on small windows.
        // A temporary small window must not erase the user's preferred panel height.
        double cap=Math.Max(0,available-320-60);
        double height=Math.Min(preferred,cap);
        if(body.Height!=height){body.Height=height;BodyHeightChanged?.Invoke(height);}
    }
}
