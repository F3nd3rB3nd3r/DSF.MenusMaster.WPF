using System.Windows;
using System.Windows.Controls;
using DSF.MenusMaster.Core;

namespace DSF.MenusMaster.Editor;

/// <summary>Read-only evidence from the current prepared packet, never from a previous revision.</summary>
internal sealed class WorkspacePreviewPane : StackPanel {
    readonly TextBlock performance=new(){TextWrapping=TextWrapping.Wrap};
    readonly TextBlock selected=new(){TextWrapping=TextWrapping.Wrap};
    readonly TextBlock totals=new(){TextWrapping=TextWrapping.Wrap};
    readonly TextBox filter=new(){Margin=new Thickness(0,4,0,4)};
    readonly CheckBox issues=new(){Content="Only objects with reported diagnostics"};
    readonly ListBox rows=new(){MaxHeight=280};
    readonly TextBlock details=new(){TextWrapping=TextWrapping.Wrap};
    readonly TextBlock other=new(){TextWrapping=TextWrapping.Wrap};
    readonly TextBlock modelSummary=new(){TextWrapping=TextWrapping.Wrap};
    readonly Button inspectModel=new(){Content="Inspect stored 3D model (local geometry)",IsEnabled=false,Margin=new Thickness(0,4,0,4)};
    IReadOnlyList<CameraModelProjectionAudit> models=Array.Empty<CameraModelProjectionAudit>();
    WorkspacePreviewEvidence? evidence;int? selectedId;bool binding;
    public event Action<int>? ObjectRequested;
    sealed record Row(WorkspaceObjectPreview Object){public override string ToString()=>$"{Object.Name} [0x{Object.Object:X}] · {Object.State}";}
    public WorkspacePreviewPane(){
        Margin=new Thickness(4);Children.Add(new TextBlock{Text="Prepared preview evidence",FontWeight=FontWeights.SemiBold});
        Children.Add(new TextBlock{Text="CPU preparation only; no packet does not mean native invisibility or unsupported rendering. GPU completion is reported separately.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,4,0,8)});
        Children.Add(performance);Children.Add(modelSummary);Children.Add(inspectModel);Children.Add(totals);Children.Add(selected);Children.Add(new TextBlock{Text="Filter by object name, class or hex offset"});Children.Add(filter);Children.Add(issues);Children.Add(rows);Children.Add(details);
        Children.Add(new Expander{Header="Page / other diagnostics",Content=other,Margin=new Thickness(0,8,0,0)});
        rows.SelectionChanged+=(_,_)=>{if(!binding&&rows.SelectedItem is Row r){ShowRow(r.Object);ObjectRequested?.Invoke(r.Object.Object);}};
        inspectModel.Click+=(_,_)=>{if(models.Count==1){var win=new CameraModelInspectionWindow(models[0]);var owner=Window.GetWindow(this);if(owner!=null)win.Owner=owner;win.ShowDialog();}};
        filter.TextChanged+=(_,_)=>Rebind();issues.Checked+=(_,_)=>Rebind();issues.Unchecked+=(_,_)=>Rebind();SetData(null);
    }
    public void SetData(ManagedPreview.PreviewData? data){evidence=data?.Evidence;models=data?.ModelProjections??Array.Empty<CameraModelProjectionAudit>();inspectModel.Visibility=models.Count==1?Visibility.Visible:Visibility.Collapsed;inspectModel.IsEnabled=models.Count==1;modelSummary.Text=models.Count==1?$"Stored model: {models[0].Model.Name} · {models[0].SourceTriangles} source triangles · {models[0].CandidateTriangles} after candidate clipping. Local geometry inspection only; native rendering is unresolved.":"";performance.Text=data?.PerformanceSummary??"No prepared frame.";totals.Text=evidence==null?"":$"{evidence.Objects.Length} objects · {evidence.Objects.Count(o=>o.NonemptyPackets>0)} with geometry · {evidence.Objects.Count(o=>o.Diagnostics.Length>0)} with reported diagnostics";other.Text=evidence==null?"":string.Join("\n",evidence.OtherDiagnostics);Rebind();}
    public void SetSelection(int? id){selectedId=id;Rebind();}
    void Rebind(){binding=true;try{string q=filter.Text.Trim();var list=evidence?.Objects.Where(o=>(issues.IsChecked!=true||o.Diagnostics.Length>0)&&(q.Length==0||o.Name.Contains(q,StringComparison.OrdinalIgnoreCase)||o.Class.Contains(q,StringComparison.OrdinalIgnoreCase)||$"0x{o.Object:X}".Contains(q,StringComparison.OrdinalIgnoreCase))).Select(o=>new Row(o)).ToArray()??Array.Empty<Row>();rows.ItemsSource=list;rows.SelectedItem=list.FirstOrDefault(r=>r.Object.Object==selectedId);var obj=evidence?.Objects.FirstOrDefault(o=>o.Object==selectedId);selected.Text=obj==null?"Select a hierarchy object or diagnostic row.":$"Selection: {obj.Name} · {obj.State}";ShowRow(obj);}finally{binding=false;}}
    void ShowRow(WorkspaceObjectPreview? o){details.Text=o==null?"":$"{o.Class} [0x{o.Object:X}] · {o.Packets} packets, {o.NonemptyPackets} nonempty, {o.Vertices} vertices\n"+string.Join("\n",o.Diagnostics);}
}
