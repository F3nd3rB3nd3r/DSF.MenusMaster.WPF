using System.IO;
using System.Diagnostics;
using System.Windows.Threading;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using DSF.MenusMaster.Core;
using MenuPage=DSF.MenusMaster.Core.Page;

namespace DSF.MenusMaster.Editor;

/// <summary>Persistent, revision-scoped scene/channel/key browser. Scrubbing never writes package bytes.</summary>
internal sealed class WorkspaceAnimationPane : StackPanel {
    readonly TextBlock membershipStatus=new(){TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,8,0)};
    readonly Button registerMember=new(){Content="Register in scene"},unregisterMember=new(){Content="Unregister from scene"};
    readonly CheckBox autoKey=new(){Content="Auto Key in Properties",VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(8,0,0,0),
        ToolTip="Apply numeric position and scale changes as keys at the current playhead in the selected secondary scene."};
    readonly ComboBox scenes=new(){DisplayMemberPath="Display"};
    readonly ListBox tracks=new(){MaxHeight=160};
    readonly ListBox keys=new(){MaxHeight=112};
    readonly Slider scrub=new(){Minimum=0,Maximum=1};
    readonly TextBox sceneName=new(){Text="NewScene"},sceneFirst=new(){Text="0"},sceneLast=new(){Text="30"};
    sealed record ChannelChoice(int Id,string Label);
    readonly ComboBox createChannelType=new(){DisplayMemberPath=nameof(ChannelChoice.Label),SelectedValuePath=nameof(ChannelChoice.Id)};

    void BindChannelChoices(AdChannelCatalog? catalog){
        int selected=createChannelType.SelectedValue is int id?id:0;
        createChannelType.ItemsSource=WorkspaceAnimation.AuthorableFloatChannels
            .Select(ch=>new ChannelChoice(ch,catalog?.Label((uint)ch)??$"Channel {ch}")).ToArray();
        createChannelType.SelectedValue=selected;
    }
    readonly TextBox channelFirst=new(){Text="0"},channelLast=new(){Text="1"};
    readonly TextBox authoredKeys=new(){Text="",AcceptsReturn=true,MinHeight=48,TextWrapping=TextWrapping.Wrap};
    readonly CheckBox convertConstant=new(){Content="Replace an existing private constant float channel"};
    readonly Button createChannel=new(){Content="Author linear channel on selected object"};
    readonly Button createScene=new(){Content="Create independent scene"};
    readonly TextBox frame=new(),keyFrame=new(),keyValue=new(),filter=new(),tcb=new();
    readonly CheckBox selectedOnly=new(){Content="Selected object only"},renderOnRelease=new(){Content="Render on scrub",IsChecked=true,ToolTip="Render after manual scrubbing or frame selection; playback uses Live preview."};
    readonly TextBlock details=new(){TextWrapping=TextWrapping.Wrap},sample=new(){TextWrapping=TextWrapping.Wrap},message=new(){TextWrapping=TextWrapping.Wrap},keyFeedback=new(){TextWrapping=TextWrapping.Wrap};
    readonly WorkspaceDopeSheet sheet=new();readonly Slider timelineZoom=new(){Minimum=1,Maximum=5,Value=1,Width=100,TickFrequency=1};readonly TextBlock sheetInfo=new(){TextWrapping=TextWrapping.Wrap};
    ScrollViewer? trackScroll,sheetViewport,keyScroll;
    readonly Canvas graph=new(){Height=112,Background=Brushes.Black,ClipToBounds=true};
    TimelineScene? graphScene;TimelineTrack? graphTrack;double graphWidth,graphHeight;Line? graphPlayhead;
    void ClearGraph(){graph.Children.Clear();graphScene=null;graphTrack=null;graphPlayhead=null;}
    readonly Button load=new(){Content="Reload",ToolTip="Reload animation data for the current page; normally loaded automatically."},render=new(){Content="Render frame"},apply=new(){Content="Apply key"},insert=new(){Content="Insert before",ToolTip="Leave the frame unchanged to insert a key halfway between the selected key and the preceding key."},remove=new(){Content="Remove interior"},applyTcb=new(){Content="Apply TCB"};
    readonly Button playback=new(){Content="▶ Play",ToolTip="Play the current scene"},previousKey=new(){Content="◀◆",ToolTip="Previous key on selected track"},nextKey=new(){Content="◆▶",ToolTip="Next key on selected track"};
    readonly CheckBox loopPlayback=new(){Content="Loop timeline",IsChecked=true},previewPlayback=new(){Content="Live preview",IsChecked=true,ToolTip="Update the viewport while playing; slow frames are skipped. Turn off for playhead-only playback."};
    readonly TextBox previewRate=new(){Text="30",Width=55,ToolTip="Assumed frame timebase; original native timebase is not authenticated."};
    readonly ComboBox playbackSpeed=new(){ItemsSource=new[]{"0.25×","0.5×","1×","2×","4×"},SelectedIndex=2,Width=76,ToolTip="Preview speed relative to the assumed timebase; does not modify animation data."};
    public event Action? PreferencesChanged;
    public void ApplyTheme(string theme)=>sheet.ApplyTheme(theme);
    public void ApplyPreferences(WorkspacePreferences p){ApplyTheme(p.Theme);previewRate.Text=p.Timebase.ToString(CultureInfo.InvariantCulture);playbackSpeed.SelectedItem=p.Speed;liveLimit.SelectedItem=p.PreviewCap;previewPlayback.IsChecked=p.LivePreview;loopPlayback.IsChecked=p.Loop;renderOnRelease.IsChecked=p.RenderOnScrub;}
    public void CapturePreferences(WorkspacePreferences p){if(double.TryParse(previewRate.Text,NumberStyles.Float,CultureInfo.InvariantCulture,out double f)&&double.IsFinite(f)&&f>=1&&f<=120)p.Timebase=f;p.Speed=playbackSpeed.SelectedItem as string??"1×";p.PreviewCap=liveLimit.SelectedItem as string??"Auto";p.LivePreview=LivePreview;p.Loop=loopPlayback.IsChecked==true;p.RenderOnScrub=renderOnRelease.IsChecked==true;}
    public void MarkLoading(){details.Text="Preparing page animations…";}
    public void MarkLoadFailed(string error){details.Text="Automatic timeline load failed. Use Reload to retry.";message.Text=error;}
    readonly DispatcherTimer playbackTimer=new(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(16)};
    readonly ComboBox liveLimit=new(){ItemsSource=new[]{"Auto","5","15","30","60"},SelectedIndex=0,Width=76,ToolTip="Auto presents up to 60 FPS as preparation allows. Other values cap preview presentation; scene speed is unchanged."};
    readonly Button stop=new(){Content="■ Stop",ToolTip="Stop playback and return to the first frame"};
    readonly TextBlock playbackInfo=new(){Text="Preview idle",VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(5,0,0,0)};
    readonly Queue<long> presented=new();long lastRateUpdate;int dropped,shown;double measuredFps;
    public object PlaybackStatistics=>new{IsPlaying,LivePreview,PreviewCap=liveLimit.SelectedItem as string,Presented=shown,SkippedRequests=dropped,LastMeasuredFps=measuredFps};
    public event Action<bool>? PlaybackFrameRequested; // true: final non-looping frame
    public event Action? PlaybackInvalidated;
    public bool IsPlaying=>playbackTimer.IsEnabled;
    public bool LivePreview=>previewPlayback.IsChecked==true;
    public void CountSkippedFrame()=>dropped++;
    public void ReportPresentedFrame(){shown++;long now=Stopwatch.GetTimestamp();presented.Enqueue(now);while(presented.Count>1&&Stopwatch.GetElapsedTime(presented.Peek(),now).TotalSeconds>1.5)presented.Dequeue();if(lastRateUpdate!=0&&Stopwatch.GetElapsedTime(lastRateUpdate,now).TotalSeconds<.35)return;lastRateUpdate=now;double seconds=Stopwatch.GetElapsedTime(presented.Peek(),now).TotalSeconds;double fps=seconds>0?(presented.Count-1)/seconds:0;measuredFps=fps;playbackInfo.Text=$"{(IsPlaying?"Preview":"Stopped · last preview")} {fps:F1} fps · {dropped} requests skipped";}
    public void ReportPlaybackFailure(string error){StopPlayback();message.Text="Playback preview stopped: "+error;playbackInfo.Text="Preview failed";}
    readonly Stopwatch playbackClock=new();double playbackStart,playbackRate,nextPreviewAt;
    sealed record KeyDrag(TimelineTrack Track,int Offset,double First,double Last,double Lo,double Hi,double Width,double Height);
    KeyDrag? drag; Point dragOrigin; bool dragMoved;
    MenuPage? page;bool authenticated,binding,loaded;int? selectedObject;IReadOnlyList<TimelineScene> rows=Array.Empty<TimelineScene>();
    sealed record TrackItem(TimelineTrack Row,string Label){public override string ToString()=>Label;}
    sealed record KeyItem(int Index,int? Offset,double Frame,double Value,int Shape){public override string ToString()=>$"{Index}: {F(Frame)} → {F(Value)} (shape {Shape})";}
    TimelineScene? Scene=>scenes.SelectedItem as TimelineScene;
    TimelineTrack? Track=>(tracks.SelectedItem as TrackItem)?.Row;
    KeyItem? Key=>keys.SelectedItem as KeyItem;
    public bool IsTimelineLoaded=>loaded;
    public event Action? LoadRequested;public event Action? RenderRequested;public event Action<string>? EditRequested;public event Action<int>? ObjectRequested;
    public event Action? AutoKeyContextChanged;
    public bool AutoKeyArmed=>autoKey.IsChecked==true;
    public (TimelineScene Scene,float Frame)? AutoKeyContext=>AutoKeyArmed&&!IsPlaying&&WorkspaceAnimation.SupportsSecondaryScene(Scene)&&Scene is { } scene
        ? (scene,(float)scrub.Value) : null;
    public void DisableAutoKey()=>autoKey.IsChecked=false;
    public void SubmitAutoKey(string step)=>EditRequested?.Invoke(step);
    static string F(double n)=>n.ToString("G9",CultureInfo.InvariantCulture);
    static TextBlock Label(string s)=>new(){Text=s,Margin=new Thickness(0,5,0,2),TextWrapping=TextWrapping.Wrap};
    public WorkspaceAnimationPane(){
        Margin=new Thickness(4);
        var header=new WrapPanel();header.Children.Add(load);header.Children.Add(Label("Scene"));scenes.Width=240;header.Children.Add(scenes);header.Children.Add(details);foreach(var control in header.Children.OfType<Control>())WorkspaceTheme.Compact(control);Children.Add(header);message.Margin=new Thickness(0,2,0,2);Children.Add(message);
        var membership=new WrapPanel();membership.Children.Add(membershipStatus);membership.Children.Add(registerMember);membership.Children.Add(unregisterMember);membership.Children.Add(autoKey);Children.Add(membership);
        registerMember.Click+=(_,_)=>Try(()=>EditMembership(true));unregisterMember.Click+=(_,_)=>Try(()=>EditMembership(false));
        autoKey.Checked+=(_,_)=>UpdateSceneTools();autoKey.Unchecked+=(_,_)=>UpdateSceneTools();
        var transport=new WrapPanel();frame.Width=75;previewRate.Width=48;foreach(var (label,kind) in new[]{("⏮",-2),("◀",-1),("▶",1),("⏭",2)}){var jump=new Button{Content=label,ToolTip=kind switch{-2=>"First frame",-1=>"Previous frame",1=>"Next frame",_=>"Last frame"},MinWidth=32,Margin=new Thickness(0,0,4,4)};jump.Click+=(_,_)=>Try(()=>Jump(kind));transport.Children.Add(jump);}transport.Children.Add(previousKey);transport.Children.Add(nextKey);previousKey.Click+=(_,_)=>Try(()=>JumpKey(-1));nextKey.Click+=(_,_)=>Try(()=>JumpKey(1));transport.Children.Add(Label("Frame"));transport.Children.Add(frame);transport.Children.Add(render);transport.Children.Add(playback);transport.Children.Add(stop);transport.Children.Add(Label("Speed"));transport.Children.Add(playbackSpeed);var timingSettings=new Expander{Header="Timebase…",Content=new StackPanel{Children={Label("Assumed FPS (not recovered from game)"),previewRate}},Margin=new Thickness(4,0,4,0)};transport.Children.Add(timingSettings);transport.Children.Add(loopPlayback);transport.Children.Add(previewPlayback);transport.Children.Add(Label("Preview cap"));transport.Children.Add(liveLimit);transport.Children.Add(renderOnRelease);transport.Children.Add(playbackInfo);foreach(var control in transport.Children.OfType<Control>()){if(control is Button or ComboBox or TextBox)WorkspaceTheme.Compact(control);control.VerticalAlignment=VerticalAlignment.Center;control.Margin=new Thickness(0,0,3,0);}foreach(var label in transport.Children.OfType<TextBlock>()){label.VerticalAlignment=VerticalAlignment.Center;label.Margin=new Thickness(3,0,3,0);}Children.Add(transport);Children.Add(scrub);scrub.ToolTip="Scrub the scene frame. Fractional frames remain supported.";
        var columns=new Grid();columns.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(245)});columns.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star),MinWidth=220});columns.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(300)});
        var left=new StackPanel{Margin=new Thickness(0,0,6,0)};left.Children.Add(Label("Channels / object names"));left.Children.Add(filter);left.Children.Add(selectedOnly);left.Children.Add(tracks);trackScroll=new ScrollViewer{Content=left,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,MaxHeight=220};columns.Children.Add(trackScroll);
        var middle=new StackPanel();var zoomBar=new WrapPanel();zoomBar.Children.Add(Label("Time zoom"));zoomBar.Children.Add(timelineZoom);zoomBar.Children.Add(sheetInfo);middle.Children.Add(zoomBar);var sheetScroll=new ScrollViewer{Content=sheet,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Height=118};sheetViewport=sheetScroll;middle.Children.Add(sheetScroll);middle.Children.Add(graph);middle.Children.Add(sample);Grid.SetColumn(middle,1);columns.Children.Add(middle);
        var right=new StackPanel{Margin=new Thickness(6,0,0,0)};right.Children.Add(Label("Keys (select to scrub)"));right.Children.Add(keys);right.Children.Add(Label("Key frame / value"));var fields=new Grid();fields.ColumnDefinitions.Add(new ColumnDefinition());fields.ColumnDefinitions.Add(new ColumnDefinition());Grid.SetColumn(keyValue,1);fields.Children.Add(keyFrame);fields.Children.Add(keyValue);right.Children.Add(fields);var buttons=new WrapPanel();buttons.Children.Add(apply);buttons.Children.Add(insert);buttons.Children.Add(remove);right.Children.Add(buttons);right.Children.Add(keyFeedback);right.Children.Add(Label("TCB tension, continuity, bias"));right.Children.Add(tcb);right.Children.Add(applyTcb);
        var sceneTools=new StackPanel();sceneTools.Children.Add(Label("Name / first frame / last frame"));sceneTools.Children.Add(sceneName);sceneTools.Children.Add(sceneFirst);sceneTools.Children.Add(sceneLast);sceneTools.Children.Add(createScene);right.Children.Add(new Expander{Header="Create independent scene",Content=sceneTools});
        var channelTools=new StackPanel();channelTools.Children.Add(Label("Selected scene and hierarchy object"));channelTools.Children.Add(createChannelType);channelTools.Children.Add(channelFirst);channelTools.Children.Add(channelLast);channelTools.Children.Add(Label("Optional frame,value pairs (one per line)"));channelTools.Children.Add(authoredKeys);channelTools.Children.Add(convertConstant);channelTools.Children.Add(createChannel);right.Children.Add(new Expander{Header="Author channel",Content=channelTools});var rightScroll=new ScrollViewer{Content=right,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,MaxHeight=260};keyScroll=rightScroll;Grid.SetColumn(rightScroll,2);columns.Children.Add(rightScroll);Children.Add(columns);
        sheetScroll.SizeChanged+=(_,_)=>RefreshSheetWidth(sheetScroll.ViewportWidth);sheetScroll.ScrollChanged+=(_,e)=>{if(Math.Abs(e.ViewportWidthChange)>.5)RefreshSheetWidth(sheetScroll.ViewportWidth);};timelineZoom.ValueChanged+=(_,_)=>RefreshSheetWidth(sheetScroll.ViewportWidth);sheet.MarkerPressed+=()=>StopPlayback();sheet.MarkerReleased+=(sc,t,i,f,moved)=>Try(()=>SelectSheetKey(sc,t,i,f,moved));sheet.TrackFrameRequested+=(id,f)=>Try(()=>{StopPlayback();var item=(tracks.ItemsSource as IEnumerable<TrackItem>)?.FirstOrDefault(t=>t.Row.Track.Offset==id);if(item!=null)tracks.SelectedItem=item;SetFrame(f);if(renderOnRelease.IsChecked==true)RenderRequested?.Invoke();});sheet.FrameRequested+=f=>Try(()=>{StopPlayback();SetFrame(f);if(renderOnRelease.IsChecked==true)RenderRequested?.Invoke();});

        createChannel.Click+=(_,_)=>Try(()=>{if(page==null||Scene is not TimelineScene sc||selectedObject is not int o||createChannelType.SelectedValue is not int channel)throw new InvalidOperationException("Select a scene, hierarchy object and channel.");var authored=string.IsNullOrWhiteSpace(authoredKeys.Text)?new[]{new AuthoredFloatKey((float)sc.Scene.First,WorkspaceAuthoring.ReadNumber(channelFirst.Text)),new AuthoredFloatKey((float)sc.Scene.Last,WorkspaceAuthoring.ReadNumber(channelLast.Text))}:authoredKeys.Text.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries).Select(line=>{var pair=line.Split(',');if(pair.Length!=2)throw new InvalidDataException("Use frame,value on each line.");return new AuthoredFloatKey(WorkspaceAuthoring.ReadNumber(pair[0]),WorkspaceAuthoring.ReadNumber(pair[1]));}).ToArray();EditRequested?.Invoke(WorkspaceAnimation.AuthorFloatChannelStep(page,sc.Scene.Name,o,channel,authored,convertConstant.IsChecked==true,authenticated));});
        createScene.Click+=(_,_)=>Try(()=>{if(page==null)throw new InvalidOperationException("Select a page first.");EditRequested?.Invoke(WorkspaceAnimation.CreateSceneStep(page,sceneName.Text,WorkspaceAuthoring.ReadNumber(sceneFirst.Text),WorkspaceAuthoring.ReadNumber(sceneLast.Text),authenticated));});
        load.Click+=(_,_)=>LoadRequested?.Invoke();render.Click+=(_,_)=>Try(()=>{SetFrame(ParseFrame());RenderRequested?.Invoke();});
        scenes.SelectionChanged+=(_,_)=>{if(!binding)BindScene(null);};filter.TextChanged+=(_,_)=>{if(!binding)BindTracks(Track?.Track.Offset);};selectedOnly.Checked+=(_,_)=>BindTracks(Track?.Track.Offset);selectedOnly.Unchecked+=(_,_)=>BindTracks(Track?.Track.Offset);
        tracks.SelectionChanged+=(_,_)=>{if(!binding){BindKeys(null);if(Track is TimelineTrack t)ObjectRequested?.Invoke(t.Track.Object);}};
        keys.SelectionChanged+=(_,_)=>{if(!binding&&Key is KeyItem k){StopPlayback();keyFrame.Text=F(k.Frame);keyValue.Text=F(k.Value);SetFrame(k.Frame);UpdateTcb();UpdateButtons();}};
        scrub.ValueChanged+=(_,_)=>{if(!binding){frame.Text=F(scrub.Value);Draw();if(AutoKeyArmed&&!IsPlaying)AutoKeyContextChanged?.Invoke();}};scrub.PreviewMouseLeftButtonDown+=(_,_)=>StopPlayback();scrub.PreviewKeyDown+=(_,e)=>{if(e.Key is System.Windows.Input.Key.Left or System.Windows.Input.Key.Right or System.Windows.Input.Key.Up or System.Windows.Input.Key.Down or System.Windows.Input.Key.Home or System.Windows.Input.Key.End or System.Windows.Input.Key.PageUp or System.Windows.Input.Key.PageDown)StopPlayback();};scrub.PreviewMouseLeftButtonUp+=(_,_)=>{if(renderOnRelease.IsChecked==true&&Scene!=null)RenderRequested?.Invoke();};
        frame.KeyDown+=(_,e)=>{if(e.Key==System.Windows.Input.Key.Enter){Try(()=>{SetFrame(ParseFrame());RenderRequested?.Invoke();});e.Handled=true;}};
        graph.SizeChanged+=(_,_)=>Draw();graph.MouseLeftButtonDown+=(_,e)=>BeginGraphDrag(e);graph.MouseMove+=(_,e)=>MoveGraphDrag(e);graph.MouseLeftButtonUp+=(_,e)=>EndGraphDrag(e);graph.LostMouseCapture+=(_,_)=>{drag=null;dragMoved=false;};
        playback.Click+=(_,_)=>Try(TogglePlayback);stop.Click+=(_,_)=>Try(()=>{StopPlayback();if(Scene is TimelineScene sc){SetFrame(sc.Scene.First);if(LivePreview)PlaybackFrameRequested?.Invoke(true);else if(renderOnRelease.IsChecked==true)RenderRequested?.Invoke();}});
        previewPlayback.Unchecked+=(_,_)=>{PlaybackInvalidated?.Invoke();playbackInfo.Text="Playhead only";};previewPlayback.Checked+=(_,_)=>{nextPreviewAt=0;presented.Clear();dropped=shown=0;measuredFps=0;lastRateUpdate=0;if(IsPlaying)playbackInfo.Text="Preparing preview…";};
        PreviewKeyDown+=(_,e)=>{if(e.Key==System.Windows.Input.Key.Space&&Keyboard.Modifiers==ModifierKeys.None&&Keyboard.FocusedElement is not (TextBox or ComboBox or System.Windows.Controls.Primitives.ButtonBase or Slider)){if(Scene!=null){e.Handled=true;Try(TogglePlayback);}}};
        playbackSpeed.SelectionChanged+=(_,_)=>{StopPlayback();PreferencesChanged?.Invoke();};previewRate.LostFocus+=(_,_)=>{StopPlayback();PreferencesChanged?.Invoke();};liveLimit.SelectionChanged+=(_,_)=>PreferencesChanged?.Invoke();foreach(var check in new[]{previewPlayback,loopPlayback,renderOnRelease}){check.Checked+=(_,_)=>PreferencesChanged?.Invoke();check.Unchecked+=(_,_)=>PreferencesChanged?.Invoke();}
        playbackTimer.Tick+=(_,_)=>Try(PlaybackTick);Unloaded+=(_,_)=>StopPlayback();
        apply.Click+=(_,_)=>Try(()=>Edit(false,false),keyFeedback);insert.Click+=(_,_)=>Try(()=>Edit(true,false),keyFeedback);remove.Click+=(_,_)=>Try(()=>Edit(false,true),keyFeedback);applyTcb.Click+=(_,_)=>Try(()=>{if(page==null||Track is not TimelineTrack t||Key?.Offset is not int k)throw new InvalidOperationException("Select a private TCB key.");var step=WorkspaceAnimation.TcbStep(page,t,k,tcb.Text.Split(',').Select(WorkspaceAuthoring.ReadNumber).ToArray(),authenticated);if(step!=null)EditRequested?.Invoke(step);});SetPage(null,false);
    }
    public void SetWorkspaceHeight(double height){
        // Keep useful minimum dimensions; the dock itself scrolls when space is limited.
        double extra=Math.Max(0,height-310);
        if(trackScroll!=null)trackScroll.MaxHeight=220+extra;
        if(keyScroll!=null)keyScroll.MaxHeight=260+extra;
        if(sheetViewport!=null)sheetViewport.Height=118+extra*.65;
        tracks.MaxHeight=160+extra;keys.MaxHeight=112+extra*.35;graph.Height=112+extra*.35;
    }
    public void RequestLoadIfNeeded(){if(!loaded&&page?.Version==173)LoadRequested?.Invoke();}
    public void PausePlayback()=>StopPlayback();
    void RefreshSheetWidth(double width){if(double.IsFinite(width)&&width>0)sheet.Width=Math.Clamp(width*timelineZoom.Value,220,5000);}
    void RefreshSheet(){var visible=(tracks.ItemsSource as IEnumerable<TrackItem>)?.Select(t=>t.Row).ToArray()??Array.Empty<TimelineTrack>();sheet.SetData(Scene,visible,Track?.Track.Offset,scrub.Value,authenticated,Key?.Index);sheetInfo.Text=visible.Length>WorkspaceDopeSheet.TrackLimit?$"First {WorkspaceDopeSheet.TrackLimit} of {visible.Length} tracks · filter to see others":$"{visible.Length} tracks · gold = private keys; gray = read-only";}
    void Try(Action a, TextBlock? feedback = null){var output=feedback??message;try{a();output.Text="";}catch(Exception ex) when(ex is InvalidDataException or InvalidOperationException or ArgumentException or OverflowException){output.Text=ex.Message;}}
    public void SetPage(MenuPage? next,bool canAuthor,bool preserveAutoKey=false){StopPlayback();drag=null;page=next;authenticated=canAuthor;convertConstant.IsChecked=false;loaded=false;rows=Array.Empty<TimelineScene>();BindChannelChoices(null);binding=true;try{scenes.ItemsSource=null;tracks.ItemsSource=null;keys.ItemsSource=null;frame.Text=keyFrame.Text=keyValue.Text=tcb.Text="";scrub.Minimum=0;scrub.Maximum=1;scrub.Value=0;}finally{binding=false;}if(!preserveAutoKey||!canAuthor)DisableAutoKey();details.Text=next?.Version==173?"Preparing page animations…":"Timeline preview requires SDF 173.";message.Text="";load.IsEnabled=next?.Version==173;createScene.IsEnabled=next?.Version==173&&canAuthor;createChannel.IsEnabled=createScene.IsEnabled;Draw();UpdateButtons();UpdateSceneTools();}
    public void SetSelectedObject(int? id){if(selectedObject==id)return;selectedObject=id;if(loaded){if(selectedOnly.IsChecked==true)BindTracks(Track?.Track.Offset);else if(id!=null&&Track?.Track.Object!=id&&Scene?.Tracks.FirstOrDefault(t=>t.Track.Object==id) is TimelineTrack match)BindTracks(match.Track.Offset);}UpdateSceneTools();}
    MenuObject? HierarchyObject=>page?.Objects.FirstOrDefault(o=>o.Offset==selectedObject);
    void UpdateSceneTools(){
        var obj=HierarchyObject;
        var info=WorkspaceAnimation.Membership(Scene,obj?.Offset);
        membershipStatus.Text=info.Status switch{
            SceneMembershipStatus.Absent=>$"{obj!.Name} · absent from scene",
            SceneMembershipStatus.Empty=>$"{obj!.Name} · registered, no tracks",
            SceneMembershipStatus.Tracked=>$"{obj!.Name} · registered, {info.TrackCount} serialized track(s)",
            SceneMembershipStatus.Ambiguous=>$"{obj!.Name} · ambiguous scene membership",
            _=>"Select a scene and hierarchy object"
        };
        bool canEdit=page!=null&&obj!=null&&authenticated&&WorkspaceAnimation.SupportsSecondaryScene(Scene);
        bool canChange=canEdit&&WorkspaceAnimation.SupportsSceneMembership(page!,obj!);
        registerMember.IsEnabled=canChange&&info.Status==SceneMembershipStatus.Absent&&
            rows.Any(row=>row.Scene.Name=="Main"&&WorkspaceAnimation.Membership(row,obj!.Offset).Status is SceneMembershipStatus.Empty or SceneMembershipStatus.Tracked);
        unregisterMember.IsEnabled=canChange&&info.Status==SceneMembershipStatus.Empty;
        autoKey.IsEnabled=AutoKeyArmed||canEdit&&WorkspaceAuthoring.VisualClass(obj!);
        AutoKeyContextChanged?.Invoke();
    }
    void EditMembership(bool register){
        if(page==null||Scene is not { } scene||HierarchyObject is not { } obj)throw new InvalidOperationException("Select a scene and hierarchy object.");
        EditRequested?.Invoke(WorkspaceAnimation.SceneMembershipStep(page,scene,obj,register,authenticated));
    }
    public TimelineBookmark? Bookmark()=>Scene is TimelineScene s?new(s.Scene.Offset,s.Scene.Name,Track?.Track.Offset,Track?.Track.Object,Track?.Track.Channel,Key?.Offset,scrub.Value):null;
    public void SetData(IReadOnlyList<TimelineScene> data,TimelineBookmark? restore=null){rows=data;loaded=true;BindChannelChoices(rows.FirstOrDefault()?.Catalog);binding=true;try{scenes.ItemsSource=rows;scenes.SelectedItem=restore==null?rows.FirstOrDefault():rows.FirstOrDefault(s=>s.Scene.Offset==restore.Scene&&s.Scene.Name==restore.SceneName);if(scenes.SelectedItem==null)scenes.SelectedIndex=0;}finally{binding=false;}BindScene(restore);}
    void BindScene(TimelineBookmark? restore){StopPlayback();binding=true;try{if(Scene is TimelineScene s){scrub.Minimum=Math.Min(scrub.Minimum,s.Scene.First);scrub.Maximum=Math.Max(scrub.Maximum,s.Scene.Last);scrub.Minimum=s.Scene.First;scrub.Maximum=s.Scene.Last;scrub.Value=WorkspaceAnimation.ClampFrame(s.Scene,restore?.Scene==s.Scene.Offset?restore.Frame:s.Scene.First);frame.Text=F(scrub.Value);details.Text=$"{F(s.Scene.First)} … {F(s.Scene.Last)} frames · {s.Tracks.Count} decoded · {s.Scene.Omitted} omitted · flags 0x{s.Scene.Flags:X}";}else{details.Text="No authored scenes decoded.";frame.Text="";}}finally{binding=false;}var t=restore?.Scene==Scene?.Scene.Offset?Scene?.Tracks.FirstOrDefault(x=>x.Track.Offset==restore?.Track&&x.Track.Object==restore?.Object&&x.Track.Channel==restore?.Channel):null;BindTracks(t?.Track.Offset??Scene?.Tracks.FirstOrDefault(x=>x.Track.Object==selectedObject)?.Track.Offset,t!=null?restore?.Key:null);UpdateSceneTools();}
    void BindTracks(int? restore,int? key=null){binding=true;try{string q=filter.Text.Trim();var list=Scene?.Tracks.Where(t=>(selectedOnly.IsChecked!=true||t.Track.Object==selectedObject)&&(q.Length==0||t.ObjectName.Contains(q,StringComparison.OrdinalIgnoreCase)||t.ChannelLabel.Contains(q,StringComparison.OrdinalIgnoreCase)||$"ch {t.Track.Channel}".Contains(q,StringComparison.OrdinalIgnoreCase)||$"0x{t.Track.Offset:X}".Contains(q,StringComparison.OrdinalIgnoreCase))).Select(t=>new TrackItem(t,$"{t.ObjectName} · {t.ChannelLabel} · {(t.Editable!=null&&authenticated?"editable":t.Track.Constant!=null?"constant":"read-only")}")).ToArray()??Array.Empty<TrackItem>();tracks.ItemsSource=list;tracks.SelectedItem=list.FirstOrDefault(t=>t.Row.Track.Offset==restore);if(tracks.SelectedItem==null&&list.Length>0)tracks.SelectedIndex=0;}finally{binding=false;}BindKeys(key);}
    void BindKeys(int? restore){binding=true;try{var t=Track;var list=t==null?Array.Empty<KeyItem>():t.Track.Keys.Select((k,i)=>new KeyItem(i,t.Editable?.Keys[i].Offset,k.Frame,k.Value,k.Shape)).ToArray();keys.ItemsSource=list;keys.SelectedItem=list.FirstOrDefault(k=>restore!=null&&k.Offset==restore);if(keys.SelectedItem==null&&list.Length>0)keys.SelectedIndex=0;keyFrame.Text=Key is KeyItem a?F(a.Frame):"";keyValue.Text=Key is KeyItem b?F(b.Value):"";}finally{binding=false;}UpdateTcb();Draw();UpdateButtons();}
    void UpdateTcb(){tcb.Text=Key is KeyItem k&&k.Shape==0&&Track is TimelineTrack t?string.Join(", ",t.Track.Keys[k.Index].Parameters.Take(3).Select(F)):"";}
    void UpdateButtons(){bool edit=authenticated&&page?.Version==173&&Track?.Editable!=null&&Key?.Offset!=null;keyFrame.IsReadOnly=keyValue.IsReadOnly=!edit;apply.IsEnabled=edit;insert.IsEnabled=edit&&Key!.Index>0&&Track!.Track.Keys.Count<128;remove.IsEnabled=edit&&Key!.Index>0&&Key.Index<Track!.Track.Keys.Count-1&&Track.Track.Keys.Count>2;applyTcb.IsEnabled=edit&&Key?.Shape==0;tcb.IsReadOnly=!applyTcb.IsEnabled;render.IsEnabled=scrub.IsEnabled=frame.IsEnabled=playback.IsEnabled=stop.IsEnabled=Scene!=null;previousKey.IsEnabled=nextKey.IsEnabled=(Track?.Track.Keys.Count??0)>0;
        keyFeedback.Text = Key switch
        {
            null => "",
            _ when !edit => "This track is read-only.",
            { Index: 0 } => "To insert a key, select the later key of the pair.",
            _ when !insert.IsEnabled => "This track has reached the 128-key limit.",
            _ => ""
        };
    }
    double ParseFrame(){if(!double.TryParse(frame.Text,NumberStyles.Float,CultureInfo.InvariantCulture,out double f)||!double.IsFinite(f))throw new InvalidDataException("Enter a finite frame using a decimal point.");return f;}
    void SetFrame(double f){if(Scene is not TimelineScene s)return;var next=WorkspaceAnimation.ClampFrame(s.Scene,f);if(scrub.Value!=next&&!binding)scrub.Value=next;else{scrub.Value=next;frame.Text=F(scrub.Value);Draw();}}
    void Jump(int kind){if(Scene is not TimelineScene sc)throw new InvalidOperationException("Select a scene first.");StopPlayback();SetFrame(kind switch{-2=>sc.Scene.First,2=>sc.Scene.Last,_=>scrub.Value+kind});if(renderOnRelease.IsChecked==true)RenderRequested?.Invoke();}
    void SelectSheetKey(TimelineScene source,TimelineTrack target,int index,double proposed,bool moved){
        StopPlayback();if(!ReferenceEquals(Scene,source)||index<0||index>=target.Track.Keys.Count)return;
        var item=(tracks.ItemsSource as IEnumerable<TrackItem>)?.FirstOrDefault(t=>ReferenceEquals(t.Row,target));if(item==null)return;
        tracks.SelectedItem=item;if(!ReferenceEquals(Track,target)||!ReferenceEquals(Scene,source))return;
        keys.SelectedItem=(keys.ItemsSource as IEnumerable<KeyItem>)?.FirstOrDefault(k=>k.Index==index);
        if(Key?.Index!=index)return;
        var original=target.Track.Keys[index];SetFrame(original.Frame);
        if(moved&&authenticated&&page?.Version==173&&target.Editable!=null&&Key?.Offset is int offset){
            // Do not reorder or clamp into neighbors. The existing compiler is the authority.
            string? step=WorkspaceAnimation.TimedKeyStep(page,target,offset,(float)proposed,(float)original.Value,authenticated);
            if(step!=null){EditRequested?.Invoke(step);return;}
        }
        if(renderOnRelease.IsChecked==true)RenderRequested?.Invoke();
    }
    void JumpKey(int direction){
        if(Track==null)return;StopPlayback();var candidates=(keys.ItemsSource as IEnumerable<KeyItem>)?.Where(k=>double.IsFinite(k.Frame))??Enumerable.Empty<KeyItem>();
        var next=direction<0?candidates.Where(k=>k.Frame<scrub.Value-1e-6).OrderByDescending(k=>k.Frame).FirstOrDefault():candidates.Where(k=>k.Frame>scrub.Value+1e-6).OrderBy(k=>k.Frame).FirstOrDefault();
        if(next==null)return;keys.SelectedItem=next;SetFrame(next.Frame);if(renderOnRelease.IsChecked==true)RenderRequested?.Invoke();
    }
    public (int Scene,double Frame) Request(){if(Scene is not TimelineScene s)throw new InvalidOperationException("Select a scene first.");return(s.Scene.Offset,scrub.Value);}
    void Edit(bool add, bool delete)
    {
        if (page == null || Track is not TimelineTrack track || Key is not KeyItem key || key.Offset is not int offset)
            throw new InvalidOperationException("Select a private key first.");
        string? step;
        if (add)
        {
            float? newFrame = keyFrame.Text == F(key.Frame) ? null : WorkspaceAuthoring.ReadNumber(keyFrame.Text);
            float? newValue = newFrame == null && keyValue.Text == F(key.Value) ? null : WorkspaceAuthoring.ReadNumber(keyValue.Text);
            step = WorkspaceAnimation.InsertBeforeStep(page, track, offset, newFrame, newValue, authenticated);
        }
        else if (delete) step = WorkspaceAnimation.StructureStep(page, track, offset, false, 0, 0, authenticated);
        else step = WorkspaceAnimation.TimedKeyStep(page, track, offset,
            WorkspaceAuthoring.ReadNumber(keyFrame.Text), WorkspaceAuthoring.ReadNumber(keyValue.Text), authenticated);
        if (step != null) EditRequested?.Invoke(step);
    }
    void StopPlayback(bool invalidate=true){bool wasPlaying=IsPlaying;playbackTimer.Stop();playbackClock.Reset();playback.Content="▶ Play";if(invalidate){PlaybackInvalidated?.Invoke();playbackInfo.Text=wasPlaying?"Paused · last presented frame retained":"Preview idle";}if(wasPlaying&&AutoKeyArmed)AutoKeyContextChanged?.Invoke();}
    void TogglePlayback(){if(playbackTimer.IsEnabled){StopPlayback();return;}if(Scene is not TimelineScene sc||sc.Scene.Last<=sc.Scene.First)throw new InvalidDataException("Select a nonempty scene range.");double rate=WorkspaceAuthoring.ReadNumber(previewRate.Text);if(rate<1||rate>120)throw new InvalidDataException("Preview rate must be 1–120 frames per second.");PlaybackInvalidated?.Invoke();presented.Clear();dropped=shown=0;measuredFps=0;lastRateUpdate=0;playbackInfo.Text=LivePreview?"Preparing preview…":"Playhead only";playbackRate=rate*((playbackSpeed.SelectedItem as string) switch {"0.25×"=>.25,"0.5×"=>.5,"2×"=>2,"4×"=>4,_=>1});playbackStart=scrub.Value>=sc.Scene.Last?sc.Scene.First:scrub.Value;nextPreviewAt=0;playbackClock.Restart();playback.Content="Ⅱ Pause";playbackTimer.Start();if(AutoKeyArmed)AutoKeyContextChanged?.Invoke();}
    void PlaybackTick(){if(Scene is not TimelineScene sc){StopPlayback();return;}double elapsed=playbackClock.Elapsed.TotalSeconds,span=sc.Scene.Last-sc.Scene.First;if(span<=0){StopPlayback();return;}double f=playbackStart+elapsed*playbackRate;bool ended=f>=sc.Scene.Last&&loopPlayback.IsChecked!=true;if(ended)f=sc.Scene.Last;else if(f>sc.Scene.Last)f=sc.Scene.First+(f-sc.Scene.First)%span;SetFrame(f);double cap=liveLimit.SelectedItem is string limit&&int.TryParse(limit,out int fps)?fps:60;
        if(LivePreview&&(ended||elapsed>=nextPreviewAt)){nextPreviewAt=(Math.Floor(elapsed*cap)+1)/cap;PlaybackFrameRequested?.Invoke(ended);}if(ended){StopPlayback(false);playbackInfo.Text=LivePreview?"Scene ended · final frame requested":"Scene ended";}}
    (double Lo,double Hi)? GraphRange(TimelineScene sc,TimelineTrack t){var values=Enumerable.Range(0,129).Select(i=>RenderEnvelope.ValueAt(t.Track,sc.Scene.First+(sc.Scene.Last-sc.Scene.First)*i/128)).Where(v=>v.HasValue&&double.IsFinite(v.Value)).Select(v=>v!.Value).Concat(t.Track.Keys.Where(k=>double.IsFinite(k.Value)).Select(k=>k.Value)).ToArray();if(values.Length==0)return null;double lo=values.Min(),hi=values.Max();if(lo==hi){lo-=.5;hi+=.5;}return(lo,hi);}
    void BeginGraphDrag(MouseButtonEventArgs e){StopPlayback();if(Scene is not TimelineScene sc||graph.ActualWidth<=16)return;var p=e.GetPosition(graph);double f=sc.Scene.First+(sc.Scene.Last-sc.Scene.First)*Math.Clamp((p.X-8)/(graph.ActualWidth-16),0,1);if(authenticated&&Track is TimelineTrack t&&t.Editable is AnimationCurve c&&GraphRange(sc,t) is var range&&range.HasValue&&graph.ActualHeight>16&&sc.Scene.Last>sc.Scene.First){var (lo,hi)=range.Value;double w=graph.ActualWidth,h=graph.ActualHeight;var near=c.Keys.Select(k=>(k,d:Math.Pow(8+(k.Frame-sc.Scene.First)/(sc.Scene.Last-sc.Scene.First)*(w-16)-p.X,2)+Math.Pow(8+(hi-k.Value)/(hi-lo)*(h-16)-p.Y,2))).OrderBy(x=>x.d).FirstOrDefault();if(near.k!=null&&near.d<=100){keys.SelectedItem=(keys.ItemsSource as IEnumerable<KeyItem>)?.FirstOrDefault(k=>k.Offset==near.k.Offset);drag=new(t,near.k.Offset,sc.Scene.First,sc.Scene.Last,lo,hi,w,h);dragOrigin=p;dragMoved=false;graph.CaptureMouse();e.Handled=true;return;}}SetFrame(f);}
    void MoveGraphDrag(MouseEventArgs e){if(drag is not KeyDrag d||e.LeftButton!=MouseButtonState.Pressed||!ReferenceEquals(Track,d.Track))return;var p=e.GetPosition(graph);if(!dragMoved&&(p-dragOrigin).Length<3)return;dragMoved=true;double f=d.First+(d.Last-d.First)*Math.Clamp((p.X-8)/(d.Width-16),0,1),v=d.Hi-(d.Hi-d.Lo)*Math.Clamp((p.Y-8)/(d.Height-16),0,1);keyFrame.Text=F(f);keyValue.Text=F(v);SetFrame(f);}
    void EndGraphDrag(MouseButtonEventArgs e){if(drag is not KeyDrag d)return;bool moved=dragMoved;drag=null;dragMoved=false;graph.ReleaseMouseCapture();if(moved&&ReferenceEquals(Track,d.Track)&&Key?.Offset==d.Offset)Try(()=>Edit(false,false));}
    void Draw(){RefreshSheet();sample.Text="";if(Scene is not TimelineScene s||Track is not TimelineTrack t){ClearGraph();return;}double? current=RenderEnvelope.ValueAt(t.Track,scrub.Value);sample.Text=$"Frame {F(scrub.Value)} · {(current is double v&&double.IsFinite(v)?F(v):"unresolved")} · {(t.Editable!=null&&authenticated?"private editable curve":"read-only track")}";double w=graph.ActualWidth,h=graph.ActualHeight;if(w<=16||h<=16){ClearGraph();return;}double span=s.Scene.Last-s.Scene.First;
        double Cursor()=>8+(span==0?0:Math.Clamp((scrub.Value-s.Scene.First)/span,0,1))*(w-16);
        if(ReferenceEquals(graphScene,s)&&ReferenceEquals(graphTrack,t)&&graphWidth==w&&graphHeight==h&&graphPlayhead!=null){graphPlayhead.X1=graphPlayhead.X2=Cursor();return;}
        ClearGraph();var points=Enumerable.Range(0,129).Select(i=>{double f=s.Scene.First+span*i/128;return(f,v:RenderEnvelope.ValueAt(t.Track,f));}).ToArray();var values=points.Where(x=>x.v.HasValue&&double.IsFinite(x.v.Value)).Select(x=>x.v!.Value).Concat(t.Track.Keys.Where(k=>double.IsFinite(k.Value)).Select(k=>k.Value)).ToArray();if(values.Length==0)return;double lo=values.Min(),hi=values.Max();if(hi==lo){lo-=.5;hi+=.5;}double X(double f)=>8+(span==0?0:Math.Clamp((f-s.Scene.First)/span,0,1))*(w-16);double Y(double v)=>8+(hi-v)/(hi-lo)*(h-16);void Line(double x1,double y1,double x2,double y2,Brush color){graph.Children.Add(new Line{X1=x1,Y1=y1,X2=x2,Y2=y2,Stroke=color,StrokeThickness=1.3,IsHitTestVisible=false});}for(int i=1;i<points.Length;i++)if(points[i-1].v is double a&&points[i].v is double b&&double.IsFinite(a)&&double.IsFinite(b))Line(X(points[i-1].f),Y(a),X(points[i].f),Y(b),Brushes.DeepSkyBlue);foreach(var k in t.Track.Keys.Where(k=>k.Frame>=s.Scene.First&&k.Frame<=s.Scene.Last&&double.IsFinite(k.Value))){var dot=new Ellipse{Width=6,Height=6,Fill=Brushes.Gold,IsHitTestVisible=false};Canvas.SetLeft(dot,X(k.Frame)-3);Canvas.SetTop(dot,Y(k.Value)-3);graph.Children.Add(dot);}graphPlayhead=new Line{X1=Cursor(),X2=Cursor(),Y1=0,Y2=h,Stroke=Brushes.White,StrokeThickness=1.3,IsHitTestVisible=false};graph.Children.Add(graphPlayhead);graphScene=s;graphTrack=t;graphWidth=w;graphHeight=h;}
}
