using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DSF.MenusMaster.Core;
using MenuPage=DSF.MenusMaster.Core.Page;

namespace DSF.MenusMaster.Editor;

internal static class WorkspaceVisualToolboxDialog {
    sealed record ListChoice(int Id,string Label);
    sealed record StyleChoice(VisualToolboxStyle Style,string Label);
    public static VisualToolboxPlacement? Show(Window owner,Package package,MenuPage target,string kind,int? selected,CanvasPlacementPoint? point=null,string[]? dependencyPaths=null,
        string? newPageName=null,int? preferredPage=null,VisualToolboxPlacement? initial=null,IReadOnlyList<string>? reservedNames=null,
        int? futureDestinationShell=null,string? futureDestinationName=null){
        string cls=WorkspaceVisualToolbox.ClassFor(kind);bool control=WorkspaceVisualToolbox.IsControl(kind),textual=cls=="CObjectText";
        string displayPage=newPageName??target.Name;
        var w=new Window{Title="Create "+kind+" · "+displayPage,Width=940,Height=690,MinWidth=650,MinHeight=420,Owner=owner,WindowStartupLocation=WindowStartupLocation.CenterOwner};
        var root=new DockPanel{Margin=new Thickness(12)};w.Content=root;
        var footer=new DockPanel{Margin=new Thickness(0,8,0,0)};DockPanel.SetDock(footer,Dock.Bottom);root.Children.Add(footer);
        var row=new WrapPanel{HorizontalAlignment=HorizontalAlignment.Right};DockPanel.SetDock(row,Dock.Bottom);footer.Children.Add(row);
        var apply=new Button{Content=newPageName==null?"Create as one edit":"Use this style",IsEnabled=false,Padding=new Thickness(10,4,10,4)};var cancel=new Button{Content="Cancel",IsCancel=true,Margin=new Thickness(8,0,0,0)};row.Children.Add(apply);row.Children.Add(cancel);
        var info=new TextBlock{TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,4,0,6)};footer.Children.Add(info);
        var heading=new TextBlock{Text=newPageName==null?$"Create {kind} on {displayPage} · SDF 173. Choose a compatible visual style and set its properties. Animated styles use duplication; cross-page containers copy the root shell only.":$"Choose a {kind} style and set its properties for {displayPage}.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,8)};DockPanel.SetDock(heading,Dock.Top);root.Children.Add(heading);
        var columns=new Grid();columns.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(5,GridUnitType.Star),MinWidth=230});columns.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(6)});columns.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(5,GridUnitType.Star),MinWidth=230});root.Children.Add(columns);
        var split=new GridSplitter{Width=6,HorizontalAlignment=HorizontalAlignment.Stretch,VerticalAlignment=VerticalAlignment.Stretch,ResizeBehavior=GridResizeBehavior.PreviousAndNext};Grid.SetColumn(split,1);columns.Children.Add(split);
        var library=new DockPanel{Margin=new Thickness(0,0,8,0)};columns.Children.Add(library);
        var filters=new StackPanel();DockPanel.SetDock(filters,Dock.Top);library.Children.Add(filters);
        void Label(Panel pane,string text)=>pane.Children.Add(new TextBlock{Text=text,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,7,0,2)});
        Label(filters,"1 · Visual style library (same SDF)");var pageFilter=new TextBox{ToolTip="Filter library pages by name or offset"};filters.Children.Add(pageFilter);
        var allPages=package.Pages.Where(p=>p.Sdf==target.Sdf&&p.Version==173&&p.Objects.Any(o=>o.Class==cls&&o.Parent==null)).OrderBy(p=>p.Offset==target.Offset?0:1).ThenBy(p=>p.Name,StringComparer.Ordinal).ToArray();
        var source=new ComboBox{ItemsSource=allPages,MaxDropDownHeight=280};filters.Children.Add(source);
        Label(filters,"Filter compatible styles by name, text or texture UID");var styleFilter=new TextBox();filters.Children.Add(styleFilter);var styleCount=new TextBlock{Margin=new Thickness(0,4,0,4)};filters.Children.Add(styleCount);
        var styleDetails=new TextBlock{TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,6,0,4)};
        var detailArea=new StackPanel();DockPanel.SetDock(detailArea,Dock.Bottom);library.Children.Add(detailArea);detailArea.Children.Add(styleDetails);
        var previewTexture=new Button{Content="Preview style texture",IsEnabled=false};detailArea.Children.Add(previewTexture);var thumbnail=new Image{MaxHeight=120,Stretch=Stretch.Uniform,Margin=new Thickness(0,4,0,4)};detailArea.Children.Add(thumbnail);var thumbnailNote=new TextBlock{TextWrapping=TextWrapping.Wrap};detailArea.Children.Add(thumbnailNote);
        var styles=new ListBox{DisplayMemberPath="Label",MinHeight=80};library.Children.Add(styles);StyleChoice[] allStyles=Array.Empty<StyleChoice>();
        var panel=new StackPanel{Margin=new Thickness(8,0,0,0)};var scroller=new ScrollViewer{Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};Grid.SetColumn(scroller,2);columns.Children.Add(scroller);
        void Add(string label,Control c){Label(panel,label);panel.Children.Add(c);}
        panel.Children.Add(new TextBlock{Text="2 · Object properties",FontWeight=FontWeights.SemiBold});
        var occupied=package.Pages.Where(p=>p.Sdf==target.Sdf).SelectMany(p=>p.Objects.Select(o=>o.Name)).Concat(reservedNames??[]);
        var name=new TextBox{Text=initial?.Name??WorkspaceCanvasPlacement.NextName(target,kind,occupied)};Add("New visual name",name);
        var label=new TextBox{Text=initial?.Text??(kind=="back"?"BACK":kind=="page"?futureDestinationName?.Replace('_',' ')??"OPEN":kind=="button"?"BUTTON":newPageName?.Replace('_',' ')??"New text")};if(textual)Add("Label (literal ASCII or ID:<uint32>)",label);
        var pos=new Grid();pos.ColumnDefinitions.Add(new ColumnDefinition());pos.ColumnDefinitions.Add(new ColumnDefinition());var x=new TextBox{Text=(initial?.X??point?.X??0).ToString("R",CultureInfo.InvariantCulture),Margin=new Thickness(0,0,5,0)};var y=new TextBox{Text=(initial?.Y??point?.Y??0).ToString("R",CultureInfo.InvariantCulture)};pos.Children.Add(x);Grid.SetColumn(y,1);pos.Children.Add(y);panel.Children.Add(new TextBlock{Text=point.HasValue&&newPageName==null?"Clicked root pivot X / Y (normalized; editable)":"Root X / Y in authored units",Margin=new Thickness(0,7,0,2)});panel.Children.Add(pos);var useStylePosition=new Button{Content="Use selected style position",IsEnabled=false};panel.Children.Add(useStylePosition);
        if(control)panel.Children.Add(new TextBlock{Text="3 · Native control behavior",FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,12,0,0)});
        var logic=control?package.ReadWorkspaceLogic(target.Sdf,target.Offset):null;
        var destination=new ComboBox{DisplayMemberPath="Name",ItemsSource=logic?.Destinations};
        if(kind=="page"&&futureDestinationShell.HasValue)Add("Destination page",new TextBox{IsReadOnly=true,Text=futureDestinationName??"New menu page"});
        else if(kind=="page"){var destinationFilter=new TextBox();Add("Find destination page",destinationFilter);Add("Destination page",destination);destinationFilter.TextChanged+=(_,_)=>{var old=destination.SelectedItem as MenuPage;var candidates=logic!.Destinations.Where(p=>p.Name.Contains(destinationFilter.Text.Trim(),StringComparison.OrdinalIgnoreCase)||$"0x{p.Offset:X}".Contains(destinationFilter.Text.Trim(),StringComparison.OrdinalIgnoreCase)).ToArray();destination.ItemsSource=candidates;destination.SelectedItem=candidates.Contains(old)?old:null;};}
        var list=new ComboBox{DisplayMemberPath="Label"};if(control){var choices=new[]{new ListChoice(-1,"Automatic (unique compatible list or create list)")}.Concat(logic!.Buttons.GroupBy(b=>b.List).OrderBy(g=>g.Key).Select((g,i)=>new ListChoice(g.Key,$"Existing input list {i+1} ({g.Count()} controls)"))).ToArray();list.ItemsSource=choices;list.SelectedIndex=0;Add("Input list",list);list.IsEnabled=choices.Length>2&&!futureDestinationShell.HasValue;}
        var sound=new CheckBox{Content="Use observed native sound preset",IsChecked=initial?.Sound??false,Margin=new Thickness(0,6,0,0)};var feedback=new TextBox{Text=(initial?.FeedbackOffset??0).ToString("R",CultureInfo.InvariantCulture)};if(control){panel.Children.Add(sound);Add("Optional selection X offset (0 = no animation; two reciprocal 10-frame scenes)",feedback);}
        VisualToolboxPlacement? result=null;int generation=0,thumbnailGeneration=0;bool closed=false;w.Closed+=(_,_)=>{closed=true;generation++;thumbnailGeneration++;};
        bool initializedPosition=point.HasValue||initial!=null;
        var assetPaths=dependencyPaths??Array.Empty<string>();var dependencies=new Lazy<Task<RenderDependencySet>>(()=>Task.Run(()=>new RenderDependencySet(package,assetPaths.Select(f=>Package.Open(f,true)).ToArray())));
        if(textual){var pick=new Button{Content="Choose localization resource…"};panel.Children.Insert(panel.Children.IndexOf(label)+1,pick);pick.Click+=async(_,_)=>{pick.IsEnabled=false;try{var set=await dependencies.Value;if(!closed){var font=styles.SelectedItem is StyleChoice style?LocalizationPicker.ObjectFont(package,set,target.Sdf,style.Style.Page,style.Style.Object):null;var selectedLabel=LocalizationPicker.Show(w,set,label.Text,font);if(selectedLabel!=null)label.Text=selectedLabel;}}catch(Exception ex){if(!closed)info.Text=ex.Message;}finally{if(!closed)pick.IsEnabled=true;}};}
        void SetStylePosition(StyleChoice v){x.Text=v.Style.X.ToString("R",CultureInfo.InvariantCulture);y.Text=v.Style.Y.ToString("R",CultureInfo.InvariantCulture);initializedPosition=true;}
        styles.SelectionChanged+=(_,_)=>{thumbnailGeneration++;thumbnail.Source=null;thumbnailNote.Text="";if(styles.SelectedItem is StyleChoice v){if(!initializedPosition)SetStylePosition(v);styleDetails.Text=$"{v.Style.Name} · {v.Style.Class}\nSource object: 0x{v.Style.Object:X} · root pivot ({v.Style.X:R}, {v.Style.Y:R})"+(v.Style.Texture!=null?"\nTexture UID: "+v.Style.Texture:v.Style.Text!=null?"\nStored text: "+(v.Style.Text.Length>120?v.Style.Text[..120]+"…":v.Style.Text):"");previewTexture.IsEnabled=v.Style.Texture!=null;useStylePosition.IsEnabled=true;apply.IsEnabled=true;}else{styleDetails.Text="Choose an eligible source style.";previewTexture.IsEnabled=useStylePosition.IsEnabled=apply.IsEnabled=false;}};
        useStylePosition.Click+=(_,_)=>{if(styles.SelectedItem is StyleChoice v)SetStylePosition(v);};
        previewTexture.Click+=async(_,_)=>{if(styles.SelectedItem is not StyleChoice {Style:{Texture:string uid}})return;int stamp=++thumbnailGeneration;previewTexture.IsEnabled=false;thumbnailNote.Text="Loading texture…";try{var set=await dependencies.Value;var tex=set.ResolveTexture(uid)??throw new InvalidDataException("Texture missing or ambiguous in loaded dependencies.");var bitmap=await Task.Run(()=>WorkspaceDdsThumbnail.Decode(tex));if(!closed&&stamp==thumbnailGeneration){thumbnail.Source=bitmap;thumbnailNote.Text="Raw top-mip texture; UV, material and font layout not applied.";}}catch(Exception ex){if(!closed&&stamp==thumbnailGeneration)thumbnailNote.Text=ex.Message;}finally{if(!closed&&stamp==thumbnailGeneration)previewTexture.IsEnabled=true;}};
        void FilterStyles(int? preferred=null){var old=styles.SelectedItem as StyleChoice;var query=styleFilter.Text.Trim();var filtered=allStyles.Where(v=>v.Label.Contains(query,StringComparison.OrdinalIgnoreCase)||(v.Style.Text?.Contains(query,StringComparison.OrdinalIgnoreCase)??false)||$"0x{v.Style.Object:X}".Contains(query,StringComparison.OrdinalIgnoreCase)).ToArray();styles.ItemsSource=filtered;styles.SelectedItem=filtered.FirstOrDefault(v=>v.Style.Object==(preferred??old?.Style.Object));if(styles.SelectedItem==null&&filtered.Length>0)styles.SelectedIndex=0;styleCount.Text=$"{filtered.Length} / {allStyles.Length} compatible styles";}
        styleFilter.TextChanged+=(_,_)=>FilterStyles();
        source.SelectionChanged+=async(_,_)=>{int stamp=++generation;allStyles=Array.Empty<StyleChoice>();FilterStyles();apply.IsEnabled=false;if(source.SelectedItem is not MenuPage src){info.Text="Choose a style library page.";return;}info.Text="Checking static visual styles in "+src.Name+"…";try{var available=await Task.Run(()=>package.ReadVisualToolboxStyles(target.Sdf,target.Offset,src.Offset,kind,true,true,true));if(closed||stamp!=generation)return;var items=available.Select(s=>new StyleChoice(s,s.Name+(s.Texture!=null?" · "+s.Texture:s.Text!=null?" · "+(s.Text.Length>48?s.Text[..48]+"…":s.Text):""))).ToArray();allStyles=items;FilterStyles(initial?.SourcePage==src.Offset?initial.SourceObject:src.Offset==target.Offset?selected:null);info.Text=items.Length==0?"No compatible static root style on this page. Choose another style library page.":$"{items.Length} structurally eligible styles. Final input and resource registration is checked when compiling.";}catch(Exception ex) when(ex is InvalidDataException or InvalidOperationException or ArgumentException or KeyNotFoundException or OverflowException){if(!closed&&stamp==generation)info.Text=ex.Message;}};
        pageFilter.TextChanged+=(_,_)=>{var old=source.SelectedItem as MenuPage;string q=pageFilter.Text.Trim();var filtered=allPages.Where(p=>p.Name.Contains(q,StringComparison.OrdinalIgnoreCase)||$"0x{p.Offset:X}".Contains(q,StringComparison.OrdinalIgnoreCase)).ToArray();source.ItemsSource=filtered;source.SelectedItem=filtered.Contains(old)?old:null;};
        apply.Click+=async(_,_)=>{try{if(styles.SelectedItem is not StyleChoice v)throw new InvalidDataException("Choose a visual style");int dest=kind=="page"?futureDestinationShell??(destination.SelectedItem as MenuPage)?.Offset??throw new InvalidDataException("Choose a destination page"):-1;
            var p=new VisualToolboxPlacement(kind,v.Style.Page,v.Style.Object,v.Style.Name,name.Text,WorkspaceAuthoring.ReadNumber(x.Text),WorkspaceAuthoring.ReadNumber(y.Text),textual?label.Text:null,dest,control?(list.SelectedItem as ListChoice)?.Id??-1:-1,control&&sound.IsChecked==true,control?WorkspaceAuthoring.ReadNumber(feedback.Text):0);
            if(p.Text!=null&&p.Text.StartsWith("ID:",StringComparison.Ordinal)){apply.IsEnabled=false;try{LocalizationPicker.CheckReference(p.Text,await dependencies.Value);}finally{if(!closed)apply.IsEnabled=true;}if(closed)return;}
            package.InspectVisualPlacement(target.Sdf,target.Offset,p,true,true,true);result=futureDestinationShell.HasValue?p with{Destination=-1}:p;w.DialogResult=true;
        }catch(Exception ex) when(ex is InvalidDataException or InvalidOperationException or ArgumentException or KeyNotFoundException or OverflowException){info.Text=ex.Message;}};
        source.SelectedItem=allPages.FirstOrDefault(p=>p.Offset==(initial?.SourcePage??preferredPage??target.Offset));
        if(source.SelectedItem==null&&source.Items.Count>0)source.SelectedIndex=0;
        if(kind=="page"&&!futureDestinationShell.HasValue&&(initial?.Destination??preferredPage) is int suggested)
            destination.SelectedItem=logic!.Destinations.FirstOrDefault(p=>p.Offset==suggested);
        w.ShowDialog();return result;
    }
}
