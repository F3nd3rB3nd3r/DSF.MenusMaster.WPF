using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using DSF.MenusMaster.Core;
using MenuPage=DSF.MenusMaster.Core.Page;

namespace DSF.MenusMaster.Editor;

/// <summary>One atomic private mesh/material transaction; no direct binary writes.</summary>
internal static class WorkspaceMeshEditor {
    sealed record VertexRow(int Index,string Label);
    sealed record StateRow(ResourceBrowserMeshState State,string Label);
    static readonly CultureInfo CI=CultureInfo.InvariantCulture;
    static string Vector(IEnumerable<double> values)=>string.Join(", ",values.Select(v=>((float)v).ToString("R",CI)));
    static float[]? ParseVector(string text,int count){
        if(string.IsNullOrWhiteSpace(text))return null;
        var parts=text.Split(',');if(parts.Length!=count)throw new InvalidDataException($"Enter {count} comma-separated values (decimal point).");
        var values=parts.Select(p=>float.TryParse(p.Trim(),NumberStyles.Float,CI,out float v)&&float.IsFinite(v)?v:throw new InvalidDataException("Enter finite numeric values.")).ToArray();return values;
    }
    public static string? Show(Window owner,Package package,MenuPage page,MenuObject target,ResourceBrowserMeshTarget source){
        var w=new Window{Owner=owner,Title="Private mesh and material editor — "+target.Name,Width=920,Height=690,MinWidth=650,MinHeight=450,WindowStartupLocation=WindowStartupLocation.CenterOwner};
        var root=new DockPanel{Margin=new Thickness(12)};w.Content=root;
        var header=new StackPanel();DockPanel.SetDock(header,Dock.Top);root.Children.Add(header);
        header.Children.Add(new TextBlock{Text=$"{page.Name} / {target.Name} · Model {source.Binding.Model} · Material {source.Binding.Material}\n{source.Geometry.Vertices.Length} vertices · {source.Geometry.Indices.Length/3} triangles · {source.Material.Passes.Count} material passes",TextWrapping=TextWrapping.Wrap});
        header.Children.Add(new TextBlock{Text="One private fork per eligible donor. Edits must retain bounds and triangle winding. Native rendering of new materials is not authenticated; editor fallback may differ from the game.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,6,0,6)});
        header.Children.Add(new TextBlock{Text="New private resource name"});var name=new TextBox{Text=$"PrivateMesh_{target.Offset:X}_{Guid.NewGuid():N}"};header.Children.Add(name);
        var footer=new StackPanel();DockPanel.SetDock(footer,Dock.Bottom);root.Children.Add(footer);
        var summary=new TextBlock{TextWrapping=TextWrapping.Wrap};footer.Children.Add(summary);var message=new TextBlock{TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,4,0,4)};footer.Children.Add(message);
        var actions=new WrapPanel{HorizontalAlignment=HorizontalAlignment.Right};footer.Children.Add(actions);
        Button Add(Panel parent,string label,Action action){var b=new Button{Content=label,Margin=new Thickness(2)};parent.Children.Add(b);b.Click+=(_,_)=>{try{message.Text="";action();}catch(Exception ex){message.Text=ex.Message;}};return b;}
        TextBox Field(Panel panel,string label){panel.Children.Add(new TextBlock{Text=label,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,4,0,0)});var t=new TextBox();panel.Children.Add(t);return t;}
        var vertices=new SortedDictionary<int,PrivateMeshVertexEdit>();var states=new Dictionary<(int,string),PrivateMeshStateEdit>();string? result=null;
        var tabs=new TabControl{Margin=new Thickness(0,8,0,8)};root.Children.Add(tabs);
        Grid TwoColumns(out ListBox list,out StackPanel editor){var grid=new Grid();grid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(5,GridUnitType.Star)});grid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(4,GridUnitType.Star)});list=new ListBox{DisplayMemberPath="Label",Margin=new Thickness(4)};VirtualizingPanel.SetIsVirtualizing(list,true);VirtualizingPanel.SetVirtualizationMode(list,VirtualizationMode.Recycling);grid.Children.Add(list);editor=new StackPanel{Margin=new Thickness(6)};var scroll=new ScrollViewer{Content=editor,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};Grid.SetColumn(scroll,1);grid.Children.Add(scroll);return grid;}
        var vertexGrid=TwoColumns(out var vertexList,out var vertexFields);tabs.Items.Add(new TabItem{Header="Geometry",Content=vertexGrid});
        var referenced=source.Geometry.Indices.Distinct().OrderBy(i=>i).ToArray();
        var position=Field(vertexFields,"Position X,Y (blank = retain original)");var color=Field(vertexFields,"RGBA 0–1 (blank = retain original)");var vertexOriginal=new TextBlock{TextWrapping=TextWrapping.Wrap};vertexFields.Children.Add(vertexOriginal);
        var diagram=new Image{Height=166,Stretch=Stretch.Uniform,Margin=new Thickness(0,6,0,2)};vertexFields.Children.Add(diagram);
        var diagramNote=new TextBlock{TextWrapping=TextWrapping.Wrap};vertexFields.Children.Add(diagramNote);
        void DrawGeometry(int? selected){
            // Local coordinate diagram, not a reconstruction of game rendering.
            if(source.Geometry.Indices.Length/3>2048){diagram.Source=null;diagramNote.Text="Wireframe omitted for meshes over 2,048 triangles.";return;}
            var b=source.Geometry.Bounds;double width=b[2]-b[0],height=b[3]-b[1];if(width<=0||height<=0||!double.IsFinite(width)||!double.IsFinite(height)){diagram.Source=null;return;}
            double scale=Math.Min(276/width,140/height);if(!double.IsFinite(scale)){diagram.Source=null;diagramNote.Text="Wireframe unavailable for this coordinate scale.";return;}Point Pt(int i){var v=source.Geometry.Vertices[i];var xy=vertices.TryGetValue(i,out var edit)?edit.Position:null;double x=xy==null?v[0]:xy[0],y=xy==null?v[1]:xy[1];return new Point(Math.Clamp(150+(x-(b[0]+width/2))*scale,-300,600),Math.Clamp(83+(y-(b[1]+height/2))*scale,-166,332));}
            // Clip deliberately: an invalid staged position must not extend the diagram bounds.
            var group=new DrawingGroup();using(var dc=group.Open()){
                dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(25,28,32)),null,new Rect(0,0,300,166));dc.PushClip(new RectangleGeometry(new Rect(0,0,300,166)));
                var pen=new Pen(new SolidColorBrush(Color.FromRgb(135,154,175)),.8);var ids=source.Geometry.Indices;
                for(int i=0;i+2<ids.Length;i+=3){var a=Pt(ids[i]);var c=Pt(ids[i+1]);var d=Pt(ids[i+2]);dc.DrawLine(pen,a,c);dc.DrawLine(pen,c,d);dc.DrawLine(pen,d,a);}
                foreach(var i in vertices.Keys)dc.DrawEllipse(Brushes.DeepSkyBlue,null,Pt(i),2.5,2.5);
                if(selected is int index)dc.DrawEllipse(Brushes.Gold,null,Pt(index),4,4);
                dc.Pop();
            }group.Freeze();diagram.Source=new DrawingImage(group);diagramNote.Text="Local X/Y wireframe · staged positions in blue · selected vertex in yellow. Not the game framebuffer.";
        }
        var materialGrid=TwoColumns(out var stateList,out var stateFields);tabs.Items.Add(new TabItem{Header="Material states",Content=materialGrid});
        var stateInfo=new TextBlock{TextWrapping=TextWrapping.Wrap};stateFields.Children.Add(stateInfo);var value=Field(stateFields,"New engine-domain integer");
        var passText=new TextBox{Text=string.Join("\n",source.Material.Passes.Select((p,i)=>$"Pass {i} · technique 0x{p.Technique:X8} · effect {p.Effect}\n"+string.Join("; ",p.Parameters.Select(x=>x.Name+" ["+string.Join(",",x.Words)+"]")))),IsReadOnly=true,TextWrapping=TextWrapping.Wrap,AcceptsReturn=true,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};tabs.Items.Add(new TabItem{Header="All passes (read-only)",Content=passText});
        Button? apply=null,fork=null;
        void UpdateSummary(){summary.Text=$"Staged {vertices.Count}/1024 vertices · {states.Count}/16 material overrides. Apply compiles and verifies the entire batch as one GUI journal transaction.";if(apply!=null)apply.IsEnabled=vertices.Count+states.Count>0;if(fork!=null)fork.IsEnabled=vertices.Count+states.Count==0;}
        void BindVertices(int? selected){vertexList.ItemsSource=referenced.Select(i=>new VertexRow(i,$"{(vertices.ContainsKey(i)?"* ":"")}{i}: {Vector(source.Geometry.Vertices[i].Take(2))}")).ToArray();vertexList.SelectedItem=((VertexRow[])vertexList.ItemsSource).FirstOrDefault(r=>r.Index==selected)??((VertexRow[])vertexList.ItemsSource).FirstOrDefault();}
        void BindStates((int,string)? selected){stateList.ItemsSource=source.EditableStates.Select(s=>new StateRow(s,$"{(states.ContainsKey((s.Pass,s.Parameter))?"* ":"")}Pass {s.Pass} · {s.Parameter} = {(states.TryGetValue((s.Pass,s.Parameter),out var staged)?staged.Value:s.Value)}")).ToArray();stateList.SelectedItem=((StateRow[])stateList.ItemsSource).FirstOrDefault(r=>selected.HasValue&&(r.State.Pass,r.State.Parameter)==selected.Value)??((StateRow[])stateList.ItemsSource).FirstOrDefault();}
        vertexList.SelectionChanged+=(_,_)=>{if(vertexList.SelectedItem is not VertexRow r){position.Text=color.Text=vertexOriginal.Text="";DrawGeometry(null);return;}var original=source.Geometry.Vertices[r.Index];vertexOriginal.Text=$"Original X,Y: {Vector(original.Take(2))}\nOriginal RGBA: {Vector(original.Skip(2))}";if(vertices.TryGetValue(r.Index,out var v)){position.Text=v.Position==null?"":Vector(v.Position.Select(x=>(double)x));color.Text=v.Color==null?"":Vector(v.Color.Select(x=>(double)x));}else{position.Text=Vector(original.Take(2));color.Text=Vector(original.Skip(2));}DrawGeometry(r.Index);};
        stateList.SelectionChanged+=(_,_)=>{if(stateList.SelectedItem is not StateRow row){stateInfo.Text="No eligible existing overrides in this donor.";value.Text="";return;}var s=row.State;stateInfo.Text=$"Pass {s.Pass} / {s.Parameter}\nOriginal: {s.Value} · Allowed: 0–{s.Maximum}\nOnly existing decoded overrides are editable.";value.Text=(states.TryGetValue((s.Pass,s.Parameter),out var v)?v.Value:s.Value).ToString(CI);};
        Add(vertexFields,"Stage vertex",()=>{if(vertexList.SelectedItem is not VertexRow r)throw new InvalidDataException("Select a referenced vertex.");var xy=ParseVector(position.Text,2);var rgba=ParseVector(color.Text,4);var original=source.Geometry.Vertices[r.Index];if(xy!=null&&xy.Select(x=>(double)x).SequenceEqual(original.Take(2)))xy=null;if(rgba!=null&&rgba.Select(x=>(double)x).SequenceEqual(original.Skip(2)))rgba=null;if((xy!=null&&xy.Any(v=>Math.Abs(v)>1e7))||(rgba!=null&&rgba.Any(v=>v<0||v>1)))throw new InvalidDataException("Position or color outside supported range.");if(xy==null&&rgba==null)vertices.Remove(r.Index);else{if(vertices.Count>=1024&&!vertices.ContainsKey(r.Index))throw new InvalidDataException("Vertex edit limit reached.");vertices[r.Index]=new(r.Index,xy,rgba);}BindVertices(r.Index);UpdateSummary();});
        Add(vertexFields,"Revert staged vertex",()=>{if(vertexList.SelectedItem is VertexRow r){vertices.Remove(r.Index);BindVertices(r.Index);UpdateSummary();}});
        Add(stateFields,"Stage state",()=>{if(stateList.SelectedItem is not StateRow r)throw new InvalidDataException("Select an eligible state.");var s=r.State;if(!uint.TryParse(value.Text,NumberStyles.Integer,CI,out uint v)||v>s.Maximum)throw new InvalidDataException("Value outside supported range.");var key=(s.Pass,s.Parameter);if(v==s.Value)states.Remove(key);else{if(states.Count>=16&&!states.ContainsKey(key))throw new InvalidDataException("Material state edit limit reached.");states[key]=new(s.Pass,s.Parameter,v);}BindStates(key);UpdateSummary();});
        Add(stateFields,"Revert staged state",()=>{if(stateList.SelectedItem is StateRow r){var key=(r.State.Pass,r.State.Parameter);states.Remove(key);BindStates(key);UpdateSummary();}});
        Add(actions,"Clear staged edits",()=>{vertices.Clear();states.Clear();BindVertices(null);BindStates(null);UpdateSummary();});
        void Finish(bool forkOnly){result=package.BuildResourceBrowserMeshStep(page.Sdf,page.Offset,target.Offset,target.Name,name.Text.Trim(),vertices.Values.ToArray(),states.Values.OrderBy(x=>x.Pass).ThenBy(x=>x.Parameter,StringComparer.Ordinal).ToArray(),forkOnly);w.DialogResult=true;}
        fork=Add(actions,"Fork only",()=>{if(MessageBox.Show(w,"Forking without changes creates a private material that cannot be edited again through this bounded donor path. Continue?","Private fork",MessageBoxButton.YesNo)==MessageBoxResult.Yes)Finish(true);});
        apply=Add(actions,"Apply staged edits",()=>Finish(false));actions.Children.Add(new Button{Content="Cancel",IsCancel=true,Margin=new Thickness(2)});
        BindVertices(null);BindStates(null);UpdateSummary();return w.ShowDialog()==true?result:null;
    }
}
