using System.Buffers.Binary;
using System.Text;

namespace DSF.MenusMaster.Core;

public sealed record LocalizationEntry(uint Id,string Text,int TableOffset);
public sealed record LocalizationTableInfo(int Offset,int Entries,int PoolBytes,int AllocationBytes,int GrowthBytes);
public sealed record LocalizationInspection(string Sha256,IReadOnlyList<LocalizationEntry> Entries,IReadOnlyList<LocalizationTableInfo> Tables);
public sealed record LocalizationReplacement(uint Id,string ExpectedText,string Text);
public sealed record LocalizationAddition(uint Id,int TableOffset,string Text);

public sealed partial class Package {
    // Standalone dependency compiler. No GUI journal trust is granted to its outputs.
    // The enclosing NONR allocation and every outer entry remain at their original offsets.
    static readonly UnicodeEncoding LocalizationUtf16=new(false,false,true);
    sealed record LocTable(Entry Owner,Entry Table,List<RepackEntry> ParentRows,byte[] ParentTail,List<RepackEntry> Rows,byte[] Tail,int ExtraPadding,LocalizationEntry[] Entries);
    static int LocAlign(int n,int alignment)=>checked((n+alignment-1)&~(alignment-1));
    static int LocPoolOffset(List<RepackEntry> rows){int cursor=16+16*rows.Count;for(int i=0;i<rows.Count;i++){var r=rows[i];cursor=LocAlign(checked(cursor+r.Label.Length),1<<(int)((r.Meta>>16)&255));if(i==2)return cursor;cursor=checked(cursor+r.Body.Length);}throw new InvalidDataException("Missing localization pool");}
    static int LocMaxTable(LocTable t)=>t.Owner.Length-t.ParentRows[0].Offset-t.ParentTail.Length;
    static int LocGrowth(LocTable t)=>Math.Max(0,((LocMaxTable(t)&~15)-t.Rows[2].Offset-t.Tail.Length-t.ExtraPadding-t.Rows[2].Body.Length)&~1);
    static byte[] PackLocTable(List<RepackEntry> rows,byte[] tail,int extra){var raw=PackTextureChunk(rows,tail,16);if(extra==0)return raw;int old=raw.Length;Array.Resize(ref raw,checked(old+extra));Array.Fill(raw,(byte)62,old,extra);PutWord(raw,4,(uint)raw.Length);return raw;}
    List<LocTable> ReadLocalizationTablesForWriting(){
        Need(Blocks.Count==0&&Textures.Count==0,"Standalone localization dependency required");
        var roots=Directory.Where(e=>e.Parent==0).ToArray();
        Need(roots.Length>=2&&roots.Last().Tag=="BINF"&&roots.All(e=>e.Tag is "SPOO" or "SSIC" or "BINF"),"Unsupported localization root profile");
        var result=new List<LocTable>();var seen=new HashSet<uint>();
        foreach(var spool in roots.Where(e=>e.Tag=="SPOO")){
            var owner=Directory.Single(e=>e.Parent==spool.Offset&&e.Tag=="NONR");
            Need(Directory.Count(e=>e.Parent==spool.Offset)==1&&owner.Offset-spool.Offset==4096,"Unsupported localization spool");
            var table=Directory.Single(e=>e.Parent==owner.Offset&&e.Tag=="SLRR");
            var parentRaw=data.AsSpan(owner.Offset,owner.Length).ToArray();
            var (parents,pt)=ReadTextureChunk(parentRaw,4096,new[]{"SLRR"});
            Need(parents.Count==1&&parents[0].Offset==4096&&table.Offset==owner.Offset+4096&&PackTextureChunk(parents,pt,4096).AsSpan().SequenceEqual(parentRaw),"NONR round-trip mismatch");
            var raw=data.AsSpan(table.Offset,table.Length).ToArray();int extra=0;List<RepackEntry> rows;byte[] tail;
            try{(rows,tail)=ReadTextureChunk(raw,16,new[]{"SLRH","SLRC","SLRS"});}
            catch(InvalidDataException){
                // One stock table has an additional full 16-byte padding block.
                Need(raw.Length>=32&&raw.AsSpan(raw.Length-16).ToArray().All(v=>v==62),"Unsupported SLRR padding");
                var normalized=raw[..^16];PutWord(normalized,4,(uint)normalized.Length);(rows,tail)=ReadTextureChunk(normalized,16,new[]{"SLRH","SLRC","SLRS"});extra=16;
            }
            Need(rows.Select(r=>r.Tag).SequenceEqual(new[]{"SLRH","SLRC","SLRS"})&&PackLocTable(rows,tail,extra).AsSpan().SequenceEqual(raw),"SLRR round-trip mismatch");
            var h=rows[0];var c=rows[1];var p=rows[2];
            Need(h.Body.Length==16&&ReadWord(h.Body,4)==0&&ReadWord(h.Body,8)==2&&ReadWord(h.Body,12)==0x100626a0&&h.Offset==64&&h.Meta is 0x42c01 or 0x42b01,"Unsupported localization header");
            Need(c.Meta==h.Meta-1&&p.Meta==h.Meta-0x301,"Unsupported localization metadata");
            int n=checked((int)ReadWord(h.Body,0));Need(n>0&&n<=100000&&c.Body.Length==8*n&&p.Body.Length%2==0,"Invalid localization table extent");
            var entries=new LocalizationEntry[n];int cursor=0;uint previous=0;
            for(int i=0;i<n;i++){
                int off=checked((int)ReadWord(c.Body,i*8));uint id=ReadWord(c.Body,i*8+4);
                Need(off==cursor&&(i==0||id>previous)&&seen.Add(id),"Shared, unordered or duplicate localization entry unsupported");
                int end=cursor;while(end<=p.Body.Length-2&&BinaryPrimitives.ReadUInt16LittleEndian(p.Body.AsSpan(end,2))!=0){end+=2;Need(end-cursor<=65536,"Localization string length limit");}
                Need(end<=p.Body.Length-2,"Unterminated localization entry");entries[i]=new(id,LocalizationUtf16.GetString(p.Body,cursor,end-cursor),table.Offset);cursor=end+2;previous=id;
            }
            Need(cursor==p.Body.Length,"Unowned localization pool bytes");result.Add(new(owner,table,parents,pt,rows,tail,extra,entries));
        }
        Need(result.Count>0&&Directory.Count(e=>e.Tag=="SLRR")==result.Count,"Unrecognized localization table ancestry");return result;
    }
    public static LocalizationInspection InspectLocalizationPackage(byte[] source){
        var p=Parse(source,true);var tables=p.ReadLocalizationTablesForWriting();return new(p.Sha256,Array.AsReadOnly(tables.SelectMany(t=>t.Entries).ToArray()),Array.AsReadOnly(tables.Select(t=>new LocalizationTableInfo(t.Table.Offset,t.Entries.Length,t.Rows[2].Body.Length,t.Owner.Length,LocGrowth(t))).ToArray()));
    }
    public static byte[] CompileLocalizationReplacements(byte[] source,string expectedSha256,IEnumerable<LocalizationReplacement> replacements)=>
        CompileLocalizationEdits(source,expectedSha256,replacements,Array.Empty<LocalizationAddition>());

