using System.Text.Json;

public static class AcceptanceRunnerTests {
    static void Need(bool condition,string message){if(!condition)throw new InvalidDataException(message);}
    public static void Run(){
        string dir=Path.Combine(Path.GetTempPath(),"dsf-acceptance-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);
        string path=Path.Combine(dir,"report.json");
        try{
            int invoked=0;var run=new NativeAcceptanceRun();
            run.Check("one",()=>{invoked++;using var during=JsonDocument.Parse(File.ReadAllText(path));var r=during.RootElement;Need(!r.GetProperty("complete").GetBoolean(),"Snapshot must be incomplete during execution");Need(r.GetProperty("results")[0].GetProperty("status").GetString()=="running","Running suite not checkpointed");Need(r.GetProperty("results")[1].GetProperty("status").GetString()=="notRun","Future suite not checkpointed");});
            run.Check("two",()=>{invoked++;throw new InvalidOperationException("synthetic failure");});
            run.Check("three",()=>invoked++);
            Need(run.Finish(null,listOnly:true)==0&&invoked==0,"Listing executed tests");
            Need(run.Finish(path,new[]{"unknown"},aggregate:true)==2&&invoked==0,"Unknown group did not reject");
            Need(run.Finish(path,new[]{"one","one"},aggregate:true)==2&&invoked==0,"Duplicate group did not reject");
            Need(run.Finish(path,aggregate:true)==1&&invoked==3,"Failure hid subsequent suites");
            using(var doc=JsonDocument.Parse(File.ReadAllText(path))){var r=doc.RootElement;Need(r.GetProperty("complete").GetBoolean()&&!r.GetProperty("fullPass").GetBoolean(),"Failed full run status");Need(r.GetProperty("passed").GetInt32()==2&&r.GetProperty("failed").GetInt32()==1,"Full run totals");}
            Need(run.Finish(path,new[]{"three"},aggregate:true)==0&&invoked==4,"Selected group failed");
            using(var doc=JsonDocument.Parse(File.ReadAllText(path))){var r=doc.RootElement;Need(r.GetProperty("complete").GetBoolean()&&!r.GetProperty("fullPass").GetBoolean(),"Subset must not certify aggregate");Need(r.GetProperty("results")[0].GetProperty("status").GetString()=="notSelected","Unselected group status");}
            var scoped=new NativeAcceptanceRun();int adInvoked=0;
            scoped.Check("AD fixture",()=>adInvoked++);scoped.Check("SDF 171 strict packet parity",()=>throw new InvalidOperationException("AB executed"));scoped.Check("SplitScreen SDF 171 bounded authoring",()=>throw new InvalidOperationException("AB executed"));
            Need(scoped.Finish(path,new[]{"SDF 171 strict packet parity"},aggregate:true,adOnly:true)==2&&adInvoked==0,"AB selection rejected in AD scope");
            Need(scoped.Finish(path,aggregate:true,adOnly:true)==0&&adInvoked==1,"AD scope excludes AB groups");
            using(var doc=JsonDocument.Parse(File.ReadAllText(path))){var j=doc.RootElement;Need(j.GetProperty("catalog").GetString()=="ad"&&j.GetProperty("scopeVersion").GetInt32()==173&&j.GetProperty("scopeRegistered").GetInt32()==1&&j.GetProperty("scopePass").GetBoolean()&&!j.GetProperty("fullPass").GetBoolean(),"AD pass is not aggregate certification");}
            var pass=new NativeAcceptanceRun();pass.Check("ok",()=>{});Need(pass.Finish(path,aggregate:true)==0,"All-pass exit");
            using(var doc=JsonDocument.Parse(File.ReadAllText(path)))Need(doc.RootElement.GetProperty("fullPass").GetBoolean(),"All-pass flag");
        }finally{Directory.Delete(dir,true);}
    }
}
