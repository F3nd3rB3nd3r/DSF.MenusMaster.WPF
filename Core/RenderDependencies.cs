using System.Buffers.Binary;
using System.Text;
using System.Text.RegularExpressions;
namespace DSF.MenusMaster.Core;

public sealed record FontGlyph(int X,int Y,int Width,int Height,int BearingX,int BearingY,int Advance);
public sealed record BitmapFont(string Hash,int TextureCount,string AtlasUid,int Tracking,int LineGap,int Height,int Space,int Tab,IReadOnlyDictionary<int,FontGlyph> Glyphs,IReadOnlyDictionary<(int,int),int> Pairs);
public sealed record DependencyCatalog(IReadOnlyDictionary<string,string> Strings,IReadOnlyDictionary<string,BitmapFont> Fonts,IReadOnlySet<string> Conflicts);
public sealed record TextureSource(Package Package,Texture Texture);
public sealed record FontSource(BitmapFont Font,TextureSource Atlas);
public sealed record GlyphPlacement(FontGlyph Glyph,int Code,bool Fallback,double X,double Y);
public sealed record TextRun(IReadOnlyList<GlyphPlacement> Glyphs,double Y,double Width);
public sealed record TextLayout(IReadOnlyList<TextRun> Runs,double Width,double Height,double[] Scale,bool Wrapped=false,bool Truncated=false,int TotalLines=0);
public sealed record PreparedText(TextLayout Layout,FontSource Font,uint Color,int Alignment,double[]? ObjectScale);

public sealed partial class Package {
    /// <summary>Independent SLRH/SLRC/SLRS and FNTD decoder. No game code execution.</summary>
    public DependencyCatalog ReadDependencyCatalog(){
        var strings=new Dictionary<string,string>(StringComparer.Ordinal);var fonts=new Dictionary<string,BitmapFont>(StringComparer.Ordinal);var conflicts=new HashSet<string>(StringComparer.Ordinal);
        int H(int a){Extent(a,2);return BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(a,2));}
        int S(int a){Extent(a,2);return BinaryPrimitives.ReadInt16LittleEndian(data.AsSpan(a,2));}
        foreach(var group in Directory.GroupBy(e=>e.Parent)){
            Entry? One(string tag){var a=group.Where(e=>e.Tag==tag).ToArray();Need(a.Length<=1,"Duplicate "+tag);return a.SingleOrDefault();}
            if(group.Any(e=>e.Tag is "SLRH" or "SLRC" or "SLRS")){
                var head=One("SLRH")??throw new InvalidDataException("Incomplete localization");var codes=One("SLRC")??throw new InvalidDataException("Incomplete localization");var pool=One("SLRS")??throw new InvalidDataException("Incomplete localization");Need(head.Length>=12&&pool.Length%2==0,"Incomplete localization");int n=I(head.Offset);Need(n<=1000000&&codes.Length==8L*n&&U(head.Offset+8)==2,"Unsupported localization layout");var decoded=new Dictionary<int,string>();var decoder=new UnicodeEncoding(false,false,true);
                for(int i=0;i<n;i++){int a=codes.Offset+8*i,off=I(a);string id=U(a+4).ToString(System.Globalization.CultureInfo.InvariantCulture);Need(off%2==0&&off<pool.Length,"Invalid string offset");if(!decoded.TryGetValue(off,out var text)){int end=off;while(end<=pool.Length-2&&H(pool.Offset+end)!=0){end+=2;Need(end-off<=65536,"Localization string length limit");}Need(end<=pool.Length-2,"Unterminated localization");text=decoder.GetString(data,pool.Offset+off,end-off);decoded.Add(off,text);}if(conflicts.Contains(id))continue;if(strings.TryGetValue(id,out var old)&&old!=text){strings.Remove(id);conflicts.Add(id);}else strings[id]=text;}
            }
            foreach(var r in group.Where(e=>e.Tag=="FNTD")){int a=r.Offset;Need(r.Length>=32,"Font header");int tc=I(a),gc=I(a+4),pc=I(a+8);string hash=U(a+12).ToString("x8",System.Globalization.CultureInfo.InvariantCulture);Need(tc>0&&tc<=64&&gc<=65536&&pc<=1000000,"Font count bounds");int first=32+tc*16,pair=first+gc*20;Need(pair+pc*6L==r.Length&&!fonts.ContainsKey(hash),"Invalid font layout");var glyphs=new Dictionary<int,FontGlyph>();var pairs=new Dictionary<(int,int),int>();int previous=-1;
                for(int i=0;i<gc;i++){int q=a+first+i*20,code=H(q);Need(code>previous&&H(q+18)<tc,"Invalid glyph");previous=code;glyphs.Add(code,new(H(q+2),H(q+4),H(q+6),H(q+8),S(q+10),S(q+12),S(q+14)));}
                for(int i=0;i<pc;i++){int q=a+pair+i*6;pairs.TryAdd((H(q),H(q+2)),S(q+4));}fonts.Add(hash,new(hash,tc,Hex(a+32,8),S(a+16),S(a+18),S(a+20),S(a+22),S(a+24),glyphs,pairs));
            }
        }return new(strings,fonts,conflicts);
    }
    internal static bool SameTexture(TextureSource a,TextureSource b)=>a.Texture.Length==b.Texture.Length&&a.Package.data.AsSpan(a.Texture.Offset,a.Texture.Length).SequenceEqual(b.Package.data.AsSpan(b.Texture.Offset,b.Texture.Length));
}