    // Only the two complementary observed PC package profiles are accepted for insertion.
    // Hashes bind the caller's inspected snapshots; they do not prove native runtime acceptance.
    public static byte[] CompileLocalizationEdits(byte[] source,string expectedSha256,IEnumerable<LocalizationReplacement> replacements,
        IEnumerable<LocalizationAddition> additions,byte[]? companion=null,string? expectedCompanionSha256=null){
        var p=Parse(source,true);Need(p.Sha256==expectedSha256,"Localization source hash mismatch");var tables=p.ReadLocalizationTablesForWriting();
        var changes=replacements.Take(4097).ToArray();var added=additions.Take(4097).ToArray();Need(changes.Length+added.Length<=4096,"Localization change count limit");
        var byId=new Dictionary<uint,LocalizationReplacement>();var entries=tables.SelectMany(t=>t.Entries).ToDictionary(e=>e.Id);
        void ValidateText(string text){Need(text!=null&&text.Length<=32768&&!text.Contains('\0'),"Invalid localization text");_=LocalizationUtf16.GetByteCount(text);}
        foreach(var change in changes){Need(change!=null&&change.ExpectedText!=null,"Invalid localization replacement");ValidateText(change.Text);Need(byId.TryAdd(change.Id,change)&&entries.TryGetValue(change.Id,out var e)&&e.Text==change.ExpectedText,"Unknown, duplicate or stale localization ID");}
        var occupied=new HashSet<uint>(entries.Keys);var newByTable=new Dictionary<int,List<LocalizationEntry>>();
        if(added.Length>0){
            Need(companion!=null&&expectedCompanionSha256!=null,"Complementary localization package required for new IDs");
            var other=Parse(companion,true);Need(other.Sha256==expectedCompanionSha256&&other.Sha256!=p.Sha256,"Companion localization hash mismatch");var otherTables=other.ReadLocalizationTablesForWriting();
            bool Streamed(Package package,List<LocTable> ts)=>ts.Count==14&&package.Directory.Count(e=>e.Parent==0&&e.Tag=="SSIC")==1;
            bool Global(Package package,List<LocTable> ts)=>ts.Count==1&&!package.Directory.Any(e=>e.Parent==0&&e.Tag=="SSIC");
            Need((Streamed(p,tables)&&Global(other,otherTables))||(Global(p,tables)&&Streamed(other,otherTables)),"Expected complementary loc.sp and global.fchunk profiles");
            occupied.UnionWith(otherTables.SelectMany(t=>t.Entries).Select(e=>e.Id));
            var tableOffsets=tables.Select(t=>t.Table.Offset).ToHashSet();
            foreach(var addition in added){Need(addition!=null&&addition.Id!=0&&tableOffsets.Contains(addition.TableOffset),"Invalid new localization ID or table");ValidateText(addition.Text);Need(occupied.Add(addition.Id),"Localization ID already exists in source, companion or staged additions");
                if(!newByTable.TryGetValue(addition.TableOffset,out var list))newByTable.Add(addition.TableOffset,list=new());list.Add(new(addition.Id,addition.Text,addition.TableOffset));}
        }
        var expected=entries.ToDictionary(x=>x.Key,x=>byId.TryGetValue(x.Key,out var change)?x.Value with{Text=change.Text}:x.Value);
        foreach(var e in newByTable.Values.SelectMany(x=>x))expected.Add(e.Id,e);
        var output=(byte[])p.data.Clone();
        foreach(var t in tables.Where(t=>t.Entries.Any(e=>byId.ContainsKey(e.Id))||newByTable.ContainsKey(t.Table.Offset))){
            var target=t.Entries.Select(e=>expected[e.Id]).Concat(newByTable.TryGetValue(t.Table.Offset,out var fresh)?fresh:Enumerable.Empty<LocalizationEntry>()).OrderBy(e=>e.Id).ToArray();
            Need(target.Length<=100000,"Localization entry count limit");var header=(byte[])t.Rows[0].Body.Clone();PutWord(header,0,(uint)target.Length);
            var codes=new byte[checked(8*target.Length)];using var pool=new MemoryStream();
            for(int i=0;i<target.Length;i++){var e=target[i];PutWord(codes,i*8,checked((uint)pool.Length));PutWord(codes,i*8+4,e.Id);var encoded=LocalizationUtf16.GetBytes(e.Text);Need(pool.Length+encoded.Length+2<=LocMaxTable(t),"Localization table allocation exceeded");pool.Write(encoded);pool.WriteByte(0);pool.WriteByte(0);}
            var rows=t.Rows.ToList();rows[0]=rows[0] with{Body=header};rows[1]=rows[1] with{Body=codes};rows[2]=rows[2] with{Body=pool.ToArray()};
            // SLRC growth can shift SLRS; compute the actual aligned position, not the original offset.
            Need(LocAlign(checked(LocPoolOffset(rows)+rows[2].Body.Length+t.Tail.Length),16)+t.ExtraPadding<=LocMaxTable(t),"Edits exceed fixed NONR allocation (including ID lookup records)");
            var table=PackLocTable(rows,t.Tail,t.ExtraPadding);var parents=t.ParentRows.ToList();parents[0]=parents[0] with{Body=table};
            var packed=PackTextureChunk(parents,t.ParentTail,4096);Need(packed.Length==t.Owner.Length,"Edit would change fixed NONR allocation; use smaller batches");packed.CopyTo(output,t.Owner.Offset);
        }
        var verified=Parse(output,true);var after=verified.ReadLocalizationTablesForWriting();var afterEntries=after.SelectMany(t=>t.Entries).ToArray();
        Need(afterEntries.Length==expected.Count&&after.Count==tables.Count&&p.Directory.Where(e=>e.Parent==0).SequenceEqual(verified.Directory.Where(e=>e.Parent==0)),"Localization inventory or outer directory changed");
        foreach(var e in afterEntries)Need(expected.TryGetValue(e.Id,out var want)&&want==e,"Localization output verification failed");
        var decoded=verified.ReadDependencyCatalog();Need(decoded.Conflicts.Count==0&&decoded.Strings.Count==expected.Count&&afterEntries.All(e=>decoded.Strings.TryGetValue(e.Id.ToString(System.Globalization.CultureInfo.InvariantCulture),out var text)&&text==e.Text),"Localization decoder parity failed");
        return output;
    }
}
