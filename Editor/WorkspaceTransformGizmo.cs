using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using DSF.MenusMaster.Core;

namespace DSF.MenusMaster.Editor;

internal enum ViewportDragAxis { Free, X, Y }

/// <summary>Non-interactive overlay and matching game-pixel hit tests. Sizes are expressed in WPF DIPs.</summary>
internal sealed class WorkspaceTransformGizmo : Canvas {
    const double Arm=42, CenterDeadZone=10, Hit=9;
    static readonly Brush XBrush=Brushes.OrangeRed,YBrush=Brushes.LimeGreen;
    public WorkspaceTransformGizmo(){Width=1280;Height=720;IsHitTestVisible=false;Visibility=Visibility.Collapsed;}
    static Point Center(ManagedObjectBounds b)=>new((b.Left+b.Right)/2,(b.Top+b.Bottom)/2);
    static Point Corner(ManagedObjectBounds b)=>new(b.Right,b.Bottom);
    static Point XHandle(ManagedObjectBounds b)=>new(b.Right,(b.Top+b.Bottom)/2);
    static Point YHandle(ManagedObjectBounds b)=>new((b.Left+b.Right)/2,b.Bottom);
    static bool Near(Point p,Point q,double s)=>Math.Abs(p.X-q.X)*s<=Hit&&Math.Abs(p.Y-q.Y)*s<=Hit;
    static bool XSide(ManagedObjectBounds b,double s,bool enabled)=>enabled&&(b.Bottom-b.Top)*s>=40&&(b.Right-b.Left)*s>=40;
    static bool YSide(ManagedObjectBounds b,double s,bool enabled)=>XSide(b,s,enabled);
    public static ViewportDragAxis? Pick(ManagedObjectBounds b,Point p,double s,bool resize,bool axisScale){
        if(resize){if(Near(p,Corner(b),s))return ViewportDragAxis.Free;if(XSide(b,s,axisScale)&&Near(p,XHandle(b),s))return ViewportDragAxis.X;if(YSide(b,s,axisScale)&&Near(p,YHandle(b),s))return ViewportDragAxis.Y;return null;}
        var c=Center(b);double x=(p.X-c.X)*s,y=(p.Y-c.Y)*s;
        if(x>=CenterDeadZone&&x<=Arm+Hit&&Math.Abs(y)<=Hit)return ViewportDragAxis.X;
        if(y>=CenterDeadZone&&y<=Arm+Hit&&Math.Abs(x)<=Hit)return ViewportDragAxis.Y;
        return p.X>=b.Left&&p.X<=b.Right&&p.Y>=b.Top&&p.Y<=b.Bottom?ViewportDragAxis.Free:null;
    }
    void Stroke(Point a,Point b,Brush color,double s){
        void Add(Brush brush,double thickness){Children.Add(new Line{X1=a.X,Y1=a.Y,X2=b.X,Y2=b.Y,Stroke=brush,StrokeThickness=thickness/s,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round});}
        Add(Brushes.Black,5);Add(color,2.5);
    }
    void Handle(Point p,Brush fill,double s,bool round=false){Shape h=round?new Ellipse():new Rectangle();h.Width=h.Height=12/s;h.Fill=fill;h.Stroke=Brushes.Black;h.StrokeThickness=1.5/s;SetLeft(h,p.X-h.Width/2);SetTop(h,p.Y-h.Height/2);Children.Add(h);}
    public void Show(ManagedObjectBounds b,double s,bool resize,bool axisScale){
        Children.Clear();if(!double.IsFinite(s)||s<=0){Visibility=Visibility.Collapsed;return;}Visibility=Visibility.Visible;
        if(resize){Handle(Corner(b),Brushes.Gold,s);if(XSide(b,s,axisScale))Handle(XHandle(b),XBrush,s);if(YSide(b,s,axisScale))Handle(YHandle(b),YBrush,s);return;}
        var c=Center(b);var x=c+new Vector(Arm/s,0);var y=c+new Vector(0,Arm/s);
        Stroke(c,x,XBrush,s);Stroke(x,x+new Vector(-8/s,-5/s),XBrush,s);Stroke(x,x+new Vector(-8/s,5/s),XBrush,s);
        Stroke(c,y,YBrush,s);Stroke(y,y+new Vector(-5/s,-8/s),YBrush,s);Stroke(y,y+new Vector(5/s,-8/s),YBrush,s);Handle(c,Brushes.Gold,s,true);
    }
    public void Hide(){Visibility=Visibility.Collapsed;Children.Clear();}
}
