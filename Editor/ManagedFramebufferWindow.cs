using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using DSF.MenusMaster.Core;

namespace DSF.MenusMaster.Editor;
internal static class ManagedFramebufferWindow {
    /// <summary>Same packet, same device, two native output paths; does not compare with game captures.</summary>
    internal static void Show(Window owner,ManagedPreview.PreviewData prepared,bool alphaTarget=false,bool compareShaders=false,bool compareMeshDepth=false,bool compareMeshMaterial=false,bool compareCameraDepth=false){
        if((alphaTarget?1:0)+(compareShaders?1:0)+(compareMeshDepth?1:0)+(compareMeshMaterial?1:0)+(compareCameraDepth?1:0)>1)throw new InvalidOperationException("Isolate one comparison variable");
        string scope=compareCameraDepth?"Retained camera depth vs depth-only clear before 2D · identical geometry, shaders and target; editor policy only":compareMeshMaterial?"Existing original mesh shader state vs capture-backed ordinary mesh state · identical geometry, shader code and direct target":compareMeshDepth?"Ordinary original mesh depth test OFF vs captured LEQUAL, depth writes OFF · identical prepared geometry and shaders":compareShaders?"Fixed function vs selected original shader candidates · same direct target":alphaTarget?"Direct X8 vs A8 GUI target + A8 copy + X8 presentation · same shaders":"Direct target vs separate GUI target + final copy · same prepared packet and shader selection";
        using var gpu=new D3DViewport();var w=new Window{Owner=owner,Title="Managed framebuffer comparison",Width=1080,Height=690,MinWidth=650,MinHeight=420,WindowStartupLocation=WindowStartupLocation.CenterOwner};
        var dock=new DockPanel{Margin=new Thickness(12)};w.Content=dock;var header=new StackPanel();DockPanel.SetDock(header,Dock.Top);dock.Children.Add(header);
        header.Children.Add(new TextBlock{Text=scope,FontWeight=FontWeights.SemiBold,TextWrapping=TextWrapping.Wrap});
        header.Children.Add(new TextBlock{Text=prepared.Summary,TextWrapping=TextWrapping.Wrap});
        var status=new TextBlock{Text="Waiting for GPU readback…",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,6,0,6)};header.Children.Add(status);
        var save=new Button{Content="Save comparison report JSON",IsEnabled=false,HorizontalAlignment=HorizontalAlignment.Left,Padding=new Thickness(9,4,9,4)};header.Children.Add(save);
        var grid=new Grid();grid.ColumnDefinitions.Add(new ColumnDefinition());grid.ColumnDefinitions.Add(new ColumnDefinition());dock.Children.Add(grid);
        Image Add(string caption,int col){var panel=new DockPanel{Margin=new Thickness(4)};Grid.SetColumn(panel,col);grid.Children.Add(panel);var text=new TextBlock{Text=caption,FontWeight=FontWeights.SemiBold};DockPanel.SetDock(text,Dock.Top);panel.Children.Add(text);var image=new Image{Stretch=Stretch.Uniform};panel.Children.Add(image);return image;}
        var before=Add(compareCameraDepth?"Retained camera depth":compareMeshMaterial?"Existing mesh state":compareMeshDepth?"Existing mesh depth policy":compareShaders?"Fixed function":"Direct target",0);var after=Add(compareCameraDepth?"Camera exit depth clear":compareMeshMaterial?"Capture-backed mesh state":compareMeshDepth?"Captured mesh depth policy":compareShaders?"Selected original shaders":alphaTarget?"A8 target + A8 copy":"Separate target + copy",1);after.Source=gpu.Image;string? json=null;
        static BitmapSource Bitmap(byte[] data){var src=BitmapSource.Create(1280,720,96,96,PixelFormats.Bgr32,null,data,1280*4);src.Freeze();return src;}
        w.Loaded+=(_,_)=>{try{
            var handle=new WindowInteropHelper(w).Handle;
            var baseline=compareMeshMaterial||compareCameraDepth?JsonSerializer.SerializeToElement(prepared.Packet.EnumerateObject().Where(p=>p.Name!=(compareCameraDepth?"cameraExitResetBefore":"meshMaterial")).ToDictionary(p=>p.Name,p=>p.Value)):prepared.Packet;
            gpu.Render(handle,baseline,compareShaders?Array.Empty<OriginalShader>():prepared.Shaders,false);var a=gpu.Readback();string directStatus=gpu.Status;var directProfile=gpu.LastDrawProfile;var directCoverage=gpu.LastCoverage;before.Source=Bitmap(a);
            gpu.Render(handle,prepared.Packet,prepared.Shaders,!compareShaders&&!alphaTarget&&!compareMeshDepth&&!compareMeshMaterial&&!compareCameraDepth,alphaTarget,compareMeshDepth);var b=gpu.Readback();string copiedStatus=gpu.Status;var copiedProfile=gpu.LastDrawProfile;var copiedCoverage=gpu.LastCoverage;after.Source=Bitmap(b);bool sameProfile=compareMeshMaterial&&copiedProfile!=null?directProfile==(copiedProfile with{MaterialMeshDraws=0,MaterialMeshFallbacks=0}):compareCameraDepth&&copiedProfile!=null?directProfile==(copiedProfile with{CameraExitResets=0}):directProfile==copiedProfile;
            var diff=FramebufferComparison.Compare(a,b,1280,720);AlphaCopyDifference? alpha=null;FramebufferDifference? presentation=null;if(alphaTarget){var source=gpu.ReadbackGui(false);var copied=gpu.ReadbackGui(true);alpha=FramebufferComparison.CompareAlpha(source,copied,1280,720);presentation=FramebufferComparison.Compare(copied,b,1280,720);}
            var draws=prepared.Packet.Rows("draws").ToArray();var expected=ViewportExecutionPlan.Read(prepared.Packet,prepared.Shaders.Select(sh=>sh.EffectUid));
            int expectedMesh=expected.Mesh,expected2d=expected.Sprite2D,expected3d=expected.Sprite3D,expectedMeshMaterial=expected.MaterialMesh,expectedResets=expected.StencilResets,expectedDepthResets=expected.CameraEntryResets,expectedExitResets=expected.CameraExitResets;
            bool shaderCoverage=copiedCoverage?.CandidateCoverageComplete==true&&directCoverage?.CandidateCoverageComplete==true;
            int expectedOrdinaryMesh=draws.Count(d=>d.TryGetProperty("meshShader",out _)&&d.Int("drawing")==0&&d.Int("applied")==0);bool comparedMeshDepth=compareMeshDepth&&expectedOrdinaryMesh>0&&sameProfile&&shaderCoverage;
            bool comparedMeshMaterial=compareMeshMaterial&&expectedMeshMaterial>0&&sameProfile&&shaderCoverage&&directProfile!=null&&directProfile.MaterialMeshDraws==0&&directProfile.MaterialMeshFallbacks==0&&directProfile.UploadFailures==0&&copiedProfile!.UploadFailures==0;
            bool comparedCameraDepth=compareCameraDepth&&expectedExitResets>0&&sameProfile&&shaderCoverage&&directProfile!=null&&directProfile.CameraExitResets==0;
            bool comparedShaders=compareShaders&&expectedMesh+expected2d+expected3d>0&&shaderCoverage;
            status.Text=$"{diff.ChangedPixels:N0}/{diff.Pixels:N0} RGB pixels differ · max channel delta {diff.MaxChannelDelta} · mean absolute channel delta {diff.MeanAbsoluteChannelDelta:F6}. "+(diff.Exact?"Exact RGB match.":$"Changed bounds: [{diff.Left},{diff.Top}]–[{diff.Right},{diff.Bottom}].")+(compareShaders?(comparedShaders?" All requested shader candidates executed.":" WARNING: no candidates or incomplete shader execution; not a valid shader comparison."):(sameProfile?" Same draw/fallback counts.":" WARNING: draw/fallback counts differ; output path is not isolated."))+(!compareShaders&&!shaderCoverage?" WARNING: requested shader coverage incomplete.":"")+(compareMeshDepth?(comparedMeshDepth?" Ordinary mesh depth comparison completed.":" WARNING: incomplete mesh depth comparison."):"")+(compareMeshMaterial?(comparedMeshMaterial?" Capture-backed mesh comparison completed.":" WARNING: incomplete capture-backed mesh comparison."):"")+(compareCameraDepth?(comparedCameraDepth?" Camera exit comparison completed.":" WARNING: incomplete camera exit comparison."):"")+(alpha==null?"":$" A8 copy: {alpha.ChangedAlphaPixels} alpha changes; RGBA exact: {alpha.Exact}; X8 presentation RGB exact: {presentation!.Exact}.")+" This is an editor-path comparison, not native game parity.";
            json=JsonSerializer.Serialize(new{scope,prepared.Summary,prepared.Omissions,directStatus,copiedStatus,directProfile,copiedProfile,directCoverage,copiedCoverage,prepared=prepared.Diagnostic,sameProfile,expectedMesh,expected2d,expected3d,expectedMeshMaterial,expectedMaskedMaterial=expected.MaskedMaterial,expectedResets,expectedDepthResets,expectedExitResets,shaderCoverage,comparedShaders,expectedOrdinaryMesh,comparedMeshDepth,comparedMeshMaterial,comparedCameraDepth,difference=diff,alphaCopy=alpha,presentation},new JsonSerializerOptions{WriteIndented=true});save.IsEnabled=true;
        }catch(Exception ex){status.Text="Framebuffer comparison unavailable: "+ex.Message;}};
        save.Click+=(_,_)=>{if(json==null)return;var dlg=new SaveFileDialog{Filter="Comparison JSON|*.json",FileName="framebuffer-comparison.json"};if(dlg.ShowDialog(w)==true)try{File.WriteAllText(dlg.FileName,json);}catch(Exception ex){MessageBox.Show(w,ex.Message,"Comparison export");}};
        w.ShowDialog();
    }
}
