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

internal static class HdrResolveWindow {
    internal static void Show(Window owner,HdrPassLab lab,ManagedPreview.PreviewData? prepared){
        using var gpu=new D3DViewport();var w=new Window{Owner=owner,Title="Experimental HDR resolve — isolated diagnostic",Width=1160,Height=760,MinWidth=650,MinHeight=450,WindowStartupLocation=WindowStartupLocation.CenterOwner};
        var dock=new DockPanel{Margin=new Thickness(10)};w.Content=dock;var header=new StackPanel();DockPanel.SetDock(header,Dock.Top);dock.Children.Add(header);
        header.Children.Add(new TextBlock{Text="32-node HDR + resolve graph; explicit missing pixel constants, original serialized 165×165 lookup DDS. Not native game parity. Captures draw GUI after resolve; the completed-page input here deliberately tests a different order. The editor-frame mode samples display RGB, not scene-linear HDR; nearest-resampled to 1920×1080 with opaque alpha and zero particle fixture.",TextWrapping=TextWrapping.Wrap});
        if(prepared!=null)header.Children.Add(new TextBlock{Text=prepared.Summary+"\n"+prepared.Omissions,TextWrapping=TextWrapping.Wrap});
        var status=new TextBlock{Text="Ready",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,6,0,6)};header.Children.Add(status);var buttons=new WrapPanel();header.Children.Add(buttons);
        var pattern=new ComboBox{ItemsSource=new[]{"Constant scene fixture","Grid scene fixture"},SelectedIndex=1,IsEnabled=prepared==null};buttons.Children.Add(pattern);
        var run=new Button{Content="Run isolated 32-node graph",IsEnabled=prepared==null};buttons.Children.Add(run);var png=new Button{Content="Save resolved PNG",IsEnabled=false};buttons.Children.Add(png);var save=new Button{Content="Save comparison JSON",IsEnabled=false};buttons.Children.Add(save);
        var grid=new Grid();grid.ColumnDefinitions.Add(new ColumnDefinition());grid.ColumnDefinitions.Add(new ColumnDefinition());dock.Children.Add(grid);
        Image Add(string label,int col){var panel=new DockPanel{Margin=new Thickness(4)};Grid.SetColumn(panel,col);grid.Children.Add(panel);var text=new TextBlock{Text=label,FontWeight=FontWeights.SemiBold};DockPanel.SetDock(text,Dock.Top);panel.Children.Add(text);var img=new Image{Stretch=Stretch.Uniform};panel.Children.Add(img);return img;}
        var before=Add(prepared!=null?"Editor BGRX source (1280×720)":"Synthetic scene input",0);var after=Add("Resolved candidate (1920×1080)",1);if(prepared!=null)before.Source=gpu.Image;
        BitmapSource Bitmap(byte[] data,int width,int height){var b=BitmapSource.Create(width,height,96,96,PixelFormats.Bgr32,null,data,width*4);b.Freeze();return b;}
        HdrEditorFrame? frame=null;BitmapSource? result=null;string? json=null;bool busy=false;w.Closing+=(_,e)=>{if(busy)e.Cancel=true;};
        w.Loaded+=(_,_)=>{if(prepared==null)return;try{gpu.Render(new WindowInteropHelper(w).Handle,prepared.Packet,prepared.Shaders,prepared.Offscreen,prepared.AlphaCopy);var bytes=gpu.Readback();frame=new HdrEditorFrame(bytes);before.Source=Bitmap(bytes,1280,720);status.Text=gpu.Status+" | Complete editor readback captured; RGB SHA-256 "+frame.RgbSha256;run.IsEnabled=true;}catch(Exception ex){status.Text="Editor source capture failed: "+ex.Message;run.IsEnabled=false;}};
        run.Click+=async(_,_)=>{if(busy)return;busy=true;run.IsEnabled=pattern.IsEnabled=png.IsEnabled=save.IsEnabled=false;result=null;json=null;after.Source=null;try{
            int p=pattern.SelectedIndex;var source=frame;if(prepared!=null&&source==null)throw new InvalidOperationException("No complete editor source readback");if(prepared==null){const int sw=480,sh=270;var preview=new byte[sw*sh*4];for(int y=0;y<sh;y++)for(int x=0;x<sw;x++){var c=HdrPassLab.Texel(0,4*x+2,4*y+2,p);int pos=4*(y*sw+x);for(int k=0;k<3;k++)preview[pos+k]=(byte)MathF.Round(Math.Clamp(c[2-k],0,1)*255);preview[pos+3]=255;}before.Source=Bitmap(preview,sw,sh);}status.Text="Preparing isolated graph and explicit texture fixtures…";
            var fixture=await Task.Run(()=>lab.PrepareNativeResolved(p,source));status.Text="Executing 32 nodes on isolated Direct3D device…";
            var output=D3DViewport.ExecuteHdrResolved(new WindowInteropHelper(w).Handle,lab,fixture);result=Bitmap(output.Bgra,1920,1080);after.Source=result;
            json=JsonSerializer.Serialize(new{output.Report,StageParameters=fixture.Stages.Select(s=>new{s.Step,s.PixelConstants,s.Inputs,s.RequestSha256}),SourcePreview=prepared?.Summary,SourceDrawProfile=prepared!=null?gpu.LastDrawProfile:null,ResolvedWidth=1920,ResolvedHeight=1080,Display="BGR32 presentation; raw BGRA target hash in report"},new JsonSerializerOptions{WriteIndented=true});
            status.Text=$"32/32 nodes completed; {output.Report.Stages.Sum(x=>x.Samples.Length)} conditioned CPU samples. Resolve maximum error {output.Report.Stages[^1].MaximumAbsoluteError:G6}. No automatic parity verdict.";png.IsEnabled=save.IsEnabled=true;
        }catch(Exception ex){status.Text=ex.Message;}finally{busy=false;run.IsEnabled=true;pattern.IsEnabled=prepared==null;}};
        png.Click+=(_,_)=>{if(result==null)return;var d=new SaveFileDialog{Filter="PNG|*.png",FileName="hdr-resolved-candidate.png"};if(d.ShowDialog(w)==true)try{var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(result));using var fs=File.Create(d.FileName);enc.Save(fs);}catch(Exception ex){MessageBox.Show(w,ex.Message);}};
        save.Click+=(_,_)=>{if(json==null)return;var d=new SaveFileDialog{Filter="JSON|*.json",FileName="hdr-resolve-diagnostic.json"};if(d.ShowDialog(w)==true)try{File.WriteAllText(d.FileName,json);}catch(Exception ex){MessageBox.Show(w,ex.Message);}};
        w.ShowDialog();
    }
}