/// <summary>Deterministic local-preferred texture resolution; conflicting external assets never silently win.</summary>
public sealed class RenderDependencySet {
    public IReadOnlyDictionary<string,string> Strings {get;}
    public IReadOnlyDictionary<string,FontSource> Fonts {get;}
    public IReadOnlyDictionary<string,TextureSource?> Textures {get;}
    public IReadOnlySet<string> StringConflicts {get;}
    public IReadOnlySet<string> FontConflicts {get;}
    readonly Dictionary<string,TextureSource?> local;
    readonly bool rawLocalizationIds;
    RenderDependencySet(RenderDependencySet original){local=original.local;Strings=original.Strings;Fonts=original.Fonts;Textures=original.Textures;StringConflicts=original.StringConflicts;FontConflicts=original.FontConflicts;rawLocalizationIds=true;}
    public RenderDependencySet WithRawLocalizationIds()=>rawLocalizationIds?this:new RenderDependencySet(this);
    static Dictionary<string,TextureSource?> Index(IEnumerable<Package> packages){var map=new Dictionary<string,TextureSource?>(StringComparer.Ordinal);foreach(var p in packages)foreach(var t in p.Textures){var item=new TextureSource(p,t);if(!map.TryGetValue(t.Uid,out var old))map.Add(t.Uid,item);else if(old!=null&&!Package.SameTexture(old,item))map[t.Uid]=null;}return map;}
    static bool SameFont(BitmapFont a,BitmapFont b)=>a.Hash==b.Hash&&a.TextureCount==b.TextureCount&&a.AtlasUid==b.AtlasUid&&a.Tracking==b.Tracking&&a.LineGap==b.LineGap&&a.Height==b.Height&&a.Space==b.Space&&a.Tab==b.Tab&&a.Glyphs.Count==b.Glyphs.Count&&a.Pairs.Count==b.Pairs.Count&&a.Glyphs.All(x=>b.Glyphs.TryGetValue(x.Key,out var g)&&g==x.Value)&&a.Pairs.All(x=>b.Pairs.TryGetValue(x.Key,out int v)&&v==x.Value);
    public RenderDependencySet(Package package,IEnumerable<Package> dependencies){var all=new[]{package}.Concat(dependencies).ToArray();if(all.Length>128)throw new InvalidDataException("Dependency count budget");local=Index(new[]{package});Textures=Index(all);var strings=new Dictionary<string,string>(StringComparer.Ordinal);var fonts=new Dictionary<string,BitmapFont>(StringComparer.Ordinal);var conflicts=new HashSet<string>(StringComparer.Ordinal);var fontConflicts=new HashSet<string>(StringComparer.Ordinal);
        foreach(var p in all){var c=p.ReadDependencyCatalog();conflicts.UnionWith(c.Conflicts);foreach(var (id,t) in c.Strings){if(strings.TryGetValue(id,out var old)&&old!=t)conflicts.Add(id);else strings[id]=t;}foreach(var (hash,f) in c.Fonts){if(fonts.TryGetValue(hash,out var old)){if(!SameFont(old,f))fontConflicts.Add(hash);}else fonts.Add(hash,f);}}
        foreach(string id in conflicts)strings.Remove(id);Strings=strings;StringConflicts=conflicts;FontConflicts=fontConflicts;Fonts=fonts.Where(x=>!fontConflicts.Contains(x.Key)&&x.Value.TextureCount==1&&Textures.GetValueOrDefault(x.Value.AtlasUid)!=null).ToDictionary(x=>x.Key,x=>new FontSource(x.Value,Textures[x.Value.AtlasUid]!));
    }
    public TextureSource? ResolveTexture(string uid)=>local.TryGetValue(uid,out var t)?t:Textures.GetValueOrDefault(uid);
    public static string? FontHash(string s){uint c=0;foreach(char ch in s){if(ch>127)return null;c^=ch;for(int i=0;i<8;i++)c=(c>>1)^((c&1)!=0?0xedb88320u:0u);}return (c^0xffffffffu).ToString("x8",System.Globalization.CultureInfo.InvariantCulture);}
    internal static bool JsWhitespace(char c)=>c is ' ' or '\t' or '\n' or '\v' or '\f' or '\r' or '\u00a0' or '\u1680' or '\u2028' or '\u2029' or '\u202f' or '\u205f' or '\u3000' or '\ufeff'||c>='\u2000'&&c<='\u200a';
    public string? ResolveText(string? text){if(text==null)return null;var match=Regex.Match(text,@"^ID:([0-9]+)");if(match.Success&&text[match.Length..].All(JsWhitespace))return rawLocalizationIds?"ID:"+match.Groups[1].Value:Strings.GetValueOrDefault(match.Groups[1].Value);return text;}
}

