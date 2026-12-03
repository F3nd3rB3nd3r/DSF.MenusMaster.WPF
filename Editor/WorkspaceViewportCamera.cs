using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace DSF.MenusMaster.Editor;

/// <summary>Display-only camera. The child canvas and its overlays retain game-pixel coordinates.</summary>
internal sealed class WorkspaceViewportCamera {
    readonly Canvas host=new(){ClipToBounds=true,Focusable=true};
    readonly Canvas artboard;
    readonly MatrixTransform transform=new();
    readonly Func<bool> editDragging;
    readonly Action cancelEditDrag;
    readonly TextBlock zoomLabel=new(){MinWidth=90,VerticalAlignment=VerticalAlignment.Center,TextAlignment=TextAlignment.Center};
    readonly Button focus=new(){Content="Focus selection",IsEnabled=false};
    bool fit=true;
    Size extent;
    double scale=1,tx,ty;
    Point? panStart;
    Point panOrigin;
    MouseButton panButton;
    public FrameworkElement Surface=>host;
    public FrameworkElement Toolbar{get;}
    public double Scale=>scale;
    public bool IsPanning=>panStart.HasValue;
    public event Action? Changed;
    public event Action? FocusRequested;
    public WorkspaceViewportCamera(Canvas child,Func<bool> editDragging,Action cancelEditDrag){
        host.SetResourceReference(Panel.BackgroundProperty,"WorkspaceCanvasBrush");
        artboard=child;this.editDragging=editDragging;this.cancelEditDrag=cancelEditDrag;
        artboard.RenderTransform=transform;host.Children.Add(artboard);
        var bar=new WrapPanel{Margin=new Thickness(0,0,0,4)};
        Button Add(string text,string tip,Action action){var b=new Button{Content=text,ToolTip=tip,Margin=new Thickness(0,0,4,0)};b.Click+=(_,_)=>action();bar.Children.Add(b);return b;}
        Add("Fit","Fit the complete 1280 × 720 preview (F)",Fit);
        Add("−","Zoom out around the viewport center",()=>ZoomAt(Center,1/1.2));
        bar.Children.Add(zoomLabel);
        Add("+","Zoom in around the viewport center",()=>ZoomAt(Center,1.2));
        Add("100%","One preview pixel per WPF device-independent unit",()=>SetAbsoluteScale(1));
        focus.ToolTip="Center and fit the selected object's visible bounds (G)";focus.Margin=new Thickness(4,0,4,0);focus.Click+=(_,_)=>FocusRequested?.Invoke();bar.Children.Add(focus);
        bar.Children.Add(new TextBlock{Text="Wheel: zoom · Middle / Space+drag: pan",VerticalAlignment=VerticalAlignment.Center,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(4,0,0,0)});
        Toolbar=bar;
        host.SizeChanged+=(_,e)=>Resize(e.NewSize);
        host.PreviewMouseWheel+=(_,e)=>{e.Handled=true;if(e.Delta!=0)ZoomAt(e.GetPosition(host),Math.Pow(1.2,e.Delta/120.0));};
        host.PreviewMouseDown+=(_,e)=>{
            if(e.ChangedButton!=MouseButton.Middle&&(e.ChangedButton!=MouseButton.Left||!Keyboard.IsKeyDown(Key.Space)))return;
            // A pan must never propagate into the normal selection/placement handlers.
            e.Handled=true;if(editDragging()||IsPanning)return;
            artboard.Focus();panButton=e.ChangedButton;panStart=e.GetPosition(host);panOrigin=new Point(tx,ty);
            if(!host.CaptureMouse()){panStart=null;return;}host.Cursor=Cursors.SizeAll;
        };
        host.PreviewMouseMove+=(_,e)=>{if(panStart is not Point start)return;e.Handled=true;var d=e.GetPosition(host)-start;fit=false;tx=panOrigin.X+d.X;ty=panOrigin.Y+d.Y;Apply();};
        host.PreviewMouseUp+=(_,e)=>{if(IsPanning&&e.ChangedButton==panButton){e.Handled=true;StopPan();}};
        host.LostMouseCapture+=(_,_)=>{if(IsPanning&&!host.IsMouseCaptured)StopPan();};
        host.IsEnabledChanged+=(_,_)=>{if(!host.IsEnabled)StopPan();};
        host.PreviewKeyDown+=(_,e)=>{
            if(e.Key==Key.Escape&&IsPanning){StopPan();e.Handled=true;return;}
            if(Keyboard.Modifiers!=ModifierKeys.None)return;
            switch(e.Key){case Key.F:Fit();break;case Key.G:if(focus.IsEnabled)FocusRequested?.Invoke();break;case Key.Add:case Key.OemPlus:ZoomAt(Center,1.2);break;case Key.Subtract:case Key.OemMinus:ZoomAt(Center,1/1.2);break;default:return;}e.Handled=true;
        };
        Apply();
    }
    Point Center=>new(extent.Width/2,extent.Height/2);
    bool Ready=>extent.Width>0&&extent.Height>0;
    bool CanChange=>Ready&&!editDragging()&&!IsPanning;
    double FitScale=>Math.Min(extent.Width/artboard.Width,extent.Height/artboard.Height);
    double Bound(double value)=>Math.Clamp(value,Math.Min(FitScale/8,1),Math.Max(16,FitScale));
    void Apply(){transform.Matrix=new Matrix(scale,0,0,scale,tx,ty);zoomLabel.Text=(fit?"Fit · ":"")+$"{scale:P0}";Changed?.Invoke();}
    void CenterOn(Point p,double s){scale=s;tx=Center.X-p.X*s;ty=Center.Y-p.Y*s;Apply();}
    void FitNow(){fit=true;if(Ready)CenterOn(new Point(artboard.Width/2,artboard.Height/2),FitScale);}
    public void Fit(){if(editDragging()||IsPanning)return;FitNow();}
    public void Reset(){StopPan();FitNow();}
    void Resize(Size size){
        if(editDragging())cancelEditDrag();StopPan();
        var oldCenter=Center;var anchor=new Point((oldCenter.X-tx)/scale,(oldCenter.Y-ty)/scale);bool wasReady=Ready;
        extent=size;if(!Ready)return;
        if(fit||!wasReady)FitNow();else CenterOn(anchor,Bound(scale));
    }
    void SetAbsoluteScale(double value){if(!CanChange)return;ZoomAt(Center,value/scale);}
    void ZoomAt(Point anchor,double factor){
        if(!CanChange||!double.IsFinite(factor)||factor<=0)return;
        var local=new Point((anchor.X-tx)/scale,(anchor.Y-ty)/scale);double next=Bound(scale*factor);
        if(next==scale)return;fit=false;scale=next;tx=anchor.X-local.X*scale;ty=anchor.Y-local.Y*scale;Apply();
    }
    public void SetFocusAvailable(bool value)=>focus.IsEnabled=value;
    public void FocusBounds(Rect bounds){
        if(!CanChange||bounds.IsEmpty||!double.IsFinite(bounds.X)||!double.IsFinite(bounds.Y)||!double.IsFinite(bounds.Width)||!double.IsFinite(bounds.Height))return;
        bounds.Intersect(new Rect(0,0,artboard.Width,artboard.Height));
        if(bounds.IsEmpty||bounds.Width<=0||bounds.Height<=0)return;
        fit=false;double s=Bound(.8*Math.Min(extent.Width/bounds.Width,extent.Height/bounds.Height));
        CenterOn(new Point(bounds.X+bounds.Width/2,bounds.Y+bounds.Height/2),s);
    }
    public void StopPan(){if(!IsPanning)return;panStart=null;host.ClearValue(FrameworkElement.CursorProperty);if(host.IsMouseCaptured)host.ReleaseMouseCapture();}
}
