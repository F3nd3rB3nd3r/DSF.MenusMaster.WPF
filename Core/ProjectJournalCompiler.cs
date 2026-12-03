using System.Text.Json;
using System.Globalization;
using System.Buffers.Binary;

namespace DSF.MenusMaster.Core;

public sealed record ManagedHistoryRestoreTiming(bool CacheHit,int ReplayedTransactions,double ReplayMilliseconds,double DependencyMilliseconds,int CachedRevisions,long CachedBytes);
public sealed record JournalReplayResult(byte[] Bytes, string Sha256, int Transactions){
    public ManagedHistoryRestoreTiming? HistoryTiming {get;init;}
}

public sealed partial class Package {
    // Never set on an arbitrary Package.Open/Parse result. Only replay
    // and trusted incremental authoring create these private, ephemeral
    // Package instances from verified compiler output.
    private bool journalVerified;
    private string? journalButtonProofName;
    private bool CanCompile => (journalVerified && !LegacySplitScreenProfile) || OriginalHashes.Contains(Sha256);
    private static void Fields(JsonElement e, params string[] allowed) {
        Need(e.ValueKind==JsonValueKind.Object,"Expected journal object");
        var names=new HashSet<string>(StringComparer.Ordinal);
        foreach(var p in e.EnumerateObject()) Need(names.Add(p.Name)&&allowed.Contains(p.Name),"Duplicate or unsupported journal field: "+p.Name);
    }
    private static string Str(JsonElement e,string k) => e.GetProperty(k).GetString() ?? throw new InvalidDataException("Missing string: "+k);
    private static int Num(JsonElement e,string k) => e.GetProperty(k).GetInt32();
    private static bool HashText(string s) => s.Length==64&&s.All(c=>c is >= '0' and <= '9' or >= 'a' and <= 'f');
    private static float[] FloatList(JsonElement e,int n) {
        Need(e.ValueKind==JsonValueKind.Array&&e.GetArrayLength()==n,"Invalid journal vector length");
        return e.EnumerateArray().Select(x=>x.GetSingle()).ToArray();
    }
    private static List<(string Key,JsonElement Edit)> MapRows(JsonElement step,string k) {
        var list=new List<(string,JsonElement)>();if(!step.TryGetProperty(k,out var a))return list;
        Need(a.ValueKind==JsonValueKind.Array&&a.GetArrayLength()<=2000,"Invalid "+k+" entries");var keys=new HashSet<string>(StringComparer.Ordinal);
        foreach(var r in a.EnumerateArray()) {Need(r.ValueKind==JsonValueKind.Array&&r.GetArrayLength()==2,"Invalid map row");var key=r[0].GetString()??throw new InvalidDataException("Missing map key");Need(keys.Add(key)&&r[1].ValueKind==JsonValueKind.Object,"Duplicate/invalid map entry");list.Add((key,r[1]));}return list;
    }
    /// <summary>Replay a bounded Stage225 journal using only managed compilers.
    /// Unsupported operations fail closed; this is not yet a production backend.
    /// The caller cannot supply a trusted intermediate or raw binary writes.</summary>
    public JournalReplayResult ReplayProjectJournal(string json) => ReplayProjectJournalCore(json,out _);
    // Always performs independent replay. Only private compiler code can obtain
    // the final parsed, trusted Package; it never escapes through the result.
    private JournalReplayResult ReplayProjectJournalCore(string json,out Package verified) {
        Need(IsAuthenticatedJournalSource,"Replay requires exact authenticated original");Need(json.Length<=4*1024*1024,"Journal size limit");
        using var doc=JsonDocument.Parse(json,new JsonDocumentOptions{MaxDepth=48});var j=doc.RootElement;
        Fields(j,"format","originalSha","originalBytes","steps");string format=Str(j,"format");Need(format is "DSF-MM-PC-225" or "DSF-MM-PC-WPF-PROOF-1","Unsupported journal format");bool proof=format=="DSF-MM-PC-WPF-PROOF-1";
        Need(Str(j,"originalSha")==Sha256&&Num(j,"originalBytes")==Bytes,"Journal source mismatch");var steps=j.GetProperty("steps");Need(steps.ValueKind==JsonValueKind.Array&&steps.GetArrayLength()>=1&&steps.GetArrayLength()<=JournalTransactionLimit,"Journal transaction limit");
        // Preflight entire chain before performing any compilation.
        string prev=Sha256;int index=0,operations=0;foreach(var row in steps.EnumerateArray()) {Fields(row,"step","inputSha","outputSha","outputBytes");var step=row.GetProperty("step");Need(step.ValueKind==JsonValueKind.Object&&step.TryGetProperty("buttonProof",out _)==(proof&&index==0),"Invalid offline proof journal sequence");operations+=JournalOperationCount(step);Need(operations<=AtomicJournalOperationLimit,"Journal operation limit");string next=Str(row,"outputSha");Need(Str(row,"inputSha")==prev&&HashText(next)&&Num(row,"outputBytes") is >=16 and <=134217728,"Invalid journal chain");prev=next;index++;}
        var current=Parse(data);byte[]? result=null;int count=0;
        foreach(var row in steps.EnumerateArray()) {
            result=current.CompileJournalStep(row.GetProperty("step"),this);var parsed=Parse(result);
            Need(parsed.Sha256==Str(row,"outputSha")&&parsed.Bytes==Num(row,"outputBytes"),$"Replay output mismatch at transaction {count+1}");
            parsed.journalVerified=true;parsed.journalButtonProofName=current.journalButtonProofName;
            if(proof&&count==0){var opts=row.GetProperty("step").GetProperty("buttonProof");parsed.journalButtonProofName=opts.TryGetProperty("name",out var name)?name.GetString():"button225";}current=parsed;count++;
        }
        verified=current;return new JournalReplayResult(result!,current.Sha256,count);
    }
    private byte[] CompileJournalStep(JsonElement step,Package original) {
        if(LegacySplitScreenProfile){
            Need(CanCompileLegacySplitScreen,"Unauthenticated SplitScreen journal input");
            if(step.TryGetProperty("sequence",out _))return CompileAtomicSequence(step,original);
            Fields(step,"splitScreenOrderV570","splitScreenPositionV570");Need(step.EnumerateObject().Count()==1,"One AB operation required");
            if(step.TryGetProperty("splitScreenOrderV570",out var order)){Fields(order,"sdf","page","object","name","direction");return CompileLegacySplitScreenOrder(Num(order,"sdf"),Num(order,"page"),Num(order,"object"),Str(order,"name"),Num(order,"direction"));}
            var pos=step.GetProperty("splitScreenPositionV570");Fields(pos,"sdf","page","object","name","x","y");return CompileLegacySplitScreenPosition(Num(pos,"sdf"),Num(pos,"page"),Num(pos,"object"),Str(pos,"name"),pos.GetProperty("x").GetSingle(),pos.GetProperty("y").GetSingle());
        }
        Need(CanCompile,"Unauthenticated journal input");if(step.TryGetProperty("sequence",out _))return CompileAtomicSequence(step,original);Fields(step,"layout","logic","navigation","structural","keyframes","keyStructure","actionInsert","spriteUv","spriteRebind","spriteHighlightIdleV950","buttonHighlightPulseV951","buttonProof","transform2D","navigationButton","seedButtonEvent","retargetNavigation","blankPage","removeAddedPageV991","copyToPage","firstNavigationButton","seedPageSoundEvent","typedButtonEvent","createLocalAction","appendTypedLocalAction","setLocalCondition","branchLocalAction","createMenuInteger","setNamedIntegerCondition","appendIntegerAssignment","branchNamedInteger","setIntegerExpressionCondition","branchIntegerExpression","generalControl","firstGeneralControl","nativeControlV476","sceneMembershipV1010","createSceneV480","createFloatChannelV480","authorFloatChannelV481","bindButtonAnimationV482","timedAnimationKeyV482","typedAnimationValueV730","placeVisualV490","placeVisualV491","placeVisualV492","placeVisualV500","privateSpriteAppearanceV500","groupMoveV492","nativeSubtreeTransferV501","animatedSubtreeV560","duplicatePageV501","duplicatePageV502","duplicatePageV510","crossSdfTransferV520","crossPackageTransferV550","crossPackageImportV551","crossPackageMergeV552","textureImportV530","meshResourceForkV540","meshForkEditV541");
        var layout=MapRows(step,"layout");var logic=MapRows(step,"logic");var nav=MapRows(step,"navigation");
        bool structural=step.TryGetProperty("structural",out var st)&&st.ValueKind!=JsonValueKind.Null;
        var keys=step.TryGetProperty("keyframes",out var kf)?(kf.ValueKind==JsonValueKind.Array?kf.EnumerateArray().ToArray():throw new InvalidDataException("Invalid keyframe transaction")):Array.Empty<JsonElement>();Need(keys.Length<=256,"Keyframe transaction limit");
        var stand=new[]{"keyStructure","actionInsert","spriteUv","spriteRebind","spriteHighlightIdleV950","buttonHighlightPulseV951","buttonProof","transform2D","navigationButton","seedButtonEvent","retargetNavigation","blankPage","removeAddedPageV991","copyToPage","firstNavigationButton","seedPageSoundEvent","typedButtonEvent","createLocalAction","appendTypedLocalAction","setLocalCondition","branchLocalAction","createMenuInteger","setNamedIntegerCondition","appendIntegerAssignment","branchNamedInteger","setIntegerExpressionCondition","branchIntegerExpression","generalControl","firstGeneralControl","nativeControlV476","sceneMembershipV1010","createSceneV480","createFloatChannelV480","authorFloatChannelV481","bindButtonAnimationV482","timedAnimationKeyV482","typedAnimationValueV730","placeVisualV490","placeVisualV491","placeVisualV492","placeVisualV500","privateSpriteAppearanceV500","groupMoveV492","nativeSubtreeTransferV501","animatedSubtreeV560","duplicatePageV501","duplicatePageV502","duplicatePageV510","crossSdfTransferV520","crossPackageTransferV550","crossPackageImportV551","crossPackageMergeV552","textureImportV530","meshResourceForkV540","meshForkEditV541"}.Where(k=>step.TryGetProperty(k,out _)).ToArray();
        if(stand.Length!=0) {
            Need(stand.Length==1&&layout.Count+logic.Count+nav.Count+keys.Length==0&&!structural,"Mixed standalone transaction");var e=step.GetProperty(stand[0]);
            switch(stand[0]) {
                case "transform2D": {
                    Fields(e,"sdf","page","object","name","rotation","anchor","propagate");return CompileTransform2D(Num(e,"sdf"),Num(e,"page"),Num(e,"object"),Str(e,"name"),e.TryGetProperty("rotation",out var r)?r.GetSingle():null,e.TryGetProperty("anchor",out var a)?FloatList(a,2):null,e.TryGetProperty("propagate",out var pr)&&pr.GetBoolean());
                }
                case "keyStructure": {
                    Fields(e,"sdf","page","id","index","op","frame","value");var op=Str(e,"op");Need(op is "insert" or "remove","Invalid key operation");bool ins=op=="insert";Need(ins||!e.TryGetProperty("frame",out _)&&!e.TryGetProperty("value",out _),"Remove accepts no frame/value");
                    return CompileAnimationKeyStructure(Num(e,"sdf"),Num(e,"page"),Str(e,"id"),Num(e,"index"),ins,ins?e.GetProperty("frame").GetSingle():0,ins?e.GetProperty("value").GetSingle():0);
                }
                case "actionInsert": Fields(e,"sdf","page","target","donor");return CompileActionAppend(Num(e,"sdf"),Num(e,"page"),Str(e,"target"),Str(e,"donor"));
                case "spriteHighlightIdleV950": Fields(e,"sdf","page","object","name");return CompileSpriteHighlightIdle(Num(e,"sdf"),Num(e,"page"),Num(e,"object"),Str(e,"name"));
                case "buttonHighlightPulseV951": Fields(e,"sdf","page","button","buttonName","object","name");return CompileButtonHighlightPulse(Num(e,"sdf"),Num(e,"page"),Num(e,"button"),Str(e,"buttonName"),Num(e,"object"),Str(e,"name"));
                case "spriteUv": Fields(e,"sdf","page","resource","uv");return CompileSpriteUv(Num(e,"sdf"),Num(e,"page"),Num(e,"resource"),FloatList(e.GetProperty("uv"),8));
                case "spriteRebind": Fields(e,"sdf","page","object","name","node");return CompileSpriteBinding(Num(e,"sdf"),Num(e,"page"),Num(e,"object"),Str(e,"name"),Num(e,"node"));
                case "seedButtonEvent": Fields(e,"sdf","page","button","eventId","donor");return CompileEmptyButtonEvent(Num(e,"sdf"),Num(e,"page"),Num(e,"button"),Num(e,"eventId"),Str(e,"donor"));
                case "blankPage": Fields(e,"sdf","page","name");return CompileBlankPage(Num(e,"sdf"),Num(e,"page"),Str(e,"name"));
                case "removeAddedPageV991": Fields(e,"sdf","page","name");return CompilePageRemoval(original,Num(e,"sdf"),Num(e,"page"),Str(e,"name"));
                case "copyToPage": Fields(e,"sdf","page","object","name","destination","newName");return CompileCrossPageCopy(Num(e,"sdf"),Num(e,"page"),Num(e,"object"),Str(e,"name"),Num(e,"destination"),Str(e,"newName"));
                case "retargetNavigation": Fields(e,"sdf","page","button","destination");return CompileSafeDirectPageLink(Num(e,"sdf"),Num(e,"page"),Num(e,"button"),Num(e,"destination"));
                case "typedButtonEvent": Fields(e,"sdf","page","button","eventId","donorPage","donor","arguments");var arguments=e.GetProperty("arguments");Need(arguments.ValueKind==JsonValueKind.Array&&arguments.GetArrayLength()<=5,"Typed argument array");return CompileTypedButtonEvent(Num(e,"sdf"),Num(e,"page"),Num(e,"button"),Num(e,"eventId"),Num(e,"donorPage"),Str(e,"donor"),arguments.EnumerateArray().ToArray());
                case "createMenuInteger": Fields(e,"sdf","page","name","initial");return CompileCreateMenuInteger(Num(e,"sdf"),Num(e,"page"),Str(e,"name"),Num(e,"initial"));
                case "setNamedIntegerCondition": Fields(e,"sdf","page","name","variable","literal","comparison");return CompileSetNamedIntegerCondition(Num(e,"sdf"),Num(e,"page"),Str(e,"name"),Str(e,"variable"),Num(e,"literal"),Num(e,"comparison"));
                case "appendIntegerAssignment": Fields(e,"sdf","page","name","variable","value");return CompileAppendIntegerAssignment(Num(e,"sdf"),Num(e,"page"),Str(e,"name"),Str(e,"variable"),Num(e,"value"));
                case "setIntegerExpressionCondition": Fields(e,"sdf","page","name","clauses","join");return CompileSetIntegerExpressionCondition(Num(e,"sdf"),Num(e,"page"),Str(e,"name"),e.GetProperty("clauses"),Num(e,"join"));
                case "branchIntegerExpression": Fields(e,"sdf","page","name","clauses","join","trueCount");return CompileBranchIntegerExpression(Num(e,"sdf"),Num(e,"page"),Str(e,"name"),e.GetProperty("clauses"),Num(e,"join"),Num(e,"trueCount"));
                case "branchNamedInteger": Fields(e,"sdf","page","name","variable","literal","comparison","trueCount");return CompileBranchNamedInteger(Num(e,"sdf"),Num(e,"page"),Str(e,"name"),Str(e,"variable"),Num(e,"literal"),Num(e,"comparison"),Num(e,"trueCount"));
                case "branchLocalAction":
                    Fields(e,"sdf","page","name","donor","literal","comparison","trueCount");return CompileBranchLocalAction(Num(e,"sdf"),Num(e,"page"),Str(e,"name"),Num(e,"donor"),Num(e,"literal"),Num(e,"comparison"),Num(e,"trueCount"));
                case "setLocalCondition":
                    Fields(e,"sdf","page","name","donor","literal","comparison");return CompileSetLocalCondition(Num(e,"sdf"),Num(e,"page"),Str(e,"name"),Num(e,"donor"),Num(e,"literal"),Num(e,"comparison"));
                case "createLocalAction": {
                    Fields(e,"sdf","page","name","templatePage","template","donorPage","donor","arguments");var a=e.GetProperty("arguments");Need(a.ValueKind==JsonValueKind.Array&&a.GetArrayLength() is >=2 and <=5,"Typed argument array");return CompileCreateLocalAction(Num(e,"sdf"),Num(e,"page"),Str(e,"name"),Num(e,"templatePage"),Num(e,"template"),Num(e,"donorPage"),Str(e,"donor"),a.EnumerateArray().ToArray());
                }
                case "appendTypedLocalAction": {
                    Fields(e,"sdf","page","name","donorPage","donor","arguments");var a=e.GetProperty("arguments");Need(a.ValueKind==JsonValueKind.Array&&a.GetArrayLength() is >=2 and <=5,"Typed argument array");return CompileAppendTypedLocalAction(Num(e,"sdf"),Num(e,"page"),Str(e,"name"),Num(e,"donorPage"),Str(e,"donor"),a.EnumerateArray().ToArray());
                }
                case "seedPageSoundEvent": Fields(e,"sdf","page","button","eventId","donorPage","donor");return CompilePageSoundEvent(Num(e,"sdf"),Num(e,"page"),Num(e,"button"),Num(e,"eventId"),Num(e,"donorPage"),Str(e,"donor"));
                case "firstNavigationButton": Fields(e,"sdf","page","donorPage","donor","visual","visualName","name","destination");return CompileFirstNavigationButton(Num(e,"sdf"),Num(e,"page"),Num(e,"donorPage"),Num(e,"donor"),Num(e,"visual"),Str(e,"visualName"),Str(e,"name"),Num(e,"destination"));
                case "groupMoveV492": {
                    Fields(e,"sdf","page","edits");var list=e.GetProperty("edits");Need(list.ValueKind==JsonValueKind.Array&&list.GetArrayLength() is >=1 and <=WorkspaceTransforms.BatchLimit,"Invalid group edit extent");var edits=list.EnumerateArray().Select(v=>{Fields(v,"object","name","x","y");return new GroupPositionEdit(Num(v,"object"),Str(v,"name"),v.GetProperty("x").GetSingle(),v.GetProperty("y").GetSingle());}).ToArray();return CompileGroupMoveV492(Num(e,"sdf"),Num(e,"page"),edits);
                }
                case "privateSpriteAppearanceV500": {
                    Fields(e,"sdf","page","object","name","resourceName","sourcePage","sourceObject","sourceName","uv");var uv=e.GetProperty("uv");Need(uv.ValueKind==JsonValueKind.Array&&uv.GetArrayLength()==8,"Expected eight UV values");return CompilePrivateSpriteAppearanceV500(Num(e,"sdf"),Num(e,"page"),Num(e,"object"),Str(e,"name"),Str(e,"resourceName"),Num(e,"sourcePage"),Num(e,"sourceObject"),Str(e,"sourceName"),uv.EnumerateArray().Select(v=>v.GetSingle()).ToArray());
                }
                case "animatedSubtreeV560": Fields(e,"sdf","page","object","name","destination","newName");return CompileAnimatedSubtreeV560(Num(e,"sdf"),Num(e,"page"),Num(e,"object"),Str(e,"name"),Num(e,"destination"),Str(e,"newName"));
                case "nativeSubtreeTransferV501": Fields(e,"sdf","page","object","name","destination","newName");return CompileNativeSubtreeTransferV501(Num(e,"sdf"),Num(e,"page"),Num(e,"object"),Str(e,"name"),Num(e,"destination"),Str(e,"newName"));
                case "duplicatePageV501": Fields(e,"sdf","page","shell","name");return CompileDuplicatePageV501(Num(e,"sdf"),Num(e,"page"),Num(e,"shell"),Str(e,"name"));
                case "duplicatePageV502": Fields(e,"sdf","page","shell","name");return CompileDuplicatePageV502(Num(e,"sdf"),Num(e,"page"),Num(e,"shell"),Str(e,"name"));
                case "meshForkEditV541": {
                    Fields(e,"sdf","page","object","name","resourceName","vertices","states");var verts=e.GetProperty("vertices");var materialEdits=e.GetProperty("states");Need(verts.ValueKind==JsonValueKind.Array&&verts.GetArrayLength()<=1024&&materialEdits.ValueKind==JsonValueKind.Array&&materialEdits.GetArrayLength()<=16,"Private mesh edit count");
                    var edits=verts.EnumerateArray().Select(v=>{Fields(v,"index","position","color");return new PrivateMeshVertexEdit(Num(v,"index"),v.TryGetProperty("position",out var xy)?FloatList(xy,2):null,v.TryGetProperty("color",out var rgba)?FloatList(rgba,4):null);}).ToArray();
                    var stateEdits=materialEdits.EnumerateArray().Select(v=>{Fields(v,"pass","parameter","value");return new PrivateMeshStateEdit(Num(v,"pass"),Str(v,"parameter"),v.GetProperty("value").GetUInt32());}).ToArray();return CompileMeshForkEditV541(Num(e,"sdf"),Num(e,"page"),Num(e,"object"),Str(e,"name"),Str(e,"resourceName"),edits,stateEdits);
                }
                case "meshResourceForkV540": Fields(e,"sdf","page","object","name","resourceName");return CompileMeshResourceForkV540(Num(e,"sdf"),Num(e,"page"),Num(e,"object"),Str(e,"name"),Str(e,"resourceName"));
                case "textureImportV530": {Fields(e,"sdf","page","object","name","resourceName","ddsBase64");string encoded=Str(e,"ddsBase64");Need(encoded.Length<=(TextureImportLimit+2)/3*4,"Texture import size limit");return CompileTextureImportV530(Num(e,"sdf"),Num(e,"page"),Num(e,"object"),Str(e,"name"),Str(e,"resourceName"),Convert.FromBase64String(encoded));}
                case "crossPackageTransferV550": Fields(e,"donorPath","donorSha","sourceSdf","sourcePage","object","name","destinationSdf","destinationPage","newName");return CompileCrossPackageTransfer(Str(e,"donorPath"),Str(e,"donorSha"),Num(e,"sourceSdf"),Num(e,"sourcePage"),Num(e,"object"),Str(e,"name"),Num(e,"destinationSdf"),Num(e,"destinationPage"),Str(e,"newName"));
                case "crossPackageImportV551": Fields(e,"donorPath","donorSha","sourceSdf","sourcePage","object","name","destinationSdf","destinationPage","newName");return CompileCrossPackageImportV551(Str(e,"donorPath"),Str(e,"donorSha"),Num(e,"sourceSdf"),Num(e,"sourcePage"),Num(e,"object"),Str(e,"name"),Num(e,"destinationSdf"),Num(e,"destinationPage"),Str(e,"newName"));
                case "crossPackageMergeV552": Fields(e,"donorPath","donorSha","sourceSdf","sourcePage","object","name","destinationSdf","destinationPage","newName");return CompileCrossPackageMergeV552(Str(e,"donorPath"),Str(e,"donorSha"),Num(e,"sourceSdf"),Num(e,"sourcePage"),Num(e,"object"),Str(e,"name"),Num(e,"destinationSdf"),Num(e,"destinationPage"),Str(e,"newName"));
                case "crossSdfTransferV520": Fields(e,"sourceSdf","sourcePage","object","name","destinationSdf","destinationPage","newName");return CompileCrossSdfTransfer(Num(e,"sourceSdf"),Num(e,"sourcePage"),Num(e,"object"),Str(e,"name"),Num(e,"destinationSdf"),Num(e,"destinationPage"),Str(e,"newName"));
                case "duplicatePageV510": Fields(e,"sdf","page","shell","name");return CompileDuplicatePageV510(Num(e,"sdf"),Num(e,"page"),Num(e,"shell"),Str(e,"name"));
                case "placeVisualV490": case "placeVisualV491": case "placeVisualV492": case "placeVisualV500": {
                    Fields(e,"sdf","page","kind","sourcePage","sourceObject","sourceName","name","x","y","text","destination","list","sound","feedbackOffset");
                    var text=e.GetProperty("text");Need(text.ValueKind is JsonValueKind.Null or JsonValueKind.String,"Invalid toolbox text");
                    return CompileVisualPlacement(Num(e,"sdf"),Num(e,"page"),new VisualToolboxPlacement(Str(e,"kind"),Num(e,"sourcePage"),Num(e,"sourceObject"),Str(e,"sourceName"),Str(e,"name"),e.GetProperty("x").GetSingle(),e.GetProperty("y").GetSingle(),text.GetString(),Num(e,"destination"),Num(e,"list"),e.GetProperty("sound").GetBoolean(),e.GetProperty("feedbackOffset").GetSingle()),stand[0]!="placeVisualV490",stand[0] is "placeVisualV492" or "placeVisualV500",stand[0]=="placeVisualV500");
                }
                case "bindButtonAnimationV482": Fields(e,"sdf","page","button","buttonName","action","sceneName");return CompileBindButtonAnimationV482(Num(e,"sdf"),Num(e,"page"),Num(e,"button"),Str(e,"buttonName"),Num(e,"action"),Str(e,"sceneName"));
                case "typedAnimationValueV730": Fields(e,"sdf","page","scene","object","track","index","kind","expected","value");return CompileTypedAnimationValueV730(Num(e,"sdf"),Num(e,"page"),Num(e,"scene"),Num(e,"object"),Num(e,"track"),Num(e,"index"),Str(e,"kind"),Str(e,"expected"),Str(e,"value"));
                case "timedAnimationKeyV482": Fields(e,"sdf","page","id","index","frame","value");return CompileTimedAnimationKeyV482(Num(e,"sdf"),Num(e,"page"),Str(e,"id"),Num(e,"index"),e.GetProperty("frame").GetSingle(),e.GetProperty("value").GetSingle());
                case "authorFloatChannelV481": {
                    Fields(e,"sdf","page","sceneName","object","objectName","channel","keys","convertConstant");var k=e.GetProperty("keys");Need(k.ValueKind==JsonValueKind.Array&&k.GetArrayLength() is >=2 and <=128,"Invalid authored key list");var authoredKeys=k.EnumerateArray().Select(v=>{Fields(v,"frame","value");return new AuthoredFloatKey(v.GetProperty("frame").GetSingle(),v.GetProperty("value").GetSingle());}).ToArray();return CompileAuthorFloatChannelV481(Num(e,"sdf"),Num(e,"page"),Str(e,"sceneName"),Num(e,"object"),Str(e,"objectName"),Num(e,"channel"),authoredKeys,e.GetProperty("convertConstant").GetBoolean());
                }
                case "createFloatChannelV480": Fields(e,"sdf","page","sceneName","object","objectName","channel","firstValue","lastValue");return CompileCreateFloatChannelV480(Num(e,"sdf"),Num(e,"page"),Str(e,"sceneName"),Num(e,"object"),Str(e,"objectName"),Num(e,"channel"),e.GetProperty("firstValue").GetSingle(),e.GetProperty("lastValue").GetSingle());
                case "sceneMembershipV1010":
                    Fields(e,"sdf","page","scene","sceneName","object","objectName","register");
                    return CompileSceneMembershipV1010(Num(e,"sdf"),Num(e,"page"),Num(e,"scene"),Str(e,"sceneName"),Num(e,"object"),Str(e,"objectName"),e.GetProperty("register").GetBoolean());
                case "createSceneV480": Fields(e,"sdf","page","name","first","last");return CompileCreateSceneV480(Num(e,"sdf"),Num(e,"page"),Str(e,"name"),e.GetProperty("first").GetSingle(),e.GetProperty("last").GetSingle());
                case "nativeControlV476": Fields(e,"sdf","page","kind","visual","visualName","name","destination","list","sound");return CompileNativeControl(Num(e,"sdf"),Num(e,"page"),Str(e,"kind"),Num(e,"visual"),Str(e,"visualName"),Str(e,"name"),Num(e,"destination"),Num(e,"list"),e.TryGetProperty("sound",out var nativeSound)&&nativeSound.GetBoolean());
                case "firstGeneralControl": Fields(e,"sdf","page","donorPage","donor","visual","visualName","name");return CompileFirstGeneralControl(Num(e,"sdf"),Num(e,"page"),Num(e,"donorPage"),Num(e,"donor"),Num(e,"visual"),Str(e,"visualName"),Str(e,"name"));
                case "generalControl": Fields(e,"sdf","page","donor","visual","visualName","name");return CompileGeneralControl(Num(e,"sdf"),Num(e,"page"),Num(e,"donor"),Num(e,"visual"),Str(e,"visualName"),Str(e,"name"));
                case "navigationButton": Fields(e,"sdf","page","donor","visual","visualName","name","destination");return CompileNavigationButton(Num(e,"sdf"),Num(e,"page"),Num(e,"donor"),Num(e,"visual"),Str(e,"visualName"),Str(e,"name"),Num(e,"destination"));
                case "buttonProof": {
                    Fields(e,"name","label","destination","position");var pos=e.TryGetProperty("position",out var v)?FloatList(v,2):new[]{.428f,.743f};
                    return CompileRegisteredButtonProof(e.TryGetProperty("name",out _)?Str(e,"name"):"button225",e.TryGetProperty("label",out _)?Str(e,"label"):"CUSTOM SETTINGS",e.TryGetProperty("destination",out _)?Str(e,"destination"):"PC_Settings_Audio",pos[0],pos[1]);
                }
                default: throw new NotSupportedException("Unsupported standalone operation");
            }
        }
        // Fixed edits compile against the same snapshot. Merge only independent
        // changed 32-bit words, never sequentially reinterpret a shared expression.
        var output=(byte[])data.Clone();var occupied=new HashSet<int>();
        void Write(int offset,uint value) {
            Need(offset>=0&&offset<=data.Length-4&&offset%4==0,"Invalid fixed write extent");
            if(ReadWord(data,offset)==value)return;
            Need(occupied.Add(offset),"Overlapping managed edits");
            BinaryPrimitives.WriteUInt32LittleEndian(output.AsSpan(offset,4),value);
        }
        // Final validation is performed on the combined fixed candidate before any repack.
        var validateFixed=new List<Action<Package>>();
        void Merge(byte[] patch) {
            Need(patch.Length==data.Length,"Fixed edit resized package");bool changed=false;
            for(int i=0;i<data.Length;i+=4) {int n=Math.Min(4,data.Length-i);if(data.AsSpan(i,n).SequenceEqual(patch.AsSpan(i,n)))continue;Need(occupied.Add(i),"Overlapping managed edits");patch.AsSpan(i,n).CopyTo(output.AsSpan(i,n));changed=true;}
            Need(changed,"No changed fields");
        }
        Need(layout.Count+logic.Count+nav.Count+keys.Length<=256,"Managed fixed transaction limit");
        foreach(var (key,e) in layout) {
            Fields(e,"sdf","page","object","name","position","scale","scene185");int sdf=Num(e,"sdf"),page=Num(e,"page"),obj=Num(e,"object");string name=Str(e,"name");Need(key==$"{sdf}:{page}:{obj}","Layout identity mismatch");
            bool scene=e.TryGetProperty("scene185",out var sc)&&sc.GetBoolean();bool pos=e.TryGetProperty("position",out var v),scale=e.TryGetProperty("scale",out var s);Need(pos||scale,"Empty layout row");
            Merge(CompileLayoutPropagation(sdf,page,obj,name,pos?FloatList(v,2):null,scale?FloatList(s,2):null,scene));
        }
        foreach(var (key,e) in logic) {
            Fields(e,"sdf","page","record","values","donor");int sdf=Num(e,"sdf"),page=Num(e,"page");string id=Str(e,"record");Need(key==$"{sdf}:{page}:{id}","Logic identity mismatch");
            if(e.TryGetProperty("donor",out var donor)) {Need(!e.TryGetProperty("values",out _),"Mixed call/literal edit");Merge(CompileLogicCall(sdf,page,id,donor.GetString()!));continue;}
            var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page&&x.Version==173);
            var g=new AdGraph(this,sdf);var rows=ReadLogic(p,g);var r=rows.Single(x=>x.Id==id);
            var values=e.GetProperty("values");Need(values.ValueKind==JsonValueKind.Object,"Expected atom map");var indices=new HashSet<int>();
            Need(values.EnumerateObject().Any(),"Empty atom map");
            var expected=r.Atoms.ToArray();
            foreach(var v in values.EnumerateObject()) {
                Need(int.TryParse(v.Name,NumberStyles.None,CultureInfo.InvariantCulture,out int i)&&indices.Add(i)&&i>=0&&i<r.Atoms.Count&&v.Name==i.ToString(CultureInfo.InvariantCulture),"Invalid atom index");
                var a=r.Atoms[i];int slot;uint word;
                if(a.Operator==0&&a.Type is 1 or 3 or 5){(slot,word)=PlanLogicLiteral(r,a,g,v.Value.GetDouble(),false);expected[i]=a with {Raw=word};}
                else if(r.Condition&&a.Type==0&&a.Operator is >=9 and <=14){(slot,word)=PlanLogicLiteral(r,a,g,v.Value.GetDouble(),true);expected[i]=a with {Operator=(int)word};}
                else {int reference=v.Value.GetInt32();ValidateLogicReference(p,g,rows,r,i,reference);slot=a.Offset+4;word=(uint)reference;expected[i]=a with {Raw=word,Reference=reference};}
                Write(g.Start+slot,word);
            }
            validateFixed.Add(check=>{
                var after=check.ReadLogicExpressions(sdf,page).Single(x=>x.Id==id);
                Need(after.Private&&after.Atoms.Count==expected.Length&&(!r.Pristine||after.Pristine),"Batch logic ownership/cache mismatch");
                for(int i=0;i<expected.Length;i++){
                    var a=expected[i];var b=after.Atoms[i];
                    Need(a.Offset==b.Offset&&a.Type==b.Type&&a.Arity==b.Arity&&a.Raw==b.Raw&&a.Operator==b.Operator&&a.Reference==b.Reference&&(b.Type!=10||b.Operator!=1||b.Function!=null),"Batch logic reparse mismatch");
                }
            });
        }
        foreach(var (key,e) in nav) {
            Fields(e,"sdf","page","button","destination","kind","record","index");int sdf=Num(e,"sdf"),page=Num(e,"page"),dest=Num(e,"destination");
            if(e.TryGetProperty("kind",out var kind)){Need(kind.GetString()=="call"&&!e.TryGetProperty("button",out _),"Invalid conditional navigation");string id=Str(e,"record");int i=Num(e,"index");Need(key==$"{sdf}:{page}:call:{id}:{i}","Conditional identity mismatch");Merge(CompileConditionalPageLink(sdf,page,id,i,dest));}
            else {Need(!e.TryGetProperty("record",out _)&&!e.TryGetProperty("index",out _),"Invalid button navigation");int b=Num(e,"button");Need(key==$"{sdf}:{page}:{b}","Button identity mismatch");var link=ReadDirectPageLinks(sdf,page).Single(x=>x.Button==b);Merge(CompileLegacyDirectPageLink(sdf,page,b,link.Name,dest));}
        }
        // Group by curve on the original snapshot. Coordinated frame moves are
        // checked against the final ordering, never intermediate key positions.
        foreach(var e in keys)Fields(e,"sdf","page","id","index","frame","value","tcb");
        var curveSlots=new HashSet<int>();
        foreach(var group in keys.GroupBy(e=>(Sdf:Num(e,"sdf"),Page:Num(e,"page"),Id:Str(e,"id")))){
            var (sdf,page,id)=group.Key;var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page&&x.Version==173);
            var g=new AdGraph(this,sdf);var curve=ReadCurves(p,g,true).Single(x=>x.Id==id);
            var expected=curve.Keys.ToArray();var seen=new HashSet<int>();var parameters=new Dictionary<int,uint[]>();
            foreach(var k in expected)foreach(int delta in new[]{12,24,28,32,36})Need(curveSlots.Add(g.Start+k.Offset+delta),"Overlapping keyframe field ownership");
            foreach(var e in group){
                int index=Num(e,"index");Need(index>=0&&index<expected.Length&&seen.Add(index),"Invalid or duplicate keyframe edit");
                var old=curve.Keys[index];bool frame=e.TryGetProperty("frame",out var f),value=e.TryGetProperty("value",out var v),tcb=e.TryGetProperty("tcb",out var t);Need(frame||value||tcb,"Empty keyframe edit");
                if(frame){float n=f.GetSingle();Need(float.IsFinite(n)&&n>=Math.Min(curve.First,curve.Last)&&n<=Math.Max(curve.First,curve.Last),"Frame outside authored scene");expected[index]=expected[index] with {Frame=n};Write(g.Start+old.Offset+12,unchecked((uint)BitConverter.SingleToInt32Bits(n)));}
                if(value){double n=v.GetDouble();Need(double.IsFinite(n)&&(curve.Channel==58?n>=0&&n<=1:Math.Abs(n)<=32),"Key value outside safe channel range");float fv=(float)n;expected[index]=expected[index] with {Value=fv};Write(g.Start+old.Offset+24,unchecked((uint)BitConverter.SingleToInt32Bits(fv)));}
                if(tcb){Need(t.ValueKind==JsonValueKind.Array&&t.GetArrayLength()==3&&old.Shape==0,"TCB shape or extent");var a=t.EnumerateArray().Select(x=>x.GetDouble()).ToArray();Need(a.All(x=>double.IsFinite(x)&&Math.Abs(x)<=1),"TCB range");var words=a.Select(x=>unchecked((uint)BitConverter.SingleToInt32Bits((float)x))).ToArray();parameters.Add(index,words);for(int j=0;j<3;j++)Write(g.Start+old.Offset+28+j*4,words[j]);}
            }
            for(int i=1;i<expected.Length;i++)Need(expected[i].Frame>expected[i-1].Frame,"Keyframes must be strictly ordered");
            validateFixed.Add(check=>{
                var cg=new AdGraph(check,sdf);var after=check.ReadCurves(check.Pages.Single(x=>x.Sdf==sdf&&x.Offset==page),cg,true).Single(x=>x.Id==id);
                Need(after.Keys.SequenceEqual(expected),"Batch animation reparse mismatch");
                foreach(var k in expected){for(int j=0;j<4;j++){
                    uint word=j<3&&parameters.TryGetValue(k.Index,out var words)?words[j]:g.Word(k.Offset+28+j*4);
                    Need(cg.Word(k.Offset+28+j*4)==word,"Batch TCB reparse mismatch");
                }}
            });
        }
        if(validateFixed.Count>0){var fixedCandidate=Parse(output);foreach(var validate in validateFixed)validate(fixedCandidate);}
        if(structural){
            Fields(st,"pid","object","name","options");var pid=st.GetProperty("pid");Fields(pid,"sdf","page");int sdf=Num(pid,"sdf"),page=Num(pid,"page"),obj=Num(st,"object");string name=Str(st,"name");var options=st.GetProperty("options");string op=Str(options,"op");
            Need(Pages.Any(p=>p.Sdf==sdf&&p.Offset==page&&p.Objects.Any(o=>o.Offset==obj&&o.Name==name)),"Structural source identity mismatch");
            if(op=="delete"){Need(!layout.Any(r=>r.Key==$"{sdf}:{page}:{obj}"),"Cannot edit and remove the same object");Need(journalButtonProofName==null||name!="Text."+journalButtonProofName,"Cannot delete registered proof root");}
            // Fixed writes are compiled and checked against the current authenticated snapshot.
            // Only that locally produced intermediate is allowed into the repacker.
            var intermediate=occupied.Count==0?this:Parse(output);if(occupied.Count>0){intermediate.journalVerified=true;intermediate.journalButtonProofName=journalButtonProofName;}
            byte[] rebuilt;
            switch(op){case "text":Fields(options,"op","text");rebuilt=intermediate.CompileStoredText(sdf,page,obj,name,Str(options,"text"));break;
                case "clone":Fields(options,"op","name","x","y","resource");rebuilt=intermediate.CompileSpriteStructure(sdf,page,obj,name,true,Str(options,"name"),options.GetProperty("x").GetSingle(),options.GetProperty("y").GetSingle(),options.TryGetProperty("resource",out var donor)?donor.GetInt32():null);break;
                case "forkResource":Fields(options,"op","name");rebuilt=intermediate.CompileResourceFork(sdf,page,obj,name,Str(options,"name"));break;
                case "cloneGroupV710":Fields(options,"op","name","x","y");rebuilt=intermediate.CompileStructuralDuplicationV710(sdf,page,obj,name,Str(options,"name"),options.GetProperty("x").GetSingle(),options.GetProperty("y").GetSingle());break;
                case "cloneGroup":Fields(options,"op","name","x","y");rebuilt=intermediate.CompileGroupDuplicate(sdf,page,obj,name,Str(options,"name"),options.GetProperty("x").GetSingle(),options.GetProperty("y").GetSingle());break;
                case "cloneChild":Fields(options,"op","name","x","y");rebuilt=intermediate.CompileChildSpriteDuplicate(sdf,page,obj,name,Str(options,"name"),options.GetProperty("x").GetSingle(),options.GetProperty("y").GetSingle());break;
                case "delete":Fields(options,"op");rebuilt=intermediate.CompileSpriteStructure(sdf,page,obj,name,false);break;
                case "deleteHierarchy":Fields(options,"op");Need(occupied.Count==0,"Use an atomic sequence for edits and hierarchy deletion");rebuilt=intermediate.CompileHierarchyDelete(sdf,page,obj,name);break;
                case "reorderHierarchyV760":Fields(options,"op","index");Need(occupied.Count==0,"Use an atomic sequence for edits and hierarchy reordering");rebuilt=intermediate.CompileHierarchyReorderV760(sdf,page,obj,name,Num(options,"index"));break;
                case "reorderDrawV980":Fields(options,"op","index");Need(occupied.Count==0,"Use an atomic sequence for edits and draw reordering");rebuilt=intermediate.CompileVisualDrawOrder(sdf,page,obj,name,Num(options,"index"));break;
                case "reparentV763":Fields(options,"op","parent","index");Need(occupied.Count==0,"Use an atomic sequence for edits and reparenting");rebuilt=intermediate.CompileHierarchyReparentV763(sdf,page,obj,name,Num(options,"parent"),Num(options,"index"));break;
                case "reparentGroupV762":Fields(options,"op","parent","index");Need(occupied.Count==0,"Use an atomic sequence for edits and reparenting");rebuilt=intermediate.CompileHierarchyReparentV762(sdf,page,obj,name,Num(options,"parent"),Num(options,"index"));break;
                case "reparentLeafV761":Fields(options,"op","parent","index");Need(occupied.Count==0,"Use an atomic sequence for edits and reparenting");rebuilt=intermediate.CompileHierarchyReparentV761(sdf,page,obj,name,Num(options,"parent"),Num(options,"index"));break;
                case "moveHierarchy":Fields(options,"op","parent","index");Need(occupied.Count==0,"Use an atomic sequence for edits and hierarchy movement");rebuilt=intermediate.CompileHierarchyMove(sdf,page,obj,name,options.GetProperty("parent").ValueKind==JsonValueKind.Null?null:Num(options,"parent"),Num(options,"index"));break;
                default:throw new NotSupportedException("Unsupported structural operation");}
            var after=Parse(rebuilt);Need(after.Blocks.Count==Blocks.Count&&after.Pages.Count==Pages.Count,"Structural document count mismatch");
            foreach(int w in occupied){int bi=Blocks.FindIndex(b=>w>=b.Sdf+20&&w<=b.Sdf+20+I(b.Sdf+16)-4);Need(bi>=0,"Fixed write outside known SDF");int at=checked(after.Blocks[bi].Sdf+w-Blocks[bi].Sdf);Need(ReadWord(rebuilt,at)==ReadWord(output,w),"Structural transaction overwrote fixed edit");}return rebuilt;
        }
        Need(occupied.Count>0,"Empty transaction");var check=Parse(output);Need(check.Pages.Count==Pages.Count&&check.Blocks.Count==Blocks.Count,"Merged fixed transaction reparse mismatch");return output;
    }
}
