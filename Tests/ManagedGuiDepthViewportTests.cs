using DSF.MenusMaster.Core;

public static class ManagedGuiDepthViewportTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("Camera depth viewport: "+tag);}
    public static void Run(){
        PreparedDraw Draw(int page,int flags,double z,string? tex=null)=>new(1,page,tex,2,0,0,new[]{new PreparedVertex(0,0,0,0,0xffffffff,z),new PreparedVertex(1,0,1,0,0xffffffff,z),new PreparedVertex(0,1,0,1,0xffffffff,z)},false,flags);
        var ordinary=Draw(10,0,.5);var first=Draw(10,7,.2,"texture");var next=Draw(10,3,.8);var second=Draw(20,7,.7);var later=Draw(20,3,.6);
        var plan=GuiViewportDepth.Plan(new[]{ordinary,first,next,ordinary,second,later,ordinary});
        Need(plan.EntryResetBefore.SequenceEqual(new[]{1,4}),"entry boundaries");Need(plan.ExitResetBefore.SequenceEqual(new[]{3,6}),"exit boundaries");
        Need(plan.Runs.Length==2&&plan.Runs[0].Start==1&&plan.Runs[0].Count==2&&plan.Runs[0].NearOverlayPackets==1&&plan.Runs[0].MinDepth==.2&&plan.Runs[0].MaxDepth==.8&&plan.Runs[0].Untextured==1&&plan.Runs[0].HasEntryClear,"first run");
        Need(plan.Runs[1].Page==20&&plan.Runs[1].Start==4&&plan.Runs[1].Count==2&&plan.Runs[1].NearOverlayPackets==0,"second run");
        var repeated=GuiViewportDepth.Plan(new[]{first,next,first,next});Need(repeated.Runs.Length==2&&repeated.EntryResetBefore.SequenceEqual(new[]{0,2})&&repeated.ExitResetBefore.Length==0,"consecutive zones without ordinary draw");
        var missing=GuiViewportDepth.Plan(new[]{next,ordinary});Need(!missing.Runs[0].HasEntryClear&&missing.EntryResetBefore.Length==0&&missing.ExitResetBefore.SequenceEqual(new[]{1}),"missing entry marker diagnostic");
        var capture=GuiMaterialState.CapturedProfiles();
        foreach(var (role,count,writes) in new[]{("mesh-ordinary",303,0u),("sprite2-ordinary",138,0u),("sprite3-ordinary",278,1u)}){var profiles=capture.Where(p=>p.Role==role).ToArray();Need(profiles.Sum(p=>p.Draws)==count&&profiles.All(p=>p.States["ZENABLE"]==1&&p.States["ZWRITEENABLE"]==writes&&p.States["ZFUNC"]==4),"capture depth consensus "+role);}
        var empty=GuiViewportDepth.Plan(Array.Empty<PreparedDraw>());Need(empty.Runs.Length==0&&empty.EntryResetBefore.Length==0&&empty.ExitResetBefore.Length==0,"empty");
        try{GuiViewportDepth.Plan(new[]{Draw(10,7,double.NaN)});}catch(InvalidDataException){Console.WriteLine("PASS synthetic camera depth boundary and depth range diagnostics");return;}throw new InvalidDataException("Expected invalid depth rejection");
    }
}
