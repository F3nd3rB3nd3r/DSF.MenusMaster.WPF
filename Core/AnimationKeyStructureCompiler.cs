using System.Buffers.Binary;
using System.Text;

namespace DSF.MenusMaster.Core;

public sealed partial class Package {
    // Independent relocatable SDF/ordinary CHNK repacker. Streamed SPOI/SSIC
    // containers are intentionally rejected. Production editor remains on the
    // authenticated reference backend until actual managed runtime parity.
    private sealed record RepackEntry(string Tag,int Offset,uint Meta,byte[] Body,byte[] Label);
    private static uint ReadWord(byte[] b,int at){Need(at>=0&&at<=b.Length-4,"Repack read extent");return BinaryPrimitives.ReadUInt32LittleEndian(b.AsSpan(at,4));}
    private static void PutWord(byte[] b,int at,uint v){Need(at>=0&&at<=b.Length-4,"Repack write extent");BinaryPrimitives.WriteUInt32LittleEndian(b.AsSpan(at,4),v);}
    private static int AlignTo(int x,int a)=>checked((x+a-1)&~(a-1));
    private static (List<RepackEntry> Rows,byte[] Tail) ReadRepackChunk(byte[] raw,bool outer){
        Need(raw.Length>=16&&Encoding.ASCII.GetString(raw,0,4)=="CHNK"&&ReadWord(raw,4)==raw.Length&&ReadWord(raw,12)==3,"Ordinary CHNK required");
        int n=checked((int)ReadWord(raw,8)),align=outer?4096:16;Need(n>0&&n<=16&&16+16*n<=raw.Length,"CHNK directory count");
        byte[] Label(int s,int e){Need(s>=0&&e>=s&&e<=raw.Length,"CHNK gap extent");int k=e;while(k>s&&raw[k-1]==62)k--;var a=raw.AsSpan(s,k-s).ToArray();Need(a.All(v=>v>=32&&v<127&&v!=62)&&AlignTo(s+a.Length,align)==e,"Unsupported CHNK padding");return a;}
        var rows=new List<RepackEntry>();int cursor=16+16*n;
        for(int i=0;i<n;i++){int a=16+16*i,off=checked((int)ReadWord(raw,a+4)),len=checked((int)ReadWord(raw,a+12));string tag=Encoding.ASCII.GetString(raw,a,4);uint meta=ReadWord(raw,a+8);Need((outer?(i==0?tag=="PCKG":tag=="SDFF"):n==1&&tag=="SDFD")&&((meta>>16)&255)==(outer?12u:4u)&&len>0&&off>=cursor&&off<=raw.Length-len,"Unsupported ordinary CHNK entry; streamed SP protected");rows.Add(new(tag,off,meta,raw.AsSpan(off,len).ToArray(),Label(cursor,off)));cursor=off+len;}
        return (rows,Label(cursor,raw.Length));
    }
    private static byte[] PackRepackChunk(List<RepackEntry> rows,byte[] tail,bool outer,int replace=-1,byte[]? body=null){
        int align=outer?4096:16,cursor=16+16*rows.Count;var offsets=new List<int>();
        for(int i=0;i<rows.Count;i++){cursor=AlignTo(checked(cursor+rows[i].Label.Length),align);offsets.Add(cursor);cursor=checked(cursor+(i==replace?body!.Length:rows[i].Body.Length));}
        int total=AlignTo(checked(cursor+tail.Length),align);Need(total<=128*1024*1024,"Container growth limit");var output=new byte[total];Array.Fill(output,(byte)62);Encoding.ASCII.GetBytes("CHNK").CopyTo(output,0);PutWord(output,4,(uint)total);PutWord(output,8,(uint)rows.Count);PutWord(output,12,3);cursor=16+16*rows.Count;
        for(int i=0;i<rows.Count;i++){var r=rows[i];var bytes=i==replace?body!:r.Body;int a=16+16*i;Encoding.ASCII.GetBytes(r.Tag).CopyTo(output,a);PutWord(output,a+4,(uint)offsets[i]);PutWord(output,a+8,r.Meta);PutWord(output,a+12,(uint)bytes.Length);r.Label.CopyTo(output,cursor);bytes.CopyTo(output,offsets[i]);cursor=offsets[i]+bytes.Length;}tail.CopyTo(output,cursor);return output;
    }
    public byte[] CompileAnimationKeyStructure(int sdf,int page,string id,int index,bool insert,float frame=0,float value=0){
        Need(CanCompile,"Authenticated original or replay-verified session required");var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page&&x.Version==173);var g=new AdGraph(this,sdf);var r=ReadCurves(p,g,true).Single(x=>x.Id==id);int count=r.Keys.Count;
        Need(insert?count<128&&index>0&&index<count:count>2&&index>0&&index<count-1,"Only interior keys; preserve endpoints");if(insert)Need(float.IsFinite(frame)&&float.IsFinite(value)&&(r.Channel==58?value>=0&&value<=1:Math.Abs(value)<=32)&&frame>r.Keys[index-1].Frame&&frame<r.Keys[index].Frame&&frame>=Math.Min(r.First,r.Last)&&frame<=Math.Max(r.First,r.Last),"New frame/value bounds");
        Need(r.Keys.All(k=>Enumerable.Range(1,43).All(i=>!g.Classes.ContainsKey(k.Offset+i))),"Interior class registration protected");
        var (outerRows,outerTail)=ReadRepackChunk(data,true);int oi=outerRows.FindIndex(x=>x.Tag=="SDFF"&&x.Offset+32==sdf);Need(oi>=1&&PackRepackChunk(outerRows,outerTail,true).AsSpan().SequenceEqual(data),"Original outer profile");var innerRaw=outerRows[oi].Body;var (innerRows,innerTail)=ReadRepackChunk(innerRaw,false);Need(innerRows[0].Offset==32&&PackRepackChunk(innerRows,innerTail,false).AsSpan().SequenceEqual(innerRaw),"Original SDF container");
        int end=checked(g.Start+g.Size),nr=I(end+4),nv=I(end+8),nc=I(end+12),rt=end+20,ct=checked(rt+4*nr),nt=checked(ct+4*nv),tail=checked(nt+64*nc);
        Need(tail+8-sdf==innerRows[0].Body.Length&&g.Size%4==0,"SDF extent/alignment");var rel=Enumerable.Range(0,nr).Select(i=>I(rt+4*i)).ToList();var cls=Enumerable.Range(0,nv).Select(i=>I(ct+4*i)).ToList();var payload=new byte[g.Size+(insert?44:0)];data.AsSpan(g.Start,g.Size).CopyTo(payload);
        int an=g.Ptr(r.Track+4)??throw new InvalidDataException("Animator"),h=g.Ptr(an+20)??throw new InvalidDataException("Holder"),envelope=g.Ptr(h+12)??throw new InvalidDataException("Envelope");int prev=r.Keys[index-1].Offset,next=r.Keys[insert?index:index+1].Offset,old=r.Keys[index].Offset;var expected=r.Keys.ToList();
        if(insert){Need(!rel.Any(q=>g.Word(q)>=g.Size&&g.Word(q)<payload.Length),"Growth crosses anomalous relocation");int added=g.Size;payload.AsSpan(old,44).CopyTo(payload.AsSpan(added,44));cls.Add(added);PutWord(payload,prev+4,(uint)added);PutWord(payload,next+8,(uint)added);PutWord(payload,added+4,(uint)next);PutWord(payload,added+8,(uint)prev);rel.Add(added+4);rel.Add(added+8);PutWord(payload,added+12,unchecked((uint)BitConverter.SingleToInt32Bits(frame)));PutWord(payload,added+24,unchecked((uint)BitConverter.SingleToInt32Bits(value)));expected.Insert(index,new AnimationKey(index,added,frame,value,r.Keys[index].Shape));}
        else{PutWord(payload,prev+4,(uint)next);PutWord(payload,next+8,(uint)prev);Need(rel.RemoveAll(q=>q>=old&&q<old+44)==2&&cls.Remove(old),"Retired metadata mismatch");expected.RemoveAt(index);}
        PutWord(payload,envelope+12,(uint)expected.Count);var sdfBytes=new byte[checked(20+payload.Length+20+4*(rel.Count+cls.Count)+64*nc+8)];data.AsSpan(sdf,20).CopyTo(sdfBytes);PutWord(sdfBytes,16,(uint)payload.Length);payload.CopyTo(sdfBytes,20);int table=20+payload.Length;PutWord(sdfBytes,table,0);PutWord(sdfBytes,table+4,(uint)rel.Count);PutWord(sdfBytes,table+8,(uint)cls.Count);PutWord(sdfBytes,table+12,(uint)nc);PutWord(sdfBytes,table+16,1);int slot=table+20;foreach(int q in rel.Concat(cls)){PutWord(sdfBytes,slot,(uint)q);slot+=4;}data.AsSpan(nt,64*nc+8).CopyTo(sdfBytes.AsSpan(slot));var nested=PackRepackChunk(innerRows,innerTail,false,0,sdfBytes);var rebuilt=PackRepackChunk(outerRows,outerTail,true,oi,nested);
        var check=Parse(rebuilt);var cg=new AdGraph(check,sdf);var cp=check.Pages.Single(x=>x.Sdf==sdf&&x.Offset==page);var after=check.ReadCurves(cp,cg,true).Single(x=>x.Id==id);Need(after.Keys.SequenceEqual(expected.Select((k,i)=>k with {Index=i}))&&cg.Classes.Count-g.Classes.Count==(insert?1:-1)&&cg.Relocations.Count-g.Relocations.Count==(insert?2:-2)&&check.Pages.Count==Pages.Count&&check.Blocks.Count==Blocks.Count,"Structural key reparse mismatch");return rebuilt;
    }
}
