namespace DSF.MenusMaster.Core;
/// <summary>Portable preview-space manipulation math. No game memory or serialization.</summary>
public static class LayoutInteraction {
    public static double SnapDelta(double delta,int step) {
        if(!double.IsFinite(delta)||step is not (1 or 4 or 8 or 16))throw new ArgumentOutOfRangeException(nameof(step));
        return Math.Round(delta/step,MidpointRounding.AwayFromZero)*step;
    }
    public static double UniformRatio(double vx,double vy,double dx,double dy) {
        double length=vx*vx+vy*vy;if(!double.IsFinite(length)||length<1||!double.IsFinite(dx)||!double.IsFinite(dy))throw new ArgumentException("Degenerate resize handle");
        return Math.Clamp(1+(vx*dx+vy*dy)/length,.05,20);
    }
    /// <summary>Scale both authored axes by the same positive factor, preserving their signs.
    /// Reject unrepresentable or out-of-profile results instead of silently clamping authored scale.</summary>
    public static float[] UniformScale(float x,float y,double ratio) {
        if(!float.IsFinite(x)||!float.IsFinite(y)||!double.IsFinite(ratio)||ratio<.05||ratio>20||Math.Abs(x)>32||Math.Abs(y)>32)throw new InvalidDataException("Invalid authored scale or ratio");
        var result=new[]{(float)(x*ratio),(float)(y*ratio)};
        if(result.Any(v=>!float.IsFinite(v)||Math.Abs(v)>32||Math.Abs(v)<.0001))throw new InvalidDataException("Resized scale outside compiler bounds");
        return result;
    }
    public static (double X,double Y) Align(double left,double top,double right,double bottom,double width,double height,string alignment) {
        if(!new[]{left,top,right,bottom,width,height}.All(double.IsFinite)||right<left||bottom<top||width<=0||height<=0)throw new ArgumentException("Invalid bounds");
        return alignment switch {"Left"=>(-left,0),"Center X"=>((width-left-right)/2,0),"Right"=>(width-right,0),"Top"=>(0,-top),"Center Y"=>(0,(height-top-bottom)/2),"Bottom"=>(0,height-bottom),_=>throw new ArgumentException("Unknown alignment")};
    }
}
