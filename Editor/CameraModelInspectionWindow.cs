using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using DSF.MenusMaster.Core;

namespace DSF.MenusMaster.Editor;

// Standalone diagnostic viewport with neutral lighting; no game shader, texture,
// camera or depth policy is implied. The decoded vertex/index buffers are used directly.
internal sealed class CameraModelInspectionWindow : Window {
    public CameraModelInspectionWindow(CameraModelProjectionAudit audit){
        Title="Stored 3D geometry — "+audit.Model.Name;Width=720;Height=620;MinWidth=480;MinHeight=400;
        var root=new DockPanel{Margin=new Thickness(12)};Content=root;
        var info=new TextBlock{TextWrapping=TextWrapping.Wrap,Text=$"{audit.Model.ResourceName} · {audit.Model.Vertices.Length} vertices · {audit.SourceTriangles} indexed triangles\nNeutral local-geometry view, not native page rendering. Candidate stored page projection: {audit.CandidateTriangles} triangles; {audit.OutsidePlaneCounts[1]}/{audit.Model.Vertices.Length} vertices outside right plane.\nBoxmap texture: {audit.Material.TextureWidth}×{audit.Material.TextureHeight} {audit.Material.TextureFormat}, opaque white. Native technique and transform unresolved.",Margin=new Thickness(0,0,0,8)};DockPanel.SetDock(info,Dock.Top);root.Children.Add(info);
        var controls=new StackPanel{Margin=new Thickness(0,8,0,0)};DockPanel.SetDock(controls,Dock.Bottom);root.Children.Add(controls);
        var yaw=new AxisAngleRotation3D(new Vector3D(0,1,0),35);var pitch=new AxisAngleRotation3D(new Vector3D(1,0,0),-20);
        void Axis(string label,double min,double max,AxisAngleRotation3D axis){controls.Children.Add(new TextBlock{Text=label});var slider=new Slider{Minimum=min,Maximum=max,Value=axis.Angle,TickFrequency=1};slider.ValueChanged+=(_,_)=>axis.Angle=slider.Value;controls.Children.Add(slider);}
        Axis("Horizontal rotation",-180,180,yaw);Axis("Vertical rotation",-85,85,pitch);
        var mesh=new MeshGeometry3D();foreach(var v in audit.Model.Vertices){mesh.Positions.Add(new Point3D(v.Position[0],v.Position[1],v.Position[2]));mesh.TextureCoordinates.Add(new Point(v.Uv[0],v.Uv[1]));}foreach(int i in audit.Model.Indices)mesh.TriangleIndices.Add(i);
        var material=new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(140,167,196)));var geometry=new GeometryModel3D(mesh,material){BackMaterial=material};
        var rotations=new Transform3DGroup();rotations.Children.Add(new RotateTransform3D(yaw,new Point3D(0,1,0)));rotations.Children.Add(new RotateTransform3D(pitch,new Point3D(0,1,0)));geometry.Transform=rotations;
        var scene=new Model3DGroup();scene.Children.Add(new AmbientLight(Color.FromRgb(115,115,115)));scene.Children.Add(new DirectionalLight(Colors.White,new Vector3D(-1,-2,-3)));scene.Children.Add(geometry);
        var viewport=new Viewport3D{Camera=new PerspectiveCamera(new Point3D(0,1,6),new Vector3D(0,0,-1),new Vector3D(0,1,0),45)};viewport.Children.Add(new ModelVisual3D{Content=scene});root.Children.Add(viewport);
    }
}
