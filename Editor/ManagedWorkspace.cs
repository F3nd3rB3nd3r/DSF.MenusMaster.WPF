using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using Microsoft.Win32;
using DSF.MenusMaster.Core;
using MenuPage=DSF.MenusMaster.Core.Page;
using Path=System.IO.Path;

namespace DSF.MenusMaster.Editor;

/// <summary>Native WPF package browser, bounded authoring and authenticated journal replay.</summary>
internal sealed class ManagedWorkspace : Window {
    readonly string workspace=Path.Combine(Path.GetTempPath(),"DSFMenusManaged",Guid.NewGuid().ToString("N"));
    readonly List<string> deps=new();readonly HashSet<string> automaticSharedRoles=new(StringComparer.Ordinal);readonly ListBox pages=new();readonly TextBox search=new();readonly TextBlock status=new(){TextWrapping=TextWrapping.Wrap};readonly TextBlock source=new(){TextWrapping=TextWrapping.Wrap};readonly Menu actions=new();readonly WrapPanel quick=new();readonly ListBox draftRows=new(){MaxHeight=100};readonly TextBlock draftSummary=new(){TextWrapping=TextWrapping.Wrap};readonly List<Button> draftActionButtons=new();readonly CheckBox autoRefresh=new(){Content="Refresh preview after edit",IsChecked=true,Margin=new Thickness(5,0,0,0)};bool rebinding;readonly Button pageBack=new(){Content="‹",ToolTip="Previous visited page",IsEnabled=false},pageForward=new(){Content="›",ToolTip="Next visited page",IsEnabled=false};readonly TextBlock pageCount=new(){TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center};readonly List<MenuPage> pageHistory=new();Package? navigationRevision;int pageHistoryIndex=-1;bool navigatingHistory;readonly Dictionary<string,MenuItem> actionGroups=new();readonly ContentControl outputPanel=new(){HorizontalContentAlignment=HorizontalAlignment.Stretch},draftReview=new(){HorizontalContentAlignment=HorizontalAlignment.Stretch},historyPanel=new(){HorizontalContentAlignment=HorizontalAlignment.Stretch};readonly ListBox historyRows=new(){MaxHeight=260,ToolTip="The arrow marks the active revision. Use Undo or Redo to navigate; selecting a row does not change the package."};readonly TextBlock historySummary=new(){TextWrapping=TextWrapping.Wrap};readonly List<string> historyLabels=new(){"Original package"};int historyIndex;Button? historyUndo,historyRedo;readonly TextBlock documentState=new(){TextTrimming=TextTrimming.CharacterEllipsis};readonly ComboBox renderProfile=new(){ItemsSource=Enum.GetValues<ViewportProfile>(),SelectedItem=ViewportProfile.OriginalShaders,Margin=new Thickness(0,4,0,6)};
    readonly ComboBox compositionProfile=new(){ItemsSource=Enum.GetValues<WorkspaceComposition>(),SelectedItem=WorkspaceComposition.Standard,Width=155,Margin=new Thickness(0,4,0,6),ToolTip="Composition for scheduled previews and timeline. Stored-pose authoring is unchanged."};
    readonly ComboBox pageStateChoice=new(){ItemsSource=new[]{"Main — end","Main — start","All stored states"},Width=142,ToolTip="Preview only: choose authored Main scene visibility or inspect all stored draw states. Stored pose and timeline editing remain separate."};
    WorkspacePageState SelectedPageState=>pageStateChoice.SelectedIndex is >=0 and <=2?(WorkspacePageState)pageStateChoice.SelectedIndex:WorkspacePageState.MainEnd;
    WorkspaceComposition SelectedComposition=>compositionProfile.SelectedItem is WorkspaceComposition c?c:WorkspaceComposition.Standard;
    ViewportProfile SelectedProfile=>renderProfile.SelectedItem is ViewportProfile p?p:ViewportProfile.OriginalShaders;
    readonly ManagedWorkspaceViewport viewport=new();DependencyDiscoveryResult? discovery;readonly ManagedJournalHistory history=new();readonly CheckBox stageMode=new(){Content="Queue edits (atomic draft preview)",ToolTip="Enable before authoring to stage changes. When off, edits commit to the working revision immediately; Undo reverses committed edits. Save writes to disk.",Margin=new Thickness(0,4,0,6)};ManagedPendingEdits? pending;bool HasPending=>pending?.Steps.Count>0;string? WorkingJournal=>pending?.Candidate?.Journal??journal;string? savedJournal;Package? package,original;string? file,journal;byte[]? editedBytes;int transactions;bool busy,dirty,keepRevisionPreview;
    WorkspaceEditProfile? operationProfile;
    WorkspaceEditProfile? lastEditProfile;
    readonly List<WorkspaceEditProfile> recentEditProfiles=new();
    readonly TextBlock editPerformance=new(){TextWrapping=TextWrapping.Wrap,Text="No revision operation measured yet."};
    readonly WorkspacePreferences preferences=WorkspacePreferences.Load();
    readonly CheckBox previewLayers=new(){Content="Page layers",IsChecked=true,VerticalAlignment=VerticalAlignment.Center,ToolTip="Include background and foreground pages in composed preview (not stored-pose editing)."};
    readonly CheckBox autoPagePreview=new(){Content="Auto preview",IsChecked=true,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(8,0,0,0),ToolTip="Automatically render the composed preview when selecting a page."};
    readonly CheckBox rawIdsChoice=new(){Content="Raw IDs",ToolTip="Show stored ID: references in composed page and button-state previews; stored-pose editing is unchanged.",Margin=new Thickness(5,0,0,0),VerticalAlignment=VerticalAlignment.Center};
    readonly ComboBox languageChoice=new(){Width=120,DisplayMemberPath="Name",ToolTip="Switch the complete localization pair for preview; does not edit the GUI."};
    GameLanguageProfile[] languageProfiles=Array.Empty<GameLanguageProfile>();string? activeLanguage;bool bindingLanguages;string? gameRoot;string[] discoveryNotes=Array.Empty<string>();
    readonly ComboBox themeChoice=new(){ItemsSource=new[]{"Light","Dark","Classic"},Width=90,ToolTip="Application appearance; does not change game rendering."};
    public ManagedWorkspace(){
        var version = typeof(ManagedWorkspace).Assembly.GetName().Version!;
        Title = $"MenusMaster — PC editor v{version.ToString(version.Revision == 0 ? 3 : 4)}";
        Style = (Style)FindResource(typeof(Window));
        themeChoice.SelectedItem=preferences.Theme;renderProfile.SelectedItem=preferences.Profile;compositionProfile.SelectedItem=preferences.Composition;pageStateChoice.SelectedIndex=(int)preferences.PageState;previewLayers.IsChecked=preferences.Layers;autoPagePreview.IsChecked=preferences.AutoPagePreview;autoRefresh.IsChecked=preferences.RefreshAfterEdit;
        viewport.Animation.ApplyPreferences(preferences);
        Width=1440;Height=880;MinWidth=1040;MinHeight=600;WindowStartupLocation=WindowStartupLocation.CenterScreen;
        var dock=new DockPanel{Margin=new Thickness(8)};Content=dock;
        var header=new StackPanel();
        actions.Margin=new Thickness(0,0,0,2);actions.Padding=new Thickness(2,0,2,0);
        actions.SetResourceReference(Control.BackgroundProperty,"WorkspaceBandBrush");actions.SetResourceReference(Control.ForegroundProperty,"WorkspaceForeground");header.Children.Add(actions);
        header.Children.Add(new Border{Style=(Style)FindResource("WorkspaceBand"),Child=quick});
        var viewOptions=new WrapPanel{Margin=new Thickness(0,2,0,2)};
        viewOptions.Children.Add(new TextBlock{Text="Render profile",VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,5,0)});
        renderProfile.Width=170;viewOptions.Children.Add(renderProfile);
        viewOptions.Children.Add(new TextBlock{Text="Composition",VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(8,0,5,0)});
        viewOptions.Children.Add(compositionProfile);viewOptions.Children.Add(new TextBlock{Text="Page state",VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(8,0,5,0)});viewOptions.Children.Add(pageStateChoice);viewOptions.Children.Add(previewLayers);viewOptions.Children.Add(autoPagePreview);viewOptions.Children.Add(autoRefresh);viewOptions.Children.Add(new TextBlock{Text="Theme",VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(10,0,5,0)});viewOptions.Children.Add(themeChoice);viewOptions.Children.Add(new TextBlock{Text="Language",VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(8,0,5,0)});viewOptions.Children.Add(languageChoice);viewOptions.Children.Add(rawIdsChoice);
        foreach(var choice in new[]{renderProfile,compositionProfile,pageStateChoice,themeChoice,languageChoice}){WorkspaceTheme.Compact(choice);choice.Margin=new Thickness(0,1,0,1);}
        header.Children.Add(viewOptions);DockPanel.SetDock(header,Dock.Top);dock.Children.Add(header);

        // The status bar is compact; the complete original messages remain in Output.
        var summary=new DockPanel{LastChildFill=true,Margin=new Thickness(4)};documentState.MaxWidth=410;
        DockPanel.SetDock(documentState,Dock.Right);summary.Children.Add(documentState);
        var message=new TextBlock{TextTrimming=TextTrimming.CharacterEllipsis,Margin=new Thickness(0,0,12,0)};
        message.SetBinding(TextBlock.TextProperty,new Binding(nameof(TextBlock.Text)){Source=status,Converter=WorkspaceSingleLine.Instance});
        message.SetBinding(FrameworkElement.ToolTipProperty,new Binding(nameof(TextBlock.Text)){Source=status});
        summary.Children.Add(message);
        
