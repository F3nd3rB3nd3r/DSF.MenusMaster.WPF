using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using DSF.MenusMaster.Core;
using MenuPage=DSF.MenusMaster.Core.Page;

namespace DSF.MenusMaster.Editor;

/// <summary>Inventory plus bounded private sprite and mesh authoring through existing journal operations.</summary>
internal sealed class WorkspaceResourceBrowser {
    internal sealed record Result(int? SelectedObject,string? Step);
    sealed record Row(string Kind,string Id,string Label,string Detail,string Search,TextureSource? Image=null,string? TextureUid=null,MenuObject[]? Consumers=null);
    sealed record Snapshot(Row[] Rows,Package[] Dependencies,int Warnings);
    static Snapshot Read(Package package,MenuPage? page,string[] paths){
        var dependencies=paths.Select(f=>Package.Open(f,true)).ToArray();var set=new RenderDependencySet(package,dependencies);
        var origins=new Dictionary<Package,string>{{package,"Working package"}};for(int i=0;i<paths.Length;i++)origins.Add(dependencies[i],paths[i]);
        var users=package.Pages.SelectMany(p=>p.Objects.Where(o=>o.TextureUid!=null).Select(o=>(Page:p,Object:o))).ToLookup(v=>v.Object.TextureUid!,StringComparer.OrdinalIgnoreCase);
        var occurrences=origins.Keys.SelectMany(p=>p.Textures.Select(t=>(Package:p,Texture:t))).ToLookup(v=>v.Texture.Uid,StringComparer.Ordinal);
        var rows=new List<Row>();
        foreach(var uid in set.Textures.Keys.OrderBy(x=>x,StringComparer.Ordinal)){
            var t=set.ResolveTexture(uid);var matches=users[uid].ToArray();var sources=occurrences[uid].Select(v=>origins[v.Package]).Distinct().ToArray();
            var detail=t==null?"Unresolved texture identity (conflicting copies).":$"Resolved origin: {origins[t.Package]}\n{t.Texture.Width} × {t.Texture.Height} · {t.Texture.FourCC} · {t.Texture.Length:N0} bytes\nOffset: 0x{t.Texture.Offset:X}";
            if(set.Textures[uid]==null&&t!=null)detail+="\nConflicting external copies: local resolution wins for preview; strict DDS export still checks every copy.";
            var names=matches.Select(v=>$"{v.Page.Name} / {v.Object.Name}").ToArray();var current=matches.Where(v=>page!=null&&v.Page.Sdf==page.Sdf&&v.Page.Offset==page.Offset).Select(v=>v.Object).ToArray();
            rows.Add(new("Textures",uid,$"{uid} · {(t==null?"Conflict":$"{t.Texture.Width}×{t.Texture.Height} {t.Texture.FourCC}")} · {matches.Length} uses",$"{detail}\nSources: {string.Join(", ",sources)}\nWorking package references: {matches.Length}\n{string.Join("\n",names.Take(100))}{(names.Length>100?"\n…":"")}",string.Join(" ",sources.Concat(names)),t,uid,current));
        }
        foreach(var g in users.Where(g=>!set.Textures.ContainsKey(g.Key))){var names=g.Select(v=>$"{v.Page.Name} / {v.Object.Name}").ToArray();rows.Add(new("Textures",g.Key,g.Key+" · Missing dependency",string.Join("\n",names.Take(100)),string.Join(" ",names),Consumers:g.Where(v=>page!=null&&v.Page.Sdf==page.Sdf&&v.Page.Offset==page.Offset).Select(v=>v.Object).ToArray()));}
        foreach(var (id,f) in set.Fonts.OrderBy(x=>x.Key,StringComparer.Ordinal))rows.Add(new("Fonts",id,$"{id} · {f.Font.Glyphs.Count} glyphs",$"Atlas: {f.Font.AtlasUid}\nOrigin: {origins[f.Atlas.Package]}\nHeight: {f.Font.Height} · tracking: {f.Font.Tracking} · line gap: {f.Font.LineGap}\nResolved single-atlas bitmap font.",f.Font.AtlasUid,f.Atlas,f.Font.AtlasUid));
        foreach(var id in set.FontConflicts.OrderBy(x=>x,StringComparer.Ordinal))rows.Add(new("Fonts",id,id+" · Conflict","Conflicting font definitions; not resolved by the renderer.",""));
        var textUsers=package.Pages.SelectMany(p=>p.Objects.Where(o=>StoredTextAuthoring.TryLocalizationId(o.StoredText,out _)).Select(o=>(Page:p,Object:o))).ToLookup(v=>v.Object.StoredText![3..],StringComparer.Ordinal);
        foreach(var (id,value) in set.Strings.OrderBy(x=>x.Key,StringComparer.Ordinal)){
            var matches=textUsers[id].ToArray();var names=matches.Select(v=>$"{v.Page.Name} / {v.Object.Name}").ToArray();
            rows.Add(new("Localization",id,id+" · "+Short(value)+$" · {matches.Length} stored uses",$"ID:{id}\n{value}\n\nStored object references ({matches.Length}; excludes dynamic callbacks):\n{string.Join("\n",names.Take(100))}",value+" "+string.Join(" ",names),Consumers:matches.Where(v=>page!=null&&v.Page.Sdf==page.Sdf&&v.Page.Offset==page.Offset).Select(v=>v.Object).ToArray()));
        }
        foreach(var id in set.StringConflicts.OrderBy(x=>x,StringComparer.Ordinal))rows.Add(new("Localization",id,id+" · Conflict","Conflicting localization values; not resolved by the renderer.",""));
        foreach(var p in package.Pages)foreach(var o in p.Objects.Where(o=>o.Class is "CObjectMesh2D" or "CObjectMesh3D"))rows.Add(new("Mesh objects",$"0x{p.Sdf:X}:0x{o.Offset:X}",$"{o.Name} · {p.Name}",$"{o.Class}\nPage: {p.Name}\nObject: 0x{o.Offset:X}\nResource class: {o.ResourceClass??"—"}\nRead-only object reference, not a decoded model inventory.",o.Class+" "+p.Name,Consumers:page!=null&&page.Sdf==p.Sdf&&page.Offset==p.Offset?new[]{o}:null));
        int materialWarnings=0;
        foreach(var (owner,origin) in origins){
            try{foreach(var m in owner.ReadMaterialCatalog()){
                var passes=string.Join("\n",m.Passes.Select((p,i)=>$"Pass {i} · technique 0x{p.Technique:X8} · effect {p.Effect} · {p.Parameters.Count} parameters"));
                rows.Add(new("Materials",m.Uid,$"{m.Name} · {m.Uid} · {m.Passes.Count} passes",$"Origin: {origin}\nOffset: 0x{m.Offset:X}\n{passes}\nRead-only inventory; matching IDs are not necessarily interchangeable.",origin+" "+passes));
            }}catch(Exception ex) when(ex is InvalidDataException or InvalidOperationException or ArgumentException or OverflowException or KeyNotFoundException){materialWarnings++;rows.Add(new("Materials",origin,"Catalog unavailable · "+origin,ex.Message,origin));}
        }
        return new(rows.ToArray(),dependencies,set.FontConflicts.Count+set.StringConflicts.Count+set.Textures.Count(x=>x.Value==null)+materialWarnings);
    }
    static string Short(string s){s=s.Replace('\r',' ').Replace('\n',' ');return s.Length>100?s[..100]+"…":s;}
    public static async Task<Result?> Show(Window owner,Package package,MenuPage? page,string[] paths,MenuObject? target,bool canAuthor){
        string? initialTexture=target?.TextureUid;
        var snapshot=await Task.Run(()=>Read(package,page,paths));
        var w=new Window{Owner=owner,Title="Resource browser · working revision",Width=930,Height=670,MinWidth=650,MinHeight=420,WindowStartupLocation=WindowStartupLocation.CenterOwner};
        var root=new DockPanel{Margin=new Thickness(12)};w.Content=root;var top=new StackPanel();DockPanel.SetDock(top,Dock.Top);root.Children.Add(top);
        top.Children.Add(new TextBlock{Text=$"Inventory and private resource editing · {paths.Length} dependencies · {snapshot.Warnings} catalog warnings · revision {package.Sha256[..12]}",TextWrapping=TextWrapping.Wrap});
        var filters=new DockPanel{Margin=new Thickness(0,8,0,8)};top.Children.Add(filters);var kind=new ComboBox{ItemsSource=new[]{"Textures","Fonts","Localization","Mesh objects","Materials"},SelectedIndex=target?.Class is "CObjectMesh2D" or "CObjectMesh3D"?3:0,Width=145,Margin=new Thickness(0,0,8,0)};DockPanel.SetDock(kind,Dock.Left);filters.Children.Add(kind);var clear=new Button{Content="Clear"};DockPanel.SetDock(clear,Dock.Right);filters.Children.Add(clear);var search=new TextBox{ToolTip="Filter by UID, name, page, dependency or text",Text=target?.Class is "CObjectMesh2D" or "CObjectMesh3D"?target.Name:initialTexture??""};filters.Children.Add(search);
        var count=new TextBlock();top.Children.Add(count);
        var columns=new Grid();columns.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(5,GridUnitType.Star),MinWidth=220});columns.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(6)});columns.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(4,GridUnitType.Star),MinWidth=220});root.Children.Add(columns);
        var list=new ListBox{DisplayMemberPath="Label"};VirtualizingPanel.SetIsVirtualizing(list,true);VirtualizingPanel.SetVirtualizationMode(list,VirtualizationMode.Recycling);columns.Children.Add(list);
        var split=new GridSplitter{Width=6,HorizontalAlignment=HorizontalAlignment.Stretch,VerticalAlignment=VerticalAlignment.Stretch,ResizeBehavior=GridResizeBehavior.PreviousAndNext};Grid.SetColumn(split,1);columns.Children.Add(split);
        var detail=new StackPanel{Margin=new Thickness(10,0,0,0)};var scroll=new ScrollViewer{Content=detail,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};Grid.SetColumn(scroll,2);columns.Children.Add(scroll);
        var title=new TextBlock{FontWeight=FontWeights.SemiBold,TextWrapping=TextWrapping.Wrap};detail.Children.Add(title);var picture=new Image{MaxHeight=220,Stretch=Stretch.Uniform,Margin=new Thickness(0,6,0,6)};detail.Children.Add(picture);var previewNote=new TextBlock{TextWrapping=TextWrapping.Wrap};detail.Children.Add(previewNote);
        var desc=new TextBox{IsReadOnly=true,TextWrapping=TextWrapping.Wrap,BorderThickness=new Thickness(0),AcceptsReturn=true,MaxHeight=220,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};detail.Children.Add(desc);
        var copy=new Button{Content="Copy identifier",IsEnabled=false};detail.Children.Add(copy);var export=new Button{Content="Export original DDS…",IsEnabled=false};detail.Children.Add(export);
        var consumers=new ComboBox{DisplayMemberPath="Name",Margin=new Thickness(0,8,0,0)};detail.Children.Add(consumers);var select=new Button{Content="Select object on current page",IsEnabled=false};detail.Children.Add(select);
        var targetNote=new TextBlock{TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,8,0,2),Text=target==null?"Select a 2D sprite or supported 2D mesh in the page hierarchy before opening Resources to author private resources.":$"Editing target: {target.Name} (0x{target.Offset:X}) · private changes only"};detail.Children.Add(targetNote);
        bool author=canAuthor&&page?.Version==173&&target?.Class=="CObjectSprite";
        bool meshAuthor=canAuthor&&page?.Version==173&&target?.Class=="CObjectMesh2D";
        if(!author&&!meshAuthor&&target!=null)targetNote.Text+=" · authoring requires an authenticated AD project and a supported 2D sprite or mesh.";
        detail.Children.Add(new TextBlock{Text="New private sprite resource name",Margin=new Thickness(0,4,0,0),Visibility=author?Visibility.Visible:Visibility.Collapsed});
        var resourceName=new TextBox{Text=$"PrivateSprite_{target?.Offset:X}_{Guid.NewGuid():N}",ToolTip="New private resource name (ASCII letters, digits or underscores)",IsEnabled=author,Visibility=author?Visibility.Visible:Visibility.Collapsed};detail.Children.Add(resourceName);
        var assign=new Button{Content="Use selected texture region on target…",IsEnabled=false,Visibility=author?Visibility.Visible:Visibility.Collapsed};detail.Children.Add(assign);
        var import=new Button{Content="Import DDS on target…",IsEnabled=author,Visibility=author?Visibility.Visible:Visibility.Collapsed};detail.Children.Add(import);
        var meshEdit=new Button{Content="Edit target mesh / material…",IsEnabled=meshAuthor,Visibility=target?.Class=="CObjectMesh2D"?Visibility.Visible:Visibility.Collapsed};detail.Children.Add(meshEdit);
        var close=new Button{Content="Close",IsCancel=true,Margin=new Thickness(0,8,0,0)};detail.Children.Add(close);
        int generation=0;bool closed=false,preparing=false;Result? result=null;w.Closed+=(_,_)=>{closed=true;generation++;};
        void Filter(){var query=search.Text.Trim();var old=list.SelectedItem as Row;var filtered=snapshot.Rows.Where(r=>r.Kind==(string)kind.SelectedItem&&(r.Id.Contains(query,StringComparison.OrdinalIgnoreCase)||r.Label.Contains(query,StringComparison.OrdinalIgnoreCase)||r.Search.Contains(query,StringComparison.OrdinalIgnoreCase))).ToArray();list.ItemsSource=filtered;list.SelectedItem=filtered.Contains(old)?old:filtered.FirstOrDefault();count.Text=$"{filtered.Length:N0} matching / {snapshot.Rows.Count(r=>r.Kind==(string)kind.SelectedItem):N0}";}
        list.SelectionChanged+=async(_,_)=>{int stamp=++generation;picture.Source=null;previewNote.Text="";var r=list.SelectedItem as Row;title.Text=r?.Label??"No matching resource";desc.Text=r?.Detail??"";copy.IsEnabled=r!=null;assign.IsEnabled=!preparing&&author&&r?.Kind=="Textures"&&r.Image!=null&&r.TextureUid!=null;export.IsEnabled=r?.TextureUid!=null&&r.Image!=null;consumers.ItemsSource=r?.Consumers;consumers.SelectedIndex=consumers.Items.Count>0?0:-1;consumers.Visibility=select.Visibility=consumers.Items.Count>0?Visibility.Visible:Visibility.Collapsed;
            if(r?.Image is not TextureSource tex)return;previewNote.Text="Loading top-mip thumbnail…";try{await Task.Delay(150);if(closed||stamp!=generation)return;BitmapSource img=await Task.Run(()=>WorkspaceDdsThumbnail.Decode(tex));if(!closed&&stamp==generation){picture.Source=img;previewNote.Text="Raw texture / atlas · not rendered sprite UV or material appearance";}}catch(Exception ex){if(!closed&&stamp==generation)previewNote.Text="Thumbnail unavailable: "+ex.Message;}};
        consumers.SelectionChanged+=(_,_)=>select.IsEnabled=consumers.SelectedItem is MenuObject;select.Click+=(_,_)=>{if(consumers.SelectedItem is MenuObject o){result=new(o.Offset,null);w.DialogResult=true;}};
        copy.Click+=(_,_)=>{if(list.SelectedItem is Row r)try{Clipboard.SetText(r.Id);}catch(Exception ex){previewNote.Text=ex.Message;}};
        export.Click+=async(_,_)=>{if(list.SelectedItem is not Row {TextureUid:string uid})return;var dlg=new SaveFileDialog{Filter="DDS texture|*.dds",FileName=uid+".dds"};if(dlg.ShowDialog(w)!=true)return;try{export.IsEnabled=false;var bytes=await Task.Run(()=>package.ReadReferencedDds(uid,snapshot.Dependencies));if(closed)return;await File.WriteAllBytesAsync(dlg.FileName,bytes);if(!closed)previewNote.Text="Original DDS exported.";}catch(Exception ex){if(!closed)previewNote.Text="Export refused: "+ex.Message;}finally{if(!closed)export.IsEnabled=list.SelectedItem is Row {TextureUid:not null,Image:not null};}};
        assign.Click+=async(_,_)=>{
            if(preparing||!author||page==null||target==null||list.SelectedItem is not Row {Kind:"Textures",TextureUid:string uid,Image:not null})return;
            string name=resourceName.Text.Trim();preparing=true;assign.IsEnabled=import.IsEnabled=false;
            try{
                // Strict resolution: never author a binding from a conflicting texture identity.
                var candidates=await Task.Run(()=>{_=package.ReadReferencedDds(uid,snapshot.Dependencies);return package.ReadSpriteAppearanceSources(page.Sdf).Where(s=>string.Equals(s.Texture,uid,StringComparison.OrdinalIgnoreCase)).ToArray();});
                if(closed)return;if(candidates.Length==0){previewNote.Text="No supported registered source region in the current AD block. Use a private DDS import or the cross-package tools instead.";return;}
                var source=ChooseRegion(w,candidates);if(source==null)return;
                string step=await Task.Run(()=>package.BuildResourceBrowserAppearanceStep(page.Sdf,page.Offset,target.Offset,target.Name,name,source.Page,source.Object,source.ObjectName,uid));
                if(!closed){result=new(null,step);w.DialogResult=true;}
            }catch(Exception ex){if(!closed)previewNote.Text="Assignment refused: "+ex.Message;}finally{preparing=false;if(!closed){import.IsEnabled=author;assign.IsEnabled=author&&list.SelectedItem is Row {Kind:"Textures",TextureUid:not null,Image:not null};}}
        };
        import.Click+=async(_,_)=>{
            if(preparing||!author||page==null||target==null)return;var dlg=new OpenFileDialog{Filter="DDS textures (*.dds)|*.dds",CheckFileExists=true};if(dlg.ShowDialog(w)!=true)return;
            string name=resourceName.Text.Trim();preparing=true;assign.IsEnabled=import.IsEnabled=false;
            try{
                var prepared=await Task.Run(()=>{using var f=File.OpenRead(dlg.FileName);if(f.Length>Package.TextureImportLimit)throw new InvalidDataException("DDS exceeds 512 KiB import limit");byte[] bytes=new byte[checked((int)f.Length)];f.ReadExactly(bytes);if(f.ReadByte()!=-1)throw new InvalidDataException("DDS changed during read");var info=Package.InspectImportedDds(bytes);return (Info:info,Step:package.BuildResourceBrowserImportStep(page.Sdf,page.Offset,target.Offset,target.Name,name,bytes));});
                if(closed)return;if(MessageBox.Show(w,$"Import {prepared.Info.Width} × {prepared.Info.Height} {prepared.Info.Format} on {target.Name}? Full image UVs; original shared resources and object geometry are retained.","Private DDS import",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
                result=new(null,prepared.Step);w.DialogResult=true;
            }catch(Exception ex){if(!closed)previewNote.Text="Import refused: "+ex.Message;}finally{preparing=false;if(!closed){import.IsEnabled=author;assign.IsEnabled=author&&list.SelectedItem is Row {Kind:"Textures",TextureUid:not null,Image:not null};}}
        };
        meshEdit.Click+=async(_,_)=>{
            if(preparing||!meshAuthor||page==null||target==null)return;preparing=true;meshEdit.IsEnabled=false;
            try{
                var source=await Task.Run(()=>package.ReadResourceBrowserMeshTarget(page.Sdf,page.Offset,target.Offset,target.Name));
                if(closed)return;var step=WorkspaceMeshEditor.Show(w,package,page,target,source);if(step!=null&&!closed){result=new(null,step);w.DialogResult=true;}
            }catch(Exception ex){if(!closed)previewNote.Text="Mesh authoring refused: "+ex.Message;}finally{preparing=false;if(!closed)meshEdit.IsEnabled=meshAuthor;}
        };
        search.TextChanged+=(_,_)=>Filter();kind.SelectionChanged+=(_,_)=>{search.Clear();Filter();};clear.Click+=(_,_)=>search.Clear();Filter();w.ShowDialog();return result;
    }
    static SpriteAppearanceSource? ChooseRegion(Window owner,SpriteAppearanceSource[] sources){
        var w=new Window{Owner=owner,Title="Choose registered image region",Width=760,Height=440,WindowStartupLocation=WindowStartupLocation.CenterOwner};
        var panel=new DockPanel{Margin=new Thickness(12)};w.Content=panel;
        var heading=new TextBlock{Text="Choose the authored UV region to copy. The target's size and transforms are retained; the original resource is not edited.",TextWrapping=TextWrapping.Wrap};DockPanel.SetDock(heading,Dock.Top);panel.Children.Add(heading);
        var buttons=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};DockPanel.SetDock(buttons,Dock.Bottom);panel.Children.Add(buttons);
        var ok=new Button{Content="Use region",IsDefault=true};buttons.Children.Add(ok);buttons.Children.Add(new Button{Content="Cancel",IsCancel=true});
        var list=new ListBox{ItemsSource=sources.Select(s=>$"{s.ResourceName} · {s.PageName} / {s.ObjectName} · UV {string.Join(", ",s.UV.Select(v=>v.ToString("0.###",System.Globalization.CultureInfo.InvariantCulture)))}").ToArray(),SelectedIndex=0};panel.Children.Add(list);
        ok.Click+=(_,_)=>{if(list.SelectedIndex>=0)w.DialogResult=true;};return w.ShowDialog()==true&&list.SelectedIndex>=0?sources[list.SelectedIndex]:null;
    }
}
