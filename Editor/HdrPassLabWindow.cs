using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using DSF.MenusMaster.Core;

namespace DSF.MenusMaster.Editor;

// Standalone CPU/GPU diagnostic. Not wired into the production compositor.
internal static class HdrPassLabWindow {
    public static void Show(Window owner,HdrPassLab lab){
        var info=lab.InspectAll();var w=new Window{Owner=owner,Title="HDR shader pass lab — isolated CPU / GPU fixtures",Width=900,Height=850,WindowStartupLocation=WindowStartupLocation.CenterOwner};
        var panel=new DockPanel{Margin=new Thickness(10)};var controls=new StackPanel();DockPanel.SetDock(controls,Dock.Top);panel.Children.Add(controls);
        controls.Children.Add(new TextBlock{Text="Original authenticated SM3 arithmetic over explicit normalized UV samples and synthetic RGBA level-zero textures. Captured VS constants; separate explicit VS texture colors and PS constants. CPU mode evaluates normalized samples. Native mode renders an isolated test target; neither uses game pixels or replays the native HDR chain. Software target-format round-trip is an optional approximation.",TextWrapping=TextWrapping.Wrap});
        var choices=new ComboBox{Margin=new Thickness(0,6,0,6),ItemsSource=info.Select(i=>$"{i.Step:D2}  {i.Pair} — {(i.Supported?"CPU candidate":"unsupported")}").ToArray()};controls.Children.Add(choices);
        var details=new TextBlock{TextWrapping=TextWrapping.Wrap};controls.Children.Add(details);controls.Children.Add(new TextBlock{Text="Explicit missing pixel-register fixture (JSON: register → float4). Suggested values are synthetic, NOT recovered game constants."});
        var constants=new TextBox{FontFamily=new FontFamily("Consolas"),TextWrapping=TextWrapping.Wrap,MinHeight=36};controls.Children.Add(constants);
        controls.Children.Add(new TextBlock{Text="Explicit missing vertex sampler fixtures (JSON: sampler → uniform float4; NOT pixel texture bindings)."});var vertexColors=new TextBox{FontFamily=new FontFamily("Consolas"),TextWrapping=TextWrapping.Wrap,MinHeight=36};controls.Children.Add(vertexColors);
        var convert=new CheckBox{Content="Display software target-format round-trip (candidate); export raw and converted values",IsChecked=false};controls.Children.Add(convert);
        var pattern=new ComboBox{ItemsSource=new[]{"Constant RGBA fixture","Deterministic grid fixture","Full edge map (slot 0)","Striped edge map (slot 0)"},SelectedIndex=1,Margin=new Thickness(0,6,0,6)};controls.Children.Add(pattern);
        var buttons=new WrapPanel();controls.Children.Add(buttons);var run=new Button{Content="Evaluate normalized samples",Margin=new Thickness(0,0,6,0)};var export=new Button{Content="Export sample trace JSON",IsEnabled=false};buttons.Children.Add(run);buttons.Children.Add(export);var chain=new Button{Content="Run reduction fixture (6–13)",Margin=new Thickness(6,0,0,0)};buttons.Children.Add(chain);var gpu=new Button{Content="Run selected native GPU pass",Margin=new Thickness(6,0,0,0)};buttons.Children.Add(gpu);var gpuAll=new Button{Content="Run all 31 GPU passes (suggested fixtures)",Margin=new Thickness(6,0,0,0)};buttons.Children.Add(gpuAll);var gpuChain=new Button{Content="Run native reduction (6–13)",Margin=new Thickness(6,0,0,0)};buttons.Children.Add(gpuChain);var gpuBloom=new Button{Content="Run native bloom (14–27)",Margin=new Thickness(6,0,0,0)};buttons.Children.Add(gpuBloom);var gpuFull=new Button{Content="Run native HDR graph (0–30)",Margin=new Thickness(6,0,0,0)};buttons.Children.Add(gpuFull);
        var status=new TextBlock{TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,6,0,6)};controls.Children.Add(status);
        var image=new Image{Stretch=Stretch.Uniform,MaxHeight=360};RenderOptions.SetBitmapScalingMode(image,BitmapScalingMode.NearestNeighbor);DockPanel.SetDock(image,Dock.Top);panel.Children.Add(image);
        var trace=new TextBox{IsReadOnly=true,FontFamily=new FontFamily("Consolas"),HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};panel.Children.Add(trace);w.Content=panel;
        bool working=false;w.Closing+=(_,e)=>{if(working)e.Cancel=true;};string? json=null;var opts=new JsonSerializerOptions{WriteIndented=true};
        void Reset(){var item=info[choices.SelectedIndex];details.Text=$"External VS registers: {string.Join(", ",item.Vertex.ExternalFloatRegisters)}; missing VS: {string.Join(", ",item.MissingVertexConstants)}; external PS registers: {string.Join(", ",item.MissingPixelConstants)}; VS samplers: {string.Join(", ",item.Vertex.SamplerSlots)}; PS samplers: {string.Join(", ",item.Pixel.SamplerSlots)}; target: {HdrTargetFormat.Name(lab.TargetFormat(item.Step))}. {item.Limitation} {(item.Slots.Any(s=>s.FilterApproximation)?"Filter approximation: MINFILTER point or linear; anisotropic/mip behavior not reproduced.":"")}";constants.Text=JsonSerializer.Serialize(lab.SuggestedPixelConstants(item.Step));vertexColors.Text=JsonSerializer.Serialize(item.Vertex.SamplerSlots.ToDictionary(i=>i,i=>new[]{.75f,0f,0f,1f}));run.IsEnabled=gpu.IsEnabled=item.Supported;export.IsEnabled=false;json=null;image.Source=null;trace.Text=JsonSerializer.Serialize(item,opts);status.Text="";}
        choices.SelectionChanged+=(_,_)=>{if(choices.SelectedIndex>=0)Reset();};choices.SelectedIndex=2;
        run.Click+=async(_,_)=>{working=true;gpuFull.IsEnabled=gpuBloom.IsEnabled=gpuChain.IsEnabled=false;run.IsEnabled=gpu.IsEnabled=gpuAll.IsEnabled=choices.IsEnabled=constants.IsEnabled=vertexColors.IsEnabled=convert.IsEnabled=pattern.IsEnabled=export.IsEnabled=chain.IsEnabled=false;try{
            int step=choices.SelectedIndex,p=pattern.SelectedIndex;var c=JsonSerializer.Deserialize<Dictionary<int,float[]>>(constants.Text)??throw new InvalidDataException("Invalid constant fixture");var vc=JsonSerializer.Deserialize<Dictionary<int,float[]>>(vertexColors.Text)??throw new InvalidDataException("Invalid vertex sampler fixture");bool quantize=convert.IsChecked==true;int fmt=lab.TargetFormat(step);const int width=32,height=18;status.Text="Evaluating explicit sample grid…";
            var result=await Task.Run(()=>{var bytes=new byte[width*height*4];var samples=new List<HdrLabSample>();var converted=new List<float[]>();for(int y=0;y<height;y++)for(int x=0;x<width;x++){var sample=lab.Evaluate(step,(x+.5f)/width,(y+.5f)/height,p,c,vc);samples.Add(sample);var color=HdrTargetFormat.RoundTrip(fmt,sample.Color);converted.Add(color);var display=quantize?color:sample.Color;int off=4*(y*width+x);byte B(float f)=>(byte)Math.Clamp(MathF.Round(Math.Clamp(f,0,1)*255),0,255);bytes[off]=B(display[2]);bytes[off+1]=B(display[1]);bytes[off+2]=B(display[0]);bytes[off+3]=255;}return (bytes,samples,converted);});
            image.Source=BitmapSource.Create(width,height,96,96,PixelFormats.Bgr32,null,result.bytes,width*4);var center=result.samples[(height/2)*width+width/2];json=JsonSerializer.Serialize(new{Scope="Synthetic normalized sample grid; display clamps RGB, raw floats retained; no framebuffer parity",Step=lab.Inspect(step),Pattern=p,PixelConstants=c,VertexTextureColors=vc,TargetFormat=HdrTargetFormat.Name(fmt),DisplayConverted=quantize,Width=width,Height=height,Samples=result.samples,SoftwareRoundTrip=result.converted},opts);trace.Text=JsonSerializer.Serialize(new{Sample=center,SoftwareRoundTrip=result.converted[(height/2)*width+width/2]},opts);status.Text=$"{result.samples.Count} normalized samples · {result.samples.Sum(s=>s.Reads.Length)} texture reads. Display clamps RGB; exported values retain raw shader output and alpha.";export.IsEnabled=true;
        }catch(Exception ex){status.Text=ex.Message;json=null;image.Source=null;trace.Text="";}finally{working=false;gpuFull.IsEnabled=gpuBloom.IsEnabled=gpuChain.IsEnabled=true;run.IsEnabled=gpu.IsEnabled=info[choices.SelectedIndex].Supported;gpuAll.IsEnabled=choices.IsEnabled=constants.IsEnabled=vertexColors.IsEnabled=convert.IsEnabled=pattern.IsEnabled=chain.IsEnabled=true;}};
        chain.Click+=async(_,_)=>{working=true;gpuFull.IsEnabled=gpuBloom.IsEnabled=gpuChain.IsEnabled=false;run.IsEnabled=gpu.IsEnabled=gpuAll.IsEnabled=choices.IsEnabled=constants.IsEnabled=vertexColors.IsEnabled=convert.IsEnabled=pattern.IsEnabled=export.IsEnabled=chain.IsEnabled=false;try{int p=pattern.SelectedIndex;if(p>1)throw new InvalidDataException("Reduction fixture requires constant or deterministic grid pattern");status.Text="Running explicit reduction fixture: previous luminance .75, adaptation .375; chosen graph, not proven surface identity.";bool q=convert.IsChecked==true;var result=await Task.Run(()=>lab.ExecuteReductionFixture(p,.75f,.375f,q));json=JsonSerializer.Serialize(result,opts);trace.Text=json;image.Source=null;status.Text=$"{result.Stages.Length} chosen passes · final luminance {result.Stages[^1].Center[0]:G8}. {(q?"Software R32F conversion included.":"No target-format conversion.")} No native chain replay.";export.IsEnabled=true;}catch(Exception ex){status.Text=ex.Message;json=null;trace.Text="";image.Source=null;}finally{working=false;gpuFull.IsEnabled=gpuBloom.IsEnabled=gpuChain.IsEnabled=true;run.IsEnabled=gpu.IsEnabled=info[choices.SelectedIndex].Supported;gpuAll.IsEnabled=choices.IsEnabled=constants.IsEnabled=vertexColors.IsEnabled=convert.IsEnabled=pattern.IsEnabled=chain.IsEnabled=true;}};
        async Task Native(bool all){
            working=true;gpuFull.IsEnabled=gpuBloom.IsEnabled=gpuChain.IsEnabled=false;run.IsEnabled=gpu.IsEnabled=gpuAll.IsEnabled=choices.IsEnabled=constants.IsEnabled=vertexColors.IsEnabled=convert.IsEnabled=pattern.IsEnabled=export.IsEnabled=chain.IsEnabled=false;
            json=null;image.Source=null;trace.Text="";
            try {
                int p=pattern.SelectedIndex;int[] steps=all?Enumerable.Range(0,info.Length).ToArray():new[]{choices.SelectedIndex};
                var reports=new List<object>();int completed=0;var hwnd=new System.Windows.Interop.WindowInteropHelper(w).Handle;
                foreach(int step in steps){
                    status.Text=$"Preparing isolated GPU fixture {step} ({reports.Count+1}/{steps.Length})…";
                    try{
                        var c=all?lab.SuggestedPixelConstants(step):JsonSerializer.Deserialize<Dictionary<int,float[]>>(constants.Text)??throw new InvalidDataException("Invalid constant fixture");
                        var vc=all?info[step].Vertex.SamplerSlots.ToDictionary(i=>i,i=>new[]{.75f,0f,0f,1f}):JsonSerializer.Deserialize<Dictionary<int,float[]>>(vertexColors.Text)??throw new InvalidDataException("Invalid vertex sampler fixture");
                        var fixture=await Task.Run(()=>lab.PrepareNativeFixture(step,p,c,vc));
                        status.Text=$"Executing original shaders on isolated D3D9Ex device: step {step}, {fixture.Width}×{fixture.Height}…";
                        var report=D3DViewport.ExecuteHdrFixture(hwnd,fixture);completed++;reports.Add(new{Step=step,Completed=true,PixelConstants=c,VertexTextureColors=vc,Report=report});
                    }catch(Exception ex){reports.Add(new{Step=step,Completed=false,Error=ex.Message});}
                }
                json=JsonSerializer.Serialize(new{Scope="Synthetic GPU pass diagnostics; each pass uses a fresh device and explicit textures, not game state or native chain replay. Completion is not a parity verdict.",Pattern=p,Completed=completed,Requested=steps.Length,Passes=reports},opts);trace.Text=json;status.Text=$"{completed}/{steps.Length} GPU draws/readbacks completed. Review sample errors and capability failures; no automatic visual parity claim.";export.IsEnabled=true;
            }catch(Exception ex){status.Text=ex.Message;trace.Text="";json=null;}
            finally{working=false;gpuFull.IsEnabled=gpuBloom.IsEnabled=gpuChain.IsEnabled=true;run.IsEnabled=gpu.IsEnabled=info[choices.SelectedIndex].Supported;gpuAll.IsEnabled=choices.IsEnabled=constants.IsEnabled=vertexColors.IsEnabled=convert.IsEnabled=pattern.IsEnabled=chain.IsEnabled=true;}
        }
        gpuChain.Click+=async(_,_)=>{
            working=true;gpuFull.IsEnabled=gpuBloom.IsEnabled=gpuChain.IsEnabled=run.IsEnabled=gpu.IsEnabled=gpuAll.IsEnabled=choices.IsEnabled=constants.IsEnabled=vertexColors.IsEnabled=convert.IsEnabled=pattern.IsEnabled=export.IsEnabled=chain.IsEnabled=false;
            json=null;image.Source=null;trace.Text="";
            try{int p=pattern.SelectedIndex;if(p>1)throw new InvalidDataException("Native reduction requires constant or grid fixture");status.Text="Preparing eight R32F stages with previous luminance .75 and adaptation .375…";
                var fixture=await Task.Run(()=>lab.PrepareNativeReduction(p));status.Text="Executing eight passes on one isolated GPU device…";
                var report=D3DViewport.ExecuteHdrReduction(new System.Windows.Interop.WindowInteropHelper(w).Handle,fixture);json=JsonSerializer.Serialize(report,opts);trace.Text=json;status.Text=$"8/8 passes completed; GPU final luminance {report.Stages[^1].GpuCenter:G8}; CPU {report.Stages[^1].CpuCenter:G8}. Review per-pixel errors; no automatic parity verdict.";export.IsEnabled=true;
            }catch(Exception ex){status.Text=ex.Message;trace.Text="";json=null;}
            finally{working=false;gpuFull.IsEnabled=gpuBloom.IsEnabled=gpuChain.IsEnabled=true;run.IsEnabled=gpu.IsEnabled=info[choices.SelectedIndex].Supported;gpuAll.IsEnabled=choices.IsEnabled=constants.IsEnabled=vertexColors.IsEnabled=convert.IsEnabled=pattern.IsEnabled=chain.IsEnabled=true;}
        };
        gpuBloom.Click+=async(_,_)=>{
            working=true;gpuFull.IsEnabled=gpuBloom.IsEnabled=gpuChain.IsEnabled=run.IsEnabled=gpu.IsEnabled=gpuAll.IsEnabled=choices.IsEnabled=constants.IsEnabled=vertexColors.IsEnabled=convert.IsEnabled=pattern.IsEnabled=export.IsEnabled=chain.IsEnabled=false;
            json=null;image.Source=null;trace.Text="";
            try{int p=pattern.SelectedIndex;if(p>1)throw new InvalidDataException("Native bloom requires constant or grid fixture");status.Text="Preparing fourteen FP16 stages, explicit luminance .25 and threshold .125…";
                var fixture=await Task.Run(()=>lab.PrepareNativeBloom(p));status.Text="Executing bloom and five additive accumulation draws on one GPU device…";
                var report=D3DViewport.ExecuteHdrBloom(new System.Windows.Interop.WindowInteropHelper(w).Handle,fixture);json=JsonSerializer.Serialize(report,opts);trace.Text=json;status.Text=$"14/14 passes completed; final CPU/GPU center R {report.Stages[^1].CpuCenter[0]:G8} / {report.Stages[^1].GpuCenter[0]:G8}. Review per-channel errors; no automatic parity verdict.";export.IsEnabled=true;
            }catch(Exception ex){status.Text=ex.Message;trace.Text="";json=null;}
            finally{working=false;gpuFull.IsEnabled=gpuBloom.IsEnabled=gpuChain.IsEnabled=true;run.IsEnabled=gpu.IsEnabled=info[choices.SelectedIndex].Supported;gpuAll.IsEnabled=choices.IsEnabled=constants.IsEnabled=vertexColors.IsEnabled=convert.IsEnabled=pattern.IsEnabled=chain.IsEnabled=true;}
        };
        gpuFull.Click+=async(_,_)=>{
            working=true;gpuFull.IsEnabled=gpuBloom.IsEnabled=gpuChain.IsEnabled=run.IsEnabled=gpu.IsEnabled=gpuAll.IsEnabled=choices.IsEnabled=constants.IsEnabled=vertexColors.IsEnabled=convert.IsEnabled=pattern.IsEnabled=export.IsEnabled=chain.IsEnabled=false;
            json=null;image.Source=null;trace.Text="";
            try{int p=pattern.SelectedIndex;if(p>1)throw new InvalidDataException("Full graph requires constant or grid fixture");status.Text="Preparing 31-node candidate graph; synthetic external textures, linked luminance, bloom and edge maps…";
                var fixture=await Task.Run(()=>lab.PrepareNativeFull(p));status.Text="Executing 31 passes on one isolated GPU device…";
                var report=D3DViewport.ExecuteHdrFull(new System.Windows.Interop.WindowInteropHelper(w).Handle,lab,fixture);json=JsonSerializer.Serialize(report,opts);trace.Text=json;status.Text=$"31/31 passes completed; {report.Stages.Sum(x=>x.Samples.Length)} conditioned CPU/GPU samples. Not a final display resolve or automatic parity verdict.";export.IsEnabled=true;
            }catch(Exception ex){status.Text=ex.Message;trace.Text="";json=null;}
            finally{working=false;gpuFull.IsEnabled=gpuBloom.IsEnabled=gpuChain.IsEnabled=true;run.IsEnabled=gpu.IsEnabled=info[choices.SelectedIndex].Supported;gpuAll.IsEnabled=choices.IsEnabled=constants.IsEnabled=vertexColors.IsEnabled=convert.IsEnabled=pattern.IsEnabled=chain.IsEnabled=true;}
        };
        gpu.Click+=async(_,_)=>await Native(false);gpuAll.Click+=async(_,_)=>await Native(true);
        export.Click+=(_,_)=>{if(json==null)return;var dlg=new SaveFileDialog{Filter="HDR sample trace JSON|*.json",FileName="hdr-pass-synthetic.json"};if(dlg.ShowDialog(w)==true)try{File.WriteAllText(dlg.FileName,json);}catch(Exception ex){MessageBox.Show(w,ex.Message);}};w.ShowDialog();
    }
}
