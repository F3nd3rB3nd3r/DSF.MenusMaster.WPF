using System.IO;
using System.Text.Json;
using DSF.MenusMaster.Core;

namespace DSF.MenusMaster.Editor;

// Preferences are local UI state, never part of a game package or journal.
internal sealed class WorkspacePreferences {
    public WorkspacePreferences(){}
    static string Location=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DSFMenusMaster","workspace-preferences.json");
    public string Language {get;set;}="English";
    public string? GameRoot {get;set;}
    public Dictionary<string,string> ProjectOriginalPaths {get;set;}=new();
    public string Theme {get;set;}="Light";
    public ViewportProfile Profile {get;set;}=ViewportProfile.OriginalShaders;
    public WorkspaceComposition Composition {get;set;}=WorkspaceComposition.Standard;
    public WorkspacePageState PageState {get;set;}=WorkspacePageState.MainEnd;
    public bool Layers {get;set;}=true;
    public bool AutoPagePreview {get;set;}=true;
    public bool RefreshAfterEdit {get;set;}=true;
    public double Timebase {get;set;}=30;
    public string Speed {get;set;}="1×";
    public string PreviewCap {get;set;}="Auto";
    public bool LivePreview {get;set;}=true;
    public bool Loop {get;set;}=true;
    public bool RenderOnScrub {get;set;}=true;
    public static WorkspacePreferences Load(){
        try{
            var path=Location;if(!File.Exists(path)||new FileInfo(path).Length>65536)return new();
            var p=JsonSerializer.Deserialize<WorkspacePreferences>(File.ReadAllText(path))??new();
            if(p.Theme is not ("Light" or "Dark" or "Classic"))p.Theme="Light";
            if(!Enum.IsDefined(p.Profile))p.Profile=ViewportProfile.OriginalShaders;
            if(!Enum.IsDefined(p.Composition))p.Composition=WorkspaceComposition.Standard;
            if(!Enum.IsDefined(p.PageState))p.PageState=WorkspacePageState.MainEnd;
            if(!double.IsFinite(p.Timebase)||p.Timebase<1||p.Timebase>120)p.Timebase=30;
            if(p.Speed is not ("0.25×" or "0.5×" or "1×" or "2×" or "4×"))p.Speed="1×";
            if(p.PreviewCap is not ("Auto" or "5" or "15" or "30" or "60"))p.PreviewCap="Auto";
            p.ProjectOriginalPaths=(p.ProjectOriginalPaths??new()).Where(row=>row.Key.Length==64&&
                !string.IsNullOrWhiteSpace(row.Value)&&Path.IsPathFullyQualified(row.Value)).Take(16).ToDictionary();
            return p;
        }catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or JsonException or NotSupportedException){System.Diagnostics.Debug.WriteLine(ex.Message);return new();}
    }
    public void Save(){
        string? temp=null;
        try{var path=Location;Directory.CreateDirectory(Path.GetDirectoryName(path)!);temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";File.WriteAllText(temp,JsonSerializer.Serialize(this,new JsonSerializerOptions{WriteIndented=true}));File.Move(temp,path,true);}
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or NotSupportedException){System.Diagnostics.Debug.WriteLine(ex.Message);}
        finally{if(temp!=null)try{File.Delete(temp);}catch(IOException){}catch(UnauthorizedAccessException){}}
    }
}
