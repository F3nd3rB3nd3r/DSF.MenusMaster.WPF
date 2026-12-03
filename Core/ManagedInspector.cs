using System.Text.Json;
namespace DSF.MenusMaster.Core;

public sealed record EditableLogicAtom(string Record,string Scope,int Index,int Type,int Operator,double Value,string Kind,string? Function);
public sealed record ManagedObjectBounds(int Object,double Left,double Top,double Right,double Bottom);

/// <summary>Read-only inspector queries and bounded visual edit math. All writes still go through journal compiler ownership checks.</summary>
public sealed partial class Package {
    public IReadOnlyList<AnimationCurve> ReadPageAnimationCurves(int sdf,int page){var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page&&x.Version==173);return ReadCurves(p,new AdGraph(this,sdf),true);}
    public IReadOnlyList<EditableLogicAtom> ReadEditableLogicAtoms(int sdf,int page){var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page&&x.Version==173);var g=new AdGraph(this,sdf);var result=new List<EditableLogicAtom>();foreach(var r in ReadLogic(p,g))for(int i=0;i<r.Atoms.Count;i++){var a=r.Atoms[i];string? kind=Comparison(r,a,g)?"Comparison":Numeric(r,a,g)?a.Type switch{1=>"Int32",3=>"Float32",_=>"Byte"}:null;if(kind==null)continue;double value=kind switch{"Comparison"=>a.Operator,"Int32"=>unchecked((int)a.Raw),"Float32"=>BitConverter.Int32BitsToSingle(unchecked((int)a.Raw)),_=>a.Raw&255};result.Add(new(r.Id,r.Scope,i,a.Type,a.Operator,value,kind,r.Atoms.LastOrDefault()?.Function));}return result;}
    public IReadOnlyList<LogicExpression> ReadCompatibleLogicCalls(int sdf,int page,string record){var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page&&x.Version==173);var g=new AdGraph(this,sdf);var rows=ReadLogic(p,g);var r=rows.Single(x=>x.Id==record);return rows.Where(q=>CallDonor(r,q,g)).ToArray();}
    public float[] ReadKeyTcb(int sdf,int page,string id,int index){var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page&&x.Version==173);var g=new AdGraph(this,sdf);var k=ReadCurves(p,g,true).Single(c=>c.Id==id).Keys[index];Need(k.Shape==0,"TCB key required");return Enumerable.Range(0,3).Select(i=>BitConverter.Int32BitsToSingle(unchecked((int)g.Word(k.Offset+28+i*4)))).ToArray();}
    /// <summary>Author a bounded uniform local scale. The compiler independently enforces private ownership.</summary>
    public float[] ManagedResizeScale(int sdf,int page,int obj,double ratio) {
        var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page&&x.Version==173);var o=p.Objects.Single(x=>x.Offset==obj);
        Need(o.PrivateScale&&o.Scale is {Length:2}&&Is2D(o),"Private 2D scale required");var g=new AdGraph(this,sdf);
        Need(o.Class=="CObjectEmpty2D"||g.Word(obj+0xac)==0,"Constrained or unresolved scale is protected");
        return LayoutInteraction.UniformScale(o.Scale![0],o.Scale[1],ratio);
    }
    /// <summary>Stored-pose translation only. Use actual prepared transform perturbations rather than treating pixel delta as normalized coordinates for children.</summary>
    public float[] ManagedDragPosition(int sdf,int page,int obj,double dx,double dy,RenderDependencySet? dependencies=null,int width=1280,int height=720){
        Need(width>0&&height>0&&width<=8192&&height<=8192&&double.IsFinite(dx)&&double.IsFinite(dy),"Invalid drag extent");var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page&&x.Version==173);var o=p.Objects.Single(x=>x.Offset==obj);Need(o.PrivatePosition&&o.Pivot is {Length:8}&&Is2D(o),"Private 2D position required");var g=new AdGraph(this,sdf);var metrics=dependencies==null?null:PrepareTextMetrics(p,g,dependencies,width,height);var stock=StoredTransforms(p,g,width,height,null,metrics).ToDictionary(x=>x.Object);Need(stock.TryGetValue(obj,out var t)&&t.Prepared&&!t.Relative,"Unsupported stored transform");
        // Do not move objects inside camera/zone hierarchies or objects with unresolved ancestor transforms.
        bool StockDependent(MenuObject v)=>v.Class=="CObjectSprite"&&v.NativeSize is {Length:2}&&v.NativeSize.All(n=>n==0)&&Constraint(g,v)!=null;Need(!StockDependent(o),"Constraint-derived stock geometry is outside visual move profile");var cursor=o;var seen=new HashSet<int>();while(cursor.Parent is int parent){Need(seen.Add(parent)&&seen.Count<=128,"Invalid parent chain");cursor=p.Objects.Single(x=>x.Offset==parent);Need(Is2D(cursor)&&!StockDependent(cursor)&&stock.TryGetValue(parent,out var pt)&&pt.Prepared,"Unsupported ancestor transform");}
        var pivot=o.Pivot!;double x=pivot[6],y=pivot[7];const double h=.125;
        StoredTransform At(double a,double b){var sample=new SceneSample(0,0,new Dictionary<int,Dictionary<int,double>>{{obj,new(){{0,a},{1,b}}}},0,0);var q=StoredTransforms(p,g,width,height,null,metrics,sample).SingleOrDefault(v=>v.Object==obj);Need(q!=null&&q.Prepared&&!q.Relative,"Unsupported perturbed transform");return q!;}
        var xp=At(x+h,y).World;var xm=At(x-h,y).World;var yp=At(x,y+h).World;var ym=At(x,y-h).World;
        var delta=ManagedInspectorMath.InvertTranslation((xp[6]-xm[6])/(2*h),(yp[6]-ym[6])/(2*h),(xp[7]-xm[7])/(2*h),(yp[7]-ym[7])/(2*h),dx,dy);
        float nx=(float)(x+delta.X),ny=(float)(y+delta.Y);Need(float.IsFinite(nx)&&float.IsFinite(ny)&&Math.Abs(nx)<=32&&Math.Abs(ny)<=32,"Dragged position outside compiler bounds");var next=At(nx,ny).World;Need(Math.Abs(next[6]-t!.World[6]-dx)<=.25&&Math.Abs(next[7]-t.World[7]-dy)<=.25,"Stored transform does not reproduce requested translation");return new[]{nx,ny};
    }
}
public static class ManagedInspectorMath {
    public static (double X,double Y) InvertTranslation(double a,double b,double c,double d,double dx,double dy){if(!new[]{a,b,c,d,dx,dy}.All(double.IsFinite))throw new InvalidDataException("Nonfinite drag Jacobian");double det=a*d-b*c,scale=Math.Max(Math.Max(Math.Abs(a),Math.Abs(b)),Math.Max(Math.Abs(c),Math.Abs(d)));if(scale==0||!double.IsFinite(det)||Math.Abs(det)<=1e-10*scale*scale)throw new InvalidDataException("Singular drag Jacobian");return ((d*dx-b*dy)/det,(-c*dx+a*dy)/det);}
    public static IReadOnlyList<ManagedObjectBounds> DrawBounds(IEnumerable<PreparedDraw> draws,int page){return draws.Where(d=>d.Page==page&&d.Vertices.Length>0).GroupBy(d=>d.Object).Select(g=>{var vertices=g.SelectMany(d=>d.Vertices).Where(v=>double.IsFinite(v.X)&&double.IsFinite(v.Y)).ToArray();return vertices.Length==0?null:new ManagedObjectBounds(g.Key,vertices.Min(v=>v.X),vertices.Min(v=>v.Y),vertices.Max(v=>v.X),vertices.Max(v=>v.Y));}).OfType<ManagedObjectBounds>().ToArray();}
}
/// <summary>History contains only authenticated journal text, not intermediate binary blobs. A cursor move is committed only after compiler-owned history restoration succeeds.</summary>
public sealed class ManagedJournalHistory {
    readonly List<string?> revisions=new(){null};int cursor;
    public string? Current=>revisions[cursor];public bool CanUndo=>cursor>0;public bool CanRedo=>cursor+1<revisions.Count;
    public void Reset(){revisions.Clear();revisions.Add(null);cursor=0;}
    public void Push(string journal){ArgumentException.ThrowIfNullOrWhiteSpace(journal);if(CanRedo)revisions.RemoveRange(cursor+1,revisions.Count-cursor-1);revisions.Add(journal);cursor++;}
    public string? Target(int direction){if(direction is not (-1 or 1)||cursor+direction<0||cursor+direction>=revisions.Count)throw new InvalidOperationException("No history revision");return revisions[cursor+direction];}
    public void Advance(int direction){_ = Target(direction);cursor+=direction;}
}
