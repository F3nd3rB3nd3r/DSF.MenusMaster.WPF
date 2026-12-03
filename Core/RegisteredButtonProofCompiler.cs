using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace DSF.MenusMaster.Core;

public sealed partial class Package {
    private const string SettingsSourceSha="f122dea701d468424bdb07a44262aed5c2da11f34ed1688b97418853be279d28";
    private const string SettingsRecipeResource="DSF.MenusMaster.Core.SettingsDonorRecipe.json";
    private static readonly Lazy<string> SettingsRecipe=new(()=>{
        using var stream=typeof(Package).Assembly.GetManifestResourceStream(SettingsRecipeResource)??throw new InvalidDataException("Missing embedded Settings donor recipe");
        using var reader=new StreamReader(stream,Encoding.UTF8);return reader.ReadToEnd();
    });
    private sealed record DonorString(int At,int Capacity,int NewAt,int NewCapacity,string Value);

    /// <summary>Reconstructs the exact original retail Main Menu Settings donor using a
    /// parameterized, authenticated allocation recipe. Offline proof only: no arbitrary
    /// hierarchy cloning, modified-source cloning or native acceptance is implied.</summary>
    public byte[] CompileRegisteredButtonProof(string name="button225",string label="CUSTOM SETTINGS",string destination="PC_Settings_Audio",float x=.428f,float y=.743f){
        Need(Sha256==SettingsSourceSha,"Exact original retail FrontEnd required for button proof");
        Need(Regex.IsMatch(name,@"\A[A-Za-z][A-Za-z0-9_]{1,24}\z",RegexOptions.CultureInvariant)&&label.Length is >=1 and <=64&&label.All(c=>c>=32&&c<=126)&&!label.StartsWith("ID:",StringComparison.Ordinal),"Invalid independent button name or label");
        Need(float.IsFinite(x)&&float.IsFinite(y)&&Math.Abs(x)<=2&&Math.Abs(y)<=2,"Invalid local position");
        // The donor serializer preserves the original nonzero-translation flag.
        // A zero pair would require an additional native matrix flag proof.
        Need(x!=0||y!=0,"Zero-position donor profile is not verified");
        using var doc=JsonDocument.Parse(SettingsRecipe.Value);var r=doc.RootElement;
        int sdf=Num(r,"sdf"),size=Num(r,"size"),end=Num(r,"end"),page=Num(r,"page");
        Need(Str(r,"format")=="DSF-MM-SETTINGS-DONOR-1"&&Str(r,"sourceSha")==Sha256&&end>size&&end-size<65536,"Unsupported Settings donor recipe");
        var g=new AdGraph(this,sdf);Need(g.Size==size&&Convert.ToHexString(SHA256.HashData(data.AsSpan(g.Start,size))).ToLowerInvariant()==Str(r,"payloadSha"),"Donor payload mismatch");
        var p=Pages.Single(t=>t.Sdf==sdf&&t.Offset==page&&t.Name=="Main Menu"&&t.Version==173);
        var originalButtons=DirectLinks(p,g);int buttonList=0x42840,buttonArray=RequiredPtr(g,buttonList+0x48);Need(g.Word(buttonList+0x58)==8,"Original button list profile");
        Need(Enumerable.Range(0,8).All(i=>!string.Equals(g.Name(RequiredPtr(g,RequiredPtr(g,buttonArray+i*4)+4)),name,StringComparison.OrdinalIgnoreCase)),"Duplicate button name");
        var dst=Pages.SingleOrDefault(t=>t.Sdf==sdf&&t.Name==destination);Need(dst!=null&&Pages.Count(t=>t.Sdf==sdf&&string.Equals(t.Name,destination,StringComparison.OrdinalIgnoreCase))==1,"Destination must be a unique same-SDF page");
        int dest=RequiredPtr(g,dst!.Offset);Need(!g.Classes.ContainsKey(dest)&&g.Name(dest)==destination,"Invalid destination reference");
        string Rename(string text)=>text.Replace(Str(r,"canonicalName"),name,StringComparison.Ordinal);
        var visual=r.GetProperty("visualNames").EnumerateArray().Select(t=>(At:t[0].GetInt32(),Name:Rename(t[1].GetString()!))).ToArray();
        Need(visual.Length==6&&visual.All(t=>!p.Objects.Any(o=>string.Equals(o.Name,t.Name,StringComparison.OrdinalIgnoreCase))),"Duplicate visual object name");
        byte[] template=r.GetProperty("append").GetBytesFromBase64();Need(template.Length==end-size,"Donor allocation extent");
        using var stream=new MemoryStream(end+1024);stream.Write(data,g.Start,size);int cursor=size;
        var segments=new List<DonorString>();
        foreach(var s in r.GetProperty("strings").EnumerateArray()){
            int a=Num(s,"at"),n=Num(s,"capacity");Need(a>=cursor&&a%4==0&&n>0&&n%4==0&&a<=end-n,"Donor string extent");
            stream.Write(template,cursor-size,a-cursor);int at=checked((int)stream.Length);string text=s.GetProperty("label").GetBoolean()?label:Rename(Str(s,"text"));
            byte[] encoded=Encoding.ASCII.GetBytes(text+"\0");int cap=s.GetProperty("fixed").GetBoolean()?n:AlignTo(encoded.Length,4);Need(encoded.Length<=cap,"Donor string capacity");
            stream.Write(encoded);stream.Write(new byte[cap-encoded.Length]);segments.Add(new(a,n,at,cap,text));cursor=a+n;
        }
        stream.Write(template,cursor-size,end-cursor);byte[] payload=stream.ToArray();Need(payload.Length-size<65536,"Donor allocation budget");
        int Translate(int q){if(q<size)return q;Need(q<=end,"Donor address extent");int shift=0;foreach(var s in segments){if(q<s.At)break;if(q<s.At+s.Capacity){Need(q==s.At,"Reference into resized string");return s.NewAt;}shift+=s.NewCapacity-s.Capacity;}return checked(q+shift);}
        uint TranslateTarget(uint v)=>v>=size&&v<end?(uint)Translate((int)v):v;
        Need(Translate(end)==payload.Length,"Donor alignment mismatch");
        int footer=g.Start+size,nr=I(footer+4),nv=I(footer+8),nc=I(footer+12),rt=footer+20,ct=rt+4*nr,nt=ct+4*nv;
        var originalRel=Enumerable.Range(0,nr).Select(i=>I(rt+4*i)).ToArray();var originalClasses=Enumerable.Range(0,nv).Select(i=>I(ct+4*i)).ToArray();
        var retired=r.GetProperty("retiredRelocations").EnumerateArray().Select(t=>t.GetInt32()).ToHashSet();Need(retired.IsSubsetOf(g.Relocations),"Missing retired relocation");
        var added=r.GetProperty("addedRelocations").EnumerateArray().Select(t=>t.GetInt32()).ToArray();var addedClasses=r.GetProperty("addedClasses").EnumerateArray().Select(t=>t.GetInt32()).ToArray();
        var rel=originalRel.Where(q=>!retired.Contains(q)).Concat(added).ToArray();var cls=originalClasses.Concat(addedClasses).ToArray();var relSet=rel.ToHashSet();var clsSet=cls.ToHashSet();
        Need(relSet.Count==rel.Length&&clsSet.Count==cls.Length&&!relSet.Overlaps(clsSet),"Duplicate donor metadata");
        void Write(int a,uint v){Need(a>=0&&a%4==0&&a<=payload.Length-4,"Donor write extent");PutWord(payload,a,v);}
        foreach(var row in r.GetProperty("originalWrites").EnumerateArray()){int q=row[0].GetInt32();uint v=row[1].GetUInt32();Need(q<size,"Original write extent");Write(q,relSet.Contains(q)?TranslateTarget(v):v);}
        foreach(int q in added.Where(q=>q>=size)){uint v=ReadWord(template,q-size);Write(Translate(q),TranslateTarget(v));}
        // Added original slots are explicitly written by the original-write plan.
        foreach(int q in added.Where(q=>q<size))Need(r.GetProperty("originalWrites").EnumerateArray().Any(v=>v[0].GetInt32()==q),"Unspecified original relocation");
        foreach(var row in r.GetProperty("lengths").EnumerateArray()){
            int q=Translate(row[0].GetInt32()),n=segments.Single(s=>s.At==row[1].GetInt32()).Value.Length+1;string kind=row[2].GetString()!;Need(kind is "plain" or "high","Donor length encoding");Write(q,kind=="plain"?(uint)n:((uint)n<<16)|(ReadWord(payload,q)&65535));
        }
        foreach(var row in r.GetProperty("positions").EnumerateArray())Write(Translate(row[0].GetInt32()),unchecked((uint)BitConverter.SingleToInt32Bits(row[1].GetInt32()==0?x:y)));
        int newButton=Translate(Num(r,"button")),newRoot=Translate(Num(r,"root")),newNode=Translate(Num(r,"node"));Write(newButton+0xc4,(uint)dest);
        foreach(var ix in r.GetProperty("indices").EnumerateArray()){
            int a=Translate(Num(ix,"at")),n=Num(ix,"count");Need(n>0&&n<=10000&&a<=payload.Length-n*8,"Donor index extent");
            var names=ix.GetProperty("dynamic").EnumerateArray().ToDictionary(t=>(uint)Translate(t[0].GetInt32()),t=>Rename(t[1].GetString()!));
            var rows=Enumerable.Range(0,n).Select(i=>{uint key=ReadWord(payload,a+i*8),target=ReadWord(payload,a+i*8+4);return (Key:names.TryGetValue(target,out string? nm)?SpriteNameHash(nm):key,Target:target);}).OrderBy(t=>t.Key).ToArray();
            Need(rows.Zip(rows.Skip(1),(a,b)=>a.Key<b.Key).All(v=>v),"Donor name hash collision");for(int i=0;i<n;i++){Write(a+i*8,rows[i].Key);Write(a+i*8+4,rows[i].Target);}
        }
        Need(!originalRel.Any(q=>g.Word(q)>=size&&g.Word(q)<payload.Length),"Growth crosses anomalous relocation");
        rel=rel.Select(Translate).ToArray();cls=cls.Select(Translate).ToArray();relSet=rel.ToHashSet();clsSet=cls.ToHashSet();
        Need(relSet.Count==rel.Length&&clsSet.Count==cls.Length&&!relSet.Overlaps(clsSet)&&rel.All(q=>q%4==0&&q<=payload.Length-4&&(ReadWord(payload,q)<payload.Length||q<size&&g.Relocations.Contains(q)&&g.Word(q)==ReadWord(payload,q)))&&cls.All(q=>q%4==0&&q<=payload.Length-4),"Rebuilt donor metadata");
        var (outerRows,outerTail)=ReadRepackChunk(data,true);int oi=outerRows.FindIndex(t=>t.Tag=="SDFF"&&t.Offset+32==sdf);Need(oi>=1&&PackRepackChunk(outerRows,outerTail,true).AsSpan().SequenceEqual(data),"Original outer profile");
        var innerRaw=outerRows[oi].Body;var (innerRows,innerTail)=ReadRepackChunk(innerRaw,false);Need(innerRows[0].Offset==32&&PackRepackChunk(innerRows,innerTail,false).AsSpan().SequenceEqual(innerRaw),"Original SDF profile");
        var body=new byte[checked(20+payload.Length+20+4*(rel.Length+cls.Length)+64*nc+8)];data.AsSpan(sdf,20).CopyTo(body);PutWord(body,16,(uint)payload.Length);payload.CopyTo(body,20);int table=20+payload.Length;PutWord(body,table+4,(uint)rel.Length);PutWord(body,table+8,(uint)cls.Length);PutWord(body,table+12,(uint)nc);PutWord(body,table+16,1);int slot=table+20;foreach(int q in rel.Concat(cls)){PutWord(body,slot,(uint)q);slot+=4;}data.AsSpan(nt,64*nc+8).CopyTo(body.AsSpan(slot));
        byte[] rebuilt=PackRepackChunk(outerRows,outerTail,true,oi,PackRepackChunk(innerRows,innerTail,false,0,body));var check=Parse(rebuilt);var cg=new AdGraph(check,sdf);var cp=check.Pages.Single(t=>t.Sdf==sdf&&t.Offset==page);
        Need(check.Pages.Count==Pages.Count&&check.Blocks.Count==Blocks.Count&&cp.Objects.Count==p.Objects.Count+6&&cg.Relocations.SetEquals(rel)&&cg.Classes.Keys.ToHashSet().SetEquals(cls),"Donor document/metadata reparse");
        var clone=cp.Objects.Single(t=>t.Offset==newRoot);Need(clone.Name=="Text."+name&&clone.StoredText==label&&clone.Pivot is {Length:8}&&clone.Pivot[6]==x&&clone.Pivot[7]==y&&cg.Ptr(newRoot+188)==newNode&&cg.Ptr(newNode+28)==Translate(Num(r,"labelResource")),"Donor label or position reparse");
        foreach(var v in visual)Need(cp.Objects.Any(o=>o.Offset==Translate(v.At)&&o.Name==v.Name),"Donor hierarchy reparse");
        var links=check.DirectLinks(cp,cg);var link=links.Single(t=>t.Button==newButton&&t.Name==name);Need(links.Count==originalButtons.Count+1&&link.Index==8&&link.Destination==destination&&cg.Ptr(newButton+12)==newRoot&&GraphChain(cg,cg.Ptr(newButton+16),16,24).Count==16,"Donor button/event registration");
        Need(PageScenes(cg,cp).Count==PageScenes(g,p).Count+2&&cg.Word(page+0x114)==9,"Donor scene/auxiliary registration");
        foreach(var old in Pages){int bi=Blocks.FindIndex(b=>b.Sdf==old.Sdf);var np=check.Pages.Single(t=>t.Sdf==check.Blocks[bi].Sdf&&t.Offset==old.Offset);Need(np.Name==old.Name&&np.Objects.Count==old.Objects.Count+(old==p?6:0),"Unrelated page count");foreach(var ob in old.Objects){var a=np.Objects.Single(t=>t.Offset==ob.Offset);Need(a.Name==ob.Name&&a.Class==ob.Class&&a.Parent==ob.Parent&&a.Uid==ob.Uid&&a.StoredText==ob.StoredText&&a.TextureUid==ob.TextureUid&&(a.Pivot??Array.Empty<float>()).SequenceEqual(ob.Pivot??Array.Empty<float>())&&(a.Scale??Array.Empty<float>()).SequenceEqual(ob.Scale??Array.Empty<float>()),"Original object changed");}}
        return rebuilt;
    }
}
