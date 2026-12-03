using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using DSF.MenusMaster.Core;
using MenuPage=DSF.MenusMaster.Core.Page;

namespace DSF.MenusMaster.Editor;

/// <summary>Revision-scoped editable properties. Text boxes are proposals, never package writes.</summary>
internal sealed class WorkspacePropertyPane : StackPanel {
    readonly TextBlock identity=new(){TextWrapping=TextWrapping.Wrap,FontSize=15,FontWeight=FontWeights.SemiBold}, className=new(){TextWrapping=TextWrapping.Wrap}, details=new(){TextWrapping=TextWrapping.Wrap}, appearance=new(){TextWrapping=TextWrapping.Wrap}, capability=new(){TextWrapping=TextWrapping.Wrap}, note=new(){TextWrapping=TextWrapping.Wrap};
    readonly TextBlock positionStatus=new(){TextWrapping=TextWrapping.Wrap},scaleStatus=new(){TextWrapping=TextWrapping.Wrap},rotationStatus=new(){TextWrapping=TextWrapping.Wrap},anchorStatus=new(){TextWrapping=TextWrapping.Wrap};
    readonly TextBox x=new(),y=new(),sx=new(),sy=new(),rotation=new(),ax=new(),ay=new();
    readonly Button loadTransform=new(){Content="Inspect / refresh authored fields"},applyTransform=new(){Content="Apply rotation / anchor",IsEnabled=false};readonly TextBlock transformNote=new(){TextWrapping=TextWrapping.Wrap};Package? package;EditableTransform2D? transform;
    readonly CheckBox propagate=new(){Content="Propagate compatible scene/reset",IsChecked=true,Margin=new Thickness(0,6,0,6),ToolTip="The compiler checks all affected scene and reset records. Protected or incompatible tracks are rejected."};
    readonly Button apply=new(){Content="Apply position / scale",Margin=new Thickness(0,4,0,4)}, reset=new(){Content="Reset fields",Margin=new Thickness(0,4,0,4)},resetTransform=new(){Content="Reset rotation / anchor"};
    readonly Expander layoutSection,transformSection,appearanceSection,technicalSection;
    MenuPage? page;MenuObject? selected;bool editable,loading;
    bool autoKeyArmed;
    (TimelineScene Scene,float Frame)? autoKeyFrame;
    string? resizeRestriction;
    public string? ResizeRestriction(MenuObject o)=>ReferenceEquals(o,selected)?resizeRestriction:"Selection inspection is not current.";
    string? CheckResize(MenuObject? o){
        if(!editable||page==null||package==null||o==null||!WorkspaceAuthoring.ScaleEditable(o))return "Private 2D scale required.";
        try{_ = package.ManagedResizeScale(page.Sdf,page.Offset,o.Offset,1);return null;}
        catch(Exception ex) when(ex is System.IO.InvalidDataException or InvalidOperationException or ArgumentException or KeyNotFoundException or OverflowException){return ex.Message;}
    }
    public event Action<string>? ApplyRequested;public event Action<string>? AutoKeyRequested;public event Action? ResourceRequested;
    public WorkspacePropertyPane(){
        Children.Add(new TextBlock{Text="Selection properties",FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,0,0,5)});Children.Add(identity);Children.Add(className);Children.Add(capability);
        var layout=new StackPanel();AddPair(layout,"Local position (authored units)",x,y,positionStatus);AddPair(layout,"Local scale (multipliers)",sx,sy,scaleStatus);layout.Children.Add(apply);layout.Children.Add(reset);layout.Children.Add(note);layoutSection=Section("Position and scale",layout,true);Children.Add(layoutSection);
        var authored=new StackPanel();authored.Children.Add(loadTransform);authored.Children.Add(new TextBlock{Text="Rotation (radians)",Margin=new Thickness(0,6,0,2)});authored.Children.Add(rotation);authored.Children.Add(rotationStatus);AddPair(authored,"Authored anchor",ax,ay,anchorStatus);authored.Children.Add(applyTransform);authored.Children.Add(resetTransform);authored.Children.Add(transformNote);transformSection=Section("Rotation and anchor",authored,false);Children.Add(transformSection);
        Children.Add(propagate);var resourcePanel=new StackPanel();resourcePanel.Children.Add(appearance);var browseResource=new Button{Content="Browse / edit resources…",Margin=new Thickness(0,5,0,0)};browseResource.Click+=(_,_)=>ResourceRequested?.Invoke();resourcePanel.Children.Add(browseResource);appearanceSection=Section("Appearance / resource",resourcePanel,true);Children.Add(appearanceSection);technicalSection=Section("Technical identifiers",details,false);Children.Add(technicalSection);
        transformSection.Expanded+=(_,_)=>{if(transform==null)InspectTransform();};loadTransform.Click+=(_,_)=>InspectTransform();
        foreach(var f in new[]{rotation,ax,ay})f.TextChanged+=(_,_)=>UpdateTransform();applyTransform.Click+=(_,_)=>{try{var step=BuildTransform();if(step!=null)ApplyRequested?.Invoke(step);}catch(Exception ex){transformNote.Text=ex.Message;}};
        foreach(var field in new[]{x,y,sx,sy})field.TextChanged+=(_,_)=>Update();
        reset.Click+=(_,_)=>{Load();LoadTransformFields();};resetTransform.Click+=(_,_)=>LoadTransformFields();apply.Click+=(_,_)=>{try{var step=Build();if(step!=null){if(autoKeyArmed)AutoKeyRequested?.Invoke(step);else ApplyRequested?.Invoke(step);}}catch(Exception ex){note.Text=ex.Message;}};
        Load();LoadTransformFields();
    }
    static Expander Section(string title,UIElement content,bool expanded)=>new(){Header=new TextBlock{Text=title,FontWeight=FontWeights.SemiBold,TextWrapping=TextWrapping.Wrap},Content=content,IsExpanded=expanded,Margin=new Thickness(0,5,0,3)};
    static void AddPair(Panel panel,string title,TextBox a,TextBox b,TextBlock status){panel.Children.Add(new TextBlock{Text=title,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,8,0,3)});var grid=new Grid();grid.ColumnDefinitions.Add(new ColumnDefinition());grid.ColumnDefinitions.Add(new ColumnDefinition());var left=new StackPanel{Margin=new Thickness(0,0,3,0)};var right=new StackPanel{Margin=new Thickness(3,0,0,0)};left.Children.Add(new TextBlock{Text="X"});left.Children.Add(a);right.Children.Add(new TextBlock{Text="Y"});right.Children.Add(b);grid.Children.Add(left);Grid.SetColumn(right,1);grid.Children.Add(right);panel.Children.Add(grid);panel.Children.Add(status);}
    public void SetSelection(MenuPage? p,MenuObject? o,bool authenticated,Package? current=null){
        // Never reuse an ownership inspection for another object or revision. Expanding the section performs the guarded read on demand.
        page=p;selected=o;package=current;editable=WorkspaceAuthoring.CanAuthor(p,authenticated);resizeRestriction=CheckResize(o);transform=null;transformSection.IsExpanded=false;Load();LoadTransformFields();
    }
    public void SetAutoKeyContext(bool armed,(TimelineScene Scene,float Frame)? context){
        if(autoKeyArmed==armed&&autoKeyFrame==context)return;
        autoKeyArmed=armed;autoKeyFrame=context;Load();
    }
    void InspectTransform(){try{if(page==null||selected==null||package==null||!editable)return;transform=package.ReadEditableTransform2D(page.Sdf,page.Offset,selected.Offset);LoadTransformFields();if(transform==null)transformNote.Text="No supported 2D transform inspection for this class.";}catch(Exception ex){transform=null;LoadTransformFields();transformNote.Text=ex.Message;}}
    void LoadTransformFields(){loading=true;rotation.Text=transform is EditableTransform2D t?N(t.RotationRadians):"";ax.Text=transform?.Anchor is {Length:2} a?N(a[0]):"";ay.Text=transform?.Anchor is {Length:2} b?N(b[1]):"";rotation.IsReadOnly=!(editable&&transform?.RotationWritable==true);ax.IsReadOnly=ay.IsReadOnly=!(editable&&transform?.AnchorWritable==true);loadTransform.IsEnabled=editable&&selected!=null&&package!=null;resetTransform.IsEnabled=transform!=null;rotationStatus.Text=transform==null?"Not inspected":rotation.IsReadOnly?"Read-only · protected or unsupported profile":"Editable · compiler checks ownership";anchorStatus.Text=transform==null?"Not inspected":ax.IsReadOnly?"Read-only · missing, protected or unsupported matrix":"Editable · compiler checks ownership";loading=false;UpdateTransform();}
    string? BuildTransform(){if(!editable||page==null||selected==null||transform==null)return null;return WorkspaceTransforms.TransformStep(page,selected,transform,rotation.IsReadOnly?null:WorkspaceAuthoring.ReadNumber(rotation.Text),ax.IsReadOnly?null:new[]{WorkspaceAuthoring.ReadNumber(ax.Text),WorkspaceAuthoring.ReadNumber(ay.Text)},propagate.IsChecked==true);}
    void UpdateTransform(){if(loading)return;applyTransform.IsEnabled=false;try{applyTransform.IsEnabled=BuildTransform()!=null;transformNote.Text=transform==null?(!editable?"Read-only package or page.":"Expand or inspect to load authored fields."):applyTransform.IsEnabled?"Proposed authored transform. Compiler checks private ownership and propagation.":"Stored fields. Unsupported fields are protected.";}catch(Exception ex){transformNote.Text=ex.Message;}}
    static string N(float n)=>n.ToString("R",CultureInfo.InvariantCulture);
    void Load(){loading=true;var o=selected;identity.Text=o==null?"No object selected":string.IsNullOrWhiteSpace(o.Name)?"(unnamed)":o.Name;className.Text=o?.Class??"";
        capability.Text=o==null?"Select an object in the hierarchy or viewport.":!editable?"Read-only in this inspector · authenticated AD (SDF 173) required.":"AD authoring session · individual fields may be protected. Apply compiles through the existing journal.";
        layoutSection.Visibility=transformSection.Visibility=appearanceSection.Visibility=technicalSection.Visibility=propagate.Visibility=o==null?Visibility.Collapsed:Visibility.Visible;
        details.Text=o==null?"":$"Offset: 0x{o.Offset:X}\nUID: 0x{o.Uid:X8}\nParent: {(o.Parent is int par?$"0x{par:X}":"root")}\nFlags: 0x{o.Flags:X8} · mask {o.MaskBits}";
        appearance.Text=o==null?"":$"Resource: {o.ResourceClass??"—"}\nTexture: {o.TextureUid??"—"}\nNative size: {string.Join(", ",o.NativeSize??Array.Empty<float>())}";
        x.Text=o?.Pivot is {Length:8} p?N(p[6]):"";y.Text=o?.Pivot is {Length:8} q?N(q[7]):"";sx.Text=o?.Scale is {Length:2} s?N(s[0]):"";sy.Text=o?.Scale is {Length:2} t?N(t[1]):"";
        x.IsReadOnly=y.IsReadOnly=!editable||o==null||!WorkspaceAuthoring.PositionEditable(o);sx.IsReadOnly=sy.IsReadOnly=!editable||o==null||!WorkspaceAuthoring.ScaleEditable(o)||resizeRestriction=="Constrained or unresolved scale is protected";propagate.IsEnabled=editable&&o!=null;
        positionStatus.Text=x.IsReadOnly?(!editable?"Read-only · page not editable":"Read-only · private position required"):"Editable";scaleStatus.Text=sx.IsReadOnly?(!editable?"Read-only · page not editable":resizeRestriction=="Constrained or unresolved scale is protected"?"Read-only · constrained or unresolved scale":"Read-only · private scale required"):resizeRestriction==null?"Editable · propagation checked on apply":"Numeric fields available · visual resize unavailable: "+resizeRestriction;
        apply.Content=autoKeyArmed?"Apply keys at playhead":"Apply position / scale";
        transformSection.IsEnabled=!autoKeyArmed;
        if(autoKeyArmed){
            propagate.IsEnabled=false;
            var fields=page!=null&&o!=null&&autoKeyFrame is { } key?WorkspaceAnimation.AutoKeyFields(page,key.Scene,o,key.Frame,editable):[];
            var boxes=new[]{x,y,sx,sy};
            for(int i=0;i<boxes.Length;i++){
                var axis=fields.ElementAtOrDefault(i);
                boxes[i].Text=axis?.Value is float v?N(v):"";
                boxes[i].IsReadOnly=axis?.CanKey!=true;
            }
            positionStatus.Text=KeyAxes(x,y);scaleStatus.Text=KeyAxes(sx,sy);
        }
        x.ToolTip=y.ToolTip=positionStatus.Text;sx.ToolTip=sy.ToolTip=scaleStatus.Text;loading=false;Update();}
    static string KeyAxes(TextBox x,TextBox y)=>x.IsReadOnly?(y.IsReadOnly?"Read-only at this frame":"Y can be keyed"):y.IsReadOnly?"X can be keyed":"X and Y can be keyed";
    string? Build(){
        if(!editable||page==null||selected==null)return null;
        if(autoKeyArmed){
            if(autoKeyFrame is not { } key)return null;
            var axes=new[]{x,y,sx,sy}.Select(box=>box.IsReadOnly?(float?)null:WorkspaceAuthoring.ReadNumber(box.Text)).ToArray();
            return WorkspaceAnimation.AutoKeyStep(page,key.Scene,selected,key.Frame,axes,editable);
        }
        float[]? pos=x.IsReadOnly?null:new[]{WorkspaceAuthoring.ReadNumber(x.Text),WorkspaceAuthoring.ReadNumber(y.Text)};float[]? scale=sx.IsReadOnly?null:new[]{WorkspaceAuthoring.ReadNumber(sx.Text),WorkspaceAuthoring.ReadNumber(sy.Text)};return WorkspaceAuthoring.LayoutStep(page,selected,pos,scale,propagate.IsChecked==true);
    }
    void Update(){if(loading)return;apply.IsEnabled=false;reset.IsEnabled=editable&&selected!=null;try{
        apply.IsEnabled=Build()!=null;
        note.Text=selected==null?"":!editable?"Read-only package or page.":autoKeyArmed?
            autoKeyFrame is { } key?$"{key.Scene.Scene.Name} · frame {N(key.Frame)} · position and scale keys": "Pause on an editable secondary scene to key these fields.":
            apply.IsEnabled?"Proposed fields differ. Apply to compile through the journal.":"Stored values. Enter finite numbers with a decimal point.";
    }catch(Exception ex){note.Text=ex.Message;}}
}
