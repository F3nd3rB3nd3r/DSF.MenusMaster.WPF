using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class DiscreteChannelV740Tests {
    static void Need(bool condition,string tag){if(!condition)throw new InvalidDataException("v0.74.0: "+tag);}
    static int I(JsonElement e,string k)=>e.GetProperty(k).GetInt32();
    static string S(JsonElement e,string k)=>e.GetProperty(k).GetString()!;
    static string Locate(string root,string name){var path=Path.Combine(root,name);return File.Exists(path)?path:Path.Combine(root,Regex.Replace(name,@"\(\d+\)",""));}
    static int Count(JsonElement e,string k)=>e.TryGetProperty(k,out var v)?v.GetInt32():0;
    public static void Run(string resources,string root){
        var active=new ActivationObject(1,3,1);var blocked=new ActivationObject(5,0,1);
        Need(!ActivationChannelPreview.Apply(active,0).Eligible&&ActivationChannelPreview.Apply(active,2).Eligible,"candidate activation values");
        Need(!ActivationChannelPreview.Apply(blocked,3).Eligible&&ActivationChannelPreview.Apply(active,0).Count==1,"flags and membership preserved");
        foreach(double bad in new[]{double.NaN,double.PositiveInfinity,-1,1,1.5,4,255})Need(ActivationChannelPreview.Apply(active,bad)==active,"unknown activation value protected");
        Need(ActivationChannelPreview.Apply(new(1,255,1),0).Low20==255,"unknown stored state protected");
        foreach(double bad in new[]{double.NaN,double.PositiveInfinity,-1,1.5,3})Need(ActivationChannelPreview.ApplyAlignment(1,bad)==1,"invalid alignment protected");
        Need(ActivationChannelPreview.ApplyAlignment(1,2)==2&&ActivationChannelPreview.ApplyAlignment(8,1)==8,"valid and unknown stored alignment");
        var deps=new[]{"Fonts.fchunk","loc(2).sp","global(2).fchunk"}.Select(f=>Package.Open(Locate(resources,f),true)).ToArray();
        using var visibility=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.74.0-activation-channel-reference.json")));
        using var alignment=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.74.0-alignment-channel-reference.json")));
        var vis=visibility.RootElement;var align=alignment.RootElement;int files=0,pages=0,tracks=0,witnesses=0,samples=0;
        foreach(var f in vis.GetProperty("packages").EnumerateArray()){
            string name=S(f,"file");var package=Package.Open(Locate(resources,name));Need(package.Sha256==S(f,"sha"),"package identity "+name);
            var af=align.GetProperty("packages").EnumerateArray().Single(x=>S(x,"file")==name);Need(package.Sha256==S(af,"sha"),"alignment package identity");
            int nv=0,na=0;foreach(var page in package.Pages.Where(x=>x.Version==173)){
                var baseline=package.ReadRenderScenes(page.Sdf,page.Offset);var extended=package.ReadRenderScenes(page.Sdf,page.Offset,activationChannels:true);Need(baseline.Count==extended.Count,"scene inventory unchanged");
                for(int i=0;i<baseline.Count;i++){
                    var a=baseline[i];var b=extended[i];Need(a.Offset==b.Offset&&a.Members.SequenceEqual(b.Members),"scene membership unchanged");
                    var added=b.Tracks.Where(t=>t.Channel is 62 or 119).ToArray();Need(a.Tracks.All(t=>t.Channel is not (62 or 119))&&a.Tracks.Select(t=>t.Offset).SequenceEqual(b.Tracks.Where(t=>t.Channel is not (62 or 119)).Select(t=>t.Offset))&&a.Omitted-b.Omitted==added.Length,"default profile and omission accounting");
                    nv+=added.Count(t=>t.Channel==62);na+=added.Count(t=>t.Channel==119);
                }pages++;
            }
            Need(nv==Count(f.GetProperty("counts"),"eligible")&&na==Count(af.GetProperty("counts"),"eligible"),"per-package discrete coverage "+name);tracks+=nv+na;files++;
            foreach(var reference in new[]{vis,align}){
                int channel=I(reference,"channel");foreach(var w in reference.GetProperty("witnesses").EnumerateArray().Where(x=>S(x,"file")==name)){
                    int sdf=I(w,"sdf"),page=I(w,"page"),scene=I(w,"scene"),obj=I(w,"object"),offset=I(w,"track");var sceneDef=package.ReadRenderScenes(sdf,page,activationChannels:true).Single(s=>s.Offset==scene);var track=sceneDef.Tracks.Single(t=>t.Offset==offset);Need(track.Integer&&track.Object==obj&&track.Channel==channel,"witness track identity");
                    var keys=w.GetProperty("keys").EnumerateArray().ToArray();Need(track.Pre==1&&track.Post==1&&keys.Length==track.Keys.Count,"witness step shape");for(int k=0;k<keys.Length;k++)Need(track.Keys[k].Frame==keys[k][0].GetDouble()&&track.Keys[k].Value==keys[k][1].GetDouble()&&track.Keys[k].Shape==3,"raw witness key");
                    var dependencies=new RenderDependencySet(package,deps);PreparedText? baselineText=channel==119?package.ReadPreparedText(sdf,page,dependencies)[obj]:null;
                    foreach(var sample in w.GetProperty("samples").EnumerateArray()){
                        double frame=sample.GetProperty("frame").GetDouble(),value=sample.GetProperty("value").GetDouble();Need(RenderEnvelope.ValueAt(track,frame)==value,"independent step sample");var requests=new[]{new SceneRequest(scene,frame)};
                        var before=package.SampleSceneSet(sdf,page,requests);var after=package.SampleSceneSet(sdf,page,requests,activationChannels:true);
                        Need(after.Sample.Values[obj][channel]==value,"combined scene sample");Need(before.Objects[obj].Flags==after.Objects[obj].Flags&&before.Objects[obj].Count==after.Objects[obj].Count,"no flags/count rewrite");
                        if(channel==62)Need(before.Objects[obj].Low20==I(w,"stored")&&after.Objects[obj].Low20==value&&before.Objects[obj].Eligible==sample.GetProperty("baselineEligible").GetBoolean()&&after.Objects[obj].Eligible==sample.GetProperty("eligible").GetBoolean(),"activation byte witness");
                        else {var text=package.ReadPreparedText(sdf,page,dependencies,alignmentSample:after.Sample)[obj];Need(baselineText!.Alignment==I(w,"stored")&&text.Alignment==value&&text.Layout.Width==baselineText.Layout.Width&&text.Layout.Height==baselineText.Layout.Height&&text.Font.Atlas.Texture.Uid==baselineText.Font.Atlas.Texture.Uid,"alignment preserves layout/font");}
                        samples++;
                    }
                    if(channel==62&&name.StartsWith("GUI_FrontEnd",StringComparison.Ordinal)){
                        var requests=new[]{new SceneRequest(scene,w.GetProperty("samples")[0].GetProperty("frame").GetDouble())};
                        var prepared=package.PrepareScheduledDrawAudit(sdf,page,dependencies:dependencies,activeScenes:requests,activationChannels:true);
                        Need(prepared.Omissions.Any(x=>x.Contains("offline discrete channel projection"))&&GuiViewportStencil.Plan(prepared.Draws,prepared.LayerSpans).MissingProducerIndices.Length==0,"viewport wiring and local mask guard");
                        bool rejected=false;try{package.PrepareScheduledDrawAudit(sdf,page,activationChannels:true);}catch(InvalidDataException){rejected=true;}Need(rejected,"requires explicit scene activation");
                    }
                    witnesses++;
                }
            }
        }
        Need(files==6&&pages==297&&tracks==420&&witnesses==18&&samples==81,"complete independent reference totals");Console.WriteLine("PASS AD discrete channel profile: 420 tracks, 18 witnesses and 81 step samples; no GPU or game execution");
    }
}