/// <summary>Bounded authored bitmap layout, mirroring pc_text.js. Not native rich text or shaping.</summary>
public static class BitmapTextLayout {
    static double F(double x)=>RenderMatrix.F(x);
    static readonly Dictionary<int,double> Spacing=new(){{0x20,1},{0xA0,1},{0x115F,1},{0x1160,1},{0x2000,2},{0x2001,1},{0x2002,.5},{0x2003,1},{0x2004,1},{0x2005,1},{0x2006,.5},{0x2007,1},{0x2008,.5},{0x2009,.25},{0x202F,.5},{0x3000,1},{0x3164,1},{0xFFA0,1}};
    static readonly HashSet<int> Invisible=new(){0xF0B,0xF0C,0x200B,0x200C,0x200D,0x200E,0x200F,0x2027,0x202A,0x202B,0x202C,0x202D,0x202E,0xFEFF,0xFFF9,0xFFFA,0xFFFB};
    static bool Break(int code)=>code is 10 or 11 or 12 or 13 or 0x2028 or 0x2029;
    internal static LocalizationGlyphReport InspectGlyphCoverage(BitmapFont font,string text){
        var missing=new SortedSet<int>();var unsupported=new SortedSet<int>();
        for(int i=0;i<text.Length;i++){
            int c=text[i];
            if(char.IsHighSurrogate(text[i])&&i+1<text.Length&&char.IsLowSurrogate(text[i+1])){unsupported.Add(char.ConvertToUtf32(text[i],text[i+1]));i++;continue;}
            if(char.IsSurrogate(text[i])||(!Break(c)&&c<32&&c!=9)||(c==9&&font.Tab<=0)){unsupported.Add(c);continue;}
            if(Break(c)||c==9||Spacing.ContainsKey(c)||c==0x200a||Invisible.Contains(c))continue;
            if(!font.Glyphs.ContainsKey(c))missing.Add(c);
        }
        return new(missing.ToArray(),unsupported.ToArray());
    }
    static bool ScaleOk(double[] scale)=>scale.Length==2&&scale.All(v=>double.IsFinite(v)&&v>0&&v<=10);
    public static TextLayout? Layout(string text,BitmapFont font,double[] scale,int limit=128){if(string.IsNullOrEmpty(text)||text.Length>limit||font.TextureCount!=1||!ScaleOk(scale))return null;double sx=F(scale[0]),sy=F(scale[1]),pen=0,y=0,width=0,bottom=0;int prev=0;var runs=new List<TextRun>();var glyphRun=new List<GlyphPlacement>();
        void Finish(){double lineWidth=glyphRun.Count>0?Math.Max(0,F(pen-font.Tracking)):pen;runs.Add(new(glyphRun,F(y*sy),F(lineWidth*sx)));width=Math.Max(width,lineWidth);bottom=Math.Max(bottom,F(y+font.Height));y=F(y+F(font.Height+font.LineGap));glyphRun=new();pen=0;}
        for(int i=0;i<text.Length;i++){int code=text[i];if(!Break(code)&&code<32&&code!=9||code>=0xd800&&code<=0xdfff)return null;if(Break(code)){if(runs.Count==10)return null;if(code==13&&i+1<text.Length&&text[i+1]==10)i++;Finish();}else if(code==9){if(font.Tab<=0)return null;double stop=(Math.Floor(pen/font.Tab)+1)*font.Tab;pen=F(pen+font.Space>stop?stop+font.Tab:stop);}else if(Spacing.TryGetValue(code,out var spacing))pen=F(pen+F(font.Space*spacing));else if(code==0x200a)pen=F(pen+1);else if(!Invisible.Contains(code)){bool found=font.Glyphs.TryGetValue(code,out var glyph);glyph??=font.Glyphs.GetValueOrDefault(0x5f);if(glyph==null)return null;pen=F(pen+font.Pairs.GetValueOrDefault((prev,code)));glyphRun.Add(new(glyph,code,!found,F(F(pen+glyph.BearingX)*sx),F(glyph.BearingY*sy)));pen=F(pen+F(glyph.Advance+font.Tracking));}prev=code;}
        if(glyphRun.Count>0){if(runs.Count==10)return null;Finish();}return new(runs,F(width*sx),F(bottom*sy),new[]{sx,sy});
    }
    public static TextLayout? LayoutWrapped(string text,BitmapFont font,double[] scale,double[] box){if(string.IsNullOrEmpty(text)||text.Length>8192||!ScaleOk(scale)||box.Length!=2||box.Any(v=>!double.IsFinite(v)||v<=0||v>16384)||text.Any(c=>c<9||c>=14&&c<32||char.IsSurrogate(c)))return null;double sx=F(scale[0]),sy=F(scale[1]),limit=F(box[0]),maxHeight=F(box[1]),lineHeight=F(font.Height*sy),step=F(F(font.Height+font.LineGap)*sy);if(lineHeight<=0||step<=0)return null;var runs=new List<TextRun>();bool truncated=false;int total=0;
        TextLayout? Measure(string s)=>Layout(s,font,scale,8192);
        bool Push(string line){var m=line.Length>0?Measure(line):null;if(line.Length>0&&m==null)return false;double y=F(total*step);if(++total>512)return false;if(y+lineHeight>maxHeight+1e-5){truncated=true;return true;}var r=m?.Runs.FirstOrDefault();runs.Add(new(r?.Glyphs??Array.Empty<GlyphPlacement>(),y,r?.Width??0));return true;}
        var paragraphs=Regex.Split(text,"\\r\\n|[\\n\\v\\f\\r\\u2028\\u2029]");for(int i=0;i<paragraphs.Length;i++){string paragraph=paragraphs[i];if(i==paragraphs.Length-1&&paragraph.Length==0)break;string line="",pending="";foreach(Match token in Regex.Matches(paragraph,"[ \\t]+|[^ \\t]+")){string t=token.Value;if(t.All(c=>c==' '||c=='\t')){pending+=t;continue;}string candidate=line+pending+t;var m=Measure(candidate);if(m==null)return null;if(m.Width<=limit){line=candidate;pending="";continue;}if(line.All(RenderDependencySet.JsWhitespace)||!Push(line))return null;var next=Measure(t);if(next==null||next.Width>limit)return null;line=t;pending="";}if(pending.Length>0&&line.Length>0){var m=Measure(line+pending);if(m==null)return null;if(m.Width<=limit)line+=pending;}if(!Push(line))return null;}
        return new(runs,runs.Select(r=>r.Width).DefaultIfEmpty(0).Max(),runs.Count>0?F(runs[^1].Y+lineHeight):0,new[]{sx,sy},true,truncated,total);
    }
}

