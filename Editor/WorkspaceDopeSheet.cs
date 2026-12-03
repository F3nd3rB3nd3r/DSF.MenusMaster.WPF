using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using DSF.MenusMaster.Core;

namespace DSF.MenusMaster.Editor;

/// <summary>Projection of filtered numeric tracks. Marker drags request a compiler-validated time edit on release.</summary>
internal sealed class WorkspaceDopeSheet : FrameworkElement {
    public const int TrackLimit=200;
    const double HeaderHeight=24, RowHeight=22, LabelWidth=205, PaddingRight=10;
    TimelineScene? scene;
    TimelineTrack[] rows=Array.Empty<TimelineTrack>();
    int? selected;
    double frame;
    bool authenticated;
    int? selectedKey;
    DrawingGroup? staticDrawing;double drawingWidth,drawingHeight,drawingDpi;
    sealed record MarkerDrag(TimelineScene Scene, TimelineTrack Track, int Index, Point Origin, double Proposed, bool Moved);
    MarkerDrag? marker;
    public event Action? MarkerPressed;
    public event Action<TimelineScene,TimelineTrack,int,double,bool>? MarkerReleased;
    public event Action<int,double>? TrackFrameRequested;
    public event Action<double>? FrameRequested;
    public WorkspaceDopeSheet(){Width=420;Height=HeaderHeight+RowHeight;ClipToBounds=true;Focusable=true;SizeChanged+=(_,_)=>CancelMarker();Unloaded+=(_,_)=>CancelMarker();ToolTip="Click a key to select it. Drag a gold private key horizontally to retime it; Esc cancels. Gray keys are read-only.";}
    public void SetData(TimelineScene? value,IReadOnlyList<TimelineTrack> tracks,int? selection,double current,bool canAuthor,int? keyIndex){
        if(marker is MarkerDrag m&&(!ReferenceEquals(m.Scene,value)||!tracks.Any(t=>ReferenceEquals(t,m.Track))||!canAuthor))CancelMarker();
        var next=tracks.Take(TrackLimit).ToArray();
        if(!ReferenceEquals(scene,value)||selected!=selection||authenticated!=canAuthor||selectedKey!=keyIndex||!rows.SequenceEqual(next,ReferenceEqualityComparer.Instance))staticDrawing=null;
        selectedKey=keyIndex;
        scene=value;rows=next;selected=selection;frame=current;authenticated=canAuthor;
        Height=HeaderHeight+Math.Max(1,rows.Length)*RowHeight;InvalidateVisual();
    }
    double Span=>scene==null?0:scene.Scene.Last-scene.Scene.First;
    double TimeWidth=>Math.Max(1,ActualWidth-LabelWidth-PaddingRight);
    double X(double f)=>LabelWidth+(Span>0&&scene!=null?Math.Clamp((f-scene.Scene.First)/Span,0,1)*TimeWidth:0);
    double FrameAt(double x)=>scene==null?0:scene.Scene.First+Math.Clamp((x-LabelWidth)/TimeWidth,0,1)*Math.Max(0,Span);
    Brush sheetBackground=Brushes.WhiteSmoke,sheetSelected=Brushes.LightSteelBlue,sheetAlternate=Brushes.White,sheetText=Brushes.Black,sheetMuted=Brushes.DimGray,editable=Brushes.DarkGoldenrod,readOnly=Brushes.SlateGray;
    Pen gridPen=new(Brushes.LightGray,1);static readonly Pen PlayheadPen=new(Brushes.DodgerBlue,1.5);
    public void ApplyTheme(string theme){
        bool dark=theme=="Dark";
        Brush BrushFrom(string hex){var b=new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));b.Freeze();return b;}
        sheetBackground=BrushFrom(dark?"#23262C":"#F5F6F8");sheetSelected=BrushFrom(dark?"#344F72":"#DCE9FC");sheetAlternate=BrushFrom(dark?"#2B2F36":"#FFFFFF");sheetText=BrushFrom(dark?"#F0F1F4":"#22252B");sheetMuted=BrushFrom(dark?"#B8C0CC":"#536070");editable=BrushFrom(dark?"#F6CB66":"#9B6900");readOnly=BrushFrom(dark?"#9CA9BA":"#64748B");gridPen=new Pen(BrushFrom(dark?"#414650":"#D5DAE1"),1);staticDrawing=null;InvalidateVisual();
    }
    void Text(DrawingContext dc,string text,double x,double y,double max,Brush color){
        if(max<=0)return;var label=new FormattedText(text,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,new Typeface("Segoe UI"),11,color,VisualTreeHelper.GetDpi(this).PixelsPerDip){MaxTextWidth=Math.Max(1,max),MaxLineCount=1,Trimming=TextTrimming.CharacterEllipsis};dc.DrawText(label,new Point(x,y));
    }
    protected override void OnRender(DrawingContext dc){
        base.OnRender(dc);double w=ActualWidth,h=ActualHeight;if(w<=0||h<=0)return;
        double dpi=VisualTreeHelper.GetDpi(this).PixelsPerDip;
        if(staticDrawing==null||drawingWidth!=w||drawingHeight!=h||drawingDpi!=dpi){
            var drawing=new DrawingGroup();using(var context=drawing.Open())DrawStatic(context,w,h);
            if(drawing.CanFreeze)drawing.Freeze();staticDrawing=drawing;drawingWidth=w;drawingHeight=h;drawingDpi=dpi;
        }
        dc.DrawDrawing(staticDrawing);
        if(scene==null)return;
        double play=X(frame);dc.DrawLine(PlayheadPen,new Point(play,HeaderHeight-3),new Point(play,h));
        if(marker is MarkerDrag pending&&pending.Moved){int i=Array.FindIndex(rows,t=>ReferenceEquals(t,pending.Track));if(i>=0){double x=X(pending.Proposed),y=HeaderHeight+(i+.5)*RowHeight;dc.DrawLine(new Pen(Brushes.DarkOrange,1.5){DashStyle=DashStyles.Dash},new Point(x,HeaderHeight),new Point(x,h));dc.DrawEllipse(Brushes.DarkOrange,null,new Point(x,y),5,5);}}
    }
    void DrawStatic(DrawingContext dc,double w,double h){
        dc.DrawRectangle(sheetBackground,null,new Rect(0,0,w,h));
        if(scene==null){Text(dc,"Load a scene to inspect keyframes.",6,4,w-12,sheetMuted);return;}
        Text(dc,"Object / channel",6,4,LabelWidth-12,sheetText);
        if(rows.Length==0)Text(dc,"No matching tracks",6,HeaderHeight+4,w-12,sheetMuted);
        for(int i=0;i<rows.Length;i++){
            var t=rows[i];double y=HeaderHeight+i*RowHeight;
            dc.DrawRectangle(t.Track.Offset==selected?sheetSelected:i%2==0?sheetAlternate:sheetBackground,null,new Rect(0,y,w,RowHeight));
            Text(dc,$"{t.ObjectName} · {t.ChannelLabel}",6,y+4,LabelWidth-12,sheetText);
        }
        // Bounded ruler density; do not generate a tick for every source frame.
        int ticks=Math.Clamp((int)(TimeWidth/80),2,60);
        for(int i=0;i<=ticks;i++){
            double f=scene.Scene.First+Span*i/ticks,x=X(f);dc.DrawLine(gridPen,new Point(x,HeaderHeight-3),new Point(x,h));
            if(i<ticks||Span==0)Text(dc,f.ToString("0.##",CultureInfo.InvariantCulture),x+2,4,Math.Max(1,TimeWidth/ticks-4),sheetMuted);
            if(Span==0)break;
        }
        for(int i=0;i<rows.Length;i++){
            var t=rows[i];double y=HeaderHeight+(i+.5)*RowHeight;var brush=authenticated&&t.Editable!=null?editable:readOnly;
            if(t.Track.Constant.HasValue)dc.DrawLine(new Pen(brush,1),new Point(LabelWidth,y),new Point(w-PaddingRight,y));
            for(int index=0;index<t.Track.Keys.Count;index++){
                var k=t.Track.Keys[index];if(!double.IsFinite(k.Frame)||k.Frame<scene.Scene.First||k.Frame>scene.Scene.Last)continue;
                double x=X(k.Frame);var geo=new StreamGeometry();using(var g=geo.Open()){g.BeginFigure(new Point(x,y-4),true,true);g.LineTo(new Point(x+4,y),true,false);g.LineTo(new Point(x,y+4),true,false);g.LineTo(new Point(x-4,y),true,false);}geo.Freeze();dc.DrawGeometry(brush,t.Track.Offset==selected&&index==selectedKey?new Pen(Brushes.DodgerBlue,2):null,geo);
            }
        }
        dc.DrawLine(gridPen,new Point(LabelWidth,0),new Point(LabelWidth,h));
    }
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e){
        base.OnMouseLeftButtonDown(e);if(scene==null)return;var p=e.GetPosition(this);
        double f=p.X<LabelWidth?frame:FrameAt(p.X);int i=(int)Math.Floor((p.Y-HeaderHeight)/RowHeight);
        if(i>=0&&i<rows.Length){
            var t=rows[i];int hit=-1;double best=7;
            if(p.X>=LabelWidth-4)for(int j=0;j<t.Track.Keys.Count;j++){double k=t.Track.Keys[j].Frame;if(!double.IsFinite(k)||k<scene.Scene.First||k>scene.Scene.Last)continue;double d=Math.Abs(X(k)-p.X);if(d<best){best=d;hit=j;}}
            if(hit>=0){MarkerPressed?.Invoke();Focus();marker=new(scene,t,hit,p,t.Track.Keys[hit].Frame,false);if(!CaptureMouse())marker=null;}
            else TrackFrameRequested?.Invoke(t.Track.Offset,f);
        }else if(p.Y<HeaderHeight&&p.X>=LabelWidth)FrameRequested?.Invoke(f);
        e.Handled=true;
    }
    protected override void OnMouseMove(MouseEventArgs e){
        base.OnMouseMove(e);if(marker is not MarkerDrag m||e.LeftButton!=MouseButtonState.Pressed||!authenticated||m.Track.Editable==null||Span<=0)return;
        var p=e.GetPosition(this);if(!m.Moved&&Math.Abs(p.X-m.Origin.X)<3)return;
        double proposed=FrameAt(X(m.Track.Track.Keys[m.Index].Frame)+p.X-m.Origin.X);
        marker=m with{Proposed=proposed,Moved=true};InvalidateVisual();e.Handled=true;
    }
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e){
        base.OnMouseLeftButtonUp(e);if(marker is not MarkerDrag m)return;marker=null;ReleaseMouseCapture();InvalidateVisual();e.Handled=true;
        if(ReferenceEquals(scene,m.Scene)&&rows.Any(t=>ReferenceEquals(t,m.Track)))MarkerReleased?.Invoke(m.Scene,m.Track,m.Index,m.Proposed,m.Moved);
    }
    void CancelMarker(){if(marker==null)return;marker=null;if(IsMouseCaptured)ReleaseMouseCapture();InvalidateVisual();}
    protected override void OnLostMouseCapture(MouseEventArgs e){base.OnLostMouseCapture(e);CancelMarker();}
    protected override void OnKeyDown(KeyEventArgs e){base.OnKeyDown(e);if(e.Key==Key.Escape&&marker!=null){CancelMarker();e.Handled=true;}}
}
