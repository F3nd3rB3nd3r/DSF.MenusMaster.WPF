using System.Text.Json;

namespace DSF.MenusMaster.Core;

public sealed partial class Package {
    public const int AtomicSequenceLimit=16;
    private const int AtomicJournalOperationLimit=64;

    // Sequence rows are existing compiler steps or explicitly typed named steps.
    // Never expose or authenticate caller-provided intermediate bytes. Nested sequences
    // and the original-only Settings proof are intentionally excluded.
    internal static JsonElement[] AtomicRows(JsonElement step){
        Fields(step,"sequence");var rows=step.GetProperty("sequence");
        Need(rows.ValueKind==JsonValueKind.Array&&rows.GetArrayLength() is >=1 and <=AtomicSequenceLimit,"Atomic sequence operation limit");
        var result=rows.EnumerateArray().ToArray();
        foreach(var row in result){Need(row.ValueKind==JsonValueKind.Object&&!row.TryGetProperty("sequence",out _)&&!row.TryGetProperty("buttonProof",out _),"Nested sequence or proof not supported");if(row.TryGetProperty("named",out _))Fields(row,"named");}
        return result;
    }
    private static int JournalOperationCount(JsonElement step)=>step.TryGetProperty("sequence",out _)?AtomicRows(step).Length:1;
    private static JsonElement EncodeStep(object step)=>JsonSerializer.SerializeToElement(step);
    private byte[] CompileAtomicSequence(JsonElement step,Package original){
        var rows=AtomicRows(step);var current=this;byte[]? bytes=null;
        for(int i=0;i<rows.Length;i++){
            try{
                var resolved=rows[i].TryGetProperty("named",out var named)?current.ResolveNamedAtomicStep(named):rows[i];
                bytes=current.CompileJournalStep(resolved,original);var next=Parse(bytes);
                Need(next.Sha256!=current.Sha256,"Atomic operation made no change");
                // Only explicit page-creation operations may append one page to their SDF.
                bool creates=resolved.TryGetProperty("blankPage",out var create)||resolved.TryGetProperty("duplicatePageV501",out create)||resolved.TryGetProperty("duplicatePageV502",out create)||resolved.TryGetProperty("duplicatePageV510",out create);int createSdf=creates?Num(create,"sdf"):-1;
                bool removes=resolved.TryGetProperty("removeAddedPageV991",out var remove);
                int removeSdf=removes?Num(remove,"sdf"):-1,removedPage=removes?Num(remove,"page"):-1;
                Need(next.Blocks.Count==current.Blocks.Count&&next.Pages.Count==current.Pages.Count+(creates?1:0)-(removes?1:0),"Atomic operation changed document inventory");
                for(int b=0;b<current.Blocks.Count;b++){
                    var old=current.Blocks[b];var now=next.Blocks[b];bool adds=creates&&old.Sdf==createSdf;
                    bool deletes=removes&&old.Sdf==removeSdf;
                    Need(old.Version==now.Version&&now.Pages==old.Pages+(adds?1:0)-(deletes?1:0),"Atomic operation changed SDF identity");
                    var previousPages=current.Pages.Where(p=>p.Sdf==old.Sdf&&!(deletes&&p.Offset==removedPage)).Select(p=>(p.Offset,p.Name,p.Version)).ToArray();var nextPages=next.Pages.Where(p=>p.Sdf==now.Sdf).Select(p=>(p.Offset,p.Name,p.Version)).ToArray();
                    Need(previousPages.SequenceEqual(nextPages.Take(previousPages.Length))&&(!adds||nextPages[^1].Name==Str(create,"name")),"Atomic operation changed page identity");
                }
                next.journalVerified=true;next.journalButtonProofName=current.journalButtonProofName;current=next;
            }catch(Exception e) when(e is InvalidDataException or InvalidOperationException or NotSupportedException or ArgumentException or KeyNotFoundException or OverflowException or FormatException or JsonException){
                throw new InvalidDataException($"Atomic operation {i+1}/{rows.Length} rejected: {e.Message}",e);
            }
        }
        Need(current.Sha256!=Sha256,"Atomic sequence made no net change");return bytes!;
    }