        var details=new StackPanel{Margin=new Thickness(6)};
        details.Children.Add(new TextBlock{Text="Operation result",FontWeight=FontWeights.SemiBold});details.Children.Add(status);
        details.Children.Add(new TextBlock{Text="Last edit performance",FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,8,0,2)});details.Children.Add(editPerformance);
        details.Children.Add(new TextBlock{Text="Preview diagnostics",FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,8,0,2)});
        var renderDetails=new TextBlock{TextWrapping=TextWrapping.Wrap};renderDetails.SetBinding(TextBlock.TextProperty,new Binding(nameof(TextBlock.Text)){Source=viewport.DiagnosticTextSource});details.Children.Add(renderDetails);
        details.Children.Add(new TextBlock{Text="Package and dependencies",FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,8,0,2)});details.Children.Add(source);
        outputPanel.Content=details;
        var draftPanel=new StackPanel{Margin=new Thickness(6)};draftPanel.Children.Add(stageMode);draftPanel.Children.Add(draftSummary);draftPanel.Children.Add(draftRows);
        var draftCommands=new WrapPanel();foreach(var (label,action) in new (string,Func<Task>)[]{("Remove selected step",RemoveSelectedDraftStep),("Undo draft step",UndoDraftStep),("Commit draft",CommitPending),("Discard draft",DiscardPending)}){var button=CommandButton(label,action);draftActionButtons.Add(button);draftCommands.Children.Add(button);}draftPanel.Children.Add(draftCommands);stageMode.Checked+=(_,_)=>Describe();stageMode.Unchecked+=(_,_)=>Describe();draftRows.SelectionChanged+=(_,_)=>UpdateDraftButtons();
        draftReview.Content=draftPanel;
        var historyBody=new StackPanel{Margin=new Thickness(6)};historyBody.Children.Add(historySummary);var historyBar=new WrapPanel();historyUndo=CommandButton("Undo",()=>History(-1));historyRedo=CommandButton("Redo",()=>History(1));historyBar.Children.Add(historyUndo);historyBar.Children.Add(historyRedo);historyBody.Children.Add(historyBar);historyBody.Children.Add(historyRows);historyPanel.Content=historyBody;
        viewport.AddBottomPane("history","History",historyPanel);viewport.AddBottomPane("output","Output / details",outputPanel);viewport.AddBottomPane("draft","Advanced atomic editing",draftReview,false);
        var statusBand=new Border{Style=(Style)FindResource("WorkspaceBand"),Child=summary};DockPanel.SetDock(statusBand,Dock.Bottom);dock.Children.Add(statusBand);

        var browser=new DockPanel{Margin=new Thickness(4)};var filter=new StackPanel();
        filter.Children.Add(new TextBlock{Text="Pages · AD / AB",FontWeight=FontWeights.SemiBold});
        search.ToolTip="Filter pages by name, hexadecimal offset or SDF version (Ctrl+F). Esc clears the filter.";search.Margin=new Thickness(0,4,0,4);filter.Children.Add(search);
        var pageTools=new WrapPanel();pageBack.Click+=(_,_)=>NavigatePageHistory(-1);pageForward.Click+=(_,_)=>NavigatePageHistory(1);var clearPageSearch=new Button{Content="Clear"};clearPageSearch.Click+=(_,_)=>{if(!busy)search.Clear();};pageTools.Children.Add(pageBack);pageTools.Children.Add(pageForward);pageTools.Children.Add(clearPageSearch);pageTools.Children.Add(pageCount);filter.Children.Add(pageTools);search.KeyDown+=(_,e)=>{if(e.Key==Key.Escape){search.Clear();e.Handled=true;}};
        DockPanel.SetDock(filter,Dock.Top);browser.Children.Add(filter);
        pages.ItemTemplate=(DataTemplate)FindResource("WorkspacePageRow");pages.ToolTip="Select a page to preview automatically (when enabled). Double-click to request a preview. Hover for its full identifier.";
        browser.Children.Add(pages);viewport.AttachPageBrowser(browser);dock.Children.Add(viewport.View);
        pages.SelectionChanged+=(_,_)=>{if(!rebinding){BindPage();UpdatePageFilter();QueuePagePreview();ScheduleTimeline();}};viewport.LayoutRequested+=async step=>await Run(()=>viewport.PreviewCandidate?PreviewTransformStep(step):Commit(step));viewport.MoveRequested+=async move=>await Run(()=>ApplyViewportMove(move));viewport.CommandRequested+=async command=>await Run(()=>ObjectCommand(command));viewport.PlacementRequested+=async request=>await Run(()=>PlaceVisual(request.Kind,request));viewport.Animation.LoadRequested+=async()=>await Run(()=>LoadTimeline());viewport.Animation.RenderRequested+=async()=>await Run(RenderTimeline);viewport.Animation.PlaybackFrameRequested+=RequestPlaybackFrame;viewport.Animation.PlaybackInvalidated+=InvalidatePlayback;viewport.Animation.EditRequested+=async step=>await Run(()=>Commit(step));viewport.Logic.LoadRequested+=async()=>await Run(()=>LoadLogic());viewport.Logic.EditRequested+=async step=>await Run(()=>Commit(step));viewport.Logic.PageRequested+=async id=>await Run(()=>FollowLogicPage(id));viewport.Logic.AdvancedRequested+=async()=>await Run(Inspect);
        foreach(var (label,action) in new (string,Func<Task>)[]{("Open…",Open),("Save project…",Save),("Undo",()=>History(-1)),("Redo",()=>History(1)),("Stored pose",RenderStoredPose),("Preview",RenderComposedPreview),("Object tools",Inspect),("Resources",BrowseResources),("Timeline",OpenTimeline),("Logic",OpenLogic),("Diagnostics",ShowWorkspaceDiagnostics)})quick.Children.Add(WorkspaceTheme.ToolbarButton(CommandButton(label,action),label));
        Add("Open package",Open);Add("Discover assets",Discover);Add("Add assets",AddAssets);Add("Clear assets",()=>{deps.Clear();automaticSharedRoles.Clear();discovery=null;activeLanguage=null;BindLanguages();viewport.Invalidate();Describe();return Task.CompletedTask;});Add("Render workspace",RenderWorkspace);Add("Workspace PNG",WorkspacePng);Add("Probe available shaders",ProbeAvailableShaders);Add("Export workspace diagnostics",ExportWorkspaceDiagnostics);Add("Preview page",Preview);Add("Compare framebuffer",CompareFramebuffer);Add("Compare A8 target",()=>CompareRendering(true,false));Add("Compare shaders",()=>CompareRendering(false,true));Add("Compare mesh depth",()=>CompareRendering(false,false,true));Add("Compare captured mesh material",()=>CompareRendering(false,false,false,true));Add("Compare camera depth isolation",()=>CompareRendering(false,false,compareCameraDepth:true));Add("Inspect materials",InspectMaterials);Add("Inspect captured HDR",InspectCapturedHdr);Add("Inspect animation payloads",InspectAnimationPayloads);Add("Edit typed animation values",EditTypedAnimationValues);Add("HDR pass lab",HdrLab);Add("HDR resolve lab",()=>HdrResolve(false));Add("HDR resolve page",()=>HdrResolve(true));Add("GPU material tests",GpuMaterialTests);Add("Inspect page / selected object",Inspect);Add("Inspect structural ownership",InspectStructure);Add("Trace action",TraceAction);Add("Dynamic browser",DynamicBrowser);Add("Chapter labels",ChapterLabels);Add("Mission pose",MissionPose);Add("Retail host fixture",RetailHostPreview);Add("Visual layout",VisualMove);Add("Edit layout",EditLayout);Add("SplitScreen position",EditLegacyPosition);Add("SplitScreen hierarchy order",EditLegacyOrder);Add("Rotation / anchor",EditTransform);Add("Create blank page",CreateBlankPage);Add("Copy root to page",CopyRootToPage);Add("Copy root across SDF",CopyAcrossSdf);Add("Import roots from package…",ImportRootFromPackage);Add("Copy root with controls",CopyNativeRoot);Add("Duplicate populated page",DuplicatePopulatedPage);Add("Edit navigation",EditNavigation);Add("Follow navigation",FollowNavigation);Add("Native callbacks",()=>{ManagedParityTools.ShowCatalog(this);return Task.CompletedTask;});Add("Pending edits",ManagePending);Add("Undo draft step",UndoDraftStep);Add("Export draft journal",ExportDraftJournal);Add("Restore draft journal",RestoreDraftJournal);Add("Commit draft",CommitPending);Add("Compile atomic sequence JSON",ImportAtomicSequence);Add("Discard draft",DiscardPending);Add("Export journal",SaveJournal);Add("Export package",ExportPackage);Add("Settings button proof",CreateButton);Add("Export standalone button proof",ExportStandaloneButtonProof);Add("Replay journal",Replay);Add("Save project",Save);Add("Undo",()=>History(-1));Add("Redo",()=>History(1));AddMenuCommand("View","Stored pose",RenderStoredPose);AddMenuCommand("View","Render composed preview",RenderComposedPreview);AddMenuCommand("View","Preview button state…",RenderButtonState);AddMenuCommand("Animation","Reload page timeline",()=>LoadTimeline());AddMenuCommand("View","Workspace diagnostics",ShowWorkspaceDiagnostics);AddMenuCommand("Animation","Open timeline",OpenTimeline);AddMenuCommand("Logic","Open logic",OpenLogic);
        AddMenuCommand("View","Browse resources…",BrowseResources);
        AddMenuCommand("Object","Browse resources…",BrowseResources);
        AddMenuCommand("Tools","Localization workspace…",ManageLocalization);AddMenuCommand("Tools","Bitmap font workspace…",ManageBitmapFonts);AddMenuCommand("File","Choose game installation…",ChooseGameInstallation);
        AddMenuCommand("Tools","Edit standalone localization package…",()=>LocalizationPackageWindow.Show(this));
        AddMenuCommand("Object","Create menu page…",CreateMenuPage);
        AddMenuCommand("Object","Remove selected page…",RemoveSelectedPage);
        AddMenuCommand("Object","Delete selected object…",DeleteSelectedHierarchy);
        AddMenuCommand("Object","Change draw order…",ChangeDrawOrder);
        AddMenuCommand("Animation","Add button highlight…",AddButtonHighlight);
        AddMenuCommand("Animation","Enable pulse on selected highlight",EnableExistingButtonHighlightPulse);
        foreach(var (label,kind) in new[]{("Text","text"),("Sprite","sprite"),("Container","container"),("Mesh","mesh"),("Button","button"),("Page link","page"),("Back button","back")})AddMenuCommand("Object","Create "+label+"…",()=>PlaceVisual(kind));
        AddPanelMenu("View","Toggle output / package details","output");
        AddPanelMenu("Edit","Show history","history");
        var advancedPanel=new MenuItem{Header="Advanced atomic editing…"};advancedPanel.Click+=(_,_)=>{if(busy)return;viewport.SetBottomPaneAvailable("draft",true);viewport.ShowBottomPane("draft");};actionGroups["Edit"].Items.Add(advancedPanel);
        var advancedClose=new Button{Content="Hide advanced editing"};advancedClose.Click+=(_,_)=>{if(HasPending){status.Text="Commit or discard the staged edits before hiding advanced editing.";return;}stageMode.IsChecked=false;viewport.SetBottomPaneAvailable("draft",false);};draftPanel.Children.Add(advancedClose);
        ArrangeMenus();PreviewKeyDown+=WorkspaceShortcut;status.Text="Ready. Open a retail PC menu package.";search.TextChanged+=(_,_)=>UpdatePageFilter();renderProfile.SelectionChanged+=(_,_)=>LayersChanged();compositionProfile.SelectionChanged+=(_,_)=>LayersChanged();pageStateChoice.SelectionChanged+=(_,_)=>LayersChanged();pages.MouseDoubleClick+=async(_,_)=>{if(autoPagePreview.IsChecked!=true||(!pagePreviewPending&&autoTimelineTask is not {IsCompleted:false}))await Run(RenderComposedPreview);};
        rawIdsChoice.Checked+=(_,_)=>LayersChanged();rawIdsChoice.Unchecked+=(_,_)=>LayersChanged();
        languageChoice.SelectionChanged+=async(_,_)=>{if(bindingLanguages||busy||languageChoice.SelectedItem is not GameLanguageProfile lang)return;await Run(()=>SwitchLanguage(lang));};
        themeChoice.SelectionChanged+=(_,_)=>{if(themeChoice.SelectedItem is string theme){viewport.Animation.PausePlayback();WorkspaceTheme.Apply(theme);viewport.Animation.ApplyTheme(theme);SavePreferences();}};
        previewLayers.Checked+=(_,_)=>LayersChanged();previewLayers.Unchecked+=(_,_)=>LayersChanged();autoRefresh.Checked+=(_,_)=>SavePreferences();autoRefresh.Unchecked+=(_,_)=>SavePreferences();autoPagePreview.Checked+=(_,_)=>{SavePreferences();QueuePagePreview();};autoPagePreview.Unchecked+=(_,_)=>{CancelPagePreview();viewport.ClearHeldFrame();SavePreferences();};viewport.Animation.PreferencesChanged+=SavePreferences;Closing+=async(_,e)=>{if(busy||closingPlayback){e.Cancel=true;return;}viewport.Animation.PausePlayback();if(playbackTask is {IsCompleted:false}||autoTimelineTask is {IsCompleted:false}){e.Cancel=true;closingPlayback=true;try{if(playbackTask is {IsCompleted:false} drain)await drain;if(autoTimelineTask is {IsCompleted:false} read)await read;}finally{closingPlayback=false;}Close();return;}if(!ConfirmDiscard())e.Cancel=true;};Closed+=(_,_)=>{workspaceClosed=true;SavePreferences();viewport.Dispose();try{if(System.IO.Directory.Exists(workspace))System.IO.Directory.Delete(workspace,true);}catch(IOException){}catch(UnauthorizedAccessException){}};UpdatePageFilter();Describe();
    }
    void LayersChanged(){viewport.Animation.PausePlayback();viewport.Invalidate();SavePreferences();QueuePagePreview();}
    void SavePreferences(){preferences.Theme=themeChoice.SelectedItem as string??"Light";preferences.Profile=SelectedProfile;preferences.Composition=SelectedComposition;preferences.PageState=SelectedPageState;preferences.Layers=previewLayers.IsChecked==true;preferences.AutoPagePreview=autoPagePreview.IsChecked==true;preferences.RefreshAfterEdit=autoRefresh.IsChecked==true;viewport.Animation.CapturePreferences(preferences);preferences.Save();}
    ManagedPreview.PreviewOptions Recovered(ManagedPreview.PreviewOptions options)=>ManagedPreview.ApplyProfile(options,SelectedProfile,SelectedPage().Version,package?.HasAuthenticatedMeshShader==true);
    Button CommandButton(string text,Func<Task> action){var button=new Button{Content=text,Padding=new Thickness(8,3,8,3),Margin=new Thickness(0,0,5,4)};button.Click+=async(_,_)=>await Run(action);return button;}
    void Add(string text,Func<Task> action){string group=text switch{
        "Open package" or "Discover assets" or "Add assets" or "Clear assets" or "Save project" or "Export package" or "Export journal" or "Replay journal"=>"File",
        "Workspace PNG" or "Follow navigation" or "Visual layout"=>"View",
        "Inspect page / selected object" or "Inspect structural ownership" or "Edit layout" or "SplitScreen position" or "SplitScreen hierarchy order" or "Rotation / anchor" or "Create blank page" or "Copy root to page" or "Copy root across SDF" or "Import roots from package…" or "Copy root with controls" or "Duplicate populated page" or "Edit navigation" or "Settings button proof" or "Export standalone button proof"=>"Object",
        "Pending edits" or "Undo draft step" or "Export draft journal" or "Restore draft journal" or "Commit draft" or "Compile atomic sequence JSON" or "Discard draft"=>"Advanced editing",
        "Undo" or "Redo"=>"Edit",
        "Edit typed animation values" or "Inspect animation payloads"=>"Animation",
        "Trace action" or "Dynamic browser" or "Chapter labels" or "Mission pose" or "Retail host fixture" or "Native callbacks"=>"Logic",
        _=>"Tools"};
        AddMenuCommand(group,text switch{"Render workspace"=>"Advanced rendering diagnostics…","Preview page"=>"Advanced preview window…",_=>text},action);}
    void AddMenuCommand(string group,string text,Func<Task> action){
        if(!actionGroups.TryGetValue(group,out var menu)){menu=new MenuItem{Header=group};actionGroups.Add(group,menu);}
        var item=new MenuItem{Header=text,InputGestureText=text switch{"Open package"=>"Ctrl+O","Save project"=>"Ctrl+S","Undo"=>"Ctrl+Z","Redo"=>"Ctrl+Y",_=>""}};
        item.Click+=async(_,_)=>await Run(action);menu.Items.Add(item);
    }
    void AddPanelMenu(string group,string text,string pane){
        var item=new MenuItem{Header=text};item.Click+=(_,_)=>{if(!busy)viewport.ToggleBottomPane(pane);};actionGroups[group].Items.Add(item);
    }
    void ArrangeMenus(){if(actionGroups.TryGetValue("Advanced editing",out var advanced))actionGroups["Edit"].Items.Add(advanced);foreach(var group in new[]{"File","Edit","View","Object","Animation","Logic","Tools"})if(actionGroups.TryGetValue(group,out var item)){WorkspaceTheme.TopLevelMenu(item,group);actions.Items.Add(item);}}
    async void WorkspaceShortcut(object sender,KeyEventArgs e){
        if(busy)return;
        if(Keyboard.Modifiers==(ModifierKeys.Control|ModifierKeys.Shift)&&e.Key==Key.F){e.Handled=true;viewport.FocusHierarchySearch();return;}
        if(Keyboard.Modifiers!=ModifierKeys.Control)return;
        if(e.Key==Key.F){e.Handled=true;search.Focus();search.SelectAll();return;}
        // Text boxes keep their native undo/redo; project history is independent.
        if((e.Key==Key.Z||e.Key==Key.Y)&&Keyboard.FocusedElement is TextBoxBase)return;
        Func<Task>? command=e.Key switch{Key.O=>Open,Key.S=>Save,Key.Z=>()=>History(-1),Key.Y=>()=>History(1),_=>null};
        if(command!=null){e.Handled=true;await Run(command);}
    }
    void BindPage(MenuObject? restore=null,bool preserveGroup=false){var selected=pages.SelectedItem as MenuPage;viewport.SetPage(selected,package,original?.IsAuthenticatedOriginal==true,restore,preserveGroup,keepRevisionPreview);TrackPage(selected);if(package!=null)ResetTimelineCache(package);else{timelineCacheRevision=null;timelineCache.Clear();}}
    void TrackPage(MenuPage? selected){
        // Page history is revision-scoped: never reuse old offsets after a rebuild.
        if(!ReferenceEquals(navigationRevision,package)){navigationRevision=package;pageHistory.Clear();pageHistoryIndex=-1;}
        if(!navigatingHistory&&selected!=null&&(pageHistoryIndex<0||!ReferenceEquals(pageHistory[pageHistoryIndex],selected))){
            if(pageHistoryIndex+1<pageHistory.Count)pageHistory.RemoveRange(pageHistoryIndex+1,pageHistory.Count-pageHistoryIndex-1);
            pageHistory.Add(selected);if(pageHistory.Count>100)pageHistory.RemoveAt(0);pageHistoryIndex=pageHistory.Count-1;
        }
        pageBack.IsEnabled=pageHistoryIndex>0;pageForward.IsEnabled=pageHistoryIndex>=0&&pageHistoryIndex+1<pageHistory.Count;
    }
    void NavigatePageHistory(int direction){if(busy||!ReferenceEquals(navigationRevision,package))return;int next=pageHistoryIndex+direction;if(next<0||next>=pageHistory.Count)return;
        navigatingHistory=true;try{pageHistoryIndex=next;search.Clear();var target=pageHistory[next];pages.SelectedItem=target;pages.ScrollIntoView(target);}finally{navigatingHistory=false;TrackPage(pages.SelectedItem as MenuPage);}
    }
    bool PageMatches(MenuPage p){string q=search.Text.Trim();return q.Length==0||p.Name.Contains(q,StringComparison.OrdinalIgnoreCase)||$"0x{p.Offset:X}".Contains(q,StringComparison.OrdinalIgnoreCase)||$"0x{p.Sdf:X}".Contains(q,StringComparison.OrdinalIgnoreCase)||$"SDF {p.Version} {(p.Version==173?"AD":"AB")}".Contains(q,StringComparison.OrdinalIgnoreCase);}
    MenuPage[] BrowsePages()=>package?.Pages.Where(p=>p.Version==173||p.Version==171).ToArray()??Array.Empty<MenuPage>();
    void ShowFilteredPages(MenuPage? selected){var all=BrowsePages();var matches=all.Where(PageMatches).ToArray();bool pinned=selected!=null&&!matches.Contains(selected)&&all.Contains(selected);
        var visible=pinned?all.Where(p=>PageMatches(p)||ReferenceEquals(p,selected)).ToArray():matches;
        rebinding=true;try{if(pages.ItemsSource is not MenuPage[] currentRows||currentRows.Length!=visible.Length||currentRows.Where((row,index)=>!ReferenceEquals(row,visible[index])).Any())pages.ItemsSource=visible;if(!ReferenceEquals(pages.SelectedItem,selected))pages.SelectedItem=selected;}finally{rebinding=false;}
        pageCount.Text=$"{matches.Length}/{all.Length} pages"+(pinned?" · current kept":"");
    }
    void UpdatePageFilter()=>ShowFilteredPages(pages.SelectedItem as MenuPage);
    async Task ObjectCommand(string command){if(command.StartsWith("place:",StringComparison.Ordinal)){await PlaceVisual(command[6..]);return;}switch(command){case "stored-pose":await RenderStoredPose();break;case "enter-edit-mode":await RenderStoredPose();viewport.RestoreEditing();if(!viewport.Editing)status.Text="Stored pose prepared, but the selected object/group is not eligible for this operation. See the viewport hint.";else status.Text="Edit mode ready. Drag a handle to edit.";break;case "visual":await VisualMove();break;case "arrange":await ArrangeViewport();break;case "transform":await EditTransform();break;case "copy":await CopyRootToPage();break;case "ownership":await InspectStructure();break;case "animation":await InspectTab("Editable curves");break;case "resource":await InspectTab("Sprite resources");break;case "browse-resources":await BrowseResources();break;case "reorder":await ReorderSelectedHierarchyV760();break;case "draw-order":await ChangeDrawOrder();break;case "reparent763":await ReparentSelectedHierarchyV763();break;case "reparent762":await ReparentSelectedHierarchyV762();break;case "reparent761":await ReparentSelectedHierarchyV761();break;case "move":await MoveSelectedHierarchy();break;case "delete":await DeleteSelectedHierarchy();break;case "duplicate":await DuplicateSelectedHierarchy();break;default:await Inspect();break;}}
    MenuObject SelectedEditableObject(){RequireOriginal();var page=SelectedPage();if(page.Version!=173||viewport.Selection is not MenuObject o||WorkspaceAuthoring.FindObject(page,o)==null)throw new InvalidOperationException("Select an editable hierarchy object.");return o;}
    async Task ReparentSelectedHierarchyV761(){var o=SelectedEditableObject();var page=SelectedPage();var p=package!;var info=await Task.Run(()=>p.InspectHierarchyReparentV761(page.Sdf,page.Offset,o.Offset,o.Name));var step=ManagedAuthoringDialog.ReparentHierarchyV761(this,page,o,info);if(step!=null)await Commit(step);}
    async Task ReparentSelectedHierarchyV763(){var o=SelectedEditableObject();var page=SelectedPage();var p=package!;var info=await Task.Run(()=>p.InspectHierarchyReparentV763(page.Sdf,page.Offset,o.Offset,o.Name));var step=ManagedAuthoringDialog.ReparentHierarchyV763(this,page,o,info);if(step!=null)await Commit(step);}
    async Task ReparentSelectedHierarchyV762(){var o=SelectedEditableObject();var page=SelectedPage();var p=package!;var info=await Task.Run(()=>p.InspectHierarchyReparentV762(page.Sdf,page.Offset,o.Offset,o.Name));var step=ManagedAuthoringDialog.ReparentHierarchyV762(this,page,o,info);if(step!=null)await Commit(step);}
    async Task ReorderSelectedHierarchyV760(){var o=SelectedEditableObject();var page=SelectedPage();var p=package!;var info=await Task.Run(()=>p.InspectHierarchyReorderV760(page.Sdf,page.Offset,o.Offset,o.Name));var step=ManagedAuthoringDialog.ReorderHierarchyV760(this,page,o,info);if(step!=null)await Commit(step);}
    async Task ChangeDrawOrder()
    {
        var selected = SelectedEditableObject();
        var page = SelectedPage();
        var working = package!;
        var info = await Task.Run(() => working.InspectVisualDrawOrder(page.Sdf, page.Offset, selected.Offset, selected.Name));
        var step = ManagedAuthoringDialog.ReorderDraw(this, page, selected, info);
        if (step != null) await Commit(step);
    }
    async Task MoveSelectedHierarchy(){var o=SelectedEditableObject();var page=SelectedPage();var p=package!;var info=await Task.Run(()=>p.InspectHierarchyEdit(page.Sdf,page.Offset,o.Offset,o.Name));var step=ManagedAuthoringDialog.MoveHierarchy(this,page,o,info);if(step!=null)await Commit(step);}
    async Task RemoveSelectedPage()
    {
        RequireOriginal();
        var page = SelectedPage();
        var working = package!;
        var source = original!;
        var incoming = await Task.Run(() => working.InspectPageRemoval(source, page.Sdf, page.Offset, page.Name));
        string prompt = $"Remove {page.Name} and its contents from the menu?";
        if (incoming.Length > 0)
        {
            string buttons = string.Join("\n", incoming.Take(6).Select(link =>
                $"{working.Pages.Single(p => p.Sdf == link.Sdf && p.Offset == link.Page).Name} · {link.Name}"));
            if (incoming.Length > 6) buttons += $"\n… and {incoming.Length - 6} more";
            prompt += $"\n\nThese buttons will stay in place with their destinations cleared. Choose a new destination later in Logic.\n\n{buttons}";
        }
        if (MessageBox.Show(this, prompt, "Remove selected page", MessageBoxButton.YesNo, MessageBoxImage.Warning,
            MessageBoxResult.No) != MessageBoxResult.Yes) return;
        await Commit(JsonSerializer.Serialize(new { removeAddedPageV991 = new { sdf = page.Sdf, page = page.Offset, name = page.Name } }));
    }

    async Task DeleteSelectedHierarchy()
    {
        var o = SelectedEditableObject();
        var page = SelectedPage();
        var info = await Task.Run(() => package!.InspectHierarchyEdit(page.Sdf, page.Offset, o.Offset, o.Name));
        int descendants = info.Members.Length - 1;
        string prompt = descendants == 0 ? $"Delete {o.Name}?" :
            $"Delete {o.Name} and its {descendants} {(descendants == 1 ? "descendant" : "descendants")}?";
        if (MessageBox.Show(this, prompt, "Delete selected object", MessageBoxButton.YesNo, MessageBoxImage.Warning,
            MessageBoxResult.No) != MessageBoxResult.Yes) return;
        await Commit(JsonSerializer.Serialize(new { structural = new { pid = new { sdf = page.Sdf, page = page.Offset },
            @object = o.Offset, name = o.Name, options = new { op = "deleteHierarchy" } } }));
    }
    async Task DuplicateSelectedHierarchy(){var o=SelectedEditableObject();var page=SelectedPage();var p=package!;var plan=await Task.Run(()=>p.InspectStructuralDuplicationV710(page.Sdf,page.Offset,o.Offset,o.Name));var step=ManagedAuthoringDialog.DuplicateHierarchy(this,page,o,plan.Members.Length);if(step==null)return;await Commit(step);using var doc=JsonDocument.Parse(step);var name=doc.RootElement.GetProperty("structural").GetProperty("options").GetProperty("name").GetString();var matches=SelectedPage().Objects.Where(q=>q.Name==name).Take(2).ToArray();if(matches.Length==1)viewport.Select(matches[0].Offset);}
    async Task<T> MeasureRead<T>(string phase,Func<T> read){using(operationProfile?.Measure(phase)){return await Task.Run(read);}}
    async Task OpenLogic(){viewport.ShowLogic();if(!viewport.Logic.IsLogicLoaded)await LoadLogic();}
    async Task LoadLogic(LogicBookmark? bookmark=null){var p=package??throw new InvalidOperationException("Open a package first.");var page=SelectedPage();var data=await MeasureRead("Read logic model",()=>p.ReadWorkspaceLogic(page.Sdf,page.Offset));using(operationProfile?.Measure("Bind logic controls")){viewport.Logic.SetData(data,bookmark);}status.Text=$"Logic loaded: {data.Buttons.Count} buttons, {data.Expressions.Count} expressions, {data.Edges.Count} same-SDF direct links.";}
    async Task FollowLogicPage(int id){var old=SelectedPage();var destination=package!.Pages.Single(p=>p.Sdf==old.Sdf&&p.Offset==id&&p.Version==173);search.Text="";Refresh();pages.SelectedItem=destination;pages.ScrollIntoView(destination);await LoadLogic();}
    bool timelineFrame;
    // All scheduling and presentation state is dispatcher-owned. Prepare is the only worker call.
    // No concurrent Prepare calls or compiler commands: ordinary Run drains this single flight first.
    sealed record PlaybackFrame(long Generation,Package Package,MenuPage Page,int Scene,string[] Files,ViewportProfile Profile,WorkspaceComposition Composition,ManagedPreview.PreviewOptions Options);
    long playbackGeneration;Task? playbackTask;PlaybackFrame? finalPlaybackFrame;bool closingPlayback,playbackHeldFrame;
    void InvalidatePlayback(){playbackGeneration++;finalPlaybackFrame=null;if(playbackHeldFrame){playbackHeldFrame=false;viewport.MarkHeldFramePaused();}}
    bool IsCurrentPlayback(PlaybackFrame f)=>!busy&&!closingPlayback&&f.Generation==playbackGeneration&&ReferenceEquals(package,f.Package)&&ReferenceEquals(pages.SelectedItem,f.Page)&&SelectedProfile==f.Profile&&SelectedComposition==f.Composition&&deps.SequenceEqual(f.Files,StringComparer.Ordinal)&&viewport.Animation.Bookmark()?.Scene==f.Scene&&viewport.ActiveBottomPane=="animation"&&viewport.Animation.LivePreview;
    void RequestPlaybackFrame(bool final){
        if(busy||closingPlayback||package==null||pages.SelectedItem is not MenuPage page||page.Version!=173||viewport.ActiveBottomPane!="animation")return;
        CancelPagePreview(); // Playback supersedes a pending composed preview.
        if(autoTimelineTask is {IsCompleted:false}&&!final){viewport.Animation.CountSkippedFrame();return;}
        if(playbackTask is {IsCompleted:false}&&!final){viewport.Animation.CountSkippedFrame();return;}
        var req=viewport.Animation.Request();var opts=new ManagedPreview.PreviewOptions(true,false,req.Scene,req.Frame,false,TimingLabel:$"Timeline scene 0x{req.Scene:X} · frame {req.Frame:G9}");
        var frame=new PlaybackFrame(playbackGeneration,package,page,req.Scene,deps.ToArray(),SelectedProfile,SelectedComposition,opts);
        if(autoTimelineTask is {IsCompleted:false} read){_ = PresentFinalAfterRead(frame,read);return;}
        if(playbackTask is {IsCompleted:false}){finalPlaybackFrame=frame;return;}
        playbackTask=PreparePlaybackFrames(frame);
    }
    async Task PresentFinalAfterRead(PlaybackFrame frame,Task read){
        // Do not register a playback task while a background read is waiting for playback to drain.
        await read;
        if(!IsCurrentPlayback(frame))return;
        if(autoTimelineTask is {IsCompleted:false} nextRead){await PresentFinalAfterRead(frame,nextRead);return;}
        if(playbackTask is {IsCompleted:false}){finalPlaybackFrame=frame;return;}
        playbackTask=PreparePlaybackFrames(frame);
    }
    async Task PreparePlaybackFrames(PlaybackFrame first){
        PlaybackFrame? next=first;
        while(next is PlaybackFrame f){
            try{
                if(IsCurrentPlayback(f)){
                    // Disable stored-pose authoring before the first frame; leave the last valid image during subsequent frames.
                    if(!timelineFrame||Environment.GetEnvironmentVariable("DSF_MM_DISABLE_GPU_REUSE")=="1"){viewport.Invalidate(keepVisible:true);playbackHeldFrame=true;timelineFrame=false;}
                    var data=await Task.Run(()=>{var opts=ManagedPreview.ApplyComposition(ManagedPreview.ApplyProfile(f.Options,f.Profile,f.Page.Version,f.Package.HasAuthenticatedMeshShader),f.Composition,f.Page.Version);return ManagedPreview.Prepare(f.Package,f.Page,f.Files,workspace,opts);});
                    if(IsCurrentPlayback(f)){
                        playbackHeldFrame=false;viewport.Render(this,data);timelineFrame=viewport.FrameRendered;
                        if(timelineFrame){viewport.Animation.ReportPresentedFrame();status.Text=viewport.FrameStatus;}
                        else viewport.Animation.ReportPlaybackFailure(viewport.FrameStatus);
                    }
                }
            }catch(Exception ex){if(IsCurrentPlayback(f)){viewport.Animation.ReportPlaybackFailure(ex.Message);status.Text="Animation preview failed: "+ex.Message;}}
            next=finalPlaybackFrame;finalPlaybackFrame=null;
        }
    }
    // One background read at a time; ordinary commands drain it before accessing the package.
    bool workspaceClosed;Task? autoTimelineTask;Package? timelineCacheRevision;readonly Dictionary<MenuPage,IReadOnlyList<TimelineScene>> timelineCache=new();
    Package? failedTimelineRevision;MenuPage? failedTimelinePage;
    void ResetTimelineCache(Package p){if(!ReferenceEquals(timelineCacheRevision,p)){timelineCacheRevision=p;timelineCache.Clear();failedTimelineRevision=null;failedTimelinePage=null;}}
    void RememberTimeline(Package p,MenuPage page,IReadOnlyList<TimelineScene> rows){ResetTimelineCache(p);if(timelineCache.Count>=8&&!timelineCache.ContainsKey(page))timelineCache.Remove(timelineCache.Keys.First());timelineCache[page]=rows;}
    long pagePreviewGeneration;bool pagePreviewPending;
    void CancelPagePreview(){pagePreviewGeneration++;pagePreviewPending=false;}
    void QueuePagePreview(){
        CancelPagePreview();
        if(autoPagePreview.IsChecked==true&&package!=null&&pages.SelectedItem is MenuPage){pagePreviewPending=true;ScheduleTimeline();}
    }
    bool CurrentPagePreview(long generation,Package p,MenuPage page,ViewportProfile profile,WorkspaceComposition composition,WorkspacePageState pageState,bool layers,bool rawIds,string[] files)=>
        !busy&&!closingPlayback&&!workspaceClosed&&generation==pagePreviewGeneration&&autoPagePreview.IsChecked==true&&ReferenceEquals(package,p)&&ReferenceEquals(pages.SelectedItem,page)&&SelectedProfile==profile&&SelectedComposition==composition&&SelectedPageState==pageState&&(previewLayers.IsChecked==true)==layers&&(rawIdsChoice.IsChecked==true)==rawIds&&deps.SequenceEqual(files,StringComparer.Ordinal);
    async Task ReadPagePreviewAutomatically(long generation,Package p,MenuPage page,ViewportProfile profile,WorkspaceComposition composition,WorkspacePageState pageState,bool layers,bool rawIds,string[] files){
        await System.Windows.Threading.Dispatcher.Yield(System.Windows.Threading.DispatcherPriority.Background);
        try{
            if(playbackTask is {IsCompleted:false} drain)await drain;
            if(!CurrentPagePreview(generation,p,page,profile,composition,pageState,layers,rawIds,files))return;
            timelineFrame=false;viewport.Invalidate(keepVisible:true);status.Text="Preparing page preview…";
            var prepared=await Task.Run(()=>{
                var opts=ManagedPreview.PageStateOptions(p,page,profile,composition,pageState,layers,rawIds);
                return (Data:ManagedPreview.Prepare(p,page,files,workspace,opts),Label:opts.TimingLabel);
            });
            if(CurrentPagePreview(generation,p,page,profile,composition,pageState,layers,rawIds,files)){viewport.Render(this,prepared.Data);status.Text=viewport.FrameStatus+" · "+prepared.Label;}
        }catch(Exception ex){if(CurrentPagePreview(generation,p,page,profile,composition,pageState,layers,rawIds,files)){viewport.ClearHeldFrame();status.Text="Automatic preview failed: "+ex.Message+" — use Preview to retry.";}}
        finally{if(!closingPlayback&&!workspaceClosed&&!Dispatcher.HasShutdownStarted)Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background,new Action(ScheduleTimeline));}
    }
    void ScheduleTimeline(){
        if(busy||closingPlayback||workspaceClosed||package is not Package p||pages.SelectedItem is not MenuPage page||autoTimelineTask is {IsCompleted:false})return;
        if(pagePreviewPending){pagePreviewPending=false;if(autoPagePreview.IsChecked==true){autoTimelineTask=ReadPagePreviewAutomatically(pagePreviewGeneration,p,page,SelectedProfile,SelectedComposition,SelectedPageState,previewLayers.IsChecked==true,rawIdsChoice.IsChecked==true,deps.ToArray());return;}}
        if(page.Version!=173||viewport.Animation.IsTimelineLoaded)return;
        ResetTimelineCache(p);
        if(ReferenceEquals(failedTimelineRevision,p)&&ReferenceEquals(failedTimelinePage,page))return;
        if(timelineCache.TryGetValue(page,out var cached)){viewport.Animation.SetData(cached);return;}
        viewport.Animation.MarkLoading();autoTimelineTask=ReadTimelineAutomatically(p,page);
    }
    async Task ReadTimelineAutomatically(Package p,MenuPage page){
        // Yield first so the task is registered before any synchronous completion.
        await System.Windows.Threading.Dispatcher.Yield(System.Windows.Threading.DispatcherPriority.Background);
        try{
            if(playbackTask is {IsCompleted:false} drain)await drain;
            if(busy||closingPlayback||workspaceClosed||!ReferenceEquals(package,p)||!ReferenceEquals(pages.SelectedItem,page))return;
            var rows=await Task.Run(()=>WorkspaceAnimation.Read(p,page));
            if(!closingPlayback&&!workspaceClosed&&ReferenceEquals(package,p)){RememberTimeline(p,page,rows);if(!busy&&ReferenceEquals(pages.SelectedItem,page))viewport.Animation.SetData(rows);}
        }catch(Exception ex){if(ReferenceEquals(package,p)){failedTimelineRevision=p;failedTimelinePage=page;if(!busy&&!closingPlayback&&ReferenceEquals(pages.SelectedItem,page))viewport.Animation.MarkLoadFailed(ex.Message);}}
        finally{if(!closingPlayback&&!workspaceClosed&&!Dispatcher.HasShutdownStarted)Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background,new Action(ScheduleTimeline));}
    }
    async Task OpenTimeline(){viewport.ShowAnimation();if(!viewport.Animation.IsTimelineLoaded)await LoadTimeline(allowCache:true);}
    async Task LoadTimeline(TimelineBookmark? bookmark=null,bool allowCache=false){var p=package??throw new InvalidOperationException("Open a package first.");var page=SelectedPage();if(page.Version!=173)throw new InvalidOperationException("Timeline is supported for SDF 173 only.");ResetTimelineCache(p);var data=allowCache&&timelineCache.TryGetValue(page,out var cached)?cached:await MeasureRead("Read animation model",()=>WorkspaceAnimation.Read(p,page));RememberTimeline(p,page,data);failedTimelineRevision=null;failedTimelinePage=null;using(operationProfile?.Measure("Bind animation controls")){viewport.Animation.SetData(data,bookmark);}status.Text=$"Timeline loaded: {data.Count} scenes, {data.Sum(s=>s.Tracks.Count)} decoded tracks, {data.Sum(s=>s.Tracks.Count(t=>t.Editable!=null))} private curves.";}
    async Task RenderTimeline(){var p=package??throw new InvalidOperationException("Open a package first.");var page=SelectedPage();var request=viewport.Animation.Request();var files=deps.ToArray();var opts=ManagedPreview.ApplyComposition(Recovered(new ManagedPreview.PreviewOptions(true,false,request.Scene,request.Frame,false,TimingLabel:$"Timeline scene 0x{request.Scene:X} · frame {request.Frame:G9}")),SelectedComposition,page.Version);viewport.Invalidate(keepVisible:true);timelineFrame=false;var prepared=await Task.Run(()=>ManagedPreview.Prepare(p,page,files,workspace,opts));viewport.Render(this,prepared);timelineFrame=viewport.FrameRendered;status.Text=viewport.FrameStatus;}
    async Task RenderStoredPose(){timelineFrame=false;var p=package??throw new InvalidOperationException("Open a package first.");var page=SelectedPage();var files=deps.ToArray();var opts=Recovered(new ManagedPreview.PreviewOptions(false,false,null,null,false,TimingLabel:"Stored-pose workspace"));viewport.Invalidate(keepVisible:true);var prepared=await Task.Run(()=>ManagedPreview.Prepare(p,page,files,workspace,opts));viewport.Render(this,prepared,true);status.Text=viewport.FrameStatus;}
    async Task ApplyViewportMove(VisualMovement move){RequireOriginal();var p=package!;var page=SelectedPage();if(move.Group is int[] ids){if(move.Revision!=p.Sha256||!ids.SequenceEqual(viewport.GroupSelection)||!viewport.StoredFrameReady||viewport.Prepared==null||move.Ratio!=null)throw new InvalidOperationException("Stored-pose group changed.");var members=ids.Select(id=>page.Objects.Single(o=>o.Offset==id)).ToArray();var deltas=WorkspaceTransforms.GroupTranslation(page,members,viewport.Prepared.Bounds,move.Dx,move.Dy);var depsFiles=deps.ToArray();var batch=await Task.Run(()=>{var d=new RenderDependencySet(p,depsFiles.Select(f=>Package.Open(f,true)).ToArray());var edits=members.Select(o=>{var delta=deltas.Single(x=>x.Object==o.Offset);return new WorkspaceLayoutEdit(o,p.ManagedDragPosition(page.Sdf,page.Offset,o.Offset,delta.X,delta.Y,d),null);}).ToArray();return move.Propagate&&members.All(o=>o.Parent==null)?WorkspaceTransforms.RootTranslationStep(page,edits):WorkspaceTransforms.LayoutBatch(page,edits,move.Propagate);});if(batch!=null){if(move.Review&&viewport.PreviewCandidate)await PreviewTransformStep(batch);else await Commit(batch);}return;}
        var selected=viewport.Selection;if(selected==null||selected.Offset!=move.Object||move.Revision!=p.Sha256||page.Version!=173||!viewport.StoredFrameReady)throw new InvalidOperationException("Stored-pose selection changed.");var files=deps.ToArray();float[]? position=null,scale=null;
        if(move.Ratio is double r)scale=await Task.Run(()=>{if(move.Axis==ViewportDragAxis.Free)return p.ManagedResizeScale(page.Sdf,page.Offset,selected.Offset,r);if(selected.Parent!=null)throw new InvalidDataException("Visual local-axis scaling is limited to root objects.");var stock=p.ManagedResizeScale(page.Sdf,page.Offset,selected.Offset,1);int axis=move.Axis==ViewportDragAxis.X?0:1;stock[axis]=LayoutInteraction.UniformScale(stock[axis],stock[axis],r)[0];return stock;});else position=await Task.Run(()=>p.ManagedDragPosition(page.Sdf,page.Offset,selected.Offset,move.Dx,move.Dy,new RenderDependencySet(p,files.Select(f=>Package.Open(f,true)).ToArray())));
        var step=move.Propagate&&position!=null&&selected.Parent==null?WorkspaceTransforms.RootTranslationStep(page,new[]{new WorkspaceLayoutEdit(selected,position,null)}):WorkspaceAuthoring.LayoutStep(page,selected,position,scale,move.Propagate);if(step==null){status.Text="No changed layout fields.";return;}
        async Task Submit(string value){if(move.Review&&viewport.PreviewCandidate)await PreviewTransformStep(value);else await Commit(value);}
        try{await Submit(step);}catch(InvalidDataException ex) when(scale!=null&&move.Propagate&&ex.Message=="Animated/shared/unsupported scene transform track"&&ReferenceEquals(package,p)&&stageMode.IsChecked!=true&&!HasPending){
            // Never silently weaken propagation or bypass the existing compiler. The rejected edit has not been applied.
            if(MessageBox.Show(this,"This resize cannot propagate to one or more animated/shared scale tracks. No edit was applied.\n\nApply to the stored scale only instead? Existing animations/reset values remain unchanged and may override it in-game.","Resize: animation propagation blocked",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes){status.Text="Resize cancelled: animation propagation is unsupported. No edit applied.";return;}
            var baseOnly=WorkspaceAuthoring.LayoutStep(page,selected,null,scale,false);if(baseOnly!=null){await Submit(baseOnly);status.Text+=" · Stored-scale-only request; animation tracks unchanged.";}else status.Text="No changed layout fields.";
        }}
    async Task ArrangeViewport(){RequireOriginal();var p=package!;var page=SelectedPage();if(!viewport.StoredFrameReady||viewport.Prepared==null)throw new InvalidOperationException("Render a complete stored pose first.");var proposal=WorkspaceArrangeDialog.Show(this,page,viewport.Prepared.Bounds,viewport.SelectedObject,viewport.GroupSelection);if(proposal==null)return;var files=deps.ToArray();var step=await Task.Run(()=>{var dependencies=new RenderDependencySet(p,files.Select(f=>Package.Open(f,true)).ToArray());var edits=proposal.Objects.Select(o=>{var d=proposal.Deltas.Single(x=>x.Object==o.Offset);return new WorkspaceLayoutEdit(o,Math.Abs(d.X)+Math.Abs(d.Y)<=.001?null:p.ManagedDragPosition(page.Sdf,page.Offset,o.Offset,d.X,d.Y,dependencies),null);}).ToArray();var changed=edits.Where(e=>e.Position!=null).ToArray();return changed.Length==0?null:proposal.Propagate&&proposal.Objects.All(o=>o.Parent==null)?WorkspaceTransforms.RootTranslationStep(page,changed):WorkspaceTransforms.LayoutBatch(page,edits,proposal.Propagate);});if(step!=null)await PreviewTransformStep(step);else status.Text="No changed layout fields.";}
    async Task PreviewTransformStep(string step){RequireOriginal();var source=original!;var page=SelectedPage();var files=deps.ToArray();var baseline=journal;var previous=WorkingJournal;bool queue=stageMode.IsChecked==true||HasPending;var priorSteps=pending?.Steps.ToArray()??Array.Empty<string>();bool atomic=pending?.IsAtomic??true;
        var candidate=await Task.Run(()=>{if(!queue)return source.AppendManagedJournal(step,previous);var scratch=new ManagedPendingEdits(source,baseline);foreach(var row in priorSteps){if(atomic)scratch.StageAtomic(row);else scratch.Stage(row);}return atomic?scratch.StageAtomic(step):scratch.Stage(step);});
        var opts=Recovered(new ManagedPreview.PreviewOptions(false,false,null,null,false,TimingLabel:"Uncommitted compiled transformation candidate"));var prepared=await Task.Run(()=>{var q=Package.Parse(candidate.Bytes);var pg=q.Pages.Single(x=>x.Sdf==page.Sdf&&x.Offset==page.Offset);return ManagedPreview.Prepare(q,pg,files,workspace,opts);});
        if(!ManagedPreview.Show(this,prepared)){status.Text="Candidate preview failed; no edit committed.";return;}if(MessageBox.Show(this,"Accept this compiled transformation? Cancel leaves the working package unchanged.","Transformation preview",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes){status.Text="Transformation candidate discarded.";return;}await AcceptEdit(step,candidate);
    }

    async Task Run(Func<Task> action){
        if(busy||closingPlayback)return;CancelPagePreview();busy=true;viewport.Animation.PausePlayback();
        var before=package;var beforeOriginal=original;var beforePage=pages.SelectedItem as MenuPage;
        var bookmark=viewport.Animation.Bookmark();bool hadTimeline=viewport.Animation.IsTimelineLoaded;
        var logicBookmark=viewport.Logic.Bookmark();bool hadLogic=viewport.Logic.IsLogicLoaded;
        bool hadTimelineFrame=timelineFrame&&viewport.FrameRendered;bool hadFrame=viewport.FrameRendered;
        bool hadPageStateFrame=hadFrame&&viewport.Prepared?.IsPageStatePreview==true;bool hadStoredFrame=viewport.StoredFrameReady;bool wasEditing=viewport.Editing;
        keepRevisionPreview=hadFrame&&(hadStoredFrame||hadTimelineFrame||hadPageStateFrame)&&autoRefresh.IsChecked==true;
        var profile=new WorkspaceEditProfile{PriorTransactions=transactions,BeforeSha=before?.Sha256};operationProfile=profile;
        historyPanel.IsEnabled=draftReview.IsEnabled=quick.IsEnabled=actions.IsEnabled=pages.IsEnabled=stageMode.IsEnabled=search.IsEnabled=renderProfile.IsEnabled=compositionProfile.IsEnabled=pageStateChoice.IsEnabled=autoRefresh.IsEnabled=previewLayers.IsEnabled=autoPagePreview.IsEnabled=themeChoice.IsEnabled=languageChoice.IsEnabled=rawIdsChoice.IsEnabled=viewport.View.IsEnabled=false;
        try{
            string previousStatus=status.Text;status.Text="Working…";
            if(playbackTask is {IsCompleted:false} drain)await drain;
            if(autoTimelineTask is {IsCompleted:false} reading)await reading;
            using(profile.Measure("Action total")){await action();}
            if(status.Text=="Working…")status.Text=string.IsNullOrWhiteSpace(previousStatus)||previousStatus=="Working…"?"Ready.":previousStatus;
            if(before!=null&&package!=null&&!ReferenceEquals(before,package)&&ReferenceEquals(beforeOriginal,original)&&beforePage!=null&&pages.SelectedItem is MenuPage afterPage&&ManagedWorkspaceSelection.FindRevisionPage(before,package,beforePage) is MenuPage mapped&&mapped.Sdf==afterPage.Sdf&&mapped.Offset==afterPage.Offset){
                string editStatus=status.Text;double editMs=profile.ElapsedMilliseconds;
                try{
                    // SetPage has already invalidated both panes. Never reuse stale offsets or data.
                    // A hidden timeline is still required if the displayed frame must be re-rendered from its scene.
                    bool needTimeline=hadTimeline&&(viewport.ActiveBottomPane=="animation"||(hadTimelineFrame&&autoRefresh.IsChecked==true));
                    bool needLogic=hadLogic&&viewport.ActiveBottomPane=="logic";
                    if(needTimeline){using(profile.Measure("Reload timeline")){await LoadTimeline(bookmark);}}
                    else if(hadTimeline)profile.DeferredPanels.Add("Animation");
                    if(needLogic){using(profile.Measure("Reload logic")){await LoadLogic(logicBookmark);}}
                    else if(hadLogic)profile.DeferredPanels.Add("Logic");
                    if(hadFrame&&autoRefresh.IsChecked==true){
                        if(hadTimelineFrame&&viewport.Animation.Bookmark() is TimelineBookmark restored&&bookmark!=null&&restored.Scene==bookmark.Scene&&restored.SceneName==bookmark.SceneName){using(profile.Measure("Refresh timeline preview")){await RenderTimeline();}}
                        else if(hadStoredFrame){using(profile.Measure("Refresh stored pose")){await RenderStoredPose();if(wasEditing)viewport.RestoreEditing();}}
                        else if(hadPageStateFrame){using(profile.Measure("Refresh page state preview")){await RenderComposedPreview();}}
                        else{status.Text=editStatus+" · Custom preview invalidated; render it again to select the correct revised scene/options.";return;}
                        status.Text=editStatus+(viewport.FrameComplete?" · Preview refreshed.":" · Preview incomplete: "+viewport.GpuStatus);
                    }else status.Text=editStatus;
                }catch(Exception ex){profile.RefreshError=ex.Message;status.Text=editStatus+" · Timeline/logic/preview refresh failed: "+ex.Message;}
                finally{status.Text+=$" · Action/rebuild {editMs:F0} ms; refresh {profile.ElapsedMilliseconds-editMs:F0} ms (includes any dialog time).";}
            }
        }catch(Exception ex){profile.Error=ex.Message;status.Text=ex.Message;viewport.ShowBottomPane("output");MessageBox.Show(this,ex.Message,"Managed workspace",MessageBoxButton.OK,MessageBoxImage.Warning);}
        finally{
            keepRevisionPreview=false;viewport.ClearHeldFrame();
            historyPanel.IsEnabled=draftReview.IsEnabled=quick.IsEnabled=actions.IsEnabled=pages.IsEnabled=stageMode.IsEnabled=search.IsEnabled=renderProfile.IsEnabled=compositionProfile.IsEnabled=pageStateChoice.IsEnabled=autoRefresh.IsEnabled=previewLayers.IsEnabled=autoPagePreview.IsEnabled=themeChoice.IsEnabled=languageChoice.IsEnabled=rawIdsChoice.IsEnabled=viewport.View.IsEnabled=true;busy=false;
            using(profile.Measure("Final document refresh")){Describe();}
            operationProfile=null;ScheduleTimeline();
            if(before!=null&&ReferenceEquals(beforeOriginal,original)&&(!ReferenceEquals(before,package)||profile.EditLabel!=null)){
                profile.Complete(package?.Sha256,transactions);lastEditProfile=profile;recentEditProfiles.Add(profile);if(recentEditProfiles.Count>20)recentEditProfiles.RemoveAt(0);editPerformance.Text=profile.Summary()+$"\n{recentEditProfiles.Count} recent samples included in workspace diagnostics JSON.";
            }else if(!ReferenceEquals(beforeOriginal,original)){lastEditProfile=null;recentEditProfiles.Clear();editPerformance.Text="No revision operation measured yet.";}
        }
    }
    void Describe()
    {
        string? documentPath = savedPackagePath ?? file;
        string? opened = savedPackagePath == null ? file : $"{savedPackagePath}\nAuthenticated original: {file}";
        documentState.Text = package == null ? "No package" : $"{Path.GetFileName(documentPath)} · {transactions} transactions" +
            (dirty ? " · Unsaved" : "") + (HasPending ? $" · {pending!.Steps.Count} staged" : stageMode.IsChecked == true ? " · Advanced queue ON" : "");
        documentState.ToolTip = documentState.Text;
        source.Text = package == null ? "Open a retail PC menu package. Assets: " + deps.Count :
            $"{opened}\n{package.Pages.Count(p => p.Version == 173)} AD pages · {package.Pages.Count(p => p.Version == 171)} AB pages (bounded SplitScreen authoring) · {package.Textures.Count} textures · SHA-256 {package.Sha256}\n{deps.Count} selected dependencies · {transactions} transactions" +
            (dirty ? " (unsaved)" : "") + (HasPending ? $" · {pending!.Steps.Count} staged edits (not committed)" : "");
        draftSummary.Text = HasPending ? $"{pending!.Steps.Count} staged edit(s) · {(pending.IsAtomic ? "atomic" : "legacy")} · committed transactions: {transactions}" :
            $"No staged edits · committed transactions: {transactions}" + (stageMode.IsChecked == true ?
                " · Queue enabled; the next edit will be staged." : " · Queue disabled; edits commit immediately to the working revision. Use Undo for committed edits.");
        draftRows.ItemsSource = pending?.Steps.Select((step, index) => $"{index + 1}. {WorkspaceAuthoring.DescribeStep(step)}").ToArray() ?? Array.Empty<string>();
        if (package != null)
        {
            if (projectOpenNote != null) source.Text += "\n" + projectOpenNote;
            source.Text += $"\nGame root: {gameRoot ?? "not detected"} · Language: {activeLanguage ?? "manual/unresolved"}\n" +
                string.Join("\n", deps) + "\n" + string.Join("\n", discoveryNotes);
        }
        UpdateDraftButtons();
        UpdateHistoryPanel();
    }
    static string HistoryLabel(string step){
        // Presentation only; never let a history label affect the compiler result.
        try{using var doc=JsonDocument.Parse(step);var root=doc.RootElement;
            if(root.TryGetProperty("sequence",out var highlightRows)&&highlightRows.ValueKind==JsonValueKind.Array){
                if(highlightRows.GetArrayLength()>0&&highlightRows.EnumerateArray().All(row=>
                    row.TryGetProperty("keyframes",out _)||row.TryGetProperty("keyStructure",out _)||row.TryGetProperty("authorFloatChannelV481",out _)))
                    return "Key animation properties";
                var operations=highlightRows.EnumerateArray().Where(row=>row.TryGetProperty("named",out var named)&&named.TryGetProperty("op",out _))
                    .Select(row=>row.GetProperty("named").GetProperty("op").GetString()).ToArray();
                if(operations.Contains("buttonHighlightPulseV951"))return highlightRows.GetArrayLength()==1?"Enable button highlight pulse":"Add pulsing button highlight";
                if(operations.Contains("spriteHighlightIdleV950"))return "Add button highlight";
                if(operations.Length>0&&operations.Length==highlightRows.GetArrayLength()&&operations.All(o=>o is "crossPackageTransferV550" or "crossPackageMergeV552"))
                    return operations.Length==1?"Import visual root":$"Import {operations.Length} visual roots";
            }
            if(root.TryGetProperty("sequence",out var sequence)&&sequence.ValueKind==JsonValueKind.Array&&sequence.GetArrayLength()>0&&
                sequence[0].TryGetProperty("named",out var first)&&first.GetProperty("op").GetString()=="blankPage")
                return "Create menu page · "+first.GetProperty("name").GetString();
            foreach(var field in root.EnumerateObject()){
                if(field.Name.StartsWith("placeVisualV",StringComparison.Ordinal)&&field.Value.ValueKind==JsonValueKind.Object&&field.Value.TryGetProperty("name",out var name)&&field.Value.TryGetProperty("kind",out var kind))return $"Create {kind.GetString()}: {name.GetString()}";
                if(field.Name=="createSceneV480"&&field.Value.TryGetProperty("name",out var sceneName))return $"Create scene: {sceneName.GetString()}";
                if(field.Name=="sceneMembershipV1010")return (field.Value.GetProperty("register").GetBoolean()?"Register in scene: ":"Unregister from scene: ")+
                    field.Value.GetProperty("objectName").GetString();
                if(field.Name=="authorFloatChannelV481"&&field.Value.TryGetProperty("objectName",out var obj))return $"Author animation: {obj.GetString()}";
                if(field.Name=="textureImportV530")return "Import private DDS: "+field.Value.GetProperty("name").GetString();
                if(field.Name=="privateSpriteAppearanceV500")return "Change private sprite appearance: "+field.Value.GetProperty("name").GetString();
                if(field.Name=="timedAnimationKeyV482")return "Edit animation key";
                if(field.Name=="groupMoveV492"&&field.Value.TryGetProperty("edits",out var moved)&&moved.ValueKind==JsonValueKind.Array){if(moved.GetArrayLength()==1&&moved[0].TryGetProperty("name",out var movedName))return "Move: "+movedName.GetString();return $"Move {moved.GetArrayLength()} objects";}
                if(field.Name=="layout"&&field.Value.ValueKind==JsonValueKind.Array&&field.Value.GetArrayLength()==1){var row=field.Value[0];if(row.ValueKind==JsonValueKind.Array&&row.GetArrayLength()==2&&row[1].ValueKind==JsonValueKind.Object&&row[1].TryGetProperty("name",out var layoutName)){bool position=row[1].TryGetProperty("position",out _),scale=row[1].TryGetProperty("scale",out _);return (position&&scale?"Transform: ":scale?"Resize: ":"Move: ")+layoutName.GetString();}}
                if(field.Name=="retargetNavigation")return "Change page destination";
                if(field.Name=="removeAddedPageV991")return "Remove menu page · "+field.Value.GetProperty("name").GetString();
                if(field.Name=="structural"&&field.Value.TryGetProperty("options",out var options)&&
                    options.TryGetProperty("op",out var structuralOp)&&structuralOp.GetString()=="reorderDrawV980")
                    return "Change draw order · "+field.Value.GetProperty("name").GetString();
                if(field.Name=="typedButtonEvent"||field.Name=="seedButtonEvent"||field.Name=="actionInsert")return "Edit button event / callback";
                if(field.Name=="bindButtonAnimationV482")return "Bind button animation";
                if(field.Name=="nativeControlV476")return "Create native control";
                if(field.Name=="createLocalAction")return "Create local action";
                if(field.Name=="appendTypedLocalAction")return "Append local action callback";
                if(field.Name=="createMenuInteger")return "Create menu integer";
                if(field.Name=="appendIntegerAssignment")return "Assign menu integer";
                if(field.Name is "branchNamedInteger" or "branchIntegerExpression" or "branchLocalAction")return "Edit action branch";
                if(field.Name is "setNamedIntegerCondition" or "setIntegerExpressionCondition" or "setLocalCondition")return "Edit action condition";
                if(field.Name=="keyStructure"&&field.Value.TryGetProperty("op",out var op))return op.GetString()=="insert"?$"Insert animation key at frame {field.Value.GetProperty("frame").GetSingle():G9}":"Remove animation key";
            }
            return WorkspaceAuthoring.DescribeStep(step);
        }catch(Exception ex) when(ex is JsonException or InvalidOperationException or ArgumentException or KeyNotFoundException){return "Edit";}
    }
    void ResetHistory(){history.Reset();historyLabels.Clear();historyLabels.Add("Original package");historyIndex=0;}
    void PushHistory(string text,string label){history.Push(text);if(historyIndex+1<historyLabels.Count)historyLabels.RemoveRange(historyIndex+1,historyLabels.Count-historyIndex-1);historyLabels.Add(string.IsNullOrWhiteSpace(label)?"Edit":label);historyIndex++;UpdateHistoryPanel();}
    void UpdateHistoryPanel(){historySummary.Text=package==null?"Open a package to begin editing.":$"Revision {historyIndex} of {historyLabels.Count-1} · {historyLabels.Count-1-historyIndex} redoable edit(s)"+(HasPending?" · Resolve advanced staged edits before undo/redo.":"");historyRows.ItemsSource=package==null?Array.Empty<string>():historyLabels.Select((label,i)=>$"{(i==historyIndex?"▶":i>historyIndex?"○":" ")} {i}. {label}{(i>historyIndex?" (redo)":"")}").ToArray();if(historyRows.Items.Count>historyIndex){historyRows.SelectedIndex=historyIndex;historyRows.ScrollIntoView(historyRows.SelectedItem);}if(historyUndo!=null)historyUndo.IsEnabled=package!=null&&!HasPending&&history.CanUndo;if(historyRedo!=null)historyRedo.IsEnabled=package!=null&&!HasPending&&history.CanRedo;}
    void UpdateDraftButtons(){for(int i=0;i<draftActionButtons.Count;i++)draftActionButtons[i].IsEnabled=HasPending&&(i!=0||draftRows.SelectedIndex>=0);}
    void Refresh(Package? previous=null,MenuPage? oldPage=null,MenuObject? oldObject=null){var old=oldPage??pages.SelectedItem as MenuPage;var selection=oldObject??viewport.Selection;var all=BrowsePages();MenuPage? resolved=null;if(old!=null){var target=previous!=null&&package!=null?ManagedWorkspaceSelection.FindRevisionPage(previous,package,old):old;if(target!=null)resolved=ManagedWorkspaceSelection.FindPage(all,target);}ShowFilteredPages(resolved);BindPage(resolved!=null?selection:null,previous!=null&&resolved!=null);}
    void AddAsset(string path,bool explicitly){if(string.Equals(path,file,StringComparison.OrdinalIgnoreCase)||string.Equals(path,savedPackagePath,StringComparison.OrdinalIgnoreCase))return;string canonical=DependencyDiscovery.Canonical(path);if(explicitly){automaticSharedRoles.Remove(canonical);deps.RemoveAll(x=>DependencyDiscovery.Canonical(x)==canonical);if(InstalledGameDependencies.IsLocalization(path)){activeLanguage=null;BindLanguages();}}else if(deps.Any(x=>DependencyDiscovery.Canonical(x)==canonical))return;if(!deps.Contains(path,StringComparer.OrdinalIgnoreCase)){deps.Add(path);if(!explicitly&&!InstalledGameDependencies.IsLocalization(path))automaticSharedRoles.Add(canonical);viewport.Invalidate();}}
    bool ConfirmDiscard()=>!dirty&&!HasPending||MessageBox.Show(this,"Discard unsaved managed transactions and any draft edits?","Managed workspace",MessageBoxButton.YesNo,MessageBoxImage.Question)==MessageBoxResult.Yes;
    void BindLanguages(){bindingLanguages=true;try{languageChoice.ItemsSource=languageProfiles;languageChoice.SelectedItem=languageProfiles.FirstOrDefault(x=>x.Name==activeLanguage);languageChoice.ToolTip=activeLanguage==null?"Manual or unresolved localization pair; select an installed language.":"Active localization: "+activeLanguage;}finally{bindingLanguages=false;}}
    async Task SwitchLanguage(GameLanguageProfile lang){
        try{
            RequireNoPending();var p=package??throw new InvalidOperationException("Open a menu package first.");
            var candidate=deps.Where(f=>!InstalledGameDependencies.IsLocalization(f)).Concat(lang.Files).ToArray();
            await Task.Run(()=>{var loaded=candidate.Select(f=>Package.Open(f,true)).ToArray();InstalledGameDependencies.ReadLanguageCatalog(loaded[^2],loaded[^1],lang.Name);var set=new RenderDependencySet(p,loaded);if(set.StringConflicts.Count>0)throw new InvalidDataException("Language conflicts with active resources.");});
            deps.Clear();deps.AddRange(candidate);activeLanguage=lang.Name;preferences.Language=lang.Name;SavePreferences();viewport.Invalidate();Describe();status.Text="Active language: "+lang.Name;
            if(autoPagePreview.IsChecked==true&&pages.SelectedItem is MenuPage){CancelPagePreview();try{await RenderComposedPreview();}catch(Exception ex){status.Text="Language activated; preview failed: "+ex.Message;}}
        }finally{BindLanguages();}
    }
    async Task ApplyInstallation(string directory,string? explicitRoot){
        var result=await Task.Run(()=>{var found=InstalledGameDependencies.Discover(directory,explicitRoot);if(explicitRoot==null&&found.Root==null&&found.Languages.Length==0&&!string.IsNullOrWhiteSpace(preferences.GameRoot)&&Directory.Exists(preferences.GameRoot)){try{return InstalledGameDependencies.Discover(directory,preferences.GameRoot);}catch(InvalidDataException){return found;}}return found;});
        var notes=result.Diagnostics.ToList();var accepted=new List<string>();
        // Parse candidates separately so one damaged optional resource does not prevent opening a page.
        foreach(var f in result.Shared){try{await Task.Run(()=>{var q=Package.Open(f,true);if(DependencyDiscovery.Canonical(f)=="fonts.fchunk"&&q.ReadDependencyCatalog().Fonts.Count==0)throw new InvalidDataException("No font catalog.");});accepted.Add(f);}catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or InvalidDataException){notes.Add(Path.GetFileName(f)+": "+ex.Message);}}
        if(explicitRoot!=null||!StringComparer.OrdinalIgnoreCase.Equals(gameRoot,result.Root)){deps.RemoveAll(f=>automaticSharedRoles.Contains(DependencyDiscovery.Canonical(f)));automaticSharedRoles.Clear();viewport.Invalidate();}
        gameRoot=result.Root;languageProfiles=result.Languages;activeLanguage=languageProfiles.FirstOrDefault(x=>x.Files.All(f=>deps.Contains(f,StringComparer.OrdinalIgnoreCase)))?.Name;discoveryNotes=notes.ToArray();
        foreach(var f in accepted)AddAsset(f,false);
        BindLanguages();var selected=InstalledGameDependencies.Preferred(languageProfiles,preferences.Language);
        if(selected!=null){try{await SwitchLanguage(selected);if(status.Text.StartsWith("Language activated; preview failed:",StringComparison.Ordinal))notes.Add(status.Text);}catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or InvalidDataException or System.Text.DecoderFallbackException){notes.Add("Language not activated: "+ex.Message);}}
        if(activeLanguage==null&&autoPagePreview.IsChecked==true&&pages.SelectedItem is MenuPage)QueuePagePreview();
        discoveryNotes=notes.ToArray();Describe();status.Text=$"Package resources: {deps.Count} selected · {languageProfiles.Length} language profiles · "+(activeLanguage??"manual/unresolved language")+". "+(notes.Count>0?"See Output / details for discovery diagnostics.":"Ready.");
    }
    async Task ChooseGameInstallation(){if(package==null)throw new InvalidOperationException("Open a menu package first.");RequireNoPending();var dlg=new OpenFolderDialog{Title="Choose Driver San Francisco installation root"};if(dlg.ShowDialog(this)!=true)return;await ApplyInstallation(Path.GetDirectoryName(file!)!,dlg.FolderName);preferences.GameRoot=gameRoot;SavePreferences();if(autoPagePreview.IsChecked==true&&pages.SelectedItem is MenuPage&&!viewport.FrameRendered)await RenderComposedPreview();}
    string? savedPackagePath, projectOpenNote;

    async Task Open()
    {
        if (!ConfirmDiscard()) return;
        var picker = new OpenFileDialog { Filter = "Menus Master packages|*.fchunk;*.sp|All files|*.*" };
        if (picker.ShowDialog(this) != true) return;
        string selectedPath = picker.FileName;
        var selected = await Task.Run(() => Package.Open(selectedPath));
        Package sourcePackage = selected;
        string sourcePath = selectedPath;
        SavedProjectJournal? sidecar = null;
        JournalReplayResult? reopened = null;
        string? reviewMessage = null;
        try
        {
            status.Text = "Checking for a saved project journal…";
            sidecar = await Task.Run(() => selected.ReadSavedProjectSidecar(selectedPath));
            if (sidecar != null)
            {
                string? path = selected.IsAuthenticatedJournalSource && selected.Sha256 == sidecar.OriginalSha ? selectedPath : null;
                if (path == null)
                {
                    var known = new[] { file, preferences.ProjectOriginalPaths.GetValueOrDefault(sidecar.OriginalSha) }.OfType<string>().ToArray();
                    var roots = new[] { gameRoot, preferences.GameRoot }.OfType<string>().ToArray();
                    status.Text = "Locating the exact original for this project…";
                    path = await Task.Run(() => Package.FindSavedProjectOriginal(selectedPath, sidecar, known, roots));
                    if (path == null)
                    {
                        var locate = new OpenFileDialog { Title = "Locate the exact original package. Cancel opens read-only.",
                            InitialDirectory = Path.GetDirectoryName(selectedPath)!, Filter = "Original menu package|*.fchunk;*.sp", CheckFileExists = true };
                        if (locate.ShowDialog(this) == true) path = locate.FileName;
                    }
                }
                if (path == null) reviewMessage = "The exact original package was not located.";
                else
                {
                    status.Text = "Replaying and verifying the saved project…";
                    var foundPath = path;
                    var restored = await Task.Run(() =>
                    {
                        var found = string.Equals(foundPath, selectedPath, StringComparison.OrdinalIgnoreCase) ? selected : Package.Open(foundPath);
                        return (Source: found, Revision: found.RestoreSavedProject(selected, sidecar));
                    });
                    sourcePackage = restored.Source;
                    sourcePath = foundPath;
                    reopened = restored.Revision;
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or
            JsonException or InvalidOperationException or ArgumentException or KeyNotFoundException or OverflowException or NotSupportedException or FormatException)
        {
            reviewMessage = ex.Message;
        }

        pending = null;
        discovery = null;
        pages.SelectedItem = null;
        package = selected;
        original = sourcePackage;
        file = sourcePath;
        savedPackagePath = reopened == null ? null : selectedPath;
        projectOpenNote = reopened != null ? null : selected.IsAuthenticatedJournalSource
            ? reviewMessage == null ? null : $"Opened authenticated original. {reviewMessage}"
            : $"Opened read-only. {reviewMessage ?? "No companion project journal was found."}";
        journal = reopened == null ? null : sidecar!.Text;
        editedBytes = reopened?.Bytes;
        transactions = reopened?.Transactions ?? 0;
        savedJournal = journal;
        dirty = false;
        ResetHistory();
        if (journal != null) PushHistory(journal, "Reopened saved project");
        stageMode.IsChecked = false;
        viewport.SetBottomPaneAvailable("draft", false);
        deps.Clear();
        automaticSharedRoles.Clear();
        languageProfiles = Array.Empty<GameLanguageProfile>();
        activeLanguage = null;
        gameRoot = null;
        discoveryNotes = Array.Empty<string>();
        if (sourcePackage.IsAuthenticatedJournalSource)
        {
            var known = preferences.ProjectOriginalPaths;
            known.Remove(sourcePackage.Sha256);
            known.Add(sourcePackage.Sha256, sourcePath);
            if (known.Count > 16) known.Remove(known.Keys.First());
            SavePreferences();
        }
        BindLanguages();
        search.Text = "";
        Refresh();
        Describe();
        await ApplyInstallation(Path.GetDirectoryName(sourcePath)!, null);
        if (reopened != null) status.Text = $"Opened editable saved project · {transactions} verified transactions.";
        else if (projectOpenNote != null) status.Text = projectOpenNote;
        if (reviewMessage != null) viewport.ShowBottomPane("output");
    }
    async Task Discover(){var dlg=new OpenFolderDialog{Title="Choose game resource directory"};if(dlg.ShowDialog(this)!=true)return;RequireNoPending();var installed=await Task.Run(()=>InstalledGameDependencies.Discover(dlg.FolderName));if(package!=null&&installed.Root!=null){await ApplyInstallation(Path.GetDirectoryName(file!)!,installed.Root);return;}var result=await Task.Run(()=>DependencyDiscovery.Scan(dlg.FolderName,true));discovery=result;foreach(var f in result.Found.Where(x=>!InstalledGameDependencies.IsLocalization(x)))AddAsset(f,false);var loc=result.Found.SingleOrDefault(x=>DependencyDiscovery.Canonical(x)=="loc.sp");var glob=result.Found.SingleOrDefault(x=>DependencyDiscovery.Canonical(x)=="global.fchunk");if(package!=null&&loc!=null&&glob!=null&&StringComparer.OrdinalIgnoreCase.Equals(Path.GetDirectoryName(loc),Path.GetDirectoryName(glob))&&!deps.Any(InstalledGameDependencies.IsLocalization)){var lang=new GameLanguageProfile("Local pair",loc,glob);languageProfiles=new[]{lang};await SwitchLanguage(lang);}Describe();status.Text=$"Visited {result.Visited} directories; {result.Ambiguous.Count} ambiguous dependency names not loaded."+(result.Truncated?" Search truncated; no automatic selection from incomplete results.":"");if(package!=null&&autoPagePreview.IsChecked==true&&pages.SelectedItem is MenuPage&&!viewport.FrameRendered)await RenderComposedPreview();}
    Task AddAssets(){var dlg=new OpenFileDialog{Filter="Game assets|*.fchunk;*.sp|All files|*.*",Multiselect=true};if(dlg.ShowDialog(this)!=true)return Task.CompletedTask;if(dlg.FileNames.GroupBy(DependencyDiscovery.Canonical).Any(g=>g.Count()>1))throw new InvalidDataException("Select only one version of each dependency.");foreach(var f in dlg.FileNames)AddAsset(f,true);Describe();status.Text="Dependencies selected manually.";QueuePagePreview();return Task.CompletedTask;}
    async Task Preview(){if(package is null||pages.SelectedItem is not MenuPage page)throw new InvalidOperationException("Select a menu page first.");var p=package;var opts=ManagedPreview.Choose(this,p,page,SelectedProfile,SelectedComposition);if(opts==null)return;var dependencies=deps.ToArray();var prepared=await Task.Run(()=>ManagedPreview.Prepare(p,page,dependencies,workspace,opts));ManagedPreview.Show(this,prepared);status.Text=prepared.Summary;}
    async Task RenderComposedPreview(){
        var p=package??throw new InvalidOperationException("Open a package first.");var page=SelectedPage();var files=deps.ToArray();var profile=SelectedProfile;var composition=SelectedComposition;var state=SelectedPageState;bool layers=previewLayers.IsChecked==true,rawIds=rawIdsChoice.IsChecked==true;
        timelineFrame=false;viewport.Invalidate(keepVisible:true);
        var prepared=await Task.Run(()=>{var opts=ManagedPreview.PageStateOptions(p,page,profile,composition,state,layers,rawIds);return (Data:ManagedPreview.Prepare(p,page,files,workspace,opts),Label:opts.TimingLabel);});
        viewport.Render(this,prepared.Data);status.Text=viewport.FrameStatus+" · "+prepared.Label;
    }
    sealed record ButtonStateChoice(AuthoredSelection Selection)
    {
        public string EventLabel => Selection.Action switch
        {
            0 => "Select (event 0)",
            1 => "Deselect (event 1)",
            _ => $"Event {Selection.Action}"
        };
        public override string ToString() => $"{Selection.ButtonName} · {EventLabel} · scene 0x{Selection.Scene:X}";
    }
    async Task RenderButtonState(){
        var p=package??throw new InvalidOperationException("Open a package first.");var page=SelectedPage();if(page.Version!=173)throw new InvalidOperationException("Button-state preview is available for AD pages only.");
        var plan=await Task.Run(()=>p.ReadAuthoredTiming(page.Sdf,page.Offset));
        if(plan.MainError!=null||plan.Main.Count==0)throw new InvalidOperationException(plan.MainError??"No supported Main timing.");
        var choices=plan.Selections.Where(s=>!plan.Main.Any(n=>n.Scene==s.Scene)).Select(s=>new ButtonStateChoice(s)).ToArray();
        if (choices.Length == 0)
        {
            status.Text = $"{page.Name} has no button animation available for this preview.";
            string guidance = WorkspaceAuthoring.CanAuthor(page, original?.IsAuthenticatedOriginal == true)
                ? "Add a separate sprite, then choose Add button highlight… from the Animation menu."
                : "To add a highlight to a saved project, open the authenticated original package and replay its project journal.";
            MessageBox.Show(this, $"{status.Text}\n\n{guidance}", "Preview button state", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        var w=new Window{Owner=this,Title="Preview authored button state",Width=540,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterOwner};
        var panel=new StackPanel{Margin=new Thickness(16)};w.Content=panel;
        panel.Children.Add(new TextBlock{Text="Show the Main end pose plus one supported button animation event. This is a view-only authored state, not native input or callback simulation.",TextWrapping=TextWrapping.Wrap});
        var choice=new ComboBox{ItemsSource=choices,SelectedIndex=0,Margin=new Thickness(0,8,0,8)};panel.Children.Add(choice);
        panel.Children.Add(new TextBlock{Text="Button animation phase (0 = start, 1 = end)"});
        var phase=new Slider{Minimum=0,Maximum=1,Value=1,TickFrequency=.1,IsSnapToTickEnabled=false,Margin=new Thickness(0,6,0,8)};panel.Children.Add(phase);
        var value=new TextBlock{Text="1.00"};phase.ValueChanged+=(_,_)=>value.Text=phase.Value.ToString("F2",System.Globalization.CultureInfo.InvariantCulture);panel.Children.Add(value);
        var go=new Button{Content="Preview state",IsDefault=true,Margin=new Thickness(0,6,0,0)};panel.Children.Add(go);go.Click+=(_,_)=>w.DialogResult=true;
        if(w.ShowDialog()!=true||choice.SelectedItem is not ButtonStateChoice selected)return;
        var requests=plan.Requests(1,selected.Selection,phase.Value);var label=$"Authored Main end + {selected.Selection.ButtonName} · {selected.EventLabel} · phase {phase.Value:F2}";
        var opts=ManagedPreview.ApplyComposition(Recovered(new ManagedPreview.PreviewOptions(true,previewLayers.IsChecked==true,null,null,false,Timing:requests,TimingLabel:label)),SelectedComposition,page.Version) with{GuardSceneMasks=true,RawLocalizationIds=rawIdsChoice.IsChecked==true};
        var files=deps.ToArray();timelineFrame=false;viewport.Invalidate(keepVisible:true);var prepared=await Task.Run(()=>ManagedPreview.Prepare(p,page,files,workspace,opts));viewport.Render(this,prepared);status.Text=viewport.FrameStatus+" · "+label+(opts.RawLocalizationIds?" · raw localization IDs":"");
    }
    async Task RenderWorkspace(){var p=package??throw new InvalidOperationException("Open a package first.");var page=SelectedPage();var opts=ManagedPreview.Choose(this,p,page,SelectedProfile,SelectedComposition);if(opts==null)return;timelineFrame=false;var dependencies=deps.ToArray();viewport.Invalidate();var prepared=await Task.Run(()=>ManagedPreview.Prepare(p,page,dependencies,workspace,opts));viewport.Render(this,prepared);status.Text=viewport.FrameStatus;}
    Task ShowWorkspaceDiagnostics(){viewport.ShowDiagnostics();status.Text=viewport.FrameRendered?"Showing current preview diagnostics.":"Render a workspace frame to populate diagnostics.";return Task.CompletedTask;}
    string SeparateOutput(string path,string extension){string full=Path.GetFullPath(path);if(!full.EndsWith(extension,StringComparison.OrdinalIgnoreCase)||new[]{file,savedPackagePath,savedPackagePath==null?null:savedPackagePath+".project.json"}.Concat(deps).OfType<string>().Any(f=>string.Equals(Path.GetFullPath(f),full,StringComparison.OrdinalIgnoreCase)))throw new InvalidDataException("Choose a separate output file of the requested type.");return full;}
    Task WorkspacePng(){if(!viewport.FrameRendered)throw new InvalidOperationException("Render a workspace frame first.");var dlg=new SaveFileDialog{Filter="PNG image|*.png",DefaultExt=".png",FileName="MenusMaster-workspace.png"};if(dlg.ShowDialog(this)==true){viewport.SavePng(SeparateOutput(dlg.FileName,".png"));status.Text="Exported GPU image without selection overlay.";}return Task.CompletedTask;}
    async Task ProbeAvailableShaders(){if(!viewport.FrameRendered)throw new InvalidOperationException("Render a workspace frame first to initialize D3D9Ex.");var p=original??throw new InvalidOperationException("Open a package first.");var files=deps.ToArray();var shaders=await Task.Run(()=>ManagedShaderProbeCatalog.Read(p,files.Select(f=>Package.Open(f,true))));if(shaders.Count==0)throw new InvalidDataException("No authenticated shader bytecode available.");viewport.Probe(shaders);status.Text=$"Probed {shaders.Count} authenticated shader stages (creation only).";MessageBox.Show(this,string.Join("\n",viewport.ProbeResults),"Authenticated shader creation probe");}
    Task ExportWorkspaceDiagnostics(){var p=package??throw new InvalidOperationException("Open a package first.");var page=SelectedPage();var report=new{format="DSF-MM-NATIVE-WORKSPACE-DIAGNOSTIC-2",package=file,originalSha=original?.Sha256,workingSha=p.Sha256,page=new{page.Name,page.Sdf,page.Offset,page.Version},selectedObject=viewport.SelectedObject,workspaceProfile=SelectedProfile.ToString(),workspaceComposition=SelectedComposition.ToString(),objectPreview=viewport.Prepared?.Evidence,dependencies=deps.ToArray(),discovery,gameRoot,activeLanguage,languageProfiles,discoveryNotes,rawLocalizationIds=rawIdsChoice.IsChecked==true,draftSteps=pending?.Steps.Count??0,shaderProbe=viewport.ProbeResults,editPerformance=lastEditProfile,recentEditPerformance=recentEditProfiles.ToArray(),playback=viewport.Animation.PlaybackStatistics,render=viewport.Prepared?.Diagnostic,gpu=new{status=viewport.GpuStatus,rendered=viewport.FrameRendered,complete=viewport.FrameComplete,drawProfile=viewport.DrawProfile,coverage=viewport.Coverage,performance=viewport.GpuPerformance}};var dlg=new SaveFileDialog{Filter="JSON diagnostic|*.json",DefaultExt=".json",FileName="MenusMaster-workspace-report.json"};if(dlg.ShowDialog(this)==true){File.WriteAllText(SeparateOutput(dlg.FileName,".json"),System.Text.Json.JsonSerializer.Serialize(report,new System.Text.Json.JsonSerializerOptions{WriteIndented=true}));status.Text="Exported revision-scoped workspace diagnostics.";}return Task.CompletedTask;}
    async Task RemoveSelectedDraftStep(){if(!HasPending||draftRows.SelectedIndex<0){status.Text="Select a staged row first.";return;}int index=draftRows.SelectedIndex;var draft=pending!;await Task.Run(()=>draft.RemoveAt(index));if(draft.Steps.Count==0)pending=null;await RestoreWorking();status.Text=$"Removed draft row. {draft.Steps.Count} remaining.";}
    async Task UndoDraftStep(){if(!HasPending){status.Text="No pending steps.";return;}var draft=pending!;await Task.Run(()=>draft.RemoveAt(draft.Steps.Count-1));if(draft.Steps.Count==0)pending=null;await RestoreWorking();status.Text=$"Removed last draft step. {draft.Steps.Count} remaining.";}
    async Task ExportDraftJournal(){if(!HasPending)throw new InvalidOperationException("Stage edits first.");var candidate=pending!.Candidate!;var p=original!;var dlg=new SaveFileDialog{Filter="Draft journal JSON|*.json",DefaultExt=".json",FileName="MenusMaster-draft.project.json"};if(dlg.ShowDialog(this)!=true)return;string path=SeparateOutput(dlg.FileName,".json");await Task.Run(()=>{var replay=p.ReplayProjectJournal(candidate.Journal);if(!replay.Bytes.AsSpan().SequenceEqual(candidate.Bytes))throw new InvalidDataException("Draft replay mismatch");File.WriteAllText(path,candidate.Journal);});status.Text="Exported replay-verified draft journal (including committed baseline); no commit or save-state change.";}
    async Task RestoreDraftJournal(){RequireOriginal();RequireNoPending();var dlg=new OpenFileDialog{Filter="Draft journal JSON|*.json"};if(dlg.ShowDialog(this)!=true)return;string path=dlg.FileName;var draft=new ManagedPendingEdits(original!,journal);var result=await Task.Run(()=>{if(new FileInfo(path).Length>4*1024*1024)throw new InvalidDataException("Journal size limit");return draft.RestoreJournal(File.ReadAllText(path));});var parsed=await Task.Run(()=>Package.Parse(result.Bytes));pending=draft;viewport.SetBottomPaneAvailable("draft",true);viewport.ShowBottomPane("draft");stageMode.IsChecked=true;SetWorking(parsed);status.Text=$"Restored {draft.Steps.Count} draft steps. Committed project and undo history unchanged.";}
    Task CompareFramebuffer()=>CompareRendering(false,false);
    async Task CompareRendering(bool alphaTarget,bool compareShaders,bool compareMeshDepth=false,bool compareMeshMaterial=false,bool compareCameraDepth=false){var p=package??throw new InvalidOperationException("Open a package first.");var page=SelectedPage();var opts=ManagedPreview.Choose(this,p,page,SelectedProfile,SelectedComposition);if(opts==null)return;var files=deps.ToArray();var prepared=await Task.Run(()=>ManagedPreview.Prepare(p,page,files,workspace,opts with{Offscreen=false,AlphaCopy=false,MeshCaptureProfile=!compareMeshDepth,RecoveredMaterial=compareMeshMaterial||opts.RecoveredMaterial,IsolateCameraDepth=compareCameraDepth||opts.IsolateCameraDepth}));if(compareShaders&&prepared.Shaders.Count==0)throw new InvalidOperationException("Enable at least one authenticated original shader option in the preview dialog.");if(compareMeshDepth&&(!prepared.Shaders.Any(s=>s.EffectUid==Package.MeshEffect)||!prepared.Packet.Rows("draws").Any(d=>d.TryGetProperty("meshShader",out _)&&d.Int("drawing")==0&&d.Int("applied")==0)))throw new InvalidOperationException("Enable original mesh shaders and choose a page with unmasked mesh candidates.");if(compareMeshMaterial&&(!prepared.Packet.TryGetProperty("meshMaterial",out var material)||!material.Rows("eligible").Any()))throw new InvalidOperationException("Enable original mesh shaders and choose a page with authenticated ordinary mesh candidates.");if(compareCameraDepth&&!prepared.Packet.Rows("cameraExitResetBefore").Any())throw new InvalidOperationException("Enable bounded camera zones and choose a preview with a camera-to-2D transition.");ManagedFramebufferWindow.Show(this,prepared,alphaTarget,compareShaders,compareMeshDepth,compareMeshMaterial,compareCameraDepth);}
    async Task InspectMaterials(){var p=package??throw new InvalidOperationException("Open a package first.");var spriteDeps=deps.Where(f=>DependencyDiscovery.Canonical(f) is "sfxsprite.fchunk" or "sfxmisc.fchunk").ToArray();var result=await Task.Run(()=>{var plans=p.ReadGuiMaterialPlans();var profiles=GuiMaterialState.CapturedProfiles();return new{p.Sha256,Materials=p.ReadMaterialCatalog(),Effects=p.ReadShaderEffectCatalog(),PassBindings=p.ReadMaterialPassBindings(),MeshPreshader=p.HasAuthenticatedMeshShader?p.ReadMeshPreshader():null,VerifiedMeshEffectUids=p.ReadAuthenticatedMeshEffectUids(),MeshCandidateUids=p.ReadMeshMaterialCandidates().OrderBy(x=>x).ToArray(),PreviewMeshMaterialAliases=p.ReadPreviewMeshMaterialAliases(),MeshStencilPasses=p.ReadMeshStencilPasses(),GuiMaterialPlans=plans,TexturedTechniqueEvidence=p.ReadTexturedTechniqueEvidence(),NativeStateSlots=GuiStateReplay.Slots(),NativeGuiTemplates=GuiNativeDrawPlan.Templates(),NativeSpriteMaterials=spriteDeps.SelectMany(f=>Package.Open(f,true).ReadVerifiedNativeSpriteMaterials()).ToArray(),NativeSpriteObjectBindings=spriteDeps.SelectMany(f=>Package.Open(f,true).ReadVerifiedSpriteObjectBindings()).ToArray(),CompiledStateDefaults=GuiCompiledBase.DefaultRows(),CompiledEffectBases=p.ReadGuiCompiledEffectBases().Concat(spriteDeps.SelectMany(f=>Package.Open(f,true).ReadGuiCompiledEffectBases())).ToArray(),CompiledPassStates=p.ReadGuiCompiledPassStates().Concat(spriteDeps.SelectMany(f=>Package.Open(f,true).ReadGuiCompiledPassStates())).ToArray(),CompiledSpriteExamples=spriteDeps.SelectMany(f=>Package.Open(f,true).InspectGuiCompiledSpriteExamples()).ToArray(),DeferredStatePackingExamples=spriteDeps.SelectMany(f=>Package.Open(f,true).InspectGuiDeferredStateExamples()).ToArray(),ExplicitBaseOverlayExample=GuiParameterMerge.Example(),NativeSpriteMergeDiagnostics=spriteDeps.SelectMany(f=>Package.Open(f,true).InspectNativeSpriteMerge()).ToArray(),NativeSpriteExamples=new[]{GuiNativeDrawPlan.Sprite(false,0,0,0,GuiNativeDrawPlan.ScissorReset()),GuiNativeDrawPlan.Sprite(true,0,3,0),GuiNativeDrawPlan.Sprite(false,3,0,0)},ExtendedScissorExample=GuiStateReplay.ReplayExtended(GuiStateReplay.ExtendedSeed(),new Dictionary<string,uint>(),GuiNativeDrawPlan.ScissorReset().Updates,new GuiScissorViewport(0,0,1280,720)),NativeResetReplay=GuiStateReplay.Replay(GuiMaterialState.Defaults(),new Dictionary<string,uint>(),GuiStateReplay.ResetWrites()),OrderedCandidatePassReplays=plans.SelectMany(GuiStateReplay.Inspect).ToArray(),CapturedGuiProfiles=profiles,GuiOrdinaryStateComparisons=plans.SelectMany(m=>GuiMaterialState.CompareOrdinaryMesh(m,profiles)).ToArray()};});var json=System.Text.Json.JsonSerializer.Serialize(result,new System.Text.Json.JsonSerializerOptions{WriteIndented=true});var w=new Window{Owner=this,Title="Serialized material and shader register catalog",Width=900,Height=690,WindowStartupLocation=WindowStartupLocation.CenterOwner};var dock=new DockPanel{Margin=new Thickness(10)};var header=new StackPanel();DockPanel.SetDock(header,Dock.Top);dock.Children.Add(header);header.Children.Add(new TextBlock{Text=$"{result.Materials.Count} materials · {result.Materials.Sum(m=>m.Passes.Count)} pass records · {result.Effects.Count} effects · {result.MeshCandidateUids.Length} original mesh candidate material UIDs. CTAB and bounded direct bindings are read-only; Pass shapes, translated candidate defaults and capture comparisons are diagnostic; Native sprite lookup and bounded merge diagnostics are available; compiled state-default membership and sampler expansion are available; bounded group-1 destination packing and cache diagnostics are available; authenticated textured technique alternatives and packed models are available for stock packages; actual draw-time state remains unverified.",TextWrapping=TextWrapping.Wrap});var save=new Button{Content="Export material JSON",HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,6,0,6)};header.Children.Add(save);save.Click+=(_,_)=>{var dlg=new SaveFileDialog{Filter="Material catalog JSON|*.json",FileName="materials.json"};if(dlg.ShowDialog(w)==true)try{File.WriteAllText(dlg.FileName,json);}catch(Exception ex){MessageBox.Show(w,ex.Message);}};dock.Children.Add(new TextBox{Text=json,IsReadOnly=true,FontFamily=new System.Windows.Media.FontFamily("Consolas"),HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,TextWrapping=TextWrapping.NoWrap});w.Content=dock;w.ShowDialog();}
    async Task HdrResolve(bool usePage){
        var paths=deps.Where(f=>DependencyDiscovery.Canonical(f)=="sfxmisc.fchunk").ToArray();if(paths.Length!=1)throw new InvalidOperationException("Add the original retail SfxMisc.fchunk dependency first.");
        ManagedPreview.PreviewData? prepared=null;if(usePage){var p=package??throw new InvalidOperationException("Open a package first.");var page=SelectedPage();var opts=ManagedPreview.Choose(this,p,page,SelectedProfile,SelectedComposition);if(opts==null)return;var dependencies=deps.ToArray();prepared=await Task.Run(()=>ManagedPreview.Prepare(p,page,dependencies,workspace,opts));}
        var lab=await Task.Run(()=>new HdrPassLab(Package.Open(paths[0],true)));HdrResolveWindow.Show(this,lab,prepared);
    }
    async Task HdrLab(){var paths=deps.Where(f=>DependencyDiscovery.Canonical(f)=="sfxmisc.fchunk").ToArray();if(paths.Length!=1)throw new InvalidOperationException("Add the original retail SfxMisc.fchunk dependency first.");var lab=await Task.Run(()=>new HdrPassLab(Package.Open(paths[0],true)));HdrPassLabWindow.Show(this,lab);}
    async Task EditTypedAnimationValues(){
        RequireOriginal();var p=package!;var page=SelectedPage();if(page.Version!=173)throw new InvalidDataException("AD only.");
        var rows=await Task.Run(()=>p.InspectTypedAnimationValuesV730(page.Sdf,page.Offset));
        var w=new Window{Owner=this,Title="Typed AD animation values — bounded raw editing",Width=900,Height=520,WindowStartupLocation=WindowStartupLocation.CenterOwner};
        var panel=new StackPanel{Margin=new Thickness(12)};w.Content=panel;
        panel.Children.Add(new TextBlock{Text=$"{rows.Count(r=>r.Writable)} writable value slots / {rows.Count} inspected rows. Integer values are raw signed 32-bit words. Strings must keep their exact length; target validity is not guaranteed. Timing, ownership and metadata are preserved.",TextWrapping=TextWrapping.Wrap});
        var list=new ComboBox{ItemsSource=rows.Select(r=>$"{page.Objects.FirstOrDefault(o=>o.Offset==r.Object)?.Name} | scene 0x{r.Scene:X} | ch {r.Channel} | track 0x{r.Track:X} | {r.Kind} #{r.Index} | {(r.Writable?r.Value:r.Reason)}").ToArray(),MaxDropDownHeight=320};panel.Children.Add(list);
        var value=new TextBox{Margin=new Thickness(0,8,0,8)};panel.Children.Add(value);var info=new TextBlock{TextWrapping=TextWrapping.Wrap};panel.Children.Add(info);
        var apply=new Button{Content="Submit value edit",IsEnabled=false};panel.Children.Add(apply);var export=new Button{Content="Export typed value eligibility JSON"};panel.Children.Add(export);
        list.SelectionChanged+=(_,_)=>{if(list.SelectedIndex<0)return;var r=rows[list.SelectedIndex];value.Text=r.Value;value.IsReadOnly=!r.Writable;apply.IsEnabled=r.Writable;info.Text=r.Writable?(r.Capacity>0?$"Exactly {r.Capacity} printable ASCII characters.":"Canonical signed int32 decimal."):r.Reason;};
        string? step=null;apply.Click+=(_,_)=>{var r=rows[list.SelectedIndex];step=JsonSerializer.Serialize(new{typedAnimationValueV730=new{sdf=page.Sdf,page=page.Offset,scene=r.Scene,@object=r.Object,track=r.Track,index=r.Index,kind=r.Kind,expected=r.Value,value=value.Text}});w.DialogResult=true;};
        export.Click+=(_,_)=>{var dlg=new SaveFileDialog{Filter="JSON|*.json",FileName="typed-animation-values.json"};if(dlg.ShowDialog(w)==true)try{File.WriteAllText(dlg.FileName,JsonSerializer.Serialize(rows,new JsonSerializerOptions{WriteIndented=true}));}catch(Exception ex){MessageBox.Show(w,ex.Message);}};
        list.SelectedIndex=rows.Count>0?0:-1;if(w.ShowDialog()==true&&step!=null)await Commit(step);
    }
    async Task InspectAnimationPayloads(){var p=package??throw new InvalidOperationException("Open a package first.");var page=SelectedPage();if(page.Version!=173)throw new InvalidOperationException("Extended animation inspection requires SDF 173.");var rows=await Task.Run(()=>p.ReadAnimationChannelEvidence(page.Sdf,page.Offset));var result=new{p.Sha256,page.Sdf,page.Offset,page.Name,Counts=rows.GroupBy(x=>x.Kind).ToDictionary(x=>x.Key.ToString(),x=>x.Count()),Tracks=rows};var json=System.Text.Json.JsonSerializer.Serialize(result,new System.Text.Json.JsonSerializerOptions{WriteIndented=true,Converters={new System.Text.Json.Serialization.JsonStringEnumConverter()}});var w=new Window{Owner=this,Title="Extended animation payloads — inspection only",Width=900,Height=690,WindowStartupLocation=WindowStartupLocation.CenterOwner};var dock=new DockPanel{Margin=new Thickness(10)};var header=new StackPanel();DockPanel.SetDock(header,Dock.Top);dock.Children.Add(header);header.Children.Add(new TextBlock{Text=$"{rows.Count} tracks outside the legacy numeric/text-scale profile; {rows.Count(x=>x.Kind==AnimationPayloadKind.Unsupported)} unsupported payloads. Decoding is not native execution or resource switching.",TextWrapping=TextWrapping.Wrap});var save=new Button{Content="Export animation evidence JSON",HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,6,0,6)};header.Children.Add(save);save.Click+=(_,_)=>{var dlg=new SaveFileDialog{Filter="Animation evidence JSON|*.json",FileName="animation-evidence.json"};if(dlg.ShowDialog(w)==true)try{File.WriteAllText(dlg.FileName,json);}catch(Exception ex){MessageBox.Show(w,ex.Message);}};dock.Children.Add(new TextBox{Text=json,IsReadOnly=true,FontFamily=new System.Windows.Media.FontFamily("Consolas"),HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,TextWrapping=TextWrapping.NoWrap});w.Content=dock;w.ShowDialog();}
    async Task InspectCapturedHdr(){var files=deps.ToArray();var result=await Task.Run(()=>{var paths=files.Where(f=>DependencyDiscovery.Canonical(f)=="sfxmisc.fchunk").ToArray();if(paths.Length!=1)throw new InvalidOperationException("Add the original retail SfxMisc.fchunk dependency first.");return CapturedCompositionGraph.Read(Package.Open(paths[0],true));});var json=System.Text.Json.JsonSerializer.Serialize(result,new System.Text.Json.JsonSerializerOptions{WriteIndented=true});var window=new Window{Owner=this,Title="Captured HDR composition — read-only evidence",Width=900,Height=690,WindowStartupLocation=WindowStartupLocation.CenterOwner};var dock=new DockPanel{Margin=new Thickness(10)};var header=new StackPanel();DockPanel.SetDock(header,Dock.Top);dock.Children.Add(header);header.Children.Add(new TextBlock{Text=$"{result.FrameCount} captured frames · {result.Steps.Length} ordered HDR steps · {result.Copies.Length} observed surface copies. Earlier descriptor matches are NOT proven texture-to-surface connections. No HDR execution.",TextWrapping=TextWrapping.Wrap});var save=new Button{Content="Export composition JSON",HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,6,0,6)};header.Children.Add(save);save.Click+=(_,_)=>{var dlg=new SaveFileDialog{Filter="Composition JSON|*.json",FileName="captured-composition.json"};if(dlg.ShowDialog(window)==true)try{File.WriteAllText(dlg.FileName,json);}catch(Exception ex){MessageBox.Show(window,ex.Message);}};dock.Children.Add(new TextBox{Text=json,IsReadOnly=true,FontFamily=new System.Windows.Media.FontFamily("Consolas"),HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,TextWrapping=TextWrapping.NoWrap});window.Content=dock;window.ShowDialog();}
    async Task GpuMaterialTests(){var p=package??throw new InvalidOperationException("Open a package first.");var files=deps.ToArray();var shaderSource=original??p;var shaders=await Task.Run(()=>ManagedShaderProbeCatalog.Read(shaderSource,files.Select(f=>Package.Open(f,true))));using var gpu=new D3DViewport();var result=gpu.RunSelfTest(new System.Windows.Interop.WindowInteropHelper(this).Handle,shaders);var dlg=new SaveFileDialog{Filter="GPU diagnostic JSON|*.json",FileName="managed-gpu-material-tests.json"};if(dlg.ShowDialog(this)==true)File.WriteAllText(dlg.FileName,System.Text.Json.JsonSerializer.Serialize(result,new System.Text.Json.JsonSerializerOptions{WriteIndented=true}));status.Text=$"GPU material tests: {result.Cases.Count(c=>c.Passed)}/{result.Cases.Count} passed (editor diagnostics, not game parity).";MessageBox.Show(this,status.Text+"\n"+string.Join("\n",result.Cases.Where(c=>!c.Passed).Take(8).Select(c=>c.Name+": "+c.Detail)),"GPU material tests");}
    MenuPage SelectedPage()=>pages.SelectedItem as MenuPage??throw new InvalidOperationException("Select a menu page first.");
    void RequireOriginal(){if(original==null||!original.IsAuthenticatedJournalSource)throw new InvalidOperationException("Open an authenticated original package first.");}
    async Task InspectStructure(){
        var p=package??throw new InvalidOperationException("Open a package first.");var page=SelectedPage();
        if(page.Version!=173)throw new InvalidOperationException("SDF 171 is outside the structural authoring profile.");
        int? selection=viewport.SelectedObject;
        var result=await Task.Run(()=>{var graph=p.ReadStructuralOwnership(page.Sdf,page.Offset);var subtree=selection.HasValue?graph.InspectSubtree(selection.Value):null;var hierarchy=p.ReadStructuralHierarchy(page.Sdf,page.Offset);ChildSpriteDuplicationPlan? clonePlan=null;GroupDuplicationPlan? groupPlan=null;string? cloneBlocker=null;if(selection is int id){var o=page.Objects.Single(x=>x.Offset==id);if(o.Parent.HasValue&&o.Class=="CObjectSprite"){try{clonePlan=p.InspectChildSpriteDuplication(page.Sdf,page.Offset,id,o.Name);}catch(InvalidDataException ex){cloneBlocker=ex.Message;}}else if(o.Class=="CObjectEmpty2D"){try{groupPlan=p.InspectGroupDuplication(page.Sdf,page.Offset,id,o.Name);}catch(InvalidDataException ex){cloneBlocker=ex.Message;}}}GroupDuplicationPlan? expandedPlan=null;string? expandedBlocker=null;if(selection is int target){var o=page.Objects.Single(x=>x.Offset==target);try{expandedPlan=p.InspectStructuralDuplicationV710(page.Sdf,page.Offset,target,o.Name);}catch(InvalidDataException ex){expandedBlocker=ex.Message;}}return (Graph:graph,Subtree:subtree,Hierarchy:hierarchy,ClonePlan:clonePlan,GroupPlan:groupPlan,CloneBlocker:cloneBlocker,ExpandedPlan:expandedPlan,ExpandedBlocker:expandedBlocker);});
        string json=await Task.Run(()=>System.Text.Json.JsonSerializer.Serialize(new{Scope="Read-only structural ownership; not a clone or delete permission",result.Graph,result.Subtree,result.Hierarchy,result.ClonePlan,result.GroupPlan,result.CloneBlocker,result.ExpandedPlan,result.ExpandedBlocker},new System.Text.Json.JsonSerializerOptions{WriteIndented=true}));
        var w=new Window{Owner=this,Title="Structural ownership — "+page.Name,Width=920,Height=700,WindowStartupLocation=WindowStartupLocation.CenterOwner};
        var dock=new DockPanel{Margin=new Thickness(10)};var header=new StackPanel();DockPanel.SetDock(header,Dock.Top);dock.Children.Add(header);
        header.Children.Add(new TextBlock{Text=$"{result.Graph.Objects.Length} objects · {result.Graph.Objects.Count(o=>o.CompleteExtent)} established sprite extents · {result.Graph.Issues.Length} registration diagnostics. Unknown fields and references remain protected. "+(result.Subtree==null?"Select a hierarchy object before opening to include a subtree boundary report.":$"Selected subtree: {result.Subtree.Objects.Length} objects; {result.Subtree.Blockers.Length} boundary warnings."),TextWrapping=TextWrapping.Wrap});
        var save=new Button{Content="Export ownership JSON",HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,6,0,6)};header.Children.Add(save);
        var eligibility=new Button{Content="Audit duplication eligibility for this AD page",HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,0,0,6)};header.Children.Add(eligibility);
        eligibility.Click+=async (_,_)=>{eligibility.IsEnabled=false;try{var rows=await Task.Run(()=>p.ReadStructuralDuplicationEligibilityV710(page.Sdf,page.Offset,true));var summary=new{p.Sha256,page.Sdf,Page=page.Offset,Scope="Read-only source planning, not compiled or native output certification",Eligible=rows.Count(x=>x.Eligible),Historical=rows.Count(x=>x.HistoricalEligible==true),Rows=rows};var dlg=new SaveFileDialog{Filter="Eligibility JSON|*.json",FileName="ad-duplication-eligibility.json"};if(dlg.ShowDialog(w)==true)File.WriteAllText(dlg.FileName,JsonSerializer.Serialize(summary,new JsonSerializerOptions{WriteIndented=true}));MessageBox.Show(w,$"{summary.Eligible}/{rows.Length} expanded source plans; {summary.Historical} historical group plans. Name, placement, repack and runtime checks still apply.","AD eligibility");}catch(Exception ex){MessageBox.Show(w,ex.Message);}finally{eligibility.IsEnabled=true;}};
        save.Click+=(_,_)=>{var dlg=new SaveFileDialog{Filter="Ownership JSON|*.json",FileName="structural-ownership.json"};if(dlg.ShowDialog(w)==true)try{File.WriteAllText(dlg.FileName,json);}catch(Exception ex){MessageBox.Show(w,ex.Message);}};
        dock.Children.Add(new TextBox{Text=json,IsReadOnly=true,FontFamily=new System.Windows.Media.FontFamily("Consolas"),HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,TextWrapping=TextWrapping.NoWrap});w.Content=dock;w.ShowDialog();
    }
    Task Inspect()=>InspectTab(null);
    async Task InspectTab(string? tab){var p=package??throw new InvalidOperationException("Open a package first.");var page=SelectedPage();if(page.Version==171){status.Text="SDF 171 uses dedicated SplitScreen position and hierarchy order commands in Authoring. Other inspector operations remain read-only.";return;}var data=await Task.Run(()=>InspectorData.Read(p,page));var step=ManagedInspectorWindow.Show(this,data,original?.IsAuthenticatedOriginal==true,deps.ToArray(),stageMode.IsChecked==true||HasPending,viewport.SelectedObject,tab);if(step!=null){RequireOriginal();await Commit(step);}}
    async Task DynamicBrowser(){var p=package??throw new InvalidOperationException("Open a package first.");var page=SelectedPage();if(!p.SupportsBrowser(page.Sdf,page.Offset))throw new InvalidOperationException("Only the authenticated retail ChallengeBrowser and Garage ItemBrowser profiles support dynamic fixtures. Use Chapter labels for the bounded primary ChapterSelect fixture. MissionBrowser needs additional native host evidence.");var input=ManagedBrowserWindow.Choose(this,page.Name);if(input==null)return;var dependencies=deps.ToArray();var plan=await Task.Run(()=>p.PrepareBrowser(page.Sdf,page.Offset,input.Value.Json,input.Value.Index,dependencies.Select(f=>Package.Open(f,true)).ToArray()));var opts=Recovered(new ManagedPreview.PreviewOptions(true,true,null,null,false,Camera:true,TimingLabel:$"Offline browser fixture · {plan.Report.Count} items · index {plan.Report.Index} · frame {plan.Frame:G}",Browser:plan));var prepared=await Task.Run(()=>ManagedPreview.Prepare(p,page,dependencies,workspace,opts));ManagedPreview.Show(this,prepared);status.Text=prepared.Summary;}
    async Task ChapterLabels(){var p=package??throw new InvalidOperationException("Open a package first.");var page=SelectedPage();if(!p.SupportsChapterLabels(page.Sdf,page.Offset))throw new InvalidOperationException("Select the authenticated primary ChapterSelect [0x131A020:0x57A738] page.");var input=ManagedChapterWindow.Choose(this);if(input==null)return;var files=deps.ToArray();var plan=await Task.Run(()=>p.PrepareChapterLabels(page.Sdf,page.Offset,input.Value.First,input.Value.Unlocked,new RenderDependencySet(p,files.Select(f=>Package.Open(f,true)).ToArray())));var opts=Recovered(new ManagedPreview.PreviewOptions(true,true,null,null,false,Camera:true,TimingLabel:$"Offline chapter labels · first {plan.FirstChapter} · unlocked {plan.ChaptersUnlocked}",ActionTrace:plan.Action,ProjectActionChannels:true));var prepared=await Task.Run(()=>ManagedPreview.Prepare(p,page,files,workspace,opts));ManagedPreview.Show(this,prepared);status.Text=string.Join(" · ",plan.Slots.Select(x=>$"{x.Text} ({x.Alpha:P0})"));}
    async Task MissionPose(){var p=package??throw new InvalidOperationException("Open a package first.");var page=SelectedPage();if(!p.SupportsMissionPreview(page.Sdf,page.Offset))throw new InvalidOperationException("Select authenticated primary MissionBrowser [0x131A020:0x574E58].");var w=new Window{Owner=this,Title="Mission pose — serialized fixture",Width=470,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterOwner};var panel=new StackPanel{Margin=new Thickness(16)};w.Content=panel;panel.Children.Add(new TextBlock{Text="Evaluate authored startup and showArrows using serialized data and an explicit carousel index. Mission art and titles may remain placeholders; no save or native callbacks are used.",TextWrapping=TextWrapping.Wrap});var index=new ComboBox{ItemsSource=Enumerable.Range(0,5),SelectedIndex=0,Margin=new Thickness(0,8,0,8)};panel.Children.Add(index);var go=new Button{Content="Prepare mission pose",IsDefault=true};panel.Children.Add(go);go.Click+=(_,_)=>w.DialogResult=true;if(w.ShowDialog()!=true)return;int selected=(int)index.SelectedItem;var files=deps.ToArray();var plan=await Task.Run(()=>p.PrepareMissionPreview(page.Sdf,page.Offset,selected,new RenderDependencySet(p,files.Select(f=>Package.Open(f,true)).ToArray())));var opts=Recovered(new ManagedPreview.PreviewOptions(true,true,plan.Scene,plan.Frame,false,Camera:true,TimingLabel:$"Serialized mission fixture · index {plan.Index} · candidate frame {plan.Frame:G}",ActionTrace:plan.Action,ProjectActionChannels:true));var prepared=await Task.Run(()=>ManagedPreview.Prepare(p,page,files,workspace,opts));ManagedPreview.Show(this,prepared);status.Text=prepared.Summary;}
    async Task RetailHostPreview(){var p=package??throw new InvalidOperationException("Open a package first.");var page=SelectedPage();var host=await Task.Run(()=>p.ReadVerifiedRetailHostFixture(page.Sdf,page.Offset));if(MessageBox.Show(this,$"{host.Scope}\nVersion: {host.Version}; dev label hidden in combined authored Main poses only. Raw scenes remain unchanged. No game code or host callbacks are executed. Open diagnostic preview?","Authenticated retail host fixture",MessageBoxButton.YesNo,MessageBoxImage.Information)!=MessageBoxResult.Yes)return;var opts=ManagedPreview.Choose(this,p,page,SelectedProfile,SelectedComposition);if(opts==null)return;var projection=await Task.Run(()=>p.ProjectRetailHostFixture(page.Sdf,page.Offset,opts.Timing));if(projection!=null)opts=opts with{ActionTrace=projection,TimingLabel="Explicit retail host fixture · "+host.Version};var dependencies=deps.ToArray();var prepared=await Task.Run(()=>ManagedPreview.Prepare(p,page,dependencies,workspace,opts));ManagedPreview.Show(this,prepared);status.Text=projection==null?"Raw preview: retail host overlay not applied.":host.Scope;}
    async Task TraceAction(){var p=package??throw new InvalidOperationException("Open a package first.");RequireOriginal();var page=SelectedPage();var catalog=await Task.Run(()=>p.ReadManagedActions(page.Sdf,page.Offset,true));var files=deps.ToArray();var result=ManagedActionWindow.Show(this,catalog,()=>p.ReadManagedActionTexts(catalog,new RenderDependencySet(p,files.Select(f=>Package.Open(f,true)).ToArray())));if(result==null)return;var opts=ManagedPreview.Choose(this,p,page,SelectedProfile,SelectedComposition,allowActionResources:true);if(opts==null)return;opts=opts with{Scheduled=true,ActionTrace=result,ProjectActionChannels=true,SpriteDimensions=false};var dependencies=deps.ToArray();var prepared=await Task.Run(()=>ManagedPreview.Prepare(p,page,dependencies,workspace,opts));ManagedPreview.Show(this,prepared);status.Text=prepared.Summary;}
    async Task VisualMove(){
        RequireOriginal();var p=package!;var page=SelectedPage();var files=deps.ToArray();var opts=Recovered(new ManagedPreview.PreviewOptions(false,false,null,null,false));
        var prepared=await Task.Run(()=>ManagedPreview.Prepare(p,page,files,workspace,opts));var movement=ManagedVisualMove.Show(this,page,prepared,viewport.SelectedObject);if(movement==null)return;var o=page.Objects.Single(x=>x.Offset==movement.Object);
        var edit=new Dictionary<string,object?>{{"sdf",page.Sdf},{"page",page.Offset},{"object",o.Offset},{"name",o.Name},{"scene185",movement.Propagate}};
        if(movement.Ratio is double ratio)edit["scale"]=p.ManagedResizeScale(page.Sdf,page.Offset,o.Offset,ratio);
        else edit["position"]=await Task.Run(()=>p.ManagedDragPosition(page.Sdf,page.Offset,o.Offset,movement.Dx,movement.Dy,new RenderDependencySet(p,files.Select(f=>Package.Open(f,true)).ToArray())));
        var step=System.Text.Json.JsonSerializer.Serialize(new{layout=new[]{new object[]{$"{page.Sdf}:{page.Offset}:{o.Offset}",edit}}});
        // Compile in isolation and render the exact candidate. Do not update history or workspace until explicitly accepted.
        var sourcePackage=original!;var previous=WorkingJournal;
        var candidate=await Task.Run(()=>sourcePackage.AppendManagedJournal(step,previous));
        var candidatePreview=await Task.Run(()=>{var q=Package.Parse(candidate.Bytes);var pg=q.Pages.Single(x=>x.Sdf==page.Sdf&&x.Offset==page.Offset);return ManagedPreview.Prepare(q,pg,files,workspace,opts with{TimingLabel="Uncommitted compiled layout candidate"});});
        if(!ManagedPreview.Show(this,candidatePreview)){status.Text="Candidate preview failed; no transaction committed. Use numeric authoring for edits without GPU preview.";return;}
        if(MessageBox.Show(this,"Accept the compiled layout candidate as a new project transaction? Cancel leaves the package and history unchanged.","Managed layout",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes){status.Text="Layout candidate discarded.";return;}
        await AcceptEdit(step,candidate);
    }
    async Task EditTransform(){
        RequireOriginal();var p=package!;var page=SelectedPage();var profiles=await Task.Run(()=>p.ReadEditableTransforms2D(page.Sdf,page.Offset));var step=ManagedAuthoringDialog.Transform(this,page,profiles,viewport.SelectedObject);if(step==null)return;
        var source=original!;var previous=WorkingJournal;var files=deps.ToArray();var candidate=await Task.Run(()=>source.AppendManagedJournal(step,previous));
        var opts=Recovered(new ManagedPreview.PreviewOptions(true,true,null,null,false,TimingLabel:"Uncommitted authored transform candidate"));
        var prepared=await Task.Run(()=>{var q=Package.Parse(candidate.Bytes);var pg=q.Pages.Single(x=>x.Sdf==page.Sdf&&x.Offset==page.Offset);return ManagedPreview.Prepare(q,pg,files,workspace,opts);});
        if(!ManagedPreview.Show(this,prepared)){status.Text="Transform candidate preview failed; no edit committed.";return;}
        if(MessageBox.Show(this,"Accept this compiled rotation / anchor edit? Cancel preserves the current package.","Managed authored transform",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes){status.Text="Transform candidate discarded.";return;}
        await AcceptEdit(step,candidate);
    }
    async Task ManageLocalization(){
        var p=package??throw new InvalidOperationException("Open a menu package first.");RequireNoPending();
        var page=pages.SelectedItem as MenuPage;var selected=viewport.Selection;uint? initial=StoredTextAuthoring.TryLocalizationId(selected?.StoredText,out uint id)?id:null;
        bool changed=false;
        try{
            while(true){
                var paths=deps.ToArray();var catalogs=await WorkspaceLocalizationManager.Read(paths);
                var set=await Task.Run(()=>new RenderDependencySet(p,paths.Select(f=>Package.Open(f,true))));
                BitmapFont? font=null;
                if(page?.Version==173&&selected?.Class=="CObjectText"){
                    font=await Task.Run(()=>LocalizationPicker.ObjectFont(p,set,page.Sdf,page.Offset,selected.Offset));
                }
                var choice=WorkspaceLocalizationManager.Choose(this,p,catalogs,set,page?.Version==173&&original?.IsAuthenticatedOriginal==true?selected:null,font,initial);if(choice==null)break;
                if(choice.Action=="compare"){initial=choice.Id;await WorkspaceLanguageComparison.Show(this,languageProfiles,set.Strings,initial);continue;}
                if(choice.Action=="assign"&&choice.Id is uint assignId&&page?.Version==173&&selected is {Class:"CObjectText",ResourceClass:"CResText"}){
                    RequireOriginal();string label=StoredTextAuthoring.Reference(assignId);LocalizationPicker.CheckReference(label,set);
                    if(MessageBox.Show(this,$"Assign {label} to {selected.Name}? This edits its shared CResText resource and may affect other consumers. GUI undo does not revert localization package exports or dependency switches.","Assign localization",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)continue;
                    if(selected.StoredText==label){status.Text="Selected text already references this ID.";break;}
                    await Commit(JsonSerializer.Serialize(new{structural=new{pid=new{sdf=page.Sdf,page=page.Offset},@object=selected.Offset,name=selected.Name,options=new{op="text",text=label}}}));break;
                }
                string? nextPath=null,expectedHash=null;
                if(choice.Action=="edit"&&choice.Source is { } src){
                    var other=catalogs.SingleOrDefault(c=>c.Role!=src.Role);
                    var result=await LocalizationPackageWindow.Edit(this,src.Path,other?.Path,choice.Id,font);if(result==null)continue;
                    nextPath=result.Path;expectedHash=result.Sha256;initial=result.SelectedId;
                }else if(choice.Action=="switch"){nextPath=choice.Path;initial=null;}
                if(nextPath==null)continue;
                string role=DependencyDiscovery.Canonical(nextPath);if(role is not ("loc.sp" or "global.fchunk"))throw new InvalidDataException("Invalid localization role.");
                if(string.Equals(Path.GetFullPath(nextPath),Path.GetFullPath(file!),StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Cannot use the open menu package as a localization dependency.");
                if(MessageBox.Show(this,$"Use {nextPath} as the active {role} dependency? This changes the current preview dependency only; keep the exported file for deployment. GUI history does not track dependency switches.","Activate localization copy",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)continue;
                var candidatePaths=paths.Where(x=>DependencyDiscovery.Canonical(x)!=role).Append(nextPath).ToArray();
                await Task.Run(()=>{
                    var loaded=candidatePaths.Select(f=>Package.Open(f,true)).ToArray();var candidate=loaded[^1];var inspect=Package.InspectLocalizationPackage(LocalizationPackageWindow.ReadBounded(nextPath));
                    if(candidate.Sha256!=inspect.Sha256||(expectedHash!=null&&inspect.Sha256!=expectedHash))throw new InvalidDataException("Localization output changed after export.");
                    int count=role=="loc.sp"?14:1;bool hasIndex=candidate.Directory.Any(e=>e.Parent==0&&e.Tag=="SSIC");if(inspect.Tables.Count!=count||hasIndex!=(role=="loc.sp"))throw new InvalidDataException("Localization package role does not match the binary profile.");
                    var candidateSet=new RenderDependencySet(p,loaded);if(candidateSet.StringConflicts.Count>0)throw new InvalidDataException("Candidate dependencies contain conflicting localization IDs; previous active dependencies retained.");
                    var otherPaths=candidatePaths.Where(f=>DependencyDiscovery.Canonical(f) is "loc.sp" or "global.fchunk").ToArray();if(otherPaths.Length==2){var other=Package.InspectLocalizationPackage(LocalizationPackageWindow.ReadBounded(otherPaths[0]));if(loaded[Array.IndexOf(candidatePaths,otherPaths[0])].Sha256!=other.Sha256||(expectedHash!=null&&catalogs.SingleOrDefault(c=>c.Role!=role)?.Inspection.Sha256!=other.Sha256))throw new InvalidDataException("Complementary dependency changed during validation.");if(other.Entries.Select(e=>e.Id).Intersect(inspect.Entries.Select(e=>e.Id)).Any())throw new InvalidDataException("Active localization packages have duplicate IDs.");}
                });
                AddAsset(nextPath,true);changed=true;Describe();status.Text="Active localization dependency changed. Original game file untouched.";
            }
        }finally{
            if(changed&&ReferenceEquals(p,package)&&pages.SelectedItem is MenuPage&&autoPagePreview.IsChecked==true){try{await RenderComposedPreview();}catch(Exception ex){status.Text="Localization dependency activated; preview refresh failed: "+ex.Message;}}
        }
    }
    async Task ManageBitmapFonts()
    {
        RequireNoPending();
        string? path = deps.SingleOrDefault(f => DependencyDiscovery.Canonical(f) == "fonts.fchunk");
        Package? fonts = null;
        if (path != null)
        {
            try { fonts = await Task.Run(() => Package.Open(path, true)); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
            {
                status.Text = "The active font package could not be opened: " + ex.Message;
            }
        }
        if (fonts?.IsAuthenticatedStockFonts != true)
        {
            var picker = new OpenFileDialog
            {
                Title = "Choose the original retail Fonts.fchunk", Filter = "Font package|*.fchunk",
                FileName = "Fonts.fchunk", CheckFileExists = true
            };
            if (picker.ShowDialog(this) != true) return;
            path = picker.FileName;
            fonts = await Task.Run(() => Package.Open(path, true));
        }
        if (!fonts.IsAuthenticatedStockFonts)
            throw new InvalidDataException("Choose the authenticated retail Fonts.fchunk.");
        var output = WorkspaceBitmapFontWindow.Show(this, path!, fonts, gameRoot);
        if (output == null) return;
        status.Text = "Verified font copy exported.";
        if (package is not Package menu ||
            MessageBox.Show(this, $"Use {output.Path} for the current menu preview?", "Activate font copy",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        var otherPaths = deps.Where(f => DependencyDiscovery.Canonical(f) != "fonts.fchunk").ToArray();
        await Task.Run(() =>
        {
            var candidate = Package.Open(output.Path, true);
            if (candidate.Sha256 != output.Sha256)
                throw new InvalidDataException("The font copy changed after export.");
            var set = new RenderDependencySet(menu, otherPaths.Select(f => Package.Open(f, true)).Prepend(candidate));
            if (candidate.ReadDependencyCatalog().Fonts.Keys.Any(hash => !set.Fonts.ContainsKey(hash)))
                throw new InvalidDataException("The font copy conflicts with an active dependency.");
        });
        AddAsset(output.Path, true);
        Describe();
        status.Text = "Activated exported font copy.";
        if (pages.SelectedItem is MenuPage && autoPagePreview.IsChecked == true)
        {
            try { await RenderComposedPreview(); }
            catch (Exception ex) { status.Text = "Font copy activated. Preview refresh failed: " + ex.Message; }
        }
    }

    async Task BrowseResources(){var p=package??throw new InvalidOperationException("Open a package first.");var page=pages.SelectedItem as MenuPage;var result=await WorkspaceResourceBrowser.Show(this,p,page,deps.ToArray(),viewport.Selection,original?.IsAuthenticatedJournalSource==true);if(!ReferenceEquals(p,package)||!ReferenceEquals(page,pages.SelectedItem))throw new InvalidOperationException("Working revision changed while the resource browser was open.");if(result?.Step is string step){await Commit(step);return;}if(result?.SelectedObject is int id)viewport.Select(id);status.Text="Resource browser closed · working package unchanged.";}
    async Task PlaceVisual(string kind,CanvasControlPlacement? request=null){RequireOriginal();var p=package!;var page=SelectedPage();if(!WorkspaceAuthoring.CanAuthor(page,original?.IsAuthenticatedOriginal==true))throw new InvalidOperationException("Creation requires an authenticated AD (SDF 173) page.");if(request!=null&&(request.Revision!=p.Sha256||request.Sdf!=page.Sdf||request.Page!=page.Offset))throw new InvalidDataException("Placement target changed. Choose the tool and click again.");var proposal=WorkspaceVisualToolboxDialog.Show(this,p,page,kind,viewport.SelectedObject,request?.Point,deps.ToArray());if(proposal==null)return;string step=await Task.Run(()=>WorkspaceVisualToolbox.Step(p,page,proposal,p.Sha256,true,true,true,true));await Commit(step);var added=SelectedPage().Objects.Single(o=>o.Name==proposal.Name);viewport.Select(added.Offset);}
    async Task EditLegacyPosition(){RequireOriginal();var p=package!;var page=SelectedPage();if(page.Version!=171||original?.IsAuthenticatedLegacySplitScreenOriginal!=true||viewport.Selection is not MenuObject o)throw new InvalidDataException("Select an object in the authenticated SplitScreen package.");var info=await Task.Run(()=>p.InspectLegacySplitScreenPosition(page.Sdf,page.Offset,o.Offset,o.Name));var step=ManagedAuthoringDialog.LegacyPosition(this,page,info);if(step!=null)await Commit(step);}
    async Task EditLegacyOrder(){RequireOriginal();var p=package!;var page=SelectedPage();if(page.Version!=171||original?.IsAuthenticatedLegacySplitScreenOriginal!=true||viewport.Selection is not MenuObject o)throw new InvalidDataException("Select an object in the authenticated SplitScreen package.");var info=await Task.Run(()=>p.InspectLegacySplitScreenOrder(page.Sdf,page.Offset,o.Offset,o.Name));var step=ManagedAuthoringDialog.LegacyOrder(this,page,info);if(step!=null)await Commit(step);}
    async Task EditLayout(){RequireOriginal();var step=ManagedAuthoringDialog.Layout(this,SelectedPage(),viewport.SelectedObject);if(step!=null)await Commit(step);}
    async Task AddButtonHighlight()
    {
        RequireOriginal();
        var working = package!;
        var page = SelectedPage();
        if (!WorkspaceAuthoring.CanAuthor(page, original?.IsAuthenticatedOriginal == true))
            throw new InvalidOperationException("Select an authenticated AD (SDF 173) page.");
        var (controls, sprites, canPulse) = await Task.Run(() =>
        {
            var logic = working.ReadWorkspaceLogic(page.Sdf, page.Offset);
            var animated = working.ReadAuthoredTiming(page.Sdf, page.Offset).Selections
                .Where(e => e.Action is 0 or 1).Select(e => e.Button).ToHashSet();
            return (logic.Buttons.Where(b => (b.Class is "CButton" or "CbuttonPage" or "CbuttonBackPage") &&
                !animated.Contains(b.Offset)).ToArray(), working.ReadButtonHighlightSprites(page.Sdf, page.Offset),
                working.CanAuthorButtonHighlightPulse(page.Sdf));
        });
        if (controls.Length == 0)
            throw new InvalidDataException("This page needs a registered button with free Select and Deselect events.");
        if (sprites.Length == 0)
            throw new InvalidDataException("Create a separate textured sprite on this page to use as the highlight.");
        var choice = WorkspaceButtonHighlightDialog.Show(this, controls, sprites, viewport.SelectedObject, canPulse);
        if (choice == null) return;
        string step = await Task.Run(() => working.BuildButtonHighlightStep(page.Sdf, page.Offset,
            choice.Button, choice.Sprite, choice.Frames, choice.Opacity, choice.Pulse));
        await Commit(step);
    }

    async Task EnableExistingButtonHighlightPulse()
    {
        RequireOriginal();
        var working = package!;
        var page = SelectedPage();
        if (!WorkspaceAuthoring.CanAuthor(page, original?.IsAuthenticatedOriginal == true) ||
            viewport.Selection is not MenuObject { Class: "CObjectSprite" } sprite)
            throw new InvalidOperationException("Select the existing highlight sprite in the page hierarchy.");
        string step = await Task.Run(() => working.BuildExistingButtonHighlightPulseStep(page.Sdf, page.Offset, sprite.Offset));
        await Commit(step);
    }

    async Task CreateMenuPage()
    {
        RequireOriginal();
        if (original?.IsAuthenticatedOriginal != true)
            throw new InvalidOperationException("Open an authenticated AD (SDF 173) menu package.");
        var working = package!;
        var context = pages.SelectedItem as MenuPage;
        var shells = await Task.Run(() => working.ReadMenuPageShells());
        if (shells.Length == 0)
            throw new InvalidDataException("This package has no eligible empty AD page template.");
        var created = WorkspaceMenuPageDialog.Show(this, working, context, shells, deps.ToArray(), Commit,
            stageMode.IsChecked == true || HasPending);
        if (created is { } page)
            SelectCreatedPage(working.Blocks.FindIndex(b => b.Sdf == page.Sdf), page.Name);
    }

    void SelectCreatedPage(int block, string name)
    {
        var current = package!;
        var created = current.Pages.Single(p => p.Sdf == current.Blocks[block].Sdf && p.Version == 173 && p.Name == name);
        search.Text = "";
        Refresh();
        pages.SelectedItem = created;
        pages.ScrollIntoView(created);
    }
    async Task CreateBlankPage(){RequireOriginal();var p=package!;var donor=SelectedPage();int block=p.Blocks.FindIndex(b=>b.Sdf==donor.Sdf);var step=ManagedAuthoringDialog.BlankPage(this,p,donor);if(step==null)return;using var doc=JsonDocument.Parse(step);string name=doc.RootElement.GetProperty("blankPage").GetProperty("name").GetString()!;await Commit(step);SelectCreatedPage(block,name);status.Text+=" · New page selected. Choose a toolbox item and click the canvas to populate it.";}
    async Task CopyNativeRoot(){RequireOriginal();var step=ManagedAuthoringDialog.CopyNativeRoot(this,package!,SelectedPage(),viewport.SelectedObject);if(step!=null)await Commit(step);}
    async Task DuplicatePopulatedPage(){RequireOriginal();var p=package!;var source=SelectedPage();int block=p.Blocks.FindIndex(b=>b.Sdf==source.Sdf);var step=ManagedAuthoringDialog.DuplicatePopulatedPage(this,p,source);if(step==null)return;using var doc=JsonDocument.Parse(step);string name=doc.RootElement.GetProperty("duplicatePageV510").GetProperty("name").GetString()!;await Commit(step);var created=package!.Pages.Single(v=>v.Sdf==package.Blocks[block].Sdf&&v.Version==173&&v.Name==name);search.Text="";Refresh();pages.SelectedItem=created;pages.ScrollIntoView(created);}
    async Task ImportRootFromPackage()
    {
        RequireOriginal();
        var target = SelectedPage();
        if (target.Version != 173) throw new InvalidDataException("Destination requires AD SDF 173.");
        var picker = new OpenFileDialog { Title = "Choose an authenticated original donor package",
            Filter = "Menu packages (*.fchunk;*.sp)|*.fchunk;*.sp", CheckFileExists = true, Multiselect = false };
        if (picker.ShowDialog(this) != true) return;
        string path = picker.FileName;
        var donor = await Task.Run(() => Package.Open(path));
        var working = package!;
        if (!donor.IsAuthenticatedOriginal || donor.Sha256 == working.Sha256)
            throw new InvalidDataException("Choose a distinct authenticated original donor package.");
        var source = original!;
        string? prefix = WorkingJournal;
        var reviewed = WorkspaceCrossPackageImportDialog.Show(this, target, donor, path, stageMode.IsChecked == true || HasPending,
            (roots, merge) => Task.Run(() =>
            {
                string step = working.BuildCrossPackageBatchStep(donor, path, target.Sdf, target.Offset, roots, merge);
                var result = source.AppendManagedJournal(step, prefix);
                var candidate = Package.Parse(result.Bytes);
                return new ReviewedCrossPackageImport(step, result, working.ReviewCrossPackageBatch(candidate, target.Sdf, target.Offset));
            }));
        if (reviewed == null) return;
        if (!ReferenceEquals(working, package) || !string.Equals(prefix, WorkingJournal, StringComparison.Ordinal))
            throw new InvalidDataException("The destination revision changed. Review the import again.");
        if (stageMode.IsChecked == true || HasPending)
        {
            await Stage(reviewed.Step);
            return;
        }
        // The review used the authenticated compiler cache. Recheck all external donors at Apply.
        var verified = await Task.Run(() => source.RestoreManagedHistory(reviewed.Result.Journal));
        if (!verified.Bytes.AsSpan().SequenceEqual(reviewed.Result.Bytes))
            throw new InvalidDataException("The verified import does not match the reviewed bytes.");
        await AcceptEdit(reviewed.Step, reviewed.Result);
    }
    async Task CopyAcrossSdf(){RequireOriginal();var step=ManagedAuthoringDialog.CopyAcrossSdf(this,package!,SelectedPage(),viewport.SelectedObject);if(step!=null)await Commit(step);}
    async Task CopyRootToPage(){RequireOriginal();var step=ManagedAuthoringDialog.CopyToPage(this,package!,SelectedPage(),viewport.SelectedObject);if(step!=null)await Commit(step);}
    async Task EditNavigation(){RequireOriginal();var step=ManagedAuthoringDialog.Navigation(this,package!,SelectedPage());if(step!=null)await Commit(step);}
    async Task ExportStandaloneButtonProof(){RequireOriginal();var p=original!;var step=ManagedAuthoringDialog.Button(this,p);if(step==null)return;var dlg=new SaveFileDialog{Filter="New registered button proof|*.fchunk",DefaultExt=".fchunk",FileName="GUI_FrontEnd_ButtonProof.fchunk",OverwritePrompt=false};if(dlg.ShowDialog(this)!=true)return;var path=dlg.FileName;var result=await Task.Run(()=>p.ExportStandaloneRegisteredButtonProof(step,path));status.Text=$"Exported standalone proof (no journal change): {result.Sha256}";}
    async Task CreateButton(){RequireOriginal();if(WorkingJournal!=null)throw new InvalidOperationException("Button proof requires a new clean project and must be its first transaction.");var step=ManagedAuthoringDialog.Button(this,original!);if(step!=null)await Commit(step);}
    async Task Commit(string step){RequireOriginal();if(stageMode.IsChecked==true||HasPending){await Stage(step);return;}var p=original!;var previous=journal;if(operationProfile!=null)operationProfile.EditLabel=HistoryLabel(step);
        ManagedJournalBuildResult result;using(operationProfile?.Measure("Journal append (trusted revision or replay)")){result=await Task.Run(()=>p.AppendManagedJournal(step,previous));}await AcceptEdit(step,result);}
    async Task AcceptEdit(string step,ManagedJournalBuildResult result){if(stageMode.IsChecked==true||HasPending){await Stage(step);return;}if(operationProfile!=null)operationProfile.JournalCompilation=result.Timing;string label=HistoryLabel(step);await Apply(result.Bytes,result.Journal,result.Transactions);using(operationProfile?.Measure("History insertion")){PushHistory(result.Journal,label);}status.Text=$"Edit applied: {label}. Undo or save project.";}
    async Task Stage(string step){RequireOriginal();var draft=pending??new ManagedPendingEdits(original!,journal);var result=await Task.Run(()=>{
        using var doc=JsonDocument.Parse(step);
        if(!draft.IsAtomic&&(draft.Steps.Count>0||doc.RootElement.TryGetProperty("buttonProof",out _)))return draft.Stage(step);
        return doc.RootElement.TryGetProperty("sequence",out _)?draft.StageAtomicSequence(step):draft.StageAtomic(step);
    });pending=draft;viewport.SetBottomPaneAvailable("draft",true);viewport.ShowBottomPane("draft");SetWorking(await Task.Run(()=>Package.Parse(result.Bytes)));status.Text=$"Staged {draft.Steps.Count} edits ({(draft.IsAtomic?"one atomic journal transaction":"legacy draft sequence")}). Preview or trace the working package; committed history is unchanged.";}
    void SetWorking(Package parsed){var old=pages.SelectedItem as MenuPage;var before=package;var selection=viewport.Selection;package=parsed;Refresh(before,old,selection);Describe();}
    void RequireNoPending(){if(HasPending)throw new InvalidOperationException("Commit or discard draft edits first.");}
    async Task RestoreWorking(){var candidate=pending?.Candidate;var bytes=candidate?.Bytes??editedBytes;var parsed=bytes==null?original!:await Task.Run(()=>Package.Parse(bytes));SetWorking(parsed);}
    async Task ManagePending(){if(!HasPending){status.Text="No pending edits. Enable Queue edits before authoring.";return;}var index=ManagedParityTools.ChoosePending(this,pending!.Steps);if(index==null)return;var draft=pending!;await Task.Run(()=>draft.RemoveAt(index.Value));if(draft.Steps.Count==0)pending=null;await RestoreWorking();status.Text=$"Removed draft row. {draft.Steps.Count} remaining.";}
    async Task CommitPending(){if(!HasPending){status.Text="No staged edits to commit. Enable Queue edits before authoring.";return;}var result=pending!.Candidate!;var replay=await Task.Run(()=>original!.ReplayProjectJournal(result.Journal));if(!replay.Bytes.AsSpan().SequenceEqual(result.Bytes))throw new InvalidDataException("Draft replay mismatch");await Apply(result.Bytes,result.Journal,result.Transactions);PushHistory(result.Journal,"Atomic edit group");pending=null;Describe();status.Text=$"Committed draft as one undo revision ({transactions} journal transactions).";}
    async Task ImportAtomicSequence(){
        RequireOriginal();RequireNoPending();var dlg=new OpenFileDialog{Filter="Atomic sequence JSON|*.json"};if(dlg.ShowDialog(this)!=true)return;
        var p=original!;var previous=journal;string path=dlg.FileName;
        var result=await Task.Run(()=>{
            if(new FileInfo(path).Length>1024*1024)throw new InvalidDataException("Atomic sequence size limit");
            string step=File.ReadAllText(path);using var doc=JsonDocument.Parse(step,new JsonDocumentOptions{MaxDepth=48});
            if(doc.RootElement.ValueKind!=JsonValueKind.Object||!doc.RootElement.TryGetProperty("sequence",out _))throw new InvalidDataException("Expected a single { sequence: [...] } object");
            var compiled=p.AppendManagedJournal(step,previous);var replay=p.ReplayProjectJournal(compiled.Journal);
            if(!replay.Bytes.AsSpan().SequenceEqual(compiled.Bytes))throw new InvalidDataException("Atomic sequence replay mismatch");return compiled;
        });
        // Explicit import is a commit, not a queued sub-operation. No workspace
        // mutation occurs until compilation and replay both succeed.
        await Apply(result.Bytes,result.Journal,result.Transactions);PushHistory(result.Journal,"Imported atomic edit group");
        status.Text=$"Compiled and replay-verified atomic sequence as transaction {transactions}. SHA-256 {result.Sha256}.";
    }
    async Task DiscardPending(){if(!HasPending){status.Text="No staged edits to discard. Use Undo for already committed edits.";return;}if(MessageBox.Show(this,"Discard all draft edits?","Pending edits",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;pending=null;await RestoreWorking();status.Text="Draft discarded; committed history unchanged.";}
    async Task SaveJournal(){RequireNoPending();if(journal==null||original==null)throw new InvalidOperationException("Compile a project first.");var dlg=new SaveFileDialog{Filter="Project journal|*.json",DefaultExt=".json",FileName="MenusMaster.project.json"};if(dlg.ShowDialog(this)!=true)return;string path=SeparateOutput(dlg.FileName,".json");var text=journal;var p=original;var bytes=editedBytes??throw new InvalidOperationException("No rebuilt package.");await Task.Run(()=>VerifiedProjectPublication.Publish(p,text,bytes,null,path));status.Text="Exported verified journal independently; rebuilt package save state unchanged.";}
    async Task ExportPackage(){RequireNoPending();if(file==null||editedBytes==null||journal==null||original==null)throw new InvalidOperationException("Compile or replay a project first.");var dlg=new SaveFileDialog{Filter="Rebuilt package|*.fchunk;*.sp",FileName=Path.GetFileNameWithoutExtension(file)+"_managed"+Path.GetExtension(file)};if(dlg.ShowDialog(this)!=true)return;string output=Path.GetFullPath(dlg.FileName);if(!string.Equals(Path.GetExtension(output),Path.GetExtension(file),StringComparison.OrdinalIgnoreCase)||string.Equals(output,Path.GetFullPath(file),StringComparison.OrdinalIgnoreCase)||deps.Any(d=>string.Equals(output,Path.GetFullPath(d),StringComparison.OrdinalIgnoreCase))||Package.IsCrossPackageDonorPath(journal,output))throw new InvalidDataException("Choose a separate package path of the original type.");var bytes=editedBytes;var text=journal;var p=original;await Task.Run(()=>VerifiedProjectPublication.Publish(p,text,bytes,output,null));status.Text="Exported verified rebuilt package independently; journal save state unchanged.";}
    async Task FollowNavigation(){var p=package??throw new InvalidOperationException("Open a package first.");var page=SelectedPage();var destination=ManagedParityTools.ChooseDestination(this,p,page);if(destination==null)return;search.Text="";Refresh();pages.SelectedItem=destination;pages.ScrollIntoView(destination);await Preview();}
    async Task Apply(byte[] bytes,string text,int count){var old=pages.SelectedItem as MenuPage;var before=package;var selection=viewport.Selection;Package parsed;using(operationProfile?.Measure("Parse compiled package")){parsed=await Task.Run(()=>Package.Parse(bytes));}package=parsed;editedBytes=bytes;journal=text;transactions=count;dirty=text!=savedJournal;using(operationProfile?.Measure("Rebind pages and hierarchy")){Refresh(before,old,selection);}using(operationProfile?.Measure("Document/history display")){Describe();}}
    async Task Replay(){RequireOriginal();RequireNoPending();if(!ConfirmDiscard())return;var dlg=new OpenFileDialog{Filter="Project journal|*.json"};if(dlg.ShowDialog(this)!=true)return;var p=original!;var journalPath=dlg.FileName;var output=await Task.Run(()=>{if(new FileInfo(journalPath).Length>4*1024*1024)throw new InvalidDataException("Journal size limit");string text=File.ReadAllText(journalPath);return (Text:text,Result:p.RestoreManagedJournal(text));});await Apply(output.Result.Bytes,output.Text,output.Result.Transactions);ResetHistory();PushHistory(output.Text,"Replayed project journal");status.Text=$"Replayed {transactions} transactions with verified intermediate hashes. Native runtime validation remains outstanding.";}
    async Task History(int direction){RequireOriginal();RequireNoPending();if(direction<0&&!history.CanUndo||direction>0&&!history.CanRedo){status.Text=direction<0?"Nothing to undo.":"Nothing to redo.";return;}var target=history.Target(direction);if(target==null){var old=pages.SelectedItem as MenuPage;var before=package;var selection=viewport.Selection;package=original;journal=null;editedBytes=null;transactions=0;dirty=savedJournal!=null;Refresh(before,old,selection);Describe();}else{var source=original!;var revision=await MeasureRead("Restore journal for history (cache or replay)",()=>source.RestoreManagedHistory(target));if(operationProfile!=null)operationProfile.HistoryRestore=revision.HistoryTiming;await Apply(revision.Bytes,target,revision.Transactions);}history.Advance(direction);historyIndex+=direction;UpdateHistoryPanel();status.Text=direction<0?$"Undid edit. Revision {historyIndex}.":$"Redid edit: {historyLabels[historyIndex]}.";}
    async Task Save()
    {
        RequireNoPending();
        if (file == null || editedBytes == null || journal == null || original == null)
            throw new InvalidOperationException("Compile or replay a managed project first.");
        bool updateSavedPackage = savedPackagePath != null && !string.Equals(savedPackagePath, file, StringComparison.OrdinalIgnoreCase);
        var save = new SaveFileDialog
        {
            Filter = "Rebuilt package|*.fchunk;*.sp",
            FileName = updateSavedPackage ? Path.GetFileName(savedPackagePath)! :
                Path.GetFileNameWithoutExtension(file) + "_managed" + Path.GetExtension(file),
            OverwritePrompt = true
        };
        if (savedPackagePath != null) save.InitialDirectory = Path.GetDirectoryName(savedPackagePath)!;
        if (save.ShowDialog(this) != true) return;
        string output = Path.GetFullPath(save.FileName), sidecar = output + ".project.json";
        if (!string.Equals(Path.GetExtension(output), Path.GetExtension(file), StringComparison.OrdinalIgnoreCase) ||
            new[] { output, sidecar }.Any(path => string.Equals(path, Path.GetFullPath(file), StringComparison.OrdinalIgnoreCase) ||
                deps.Any(d => string.Equals(path, Path.GetFullPath(d), StringComparison.OrdinalIgnoreCase)) || Package.IsCrossPackageDonorPath(journal, path)))
            throw new InvalidOperationException("Choose a separate package path of the original type; do not overwrite source or dependency files.");
        if (File.Exists(sidecar) && MessageBox.Show(this, "Overwrite the existing project journal?", "Managed workspace",
            MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        var bytes = editedBytes;
        var text = journal;
        var p = original;
        await Task.Run(() => VerifiedProjectPublication.Publish(p, text, bytes, output, sidecar));
        savedPackagePath = output;
        savedJournal = journal;
        dirty = false;
        Describe();
        status.Text = $"Saved rebuilt package and journal: {output}";
    }
}
