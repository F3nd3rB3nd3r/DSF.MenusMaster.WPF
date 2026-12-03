using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class LegacyButtonPreviewTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException(tag);}
    static string Locate(string root,string file){var exact=Path.Combine(root,file);return File.Exists(exact)?exact:Path.Combine(root,Regex.Replace(file,@"\(\d+\)",""));}
    static bool Intersects(double[][] a,double[][] b){
        foreach(var q in new[]{a,b})for(int i=0;i<q.Length;i++){
            var next=q[(i+1)%q.Length];double x=next[1]-q[i][1],y=q[i][0]-next[0];Need(x!=0||y!=0,"Degenerate authored quad edge");
            var ap=a.Select(v=>v[0]*x+v[1]*y).ToArray();var bp=b.Select(v=>v[0]*x+v[1]*y).ToArray();if(ap.Max()<=bp.Min()||bp.Max()<=ap.Min())return false;
        }return true;
    }
    public static void Run(string resources,string root){
        using var proof=JsonDocument.Parse(File.ReadAllBytes(Path.Combine(root,"evidence","button-registration.json")));var expected=proof.RootElement;
        using var report=JsonDocument.Parse(File.ReadAllBytes(Path.Combine(root,"evidence","button-registration-preview.json")));var rows=report.RootElement.GetProperty("cases");
        var stock=Package.Open(Locate(resources,"GUI_FrontEnd(10).fchunk"));Need(stock.Sha256==expected.GetProperty("sourceSha").GetString(),"Button source SHA");var p=Package.Parse(stock.CompileRegisteredButtonProof());Need(p.Sha256==expected.GetProperty("outputSha").GetString(),"Button proof SHA");var page=p.Pages.Single(x=>x.Name=="Main Menu");
        using var depsRef=JsonDocument.Parse(File.ReadAllBytes(Path.Combine(root,"evidence","np5b-legacy-sequences.json")));var deps=depsRef.RootElement.GetProperty("dependencies").EnumerateArray().Select(e=>{var d=Package.Open(Locate(resources,e.GetProperty("file").GetString()!),true);Need(d.Sha256==e.GetProperty("sha").GetString(),"Button preview dependency SHA");return d;}).ToArray();var scene=p.ReadRenderScenes(page.Sdf,page.Offset).Single(s=>s.Name=="Main");var audit=p.PrepareScheduledDrawAudit(page.Sdf,page.Offset,dependencies:new RenderDependencySet(p,deps),scene:scene.Offset,frame:75,layers:true,camera:true,captureObjectQuads:true);
        Need(audit.Draws.Count==rows[0].GetProperty("draws").GetInt32()&&audit.Draws.Sum(d=>d.Vertices.Length)==rows[0].GetProperty("vertices").GetInt32(),"Registered button scene packet counts");
        var control=p.PrepareScheduledDrawAudit(page.Sdf,page.Offset,dependencies:new RenderDependencySet(p,deps),scene:scene.Offset,frame:75,layers:true,camera:true);
        Need(control.ObjectQuads.Count==0&&JsonElement.DeepEquals(JsonSerializer.SerializeToElement(control.Draws),JsonSerializer.SerializeToElement(audit.Draws))&&control.Omissions.SequenceEqual(audit.Omissions),"Optional bounds collection must not alter draw stream or omissions");
        var map=audit.ObjectQuads.ToDictionary(x=>x.Object,x=>x.Quad);
        void Compare(double[][] actual,JsonElement want,string tag){Need(actual.Length==4&&want.GetArrayLength()==4,tag+" corner count");for(int i=0;i<4;i++)for(int k=0;k<2;k++)Need(double.IsFinite(actual[i][k])&&Math.Abs(actual[i][k]-want[i][k].GetDouble())<=.05,tag+$" corner {i}/{k} differs: {actual[i][k]} vs {want[i][k]}");}
        foreach(var key in new[]{"newBounds","originalBounds"}){var e=rows[0].GetProperty(key);Compare(map[e.GetProperty("object").GetInt32()],e.GetProperty("quad"),key);}
        var area=page.Objects.Single(o=>o.Name=="button225_area");var quad=map[area.Offset];Compare(quad,rows[1].GetProperty("newQuad"),"Registered button area");var oldAreas=page.Objects.Where(o=>Regex.IsMatch(o.Name,@"^\d+_area$")&&map.ContainsKey(o.Offset)).ToArray();Need(oldAreas.Length==rows[1].GetProperty("originalAreas").GetInt32(),"Original area count");Need(oldAreas.All(o=>!Intersects(quad,map[o.Offset])),"Cloned area overlaps original button area");
        var cat=p.ReadManagedActions(page.Sdf,page.Offset);var button=cat.Buttons.SelectMany(l=>l.Buttons).Single(b=>b.Name=="button225");var donor=cat.Buttons.SelectMany(l=>l.Buttons).Single(b=>b.Name=="button5");Need(button.Target.HasValue&&donor.Target.HasValue&&button.Target!=donor.Target,"Independent cloned button target");var selection=p.ReadRenderScenes(page.Sdf,page.Offset).Single(s=>s.Name=="button225_select");var selectionRef=rows.EnumerateArray().Single(r=>r.GetProperty("name").GetString()=="Independent selection wrapper parsed");Need(selection.Members.SequenceEqual(selectionRef.GetProperty("members").EnumerateArray().Select(v=>v.GetInt32()))&&!selection.Members.Contains(donor.Target!.Value),"Independent cloned selection members");
        Console.WriteLine("PASS registered button prepared bounds, six non-overlap checks and selection members; native game hit-testing not asserted");
    }
}