public sealed partial class Package {
    Dictionary<int,PreparedText> PrepareTextMetrics(Page p,AdGraph g,RenderDependencySet deps,int W,int H,SceneSample? textScaleSample=null,List<string>? diagnostics=null,SceneSample? alignmentSample=null){var result=new Dictionary<int,PreparedText>();foreach(var o in p.Objects.Where(o=>o.Class=="CObjectText")){
        int a=o.Offset;if(g.Ptr(a+0xc0) is not int node||g.Classes.GetValueOrDefault(node)!="IResNode"||g.Ptr(node+4) is not int name)continue;string? hash=RenderDependencySet.FontHash(g.Name(name));if(hash==null||!deps.Fonts.TryGetValue(hash,out var font))continue;string? text=deps.ResolveText(o.StoredText);if(text==null||text.All(RenderDependencySet.JsWhitespace))continue;
        var storedScale=RenderTyped(g,a+0xd4,"CSizeBase2D<1>",2);var fs=storedScale??new double[]{1,1};var channels=textScaleSample?.Values.GetValueOrDefault(a);bool scaleApplied=false;if(channels!=null&&(channels.ContainsKey(107)||channels.ContainsKey(108))){if(storedScale!=null&&TextScalePreview.TryResolve(storedScale,channels,out var sampled)){fs=sampled;scaleApplied=true;}else diagnostics?.Add($"{a}:text-scale sample outside bounded positive font profile; stored scale retained");}var constraint=Constraint(g,o);bool ext=fs.All(v=>double.IsFinite(v)&&Math.Abs(v)<=32)&&constraint==null&&o.Scale is {Length:2}&&o.Scale.All(v=>v==1)&&fs.Any(v=>v<=0||v>10);if(ext&&fs.Any(v=>v==0))continue;var scale=ext?new double[]{1,1}:fs;var metrics=constraint!=null?BitmapTextLayout.LayoutWrapped(text,font.Font,scale,new[]{constraint[0]*W,constraint[1]*H}):BitmapTextLayout.Layout(text,font.Font,scale);var atlas=font.Atlas.Texture;if(metrics==null||metrics.Width<=0||metrics.Height<=0||metrics.Runs.Any(r=>r.Glyphs.Any(v=>v.Glyph.X+v.Glyph.Width>atlas.Width||v.Glyph.Y+v.Glyph.Height>atlas.Height))){if(scaleApplied)diagnostics?.Add($"{a}:sampled text-scale font layout unsupported");continue;}
        int alignment=(int)g.Word(a+0xc8);if(alignmentSample!=null&&alignmentSample.Values.TryGetValue(a,out var alignmentChannels)&&alignmentChannels.TryGetValue(119,out double sampledAlignment))alignment=ActivationChannelPreview.ApplyAlignment(alignment,sampledAlignment);
        result.Add(a,new(metrics,font,g.Word(a+0xc4),alignment,ext?fs:null));
    }return result;}
    public IReadOnlyDictionary<int,PreparedText> ReadPreparedText(int sdf,int page,RenderDependencySet dependencies,int W=1280,int H=720,SceneSample? textScaleSample=null,SceneSample? alignmentSample=null){Need(W>0&&H>0&&W<=8192&&H<=8192,"Viewport bounds");var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page&&x.Version==173);return PrepareTextMetrics(p,RenderGraph(sdf),dependencies,W,H,textScaleSample,alignmentSample:alignmentSample);}
}