    // Named operations resolve only documented semantic fields, not arbitrary JSON
    // paths or user-defined binary addresses. Block ordinal is zero based and refers
    // to Package.Blocks order. Names must be unique (including case variants).
    private JsonElement ResolveNamedAtomicStep(JsonElement e){
        Need(e.ValueKind==JsonValueKind.Object,"Expected named operation");
        int block=Num(e,"block");string pageName=Str(e,"page"),op=Str(e,"op");
        Need(block>=0&&block<Blocks.Count&&Blocks[block].Version==173,"Named operation requires SDF 173 block ordinal");
        int sdf=Blocks[block].Sdf;
        Page FindPage(string name){var matches=Pages.Where(p=>p.Sdf==sdf&&p.Version==173&&string.Equals(p.Name,name,StringComparison.OrdinalIgnoreCase)).Take(2).ToArray();Need(matches.Length==1&&matches[0].Name==name,"Missing or ambiguous exact page name: "+name);return matches[0];}
        var p=FindPage(pageName);int page=p.Offset;
        MenuObject FindObject(string name){var matches=p.Objects.Where(o=>string.Equals(o.Name,name,StringComparison.OrdinalIgnoreCase)).Take(2).ToArray();Need(matches.Length==1&&matches[0].Name==name,"Missing or ambiguous exact object name: "+name);return matches[0];}
        int FindButton(string name,Page? owner=null){var g=new AdGraph(this,sdf);var matches=RegisteredButtons(owner??p,g).Select(r=>(r.Button,Name:g.Name(RequiredPtr(g,r.Button+4)))).Where(r=>string.Equals(r.Name,name,StringComparison.OrdinalIgnoreCase)).Take(2).ToArray();Need(matches.Length==1&&matches[0].Name==name,"Missing or ambiguous exact button name: "+name);return matches[0].Button;}
        JsonElement Structural(MenuObject o,object options)=>EncodeStep(new{structural=new{pid=new{sdf,page},@object=o.Offset,name=o.Name,options}});
        void Allow(params string[] fields)=>Fields(e,new[]{"block","page","op"}.Concat(fields).ToArray());
        switch(op){
            case "crossPackageTransferV550": case "crossPackageMergeV552": {
                Allow("donorPath","donorSha","sourceSdf","sourcePage","object","name","newName");
                return EncodeStep(new Dictionary<string,object>{{op,new{donorPath=Str(e,"donorPath"),donorSha=Str(e,"donorSha"),
                    sourceSdf=Num(e,"sourceSdf"),sourcePage=Num(e,"sourcePage"),@object=Num(e,"object"),name=Str(e,"name"),
                    destinationSdf=sdf,destinationPage=page,newName=Str(e,"newName")}}});
            }
            case "duplicatePageV501": Allow("shell","name");return EncodeStep(new{duplicatePageV501=new{sdf,page,shell=FindPage(Str(e,"shell")).Offset,name=Str(e,"name")}});
            case "duplicatePageV502": Allow("shell","name");return EncodeStep(new{duplicatePageV502=new{sdf,page,shell=FindPage(Str(e,"shell")).Offset,name=Str(e,"name")}});
            case "meshForkEditV541": {Allow("object","resourceName","vertices","states");var o=FindObject(Str(e,"object"));return EncodeStep(new{meshForkEditV541=new{sdf,page,@object=o.Offset,name=o.Name,resourceName=Str(e,"resourceName"),vertices=e.GetProperty("vertices"),states=e.GetProperty("states")}});}
            case "meshResourceForkV540": {Allow("object","resourceName");var o=FindObject(Str(e,"object"));return EncodeStep(new{meshResourceForkV540=new{sdf,page,@object=o.Offset,name=o.Name,resourceName=Str(e,"resourceName")}});}
            case "textureImportV530": {Allow("object","resourceName","ddsBase64");var o=FindObject(Str(e,"object"));return EncodeStep(new{textureImportV530=new{sdf,page,@object=o.Offset,name=o.Name,resourceName=Str(e,"resourceName"),ddsBase64=Str(e,"ddsBase64")}});}
            case "crossSdfTransferV520": {Allow("object","name","destinationBlock","destination");var o=FindObject(Str(e,"object"));int db=Num(e,"destinationBlock");Need(db>=0&&db<Blocks.Count&&db!=block&&Blocks[db].Version==173,"Invalid destination block");int destinationSdf=Blocks[db].Sdf;var targets=Pages.Where(t=>t.Sdf==destinationSdf&&t.Version==173&&string.Equals(t.Name,Str(e,"destination"),StringComparison.OrdinalIgnoreCase)).Take(2).ToArray();Need(targets.Length==1&&targets[0].Name==Str(e,"destination"),"Missing or ambiguous destination page");return EncodeStep(new{crossSdfTransferV520=new{sourceSdf=sdf,sourcePage=page,@object=o.Offset,name=o.Name,destinationSdf,destinationPage=targets[0].Offset,newName=Str(e,"name")}});}
            case "duplicatePageV510": Allow("shell","name");return EncodeStep(new{duplicatePageV510=new{sdf,page,shell=FindPage(Str(e,"shell")).Offset,name=Str(e,"name")}});
            case "animatedSubtreeV560": {Allow("object","name","destination");var o=FindObject(Str(e,"object"));return EncodeStep(new{animatedSubtreeV560=new{sdf,page,@object=o.Offset,name=o.Name,destination=FindPage(Str(e,"destination")).Offset,newName=Str(e,"name")}});}
            case "nativeSubtreeTransferV501": {Allow("object","name","destination");var o=FindObject(Str(e,"object"));return EncodeStep(new{nativeSubtreeTransferV501=new{sdf,page,@object=o.Offset,name=o.Name,destination=FindPage(Str(e,"destination")).Offset,newName=Str(e,"name")}});}
            case "blankPage":
                Allow("name");return EncodeStep(new{blankPage=new{sdf,page,name=Str(e,"name")}});
            case "placeVisualV491": case "placeVisualV492": case "placeVisualV500": {
                Allow("kind","sourcePage","sourceObject","name","x","y","text","destination","sound","feedbackOffset");
                var src=FindPage(Str(e,"sourcePage"));string sourceName=Str(e,"sourceObject"),kind=Str(e,"kind");
                var styles=src.Objects.Where(o=>string.Equals(o.Name,sourceName,StringComparison.OrdinalIgnoreCase)).Take(2).ToArray();Need(styles.Length==1&&styles[0].Name==sourceName&&styles[0].Class==WorkspaceVisualToolbox.ClassFor(kind),"Missing or ambiguous toolbox style");
                int destination=e.TryGetProperty("destination",out var dest)?FindPage(dest.GetString()??throw new InvalidDataException("Invalid destination name")).Offset:-1;
                string? text=e.TryGetProperty("text",out var label)?label.GetString():null;
                return EncodeStep(new Dictionary<string,object>{{op,new{sdf,page,kind,sourcePage=src.Offset,sourceObject=styles[0].Offset,sourceName,name=Str(e,"name"),x=e.GetProperty("x"),y=e.GetProperty("y"),text,destination,list=-1,sound=e.TryGetProperty("sound",out var sound)&&sound.GetBoolean(),feedbackOffset=e.TryGetProperty("feedbackOffset",out var feedback)?feedback.GetSingle():0f}}});
            }
            case "privateSpriteAppearanceV500": {
                Allow("object","resourceName","sourcePage","sourceObject","uv");var o=FindObject(Str(e,"object"));var src=FindPage(Str(e,"sourcePage"));string sourceName=Str(e,"sourceObject");var donors=src.Objects.Where(o=>string.Equals(o.Name,sourceName,StringComparison.OrdinalIgnoreCase)).Take(2).ToArray();Need(donors.Length==1&&donors[0].Name==sourceName&&donors[0].Class=="CObjectSprite","Missing or ambiguous source sprite");return EncodeStep(new{privateSpriteAppearanceV500=new{sdf,page,@object=o.Offset,name=o.Name,resourceName=Str(e,"resourceName"),sourcePage=src.Offset,sourceObject=donors[0].Offset,sourceName,uv=e.GetProperty("uv")}});
            }
            case "copyToPage": {
                Allow("object","name","destination");var o=FindObject(Str(e,"object"));return EncodeStep(new{copyToPage=new{sdf,page,@object=o.Offset,name=o.Name,destination=FindPage(Str(e,"destination")).Offset,newName=Str(e,"name")}});
            }
            case "cloneGroupV710":case "cloneGroup":case "cloneChild":case "clone":
                Allow("object","name","x","y");return Structural(FindObject(Str(e,"object")),new{op,name=Str(e,"name"),x=e.GetProperty("x"),y=e.GetProperty("y")});
            case "delete":case "deleteHierarchy":
                Allow("object");return Structural(FindObject(Str(e,"object")),new{op});
            case "reorderHierarchyV760": case "reorderDrawV980":
                Allow("object","index");return Structural(FindObject(Str(e,"object")),new{op,index=Num(e,"index")});
            case "reparentV763":case "reparentGroupV762":case "reparentLeafV761":
                Allow("object","parent","index");return Structural(FindObject(Str(e,"object")),new{op,parent=FindObject(Str(e,"parent")).Offset,index=Num(e,"index")});
            case "moveHierarchy": {
                Allow("object","parent","index");var parent=e.GetProperty("parent");int? target=parent.ValueKind==JsonValueKind.Null?null:FindObject(parent.GetString()??throw new InvalidDataException("Invalid parent name")).Offset;return Structural(FindObject(Str(e,"object")),new{op,parent=target,index=Num(e,"index")});
            }
            case "forkResource":
                Allow("object","name");return Structural(FindObject(Str(e,"object")),new{op,name=Str(e,"name")});
            case "text":
                Allow("object","text");return Structural(FindObject(Str(e,"object")),new{op,text=Str(e,"text")});
            case "layout": {
                Allow("object","position","scale","scene185");var o=FindObject(Str(e,"object"));var row=new Dictionary<string,object>{{"sdf",sdf},{"page",page},{"object",o.Offset},{"name",o.Name}};
                foreach(string key in new[]{"position","scale","scene185"})if(e.TryGetProperty(key,out var v))row.Add(key,v);
                return EncodeStep(new{layout=new[]{new object[]{$"{sdf}:{page}:{o.Offset}",row}}});
            }
            case "spriteUv": {
                Allow("object","uv");var o=FindObject(Str(e,"object"));var resources=ReadSpriteResources(sdf,page).Where(r=>r.Users.Any(u=>u.Page==page&&u.Object==o.Offset)).Take(2).ToArray();Need(resources.Length==1,"Missing or ambiguous bound sprite resource");return EncodeStep(new{spriteUv=new{sdf,page,resource=resources[0].Resource,uv=e.GetProperty("uv")}});
            }
            case "spriteHighlightIdleV950": {
                Allow("object");var o=FindObject(Str(e,"object"));return EncodeStep(new{spriteHighlightIdleV950=new{sdf,page,@object=o.Offset,name=o.Name}});
            }
            case "buttonHighlightPulseV951": {
                Allow("button","object");string name=Str(e,"button");var o=FindObject(Str(e,"object"));
                return EncodeStep(new{buttonHighlightPulseV951=new{sdf,page,button=FindButton(name),buttonName=name,@object=o.Offset,name=o.Name}});
            }
            case "transform2D": {
                Allow("object","rotation","anchor","propagate");var o=FindObject(Str(e,"object"));var row=new Dictionary<string,object>{{"sdf",sdf},{"page",page},{"object",o.Offset},{"name",o.Name}};
                foreach(string key in new[]{"rotation","anchor","propagate"})if(e.TryGetProperty(key,out var v))row.Add(key,v);
                return EncodeStep(new{transform2D=row});
            }
            case "firstNavigationButton": {
                Allow("donorPage","donor","visual","name","destination");var dp=FindPage(Str(e,"donorPage"));var visual=FindObject(Str(e,"visual"));return EncodeStep(new{firstNavigationButton=new{sdf,page,donorPage=dp.Offset,donor=FindButton(Str(e,"donor"),dp),visual=visual.Offset,visualName=visual.Name,name=Str(e,"name"),destination=FindPage(Str(e,"destination")).Offset}});
            }
            case "bindButtonAnimationV482": {Allow("button","action","sceneName");string name=Str(e,"button");return EncodeStep(new{bindButtonAnimationV482=new{sdf,page,button=FindButton(name),buttonName=name,action=Num(e,"action"),sceneName=Str(e,"sceneName")}});}
            case "authorFloatChannelV481": {Allow("sceneName","object","channel","keys","convertConstant");var o=FindObject(Str(e,"object"));return EncodeStep(new{authorFloatChannelV481=new{sdf,page,sceneName=Str(e,"sceneName"),@object=o.Offset,objectName=o.Name,channel=Num(e,"channel"),keys=e.GetProperty("keys"),convertConstant=e.GetProperty("convertConstant").GetBoolean()}});}
            case "createFloatChannelV480": {Allow("sceneName","object","channel","firstValue","lastValue");var o=FindObject(Str(e,"object"));return EncodeStep(new{createFloatChannelV480=new{sdf,page,sceneName=Str(e,"sceneName"),@object=o.Offset,objectName=o.Name,channel=Num(e,"channel"),firstValue=e.GetProperty("firstValue"),lastValue=e.GetProperty("lastValue")}});}
            case "createSceneV480": Allow("name","first","last");return EncodeStep(new{createSceneV480=new{sdf,page,name=Str(e,"name"),first=e.GetProperty("first"),last=e.GetProperty("last")}});
            case "nativeControlV476": {
                Allow("kind","visual","name","destination","sound");var visual=FindObject(Str(e,"visual"));string kind=Str(e,"kind");int destination=e.TryGetProperty("destination",out _)?FindPage(Str(e,"destination")).Offset:-1;return EncodeStep(new{nativeControlV476=new{sdf,page,kind,visual=visual.Offset,visualName=visual.Name,name=Str(e,"name"),destination,list=-1,sound=e.TryGetProperty("sound",out var nativeSound)&&nativeSound.GetBoolean()}});
            }
            case "firstGeneralControl": {
                Allow("donorPage","donor","visual","name");var dp=FindPage(Str(e,"donorPage"));var visual=FindObject(Str(e,"visual"));return EncodeStep(new{firstGeneralControl=new{sdf,page,donorPage=dp.Offset,donor=FindButton(Str(e,"donor"),dp),visual=visual.Offset,visualName=visual.Name,name=Str(e,"name")}});
            }
            case "generalControl": {
                Allow("donor","visual","name");var visual=FindObject(Str(e,"visual"));return EncodeStep(new{generalControl=new{sdf,page,donor=FindButton(Str(e,"donor")),visual=visual.Offset,visualName=visual.Name,name=Str(e,"name")}});
            }
            case "navigationButton": {
                Allow("donor","visual","name","destination");var visual=FindObject(Str(e,"visual"));return EncodeStep(new{navigationButton=new{sdf,page,donor=FindButton(Str(e,"donor")),visual=visual.Offset,visualName=visual.Name,name=Str(e,"name"),destination=FindPage(Str(e,"destination")).Offset}});
            }
            case "retargetNavigation":
                Allow("button","destination");return EncodeStep(new{retargetNavigation=new{sdf,page,button=FindButton(Str(e,"button")),destination=FindPage(Str(e,"destination")).Offset}});
            case "createMenuInteger": Allow("name","initial");return EncodeStep(new{createMenuInteger=new{sdf,page,name=Str(e,"name"),initial=Num(e,"initial")}});
            case "setNamedIntegerCondition": Allow("name","variable","literal","comparison");return EncodeStep(new{setNamedIntegerCondition=new{sdf,page,name=Str(e,"name"),variable=Str(e,"variable"),literal=Num(e,"literal"),comparison=Num(e,"comparison")}});
            case "appendIntegerAssignment": Allow("name","variable","value");return EncodeStep(new{appendIntegerAssignment=new{sdf,page,name=Str(e,"name"),variable=Str(e,"variable"),value=Num(e,"value")}});
            case "setIntegerExpressionCondition": Allow("name","clauses","join");return EncodeStep(new{setIntegerExpressionCondition=new{sdf,page,name=Str(e,"name"),clauses=e.GetProperty("clauses"),join=Num(e,"join")}});
            case "branchIntegerExpression": Allow("name","clauses","join","trueCount");return EncodeStep(new{branchIntegerExpression=new{sdf,page,name=Str(e,"name"),clauses=e.GetProperty("clauses"),join=Num(e,"join"),trueCount=Num(e,"trueCount")}});
            case "branchNamedInteger": Allow("name","variable","literal","comparison","trueCount");return EncodeStep(new{branchNamedInteger=new{sdf,page,name=Str(e,"name"),variable=Str(e,"variable"),literal=Num(e,"literal"),comparison=Num(e,"comparison"),trueCount=Num(e,"trueCount")}});
            case "branchLocalAction": {
                Allow("name","donor","literal","comparison","trueCount");var matches=ReadLocalConditionTemplates(sdf,page).Where(a=>string.Equals(a.Name,Str(e,"donor"),StringComparison.OrdinalIgnoreCase)).ToArray();Need(matches.Length==1&&matches[0].Name==Str(e,"donor"),"Missing or ambiguous same-page condition template");return EncodeStep(new{branchLocalAction=new{sdf,page,name=Str(e,"name"),donor=matches[0].Action,literal=Num(e,"literal"),comparison=Num(e,"comparison"),trueCount=Num(e,"trueCount")}});
            }
            case "setLocalCondition": {
                Allow("name","donor","literal","comparison");var matches=ReadLocalConditionTemplates(sdf,page).Where(a=>string.Equals(a.Name,Str(e,"donor"),StringComparison.OrdinalIgnoreCase)).ToArray();Need(matches.Length==1&&matches[0].Name==Str(e,"donor"),"Missing or ambiguous same-page condition template");return EncodeStep(new{setLocalCondition=new{sdf,page,name=Str(e,"name"),donor=matches[0].Action,literal=Num(e,"literal"),comparison=Num(e,"comparison")}});
            }
            case "createLocalAction": {
                Allow("name","templatePage","template","donorPage","donor","arguments");var tp=FindPage(Str(e,"templatePage"));var matches=ReadManualActionTemplates(sdf,tp.Offset).Where(a=>string.Equals(a.Name,Str(e,"template"),StringComparison.OrdinalIgnoreCase)).ToArray();Need(matches.Length==1&&matches[0].Name==Str(e,"template"),"Missing or ambiguous manual template");return EncodeStep(new{createLocalAction=new{sdf,page,name=Str(e,"name"),templatePage=tp.Offset,template=matches[0].Offset,donorPage=FindPage(Str(e,"donorPage")).Offset,donor=Str(e,"donor"),arguments=e.GetProperty("arguments")}});
            }
            case "appendTypedLocalAction":
                Allow("name","donorPage","donor","arguments");return EncodeStep(new{appendTypedLocalAction=new{sdf,page,name=Str(e,"name"),donorPage=FindPage(Str(e,"donorPage")).Offset,donor=Str(e,"donor"),arguments=e.GetProperty("arguments")}});
            case "typedButtonEvent":
                Allow("button","eventId","donorPage","donor","arguments");return EncodeStep(new{typedButtonEvent=new{sdf,page,button=FindButton(Str(e,"button")),eventId=Num(e,"eventId"),donorPage=FindPage(Str(e,"donorPage")).Offset,donor=Str(e,"donor"),arguments=e.GetProperty("arguments")}});
            case "seedPageSoundEvent":
                Allow("button","eventId","donorPage","donor");return EncodeStep(new{seedPageSoundEvent=new{sdf,page,button=FindButton(Str(e,"button")),eventId=Num(e,"eventId"),donorPage=FindPage(Str(e,"donorPage")).Offset,donor=Str(e,"donor")}});
            case "seedButtonEvent":
                Allow("button","eventId","donor");return EncodeStep(new{seedButtonEvent=new{sdf,page,button=FindButton(Str(e,"button")),eventId=Num(e,"eventId"),donor=Str(e,"donor")}});
            case "appendButtonEvent": {
                Allow("button","eventId","donor");int button=FindButton(Str(e,"button")),id=Num(e,"eventId");Need(id is >=0 and <=13,"Invalid command event ID");var g=new AdGraph(this,sdf);
                var matches=GraphChain(g,g.Ptr(button+16),16,24).Where(q=>GraphKind(g,q)=="CbuttonParamCommand"&&g.Word(q+4)==9&&g.Word(q+8)==id&&g.Ptr(q+12)==button).Take(2).ToArray();Need(matches.Length==1,"Missing or ambiguous button command event");
                return EncodeStep(new{actionInsert=new{sdf,page,target=$"event:{matches[0]}",donor=Str(e,"donor")}});
            }
            default:throw new NotSupportedException("Unsupported named atomic operation: "+op);
        }
    }
}
