using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

if(args.Length==3&&(args[2]=="--legacy-batch-gap-only"||args[2]=="--legacy-batch-only")){LegacyBatchParityTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--workspace-transforms-only"){WorkspaceTransformsTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--private-mesh-edit-only"){PrivateMeshEditTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--mesh-fork-only"){MeshResourceForkTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--texture-import-only"){TextureImportTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--cross-package-transfer-only"){CrossPackageTransferTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--cross-sdf-transfer-only"){CrossSdfTransferTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--native-subtree-transfer-only"){NativeSubtreeTransferTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&(args[2]=="--page-logic-transfer-only"||args[2]=="--page-logic-transfer-replay-only")){PageLogicTransferTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]),args[2]=="--page-logic-transfer-replay-only");return 0;}
if(args.Length==3&&args[2]=="--animated-page-transfer-only"){AnimatedPageTransferTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--visual-resources-only"){VisualResourceAuthoringTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--multi-scene-placement-only"){MultiScenePlacementTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--canvas-placement-only"){CanvasPlacementTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--visual-toolbox-only"){VisualToolboxTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--animation-binding-only"){AnimationBindingTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]),false);AnimationBindingTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]),true);return 0;}
if(args.Length==3&&args[2]=="--general-float-channel-only"){GeneralFloatChannelTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]),false);GeneralFloatChannelTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]),true);return 0;}
if(args.Length==3&&args[2]=="--scene-creation-only"){SceneCreationTests.RunScenes(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));SceneCreationTests.RunChannels(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--native-control-only"){NativeControlFactoryTests.RunRegistration(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));NativeControlFactoryTests.RunMixedAndLegacy(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--general-control-only"){GeneralControlTests.RunRegistration(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));GeneralControlTests.RunDependent(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--logic-coverage-only"){LogicCoverageTests.RunExpressions(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));LogicCoverageTests.RunCycles(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--named-variable-only"){NamedVariableTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--conditional-action-only"){ConditionalActionTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));ConditionalBranchTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--local-action-only"){LocalActionTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--discrete-channel-v740-only"){DiscreteChannelV740Tests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--typed-animation-v730-only"){TypedAnimationValueV730Tests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--typed-callback-v720-only"){TypedCallbackV720Tests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--typed-event-only"){TypedEventTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--workspace-logic-only"){WorkspaceLogicTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--workspace-animation-only"){WorkspaceAnimationTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--workspace-authoring-only"){WorkspaceAuthoringTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--managed-workspace-parity-only"){ManagedWorkspaceParityTests.Run(Path.GetFullPath(args[0]));return 0;}
if(args.Length==3&&args[2]=="--managed-pending-only"){ManagedPendingEditsTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--legacy-splitscreen-only"){LegacySplitScreenParityTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--legacy-splitscreen-diagnostic-only"){LegacySplitScreenParityTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]),false);return 0;}
if(args.Length==3&&args[2]=="--legacy-inventory-only"){LegacyInventoryParityTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--managed-lifecycle-only"){ManagedLifecycleTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));ManagedLifecycleRequestTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--managed-browser-only"){ManagedBrowserTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--managed-browser-metadata-only"){ManagedBrowserTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]),false);return 0;}
if(args.Length==3&&args[2]=="--managed-action-only"){ManagedActionTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--managed-gui-deferred-packing-only"){ManagedGuiDeferredPackingTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--managed-gui-compiled-base-only"){ManagedGuiCompiledBaseTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--managed-gui-merge-only"){ManagedGuiMergeTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--structural-subtree-duplication-only"){SubtreeDuplicationTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--structural-resource-ownership-only"){ResourceOwnershipTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--structural-first-navigation-only"){FirstNavigationTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--structural-hierarchy-editing-only"){HierarchyEditingTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--structural-cross-page-animation-only"){CrossPageAnimationTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--structural-populated-page-copy-only"){PopulatedPageCopyTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--structural-page-creation-only"){PageStructureTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--structural-atomic-transaction-only"){AtomicTransactionTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--structural-registered-navigation-only"){RegisteredNavigationTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--structural-animation-duplication-only"){GroupAnimationDuplicationTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==4&&args[2]=="--ad-structural-eligibility"){StructuralDuplicationV710Tests.Audit(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]),Path.GetFullPath(args[3]));return 0;}
if(args.Length==3&&args[2]=="--structural-group-duplication-only"){GroupDuplicationTests.Extents(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));GroupDuplicationTests.Duplicate(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--structural-child-duplication-only"){ChildSpriteDuplicationTests.Hierarchy(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));ChildSpriteDuplicationTests.Duplication(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--structural-ownership-only"){StructuralOwnershipTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--managed-viewport-profiles-only"){ManagedViewportProfileTests.Run();return 0;}
if(args.Length==3&&args[2]=="--managed-gui-depth-viewport-only"){ManagedGuiDepthViewportTests.Run();return 0;}
if(args.Length==3&&args[2]=="--managed-gui-stencil-viewport-only"){ManagedGuiStencilViewportTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--managed-gui-mesh-viewport-only"){ManagedGuiMeshViewportTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--managed-gui-viewport-only"){ManagedGuiViewportTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--managed-gui-native-draw-only"){ManagedGuiNativeDrawTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--managed-gui-state-replay-only"){ManagedGuiStateReplayTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--managed-gui-material-only"){ManagedGuiMaterialTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--managed-material-only"){ManagedMaterialTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--managed-hdr-resolve-only"){ManagedHdrResolveTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--managed-hdr-full-only"){ManagedHdrFullTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--managed-hdr-bloom-only"){ManagedHdrBloomTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--managed-hdr-chain-only"){ManagedHdrChainTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--managed-hdr-native-only"){ManagedHdrNativeTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--managed-hdr-lab-only"){ManagedHdrLabTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--managed-stencil-only"){ManagedStencilTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--managed-shader-pass-only"){ManagedShaderPassTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--managed-transform-only"){ManagedTransformAuthoringTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--managed-visual-layout-only"){ManagedVisualLayoutTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--managed-inspector-only"){ManagedInspectorTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--managed-authoring-only"){ManagedJournalAuthoringTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==2&&args[0]=="--source-contract"){ManagedBuildContract.CheckSource(Path.GetFullPath(args[1]));return 0;}
if(args.Length==2&&args[0]=="--managed-publish-contract"){ManagedBuildContract.CheckPublished(Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--managed-build-contract"){ManagedBuildContract.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--managed-timing-only"){ManagedTimingTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--managed-discovery-only"){ManagedDiscoveryTests.Run(Path.GetFullPath(args[0]));return 0;}
if(args.Length==3&&args[2]=="--journal-only"){ProjectJournalTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--button-proof-only"){RegisteredButtonTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--managed-render-only"){ManagedRenderTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--managed-scene-only"){ManagedSceneTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--managed-scene-metadata-only"){ManagedSceneTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]),false);return 0;}
if(args.Length==3&&args[2]=="--managed-scene-packets-only"){ManagedSceneTests.CheckPackets(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--managed-camera-only"){ManagedCameraTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--managed-camera-metadata-only"){ManagedCameraTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]),false);return 0;}
if(args.Length==3&&args[2]=="--structure-only"){ProjectJournalTests.RunStructure(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--legacy-edited-preview-only"){LegacyEditedPreviewTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--legacy-integration-parity-only"){
    var rr=Path.GetFullPath(args[0]);var rt=Path.GetFullPath(args[1]);var run=new NativeAcceptanceRun();
    run.Check("Legacy Main pose and host overlay",()=>LegacyIntegrationParityTests.MainPose(rr,rt));
    run.Check("Legacy headless compiler sequence",()=>LegacyIntegrationParityTests.HeadlessCompiler(rr,rt));
    run.Check("Legacy headless packet smoke",()=>LegacyIntegrationParityTests.HeadlessPackets(rr,rt));
    run.Check("Legacy dynamic sprite fixture",()=>LegacyIntegrationParityTests.DynamicSprite(rr,rt));
    run.Check("Legacy standalone button export",()=>LegacyIntegrationParityTests.ButtonExport(rr,rt));
    return run.Finish(null);
}
if(args.Length==3&&args[2]=="--legacy-final-parity-only"){
    var rr=Path.GetFullPath(args[0]);var rt=Path.GetFullPath(args[1]);var run=new NativeAcceptanceRun();
    run.Check("Legacy stored scene crosscheck",()=>LegacyFinalParityTests.StoredSceneCrosscheck(rr,rt));
    run.Check("Legacy action trace sequence",()=>LegacyFinalParityTests.ActionTrace(rr,rt));
    run.Check("Legacy combined material baseline",()=>LegacyFinalParityTests.MaterialPreview(rr,rt));
    run.Check("Legacy sprite shader descriptors",()=>LegacyFinalParityTests.SpriteDescriptors(rr,rt));
    return run.Finish(null);
}
if(args.Length==3&&args[2]=="--legacy-resource-only"){LegacyResourceParityTests.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length==3&&args[2]=="--legacy-sequences-only"){
    var rr=Path.GetFullPath(args[0]);var rt=Path.GetFullPath(args[1]);var run=new NativeAcceptanceRun();
    run.Check("Legacy action append sequence",()=>LegacySequenceParityTests.ActionSequence(rr,rt));
    run.Check("Legacy animation and mixed editing",()=>LegacySequenceParityTests.AnimationAndMixed(rr,rt));
    run.Check("Legacy structural key round trips",()=>LegacySequenceParityTests.StructuralKeys(rr,rt));
    run.Check("Legacy resource rejection and journals",()=>LegacySequenceParityTests.ResourceRejections(rr,rt));
    run.Check("Legacy SFX dependency packet invariance",()=>LegacySequenceParityTests.SfxDependency(rr,rt));
    run.Check("Legacy registered button preview geometry",()=>LegacyButtonPreviewTests.Run(rr,rt));
    return run.Finish(null);
}
if(args.Length==3&&args[2]=="--resource-preflight-only"){NativeAcceptanceRun.CheckResources(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));return 0;}
if(args.Length>=1&&args[0]=="--acceptance-list")args=new[]{".","."}.Concat(args).ToArray();
int Usage(){Console.Error.WriteLine("Usage: dotnet run --project Tests -- <resource-directory> <project-directory> [--ad-only] [--acceptance-report <json-path>] [--acceptance-group <exact name>]... | --acceptance-list [--ad-only]");return 2;}
if(args.Length<2)return Usage();
string? acceptanceReport=null;bool listAcceptance=false,adOnly=false;var selectedAcceptance=new List<string>();
for(int i=2;i<args.Length;i++){
    switch(args[i]){
        case "--acceptance-report" when acceptanceReport==null&&i+1<args.Length: acceptanceReport=args[++i];break;
        case "--acceptance-group" when i+1<args.Length: selectedAcceptance.Add(args[++i]);break;
        case "--ad-only" when !adOnly: adOnly=true;break;
        case "--acceptance-list" when !listAcceptance: listAcceptance=true;break;
        default:return Usage();
    }
}
if(listAcceptance&&(acceptanceReport!=null||selectedAcceptance.Count!=0))return Usage();
var resources=Path.GetFullPath(args[0]);var root=Path.GetFullPath(args[1]);
var acceptance=new NativeAcceptanceRun();
acceptance.Check("Required original resources",()=>NativeAcceptanceRun.CheckResources(resources,root,adOnly));
acceptance.Check("Source dependency contract",()=>ManagedBuildContract.CheckSource(root));
string Locate(string name){var p=Path.Combine(resources,name);if(File.Exists(p))return p;return Path.Combine(resources,Regex.Replace(name,@"\(\d+\)",""));}
void Need(bool c,string why){if(!c)throw new InvalidDataException(why);}
acceptance.Check("Aggregate package inventory",()=>{
using var report=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","headless-results.json")));
foreach(var r in report.RootElement.GetProperty("packages").EnumerateArray()) {
    var name=r.GetProperty("file").GetString()!;if(adOnly&&name=="GUI_SplitScreen(4).fchunk")continue;var file=Locate(name);var p=Package.Open(file);
    Need(p.Sha256==r.GetProperty("sha").GetString(),"Source hash: "+name);
    Need(p.Pages.Count==r.GetProperty("pages").GetInt32(),"Page count: "+name);
    Need(p.Pages.Sum(q=>q.Objects.Count)==r.GetProperty("objects").GetInt32(),"Object count: "+name);
    Need(p.Textures.Count==r.GetProperty("textures").GetInt32(),"Texture count: "+name);
    Need(p.Blocks.Count==r.GetProperty("blocks").GetInt32(),"Block count: "+name);
    Need(p.Pages.Sum(q=>q.Objects.Count(o=>o.PrivatePosition))==r.GetProperty("privatePositions").GetInt32(),"Private position count: "+name);
    // Historical reference aggregate inventory. Detailed geometry, scene and texture
    // checks are supplied separately by the frozen managed regression fixtures.
    Console.WriteLine($"PASS C# inventory parity {name} ({p.Pages.Count} pages)");
}
});
acceptance.Check("Detailed legacy inventory",()=>{
LegacyInventoryParityTests.Run(resources,root,adOnly);
});
acceptance.Check("SDF 171 strict packet parity",()=>{
LegacySplitScreenParityTests.Run(resources,root);
});
acceptance.Check("Legacy batch and journal parity",()=>{
LegacyBatchParityTests.Run(resources,root);
});
acceptance.Check("Full sprite resource inventory",()=>{
LegacyResourceParityTests.Run(resources,root);
});
acceptance.Check("Edited sprite preview parity",()=>LegacyEditedPreviewTests.Run(resources,root));
acceptance.Check("Base position and original shader extraction",()=>{
using var report=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","headless-results.json")));
var oracle=report.RootElement.GetProperty("nativeBasePositionOracle");var source=Package.Open(Locate(oracle.GetProperty("file").GetString()!));var xy=oracle.GetProperty("position").EnumerateArray().Select(x=>x.GetSingle()).ToArray();
var copy=source.CompileBasePosition(oracle.GetProperty("sdf").GetInt32(),oracle.GetProperty("page").GetInt32(),oracle.GetProperty("object").GetInt32(),oracle.GetProperty("name").GetString()!,xy[0],xy[1]);var sha=Convert.ToHexString(SHA256.HashData(copy)).ToLowerInvariant();Need(sha==oracle.GetProperty("sha").GetString(),"Native position compiler output parity");Console.WriteLine("PASS C# base position compiler byte parity "+sha);var shaderRows=source.ReadVerifiedFrontEndShaders();Need(shaderRows.Count==4&&shaderRows.Count(s=>s.Stage=="vertex")==2,"Shader extraction parity");foreach(var s in shaderRows)Console.WriteLine($"PASS original shader {s.EffectUid} {s.Stage} {s.Bytes} bytes {s.Sha256}");
var spriteFile=Locate("SfxSprite(5).fchunk");if(File.Exists(spriteFile)){var sp=Package.Open(spriteFile,true);var sprite=sp.ReadVerifiedSpriteShaders();Need(sprite.Count==4&&sprite.Count(s=>s.EffectUid=="be184b1a64000000")==2&&sprite.Count(s=>s.EffectUid=="f8a36b8864000000")==2,"Captured 2D and 3D pair extraction parity");foreach(var s in sprite)Console.WriteLine($"PASS captured sprite shader {s.EffectUid} {s.Stage} {s.Bytes} bytes {s.Sha256}");}else throw new FileNotFoundException("Required SfxSprite.fchunk missing");
var miscFile=Locate("SfxMisc(5).fchunk");if(File.Exists(miscFile)){var misc=Package.Open(miscFile,true);var ms=misc.ReadVerifiedMiscShaders();Need(ms.Count==34&&ms.Select(s=>s.EffectUid).Distinct().Count()==17,"Captured SfxMisc pair extraction parity");foreach(var s in ms)Console.WriteLine($"PASS SfxMisc captured shader {s.EffectUid} {s.Stage} {s.Bytes} bytes {s.Sha256}");}else throw new FileNotFoundException("Required SfxMisc.fchunk missing");
});
acceptance.Check("Fixed layout and navigation",()=>{
using var fixedReport=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","fixed-parity-oracle.json")));
foreach(var r in fixedReport.RootElement.GetProperty("inventory").EnumerateArray()){
    string file=r.GetProperty("file").GetString()!;var pkg=Package.Open(Locate(file));
    Need(pkg.Sha256==r.GetProperty("sha").GetString(),"Direct-link source hash "+file);
    var links=pkg.ReadAllDirectPageLinks();Need(links.Count==r.GetProperty("directLinks").GetInt32(),"Direct link count "+file);
    Need(links.Count(l=>l.Writable)==r.GetProperty("writable").GetInt32(),"Writable direct link count "+file);
    foreach(var test in fixedReport.RootElement.GetProperty("cases").EnumerateArray().Where(t=>t.GetProperty("file").GetString()==file)){
        int sdf=test.GetProperty("sdf").GetInt32(),page=test.GetProperty("page").GetInt32();string name=test.GetProperty("name").GetString()!;
        byte[] output;if(test.GetProperty("kind").GetString()=="navigation"){
            int button=test.GetProperty("button").GetInt32(),destination=test.GetProperty("destination").GetInt32();Need(pkg.ReadDirectPageLinks(sdf,page).Any(b=>b.Button==button&&b.Name==name),"Legacy navigation identity");
            // Historical fixed-oracle hashes deliberately exercise the old journal representation.
            output=pkg.AppendManagedJournal(JsonSerializer.Serialize(new{navigation=new[]{new object[]{$"{sdf}:{page}:{button}",new{sdf,page,button,destination}}}})).Bytes;
        }
        else{var scale=test.GetProperty("scale").EnumerateArray().Select(v=>v.GetSingle()).ToArray();output=pkg.CompileBaseScale(sdf,page,test.GetProperty("object").GetInt32(),name,scale[0],scale[1]);}
        var hash=Convert.ToHexString(SHA256.HashData(output)).ToLowerInvariant();Need(hash==test.GetProperty("sha").GetString(),"Fixed compiler byte parity "+file+"/"+name);Console.WriteLine($"PASS C# {test.GetProperty("kind").GetString()} binary parity {file}/{name}: {hash}");
    }
    Console.WriteLine($"PASS C# direct-link inventory {file}: {links.Count}");
}
});
acceptance.Check("Animation keys and inventory",()=>{
using var animationReport=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","keyframe-parity-oracle.json")));
foreach(var r in animationReport.RootElement.GetProperty("packages").EnumerateArray()){
    string file=r.GetProperty("file").GetString()!;var pkg=Package.Open(Locate(file));Need(pkg.Sha256==r.GetProperty("sourceSha").GetString(),"Animation source hash "+file);
    var curves=pkg.ReadAllAnimationCurves();Need(curves.Count==r.GetProperty("curves").GetInt32()&&curves.Sum(x=>x.Keys.Count)==r.GetProperty("keys").GetInt32(),"Animation inventory parity "+file);
    var t=r.GetProperty("test");var output=pkg.CompileAnimationKey(t.GetProperty("sdf").GetInt32(),t.GetProperty("page").GetInt32(),t.GetProperty("id").GetString()!,t.GetProperty("index").GetInt32(),t.GetProperty("frame").GetSingle(),t.GetProperty("value").GetSingle());var hash=Convert.ToHexString(SHA256.HashData(output)).ToLowerInvariant();Need(hash==t.GetProperty("sha").GetString(),"Animation compiler byte parity "+file);Console.WriteLine($"PASS C# animation inventory and compiler {file}: {curves.Count} curves {hash}");
}
});
acceptance.Check("Animation TCB",()=>{
using(var tcbReport=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","tcb-update.json")))){
    foreach(var r in tcbReport.RootElement.GetProperty("oracle").EnumerateArray()){
        string file=r.GetProperty("file").GetString()!;var pkg=Package.Open(Locate(file));Need(pkg.Sha256==r.GetProperty("sourceSha").GetString(),"TCB source hash");var t=r.GetProperty("tcb").EnumerateArray().Select(v=>v.GetSingle()).ToArray();var result=pkg.CompileAnimationTcb(r.GetProperty("sdf").GetInt32(),r.GetProperty("page").GetInt32(),r.GetProperty("id").GetString()!,r.GetProperty("index").GetInt32(),t[0],t[1],t[2]);var hash=Convert.ToHexString(SHA256.HashData(result)).ToLowerInvariant();Need(hash==r.GetProperty("expectedSha").GetString(),"TCB compiler parity");Console.WriteLine("PASS C# TCB compiler "+file+" "+hash);
    }
}
});
acceptance.Check("Animation key insertion/removal",()=>{
using(var keyStructureReport=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","key-structure-update.json")))){
    foreach(var r in keyStructureReport.RootElement.GetProperty("cases").EnumerateArray().Where(x=>x.TryGetProperty("file",out _))){
        string file=r.GetProperty("file").GetString()!;var pkg=Package.Open(Locate(file));Need(pkg.Sha256==r.GetProperty("source").GetString(),"Structural source hash");var t=r.GetProperty("insert");var result=pkg.CompileAnimationKeyStructure(t.GetProperty("sdf").GetInt32(),t.GetProperty("page").GetInt32(),t.GetProperty("id").GetString()!,t.GetProperty("index").GetInt32(),true,t.GetProperty("frame").GetSingle(),t.GetProperty("value").GetSingle());var hash=Convert.ToHexString(SHA256.HashData(result)).ToLowerInvariant();Need(hash==r.GetProperty("inserted").GetString(),"Structural insertion compiler parity "+file);Console.WriteLine("PASS C# structural key insertion "+file+" "+hash);
        if(r.TryGetProperty("originalRemove",out var rm)){var removed=pkg.CompileAnimationKeyStructure(rm.GetProperty("sdf").GetInt32(),rm.GetProperty("page").GetInt32(),rm.GetProperty("id").GetString()!,rm.GetProperty("index").GetInt32(),false);var h=Convert.ToHexString(SHA256.HashData(removed)).ToLowerInvariant();Need(h==r.GetProperty("originalRemoved").GetString(),"Structural removal compiler parity "+file);Console.WriteLine("PASS C# structural key removal "+file+" "+h);}
    }
}
});
acceptance.Check("Registered button binary proof",()=>{
// Registered button proof: generate using the independent managed compiler,
// then compare bytes and inventory against the archived reference output.
using(var proofReport=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","button-registration.json")))){
    var expected=proofReport.RootElement;var original=Package.Open(Locate("GUI_FrontEnd(10).fchunk"));
    Need(original.Sha256==expected.GetProperty("sourceSha").GetString(),"Registration proof source hash");
    var name=expected.GetProperty("button").GetString()!;var label=expected.GetProperty("label").GetString()!;var destination=expected.GetProperty("destination").GetString()!;var position=expected.GetProperty("position").EnumerateArray().Select(v=>v.GetSingle()).ToArray();
    var bytes=original.CompileRegisteredButtonProof(name,label,destination,position[0],position[1]);var pkg=Package.Parse(bytes);
    Need(pkg.Sha256==expected.GetProperty("outputSha").GetString()&&bytes.Length==expected.GetProperty("outputBytes").GetInt32(),"Registration proof byte parity");
    var main=pkg.Pages.Single(x=>x.Name=="Main Menu");var obj=main.Objects.Single(o=>o.Name=="Text."+name);var link=pkg.ReadDirectPageLinks(main.Sdf,main.Offset).Single(l=>l.Name==name);
    Need(pkg.Pages.Count==expected.GetProperty("pages").GetInt32()&&main.Objects.Count==expected.GetProperty("objectsAfter").GetInt32()&&obj.StoredText==label&&link.Destination==destination,"Managed proof inventory mismatch");
    Need(obj.Pivot is {Length:8}&&obj.Pivot.Skip(6).SequenceEqual(position),"Managed proof position mismatch");Console.WriteLine("PASS C# registered button proof reader parity "+pkg.Sha256);
}
});
acceptance.Check("Sprite UV compiler",()=>{
using(var uvReport=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","resource-update.json")))){
    foreach(var r in uvReport.RootElement.GetProperty("oracle").EnumerateArray()){
        string file=r.GetProperty("file").GetString()!;var pkg=Package.Open(Locate(file));Need(pkg.Sha256==r.GetProperty("source").GetString(),"UV source hash");int sdf=r.GetProperty("sdf").GetInt32(),page=r.GetProperty("page").GetInt32(),resource=r.GetProperty("resource").GetInt32();var row=pkg.ReadSpriteResources(sdf,page).Single(x=>x.Resource==resource);Need(row.Users.Length==r.GetProperty("users").GetInt32()&&row.UV.SequenceEqual(r.GetProperty("sourceUv").EnumerateArray().Select(v=>v.GetSingle())),"UV resource reader parity");var edited=pkg.CompileSpriteUv(sdf,page,resource,r.GetProperty("uv").EnumerateArray().Select(v=>v.GetSingle()).ToArray());var hash=Convert.ToHexString(SHA256.HashData(edited)).ToLowerInvariant();Need(hash==r.GetProperty("output").GetString(),"UV compiler parity "+file);Console.WriteLine("PASS C# sprite UV compiler "+file+" "+hash);
    }
}
});
acceptance.Check("Localization package reconstruction",()=>LocalizationPackageTests.Run(Locate,root));
acceptance.Check("Localization new ID insertion",()=>LocalizationPackageTests.RunAdditions(Locate,root));
acceptance.Check("Localization workspace and font coverage",()=>LocalizationPackageTests.RunWorkspace(Locate,root));
acceptance.Check("Bounded bitmap font glyph and atlas authoring",()=>BitmapFontCompilerTests.Run(Locate));
acceptance.Check("Installed dependency and language profiles",()=>InstalledGameDependenciesTests.Run(Locate));
acceptance.Check("Stored text compiler",()=>{
    foreach(var text in new[]{"ID:","ID:01","ID:-1","ID:4294967296","ID:12 ","ID:12x","ID:１２","ID: 1","", "A\0B"})Need(!StoredTextAuthoring.IsSupported(text),"Reject invalid stored label: "+text);
    Need(StoredTextAuthoring.TryLocalizationId("ID:4294967295",out uint maxId)&&maxId==uint.MaxValue&&StoredTextAuthoring.IsSupported("Literal"),"Canonical label syntax");
    var localization=Package.Open(Locate("loc(2).sp"),true);var global=Package.Open(Locate("global(2).fchunk"),true);
    foreach(string file in new[]{"GUI_FrontEnd(10).fchunk","GUI_Online(3).fchunk"}){
        var pkg=Package.Open(Locate(file));var set=new RenderDependencySet(pkg,new[]{localization,global});
        string reference="ID:236686";Need(set.ResolveText(reference)=="EXIT","Known localization ID resolves");
        using var oracle=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","text-parity-oracle.json")));
        var r=oracle.RootElement.GetProperty("cases").EnumerateArray().Single(x=>x.GetProperty("file").GetString()==file);
        int sdf=r.GetProperty("sdf").GetInt32(),page=r.GetProperty("page").GetInt32(),obj=r.GetProperty("object").GetInt32();string name=r.GetProperty("name").GetString()!;
        string step=JsonSerializer.Serialize(new{structural=new{pid=new{sdf,page},@object=obj,name,options=new{op="text",text=reference}}});
        var result=pkg.AppendManagedJournal(step);var edited=Package.Parse(result.Bytes);Need(edited.Pages.Single(x=>x.Sdf==sdf&&x.Offset==page).Objects.Single(x=>x.Offset==obj).StoredText==reference,"Stored localization reference round trip");
        Need(pkg.ReplayProjectJournal(result.Journal).Bytes.AsSpan().SequenceEqual(result.Bytes),"Localized journal replay");
        Need(pkg.CompileStoredText(sdf,page,obj,name,reference).AsSpan().SequenceEqual(result.Bytes),"Direct and journal localized output parity");
    }

using(var textReport=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","text-parity-oracle.json")))){
    foreach(var r in textReport.RootElement.GetProperty("cases").EnumerateArray()){
        string file=r.GetProperty("file").GetString()!;var pkg=Package.Open(Locate(file));Need(pkg.Sha256==r.GetProperty("source").GetString(),"Stored text source hash");var edited=pkg.CompileStoredText(r.GetProperty("sdf").GetInt32(),r.GetProperty("page").GetInt32(),r.GetProperty("object").GetInt32(),r.GetProperty("name").GetString()!,r.GetProperty("text").GetString()!);var hash=Convert.ToHexString(SHA256.HashData(edited)).ToLowerInvariant();Need(hash==r.GetProperty("output").GetString()&&edited.Length==r.GetProperty("bytes").GetInt32(),"Stored text compiler parity "+file);Console.WriteLine("PASS C# stored text compiler "+file+" "+hash);
    }
}
});
acceptance.Check("Logic compiler",()=>{
using(var logicReport=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","logic-parity-oracle.json")))){
    foreach(var group in logicReport.RootElement.GetProperty("cases").EnumerateArray().GroupBy(r=>r.GetProperty("file").GetString()!)){
        var pkg=Package.Open(Locate(group.Key));foreach(var r in group){Need(pkg.Sha256==r.GetProperty("source").GetString(),"Logic source hash");int sdf=r.GetProperty("sdf").GetInt32(),page=r.GetProperty("page").GetInt32(),index=r.GetProperty("index").GetInt32();string record=r.GetProperty("record").GetString()!,kind=r.GetProperty("kind").GetString()!;var edited=kind=="conditional"?pkg.CompileConditionalPageLink(sdf,page,record,index,r.GetProperty("destination").GetInt32()):pkg.CompileLogicLiteral(sdf,page,record,index,r.GetProperty("value").GetDouble(),kind=="comparison");var hash=Convert.ToHexString(SHA256.HashData(edited)).ToLowerInvariant();Need(hash==r.GetProperty("expectedSha").GetString(),"Managed logic binary parity "+group.Key+" "+kind);Console.WriteLine("PASS C# logic "+kind+" "+group.Key+" "+hash);}
    }
}
});
acceptance.Check("Sprite binding compiler",()=>{
using(var bindingReport=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","sprite-rebind-update.json")))){
    foreach(var r in bindingReport.RootElement.GetProperty("oracle").EnumerateArray()){
        string file=r.GetProperty("file").GetString()!;var pkg=Package.Open(Locate(file));Need(pkg.Sha256==r.GetProperty("source").GetString(),"Sprite binding source hash");var edited=pkg.CompileSpriteBinding(r.GetProperty("sdf").GetInt32(),r.GetProperty("page").GetInt32(),r.GetProperty("object").GetInt32(),r.GetProperty("name").GetString()!,r.GetProperty("node").GetInt32());var hash=Convert.ToHexString(SHA256.HashData(edited)).ToLowerInvariant();Need(hash==r.GetProperty("expectedSha").GetString(),"Managed sprite binding parity "+file);Console.WriteLine("PASS C# sprite binding "+file+" "+hash);
    }
}
});
acceptance.Check("Logic reference compiler",()=>{
using(var references=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","logic-reference-oracle.json")))){
    foreach(var r in references.RootElement.GetProperty("cases").EnumerateArray()){
        string file=r.GetProperty("file").GetString()!;var pkg=Package.Open(Locate(file));Need(pkg.Sha256==r.GetProperty("source").GetString(),"Logic reference source hash");int sdf=r.GetProperty("sdf").GetInt32(),page=r.GetProperty("page").GetInt32();string record=r.GetProperty("record").GetString()!,kind=r.GetProperty("kind").GetString()!;var edited=kind=="call"?pkg.CompileLogicCall(sdf,page,record,r.GetProperty("donor").GetString()!):pkg.CompileLogicReference(sdf,page,record,r.GetProperty("index").GetInt32(),r.GetProperty("reference").GetInt32());var hash=Convert.ToHexString(SHA256.HashData(edited)).ToLowerInvariant();Need(hash==r.GetProperty("expectedSha").GetString(),"Managed reference compiler parity "+kind);Console.WriteLine("PASS C# logic reference "+kind+" "+hash);
    }
}
});
acceptance.Check("Action append compiler",()=>{
using(var appends=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","action-append-parity-oracle.json")))){
    foreach(var r in appends.RootElement.GetProperty("cases").EnumerateArray()){
        string file=r.GetProperty("file").GetString()!;var pkg=Package.Open(Locate(file));Need(pkg.Sha256==r.GetProperty("source").GetString(),"Action append source hash");var edited=pkg.CompileActionAppend(r.GetProperty("sdf").GetInt32(),r.GetProperty("page").GetInt32(),r.GetProperty("target").GetString()!,r.GetProperty("donor").GetString()!);var hash=Convert.ToHexString(SHA256.HashData(edited)).ToLowerInvariant();Need(hash==r.GetProperty("expectedSha").GetString()&&edited.Length==r.GetProperty("bytes").GetInt32(),"Managed action append binary parity");Console.WriteLine("PASS C# action append "+hash);
    }
}
});
acceptance.Check("Legacy action append sequence",()=>LegacySequenceParityTests.ActionSequence(resources,root));
acceptance.Check("Legacy animation and mixed editing",()=>LegacySequenceParityTests.AnimationAndMixed(resources,root));
acceptance.Check("Legacy structural key round trips",()=>LegacySequenceParityTests.StructuralKeys(resources,root));
acceptance.Check("Legacy resource rejection and journals",()=>LegacySequenceParityTests.ResourceRejections(resources,root));
acceptance.Check("Legacy SFX dependency packet invariance",()=>LegacySequenceParityTests.SfxDependency(resources,root));
acceptance.Check("Legacy registered button preview geometry",()=>LegacyButtonPreviewTests.Run(resources,root));
acceptance.Check("Legacy stored scene crosscheck",()=>LegacyFinalParityTests.StoredSceneCrosscheck(resources,root));
acceptance.Check("Legacy action trace sequence",()=>LegacyFinalParityTests.ActionTrace(resources,root));
acceptance.Check("Legacy combined material baseline",()=>LegacyFinalParityTests.MaterialPreview(resources,root));
acceptance.Check("Legacy sprite shader descriptors",()=>LegacyFinalParityTests.SpriteDescriptors(resources,root));
acceptance.Check("Legacy Main pose and host overlay",()=>LegacyIntegrationParityTests.MainPose(resources,root));
acceptance.Check("Legacy headless compiler sequence",()=>LegacyIntegrationParityTests.HeadlessCompiler(resources,root));
acceptance.Check("Legacy headless packet smoke",()=>LegacyIntegrationParityTests.HeadlessPackets(resources,root,adOnly));
acceptance.Check("Legacy dynamic sprite fixture",()=>LegacyIntegrationParityTests.DynamicSprite(resources,root));
acceptance.Check("Legacy standalone button export",()=>LegacyIntegrationParityTests.ButtonExport(resources,root));
acceptance.Check("ManagedDiscoveryTests.Run",()=>{
ManagedDiscoveryTests.Run(resources);
});
acceptance.Check("ManagedTimingTests.Run",()=>{
ManagedTimingTests.Run(resources,root);
});
acceptance.Check("ManagedJournalAuthoringTests.Run",()=>{
ManagedJournalAuthoringTests.Run(resources,root);
});
acceptance.Check("ManagedPendingEditsTests.Run",()=>{
ManagedPendingEditsTests.Run(resources,root);
});
acceptance.Check("ManagedInspectorTests.Run",()=>{
ManagedInspectorTests.Run(resources,root);
});
acceptance.Check("Retail AD channel catalog and binary provenance",()=>AdChannelCatalogTests.Run(Locate,root));
acceptance.Check("ManagedWorkspaceParityTests.Run",()=>{
ManagedWorkspaceParityTests.Run(resources);
});
acceptance.Check("ManagedVisualLayoutTests.Run",()=>{
ManagedVisualLayoutTests.Run(resources,root);
});
acceptance.Check("ManagedTransformAuthoringTests.Run",()=>{
ManagedTransformAuthoringTests.Run(resources,root);
});
acceptance.Check("ManagedMaterialTests.Run",()=>{
ManagedMaterialTests.Run(resources,root);
});
acceptance.Check("ManagedGuiMaterialTests.Run",()=>{
ManagedGuiMaterialTests.Run(resources,root);
});
acceptance.Check("ManagedGuiStateReplayTests.Run",()=>{
ManagedGuiStateReplayTests.Run(resources,root);
});
acceptance.Check("ManagedGuiViewportTests.Run",()=>ManagedGuiViewportTests.Run(resources,root));
acceptance.Check("ManagedGuiMeshViewportTests.Run",()=>ManagedGuiMeshViewportTests.Run(resources,root));
acceptance.Check("ManagedGuiDepthViewportTests.Run",()=>ManagedGuiDepthViewportTests.Run());
acceptance.Check("Structural ownership graph",()=>StructuralOwnershipTests.Run(resources,root,adOnly));
acceptance.Check("Serialized child/sibling hierarchy",()=>ChildSpriteDuplicationTests.Hierarchy(resources,root));
acceptance.Check("Same-parent child sprite duplication",()=>ChildSpriteDuplicationTests.Duplication(resources,root));
acceptance.Check("Empty2D serialized allocation boundary profile",()=>GroupDuplicationTests.Extents(resources,root));
acceptance.Check("Flat root group duplication",()=>GroupDuplicationTests.Duplicate(resources,root));
acceptance.Check("AD expanded 2D duplication and terminal ownership",()=>StructuralDuplicationV710Tests.Run(resources,root));
acceptance.Check("Independent group animation duplication",()=>GroupAnimationDuplicationTests.Run(resources,root));
acceptance.Check("Recursive same-page subtree duplication",()=>SubtreeDuplicationTests.Run(resources,root));
acceptance.Check("Mixed subtree and independent resource ownership",()=>ResourceOwnershipTests.Run(resources,root));
acceptance.Check("Registered page navigation and independent event commands",()=>RegisteredNavigationTests.Run(resources,root));
acceptance.Check("Blank page creation and bounded cross-page copy",()=>PageStructureTests.Run(resources,root));
acceptance.Check("Populated destination and recursive cross-page copy",()=>PopulatedPageCopyTests.Run(resources,root));
acceptance.Check("Cross-page keyed float animation transfer",()=>CrossPageAnimationTests.Run(resources,root));
acceptance.Check("Independent first navigation button and page sound event",()=>FirstNavigationTests.Run(resources,root));
acceptance.Check("Guarded recursive hierarchy deletion, movement and ordering",()=>HierarchyEditingTests.Run(resources,root));
acceptance.Check("Unified workspace selection and property authoring",()=>WorkspaceAuthoringTests.Run(resources,root));
acceptance.Check("Integrated workspace animation timeline",()=>WorkspaceAnimationTests.Run(resources,root));
acceptance.Check("AD scene membership and position/scale Auto Key",()=>SceneMembershipAutoKeyTests.Run(Locate));
acceptance.Check("Workspace transformation and batch arrangement",()=>WorkspaceTransformsTests.Run(resources,root));
acceptance.Check("Integrated workspace logic and navigation",()=>WorkspaceLogicTests.Run(resources,root));
acceptance.Check("Typed native button event authoring",()=>TypedEventTests.Run(resources,root));
acceptance.Check("AD expanded typed native callback authoring",()=>TypedCallbackV720Tests.Run(resources,root));
acceptance.Check("AD typed animation values and transfer dependencies",()=>TypedAnimationValueV730Tests.Run(resources,root));
acceptance.Check("AD discrete activation and text alignment preview",()=>DiscreteChannelV740Tests.Run(resources,root));
acceptance.Check("AD cumulative roundtrip and verified project publication",()=>AdRoundTripV750Tests.Run(resources,root));
acceptance.Check("AD fixed-footprint sibling reordering",()=>HierarchyReorderV760Tests.Run(resources,root));
acceptance.Check("AD visual draw ordering",()=>VisualDrawOrderTests.Run(Locate));
acceptance.Check("AD fixed-footprint leaf reparenting",()=>HierarchyReparentV761Tests.Run(resources,root));
acceptance.Check("AD fixed-footprint group reparenting",()=>HierarchyReparentV762Tests.Run(resources,root));
acceptance.Check("AD balanced relocation reparenting",()=>HierarchyReparentV763Tests.Run(resources,root));
acceptance.Check("Independent manual local action authoring",()=>LocalActionTests.Run(resources,root));
acceptance.Check("Independent named menu integer authoring",()=>NamedVariableTests.Run(resources,root));
acceptance.Check("Independent scene creation",()=>SceneCreationTests.RunScenes(resources,root));
acceptance.Check("Independent linear float channel creation",()=>SceneCreationTests.RunChannels(resources,root));
acceptance.Check("Native button scene animation binding",()=>AnimationBindingTests.Run(resources,root,false));
acceptance.Check("Private animation endpoint timing updates",()=>AnimationBindingTests.Run(resources,root,true));
acceptance.Check("Integrated visual toolbox placement",()=>VisualToolboxTests.Run(resources,root));
acceptance.Check("Guided AD menu page creation",()=>MenuPageCreationTests.Run(Locate,root));
acceptance.Check("Saved AD project reopening",()=>SavedProjectFilesTests.Run(Locate,root));
acceptance.Check("Guided AD functional menu",()=>MenuPageCreationTests.RunFunctionalMenu(Locate));
acceptance.Check("AD button sprite highlight animation",()=>ButtonHighlightTests.Run(Locate));
acceptance.Check("AD overlapping button highlight transition",()=>ButtonHighlightTests.CheckFocusHandoff(Locate));
acceptance.Check("Non-text placement and isolated sprite appearance",()=>VisualResourceAuthoringTests.Run(resources,root));
acceptance.Check("Native controlled subtree transfer and populated-page duplication",()=>NativeSubtreeTransferTests.Run(resources,root));
acceptance.Check("Animated page duplication and native feedback",()=>AnimatedPageTransferTests.Run(resources,root));
acceptance.Check("Local action and command dependency page transfer",()=>PageLogicTransferTests.Run(resources,root));
acceptance.Check("Cross-SDF static visual transfer",()=>CrossSdfTransferTests.Run(resources,root));
acceptance.Check("Cross-package static visual and resource remapping",()=>CrossPackageTransferTests.Run(resources,root));
acceptance.Check("Cross-package missing sprite and texture import",()=>CrossPackageImportTests.Run(resources,root));
acceptance.Check("Cross-package sprite dependency merging",()=>CrossPackageMergeTests.Run(resources,root));
acceptance.Check("Guided cross-package batch import",()=>CrossPackageMergeTests.RunBatch(Locate,root));
acceptance.Check("Animated individual subtree transfer",()=>AnimatedSubtreeTransferTests.Run(resources,root));
acceptance.Check("SplitScreen SDF 171 bounded authoring",()=>LegacySplitScreenAuthoringTests.Run(resources,root));
acceptance.Check("Render gap diagnostics",()=>RenderGapAuditTests.Run());
acceptance.Check("Stock mesh alpha and private material preview",()=>MaterialReproductionTests.Run(resources,root));
acceptance.Check("Partial stock schedule recovery and prepared mask isolation",()=>PartialScheduleTests.Run(resources,root));
acceptance.Check("Bounded 2D text font-scale animation preview",()=>TextScalePreviewTests.Run(resources,root));
acceptance.Check("Stock camera order recovery and packed 3D model diagnostics",()=>CameraRecoveryTests.Run(resources,root));
acceptance.Check("Revision-scoped render caching and exact prepared packet parity",()=>RenderPreparationCacheTests.Run(resources,root,adOnly));
acceptance.Check("Integrated workspace preview policy and object evidence",()=>WorkspacePreviewPolicyTests.Run());
acceptance.Check("Indexed 3D model clipping and authenticated boxmap diagnostics",()=>CameraModelProjectionTests.Run(resources,root));
acceptance.Check("Authenticated textured technique alternatives and remapping",()=>TexturedTechniqueTests.Run(resources,root));
acceptance.Check("Extended animation payload evidence and bounded sprite dimensions",()=>AnimationChannelEvidenceTests.Run(resources,root,adOnly));
acceptance.Check("Lossless mask occurrences and guarded legacy schedule recovery",()=>MaskScheduleClosureTests.Run(resources,root,adOnly));
acceptance.Check("Bounded 2D action resource switch projection",()=>ActionSpriteProjectionTests.Run(resources,root));
acceptance.Check("Independent DDS texture import and sprite binding",()=>TextureImportTests.Run(resources,root));
acceptance.Check("Resource browser private sprite authoring",()=>ResourceBrowserAuthoringTests.Run(resources,root));
acceptance.Check("Resource browser private mesh and material authoring",()=>ResourceBrowserMeshAuthoringTests.Run(resources,root));
acceptance.Check("Independent mesh and material resource fork",()=>MeshResourceForkTests.Run(resources,root));
acceptance.Check("Private mesh geometry and material state editing",()=>PrivateMeshEditTests.Run(resources,root));
acceptance.Check("Multi-scene placement and animation-aware group translation",()=>MultiScenePlacementTests.Run(resources,root));
acceptance.Check("Canvas placement and dependent page authoring",()=>CanvasPlacementTests.Run(resources,root));
acceptance.Check("General cross-object float channel authoring",()=>GeneralFloatChannelTests.Run(resources,root,false));
acceptance.Check("Private constant-to-keyed float conversion",()=>GeneralFloatChannelTests.Run(resources,root,true));
acceptance.Check("Native control factory and sound presets",()=>NativeControlFactoryTests.RunRegistration(resources,root));
acceptance.Check("Mixed native controls and historical indices",()=>NativeControlFactoryTests.RunMixedAndLegacy(resources,root));
acceptance.Check("Ordinary and back-page control registration",()=>GeneralControlTests.RunRegistration(resources,root));
acceptance.Check("Dependent and generated page controls",()=>GeneralControlTests.RunDependent(resources,root));
acceptance.Check("Main FrontEnd and bounded integer expressions",()=>LogicCoverageTests.RunExpressions(resources,root));
acceptance.Check("Literal action recursion protection",()=>LogicCoverageTests.RunCycles(resources,root));
acceptance.Check("Independent local action condition authoring",()=>ConditionalActionTests.Run(resources,root));
acceptance.Check("Terminal local action branch authoring",()=>ConditionalBranchTests.Run(resources,root));
acceptance.Check("Atomic structural sequences and safe retargeting",()=>AtomicTransactionTests.Run(resources,root));
acceptance.Check("ManagedViewportProfileTests.Run",()=>ManagedViewportProfileTests.Run());
acceptance.Check("ManagedGuiStencilViewportTests.Run",()=>ManagedGuiStencilViewportTests.Run(resources,root));
acceptance.Check("ManagedGuiNativeDrawTests.Run",()=>{
ManagedGuiNativeDrawTests.Run(resources,root);
});
acceptance.Check("ManagedGuiMergeTests.Run",()=>{
ManagedGuiMergeTests.Run(resources,root);
});
acceptance.Check("ManagedGuiCompiledBaseTests.Run",()=>{
ManagedGuiCompiledBaseTests.Run(resources,root);
});
acceptance.Check("ManagedGuiDeferredPackingTests.Run",()=>{
ManagedGuiDeferredPackingTests.Run(resources,root);
});
acceptance.Check("ManagedShaderPassTests.Run",()=>{
ManagedShaderPassTests.Run(resources,root);
});
acceptance.Check("ManagedStencilTests.Run",()=>{
ManagedStencilTests.Run(resources,root);
});
acceptance.Check("ManagedHdrLabTests.Run",()=>{
ManagedHdrLabTests.Run(resources,root);
});
acceptance.Check("ManagedHdrNativeTests.Run",()=>{
ManagedHdrNativeTests.Run(resources,root);
});
acceptance.Check("ManagedHdrChainTests.Run",()=>{
ManagedHdrChainTests.Run(resources,root);
});
acceptance.Check("ManagedHdrBloomTests.Run",()=>{
ManagedHdrBloomTests.Run(resources,root);
});
acceptance.Check("ManagedHdrFullTests.Run",()=>{
ManagedHdrFullTests.Run(resources,root);
});
acceptance.Check("ManagedHdrResolveTests.Run",()=>{
ManagedHdrResolveTests.Run(resources,root);
});
acceptance.Check("ManagedActionTests.Run",()=>{
ManagedActionTests.Run(resources,root);
});
acceptance.Check("ManagedLifecycleTests.Run",()=>{
ManagedLifecycleTests.Run(resources,root);
});
acceptance.Check("ManagedLifecycleRequestTests.Run",()=>{
ManagedLifecycleRequestTests.Run(resources,root);
});
acceptance.Check("ManagedBrowserTests.Run",()=>{
ManagedBrowserTests.Run(resources,root);
});
acceptance.Check("ManagedRenderTests.Run",()=>{
ManagedRenderTests.Run(resources,root);
});
acceptance.Check("ManagedSceneTests.Run",()=>{
ManagedSceneTests.Run(resources,root);
});
acceptance.Check("ManagedCameraTests.Run",()=>{
ManagedCameraTests.Run(resources,root);
});
acceptance.Check("ProjectJournalTests.Run",()=>{
ProjectJournalTests.Run(resources,root);
});
acceptance.Check("ProjectJournalTests.RunStructure",()=>{
ProjectJournalTests.RunStructure(resources,root);
});
acceptance.Check("RegisteredButtonTests.Run",()=>{
RegisteredButtonTests.Run(resources,root);
});
acceptance.Check("Portable layout interaction math",()=>{
Need(LayoutInteraction.SnapDelta(13,8)==16&&LayoutInteraction.SnapDelta(-12,8)==-16,"Snap parity");
Need(LayoutInteraction.UniformRatio(40,30,20,15)==1.5,"Uniform resize parity");
Need(LayoutInteraction.Align(100,50,300,150,1280,720,"Center X")== (440d,0d),"Alignment parity");Console.WriteLine("PASS portable layout manipulation math");
});
acceptance.Check("Acceptance runner reporting",()=>AcceptanceRunnerTests.Run());
return acceptance.Finish(acceptanceReport,selectedAcceptance.Count==0?null:selectedAcceptance,listAcceptance,aggregate:true,adOnly:adOnly);
