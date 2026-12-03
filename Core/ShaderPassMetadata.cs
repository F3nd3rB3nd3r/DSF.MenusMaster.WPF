using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace DSF.MenusMaster.Core;

// Read-only SM3 metadata. CTAB entries describe named hardware registers; PRES
// is retained by hash; the bounded mesh PRES is decoded separately. GPTS words have not been mapped to native
// technique dispatch. Serialized state enums are intentionally not cast to D3D9.
public sealed record EffectParameter(string Name,uint[] Words);
public sealed record ShaderComment(string Tag,int Words,string Sha);
public sealed record ShaderDefinition(int Opcode,uint[] Words);
public sealed record ShaderConstant(string Name,int RegisterSet,int Register,int Count,int Class,int Type,int Rows,int Columns,int Elements,uint[] DefaultWords);
public sealed record ShaderProgramMetadata(string Stage,int Offset,int Bytes,string Sha,int Instructions,IReadOnlyList<ShaderComment> Comments,IReadOnlyList<ShaderConstant> Constants,IReadOnlyList<ShaderDefinition> Definitions);
public sealed record ShaderEffectMetadata(string Uid,int Offset,int Length,string Sha,uint[] VertexWords,uint[] ParameterHeader,IReadOnlyList<EffectParameter> Parameters,uint[] TableWords,IReadOnlyList<ShaderProgramMetadata> Programs);
public sealed record MaterialRegisterBinding(string Parameter,string Stage,int RegisterSet,int Register,int Count,string Kind,uint[] RawWords,string? TextureUid);
public sealed record MaterialPassBinding(string Material,int MaterialOffset,int PassOffset,uint Technique,string Effect,string Shape,bool EffectResolved,IReadOnlyList<MaterialRegisterBinding> Bindings,IReadOnlyList<string> UnmappedParameters);
public sealed partial class Package {
    string ResourceSha(int a,int n){Extent(a,n);return Convert.ToHexString(SHA256.HashData(data.AsSpan(a,n))).ToLowerInvariant();}
    uint[] ResourceWords(int a,int n){Extent(a,checked(4*n));return Enumerable.Range(0,n).Select(i=>U(a+4*i)).ToArray();}
    string ShaderName(int a,int n,bool terminated){Extent(a,n);int end=a;while(end<a+n&&data[end]!=0){Need(data[end]>=32&&data[end]<127,"Non-ASCII shader metadata name");end++;}Need(!terminated||end<a+n,"Unterminated shader metadata name");return Encoding.ASCII.GetString(data,a,end-a);}
    // Scan aligned candidate SM3 signatures inside GPUS only; the strict token
    // and CTAB checks reject accidental signatures in debug/preshader data.
    ShaderProgramMetadata? ReadProgramMetadata(int start,int limit){
        uint version=U(start);if(version is not (0xfffe0300u or 0xffff0300u))return null;
        int a=start+4,instructions=0,ctabs=0;var comments=new List<ShaderComment>();var constants=new List<ShaderConstant>();var defs=new List<ShaderDefinition>();
        try{
            while(a<=limit-4){uint t=U(a);int op=(int)(t&65535);if(t==0xffffu){Need(instructions>0&&ctabs==1,"SM3 program missing CTAB or instructions");return new(version==0xfffe0300u?"VS":"PS",start,a+4-start,ResourceSha(start,a+4-start),instructions,comments,constants,defs);}
                int n=op==65534?(int)((t>>16)&32767):(int)((t>>24)&15);Need(op==65534||op<=96&&!(op>=49&&op<=63),"Unsupported SM3 token");int next=checked(a+4+4*n);Need(next<=limit,"SM3 token extent");
                if(op==65534){Need(n>=1,"Empty shader comment");string tag=ShaderName(a+4,4,false);comments.Add(new(tag,n,ResourceSha(a+4,n*4)));if(tag=="CTAB"){
                    Need(++ctabs==1,"Duplicate CTAB");int b=a+8,size=next-b;
                    void Bound(int q,int l)=>Need(q>=0&&l>=0&&q<=size-l,"CTAB relative extent");
                    uint W(int q){Bound(q,4);return U(b+q);}int Int(int q){uint u=W(q);Need(u<=int.MaxValue,"CTAB integer extent");return (int)u;}
                    int H(int q){Bound(q,2);return BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(b+q,2));}
                    string Name(int q){Bound(q,1);return ShaderName(b+q,size-q,true);}
                    Bound(0,28);Need(W(0)==28&&W(8)==version,"CTAB header/version");int count=Int(12),table=Int(16);Need(count<=4096,"CTAB constant budget");Bound(table,checked(count*20));
                    for(int i=0;i<count;i++){int q=table+20*i,reg=H(q+4),idx=H(q+6),cnt=H(q+8),type=Int(q+12),def=Int(q+16);Need((reg is 2 or 3)&&cnt>0&&H(q+10)==0,"Unsupported CTAB register record");Bound(type,16);Need(H(type+10)==0,"CTAB structures outside scalar/vector/matrix profile");uint[] defaults=Array.Empty<uint>();if(def!=0){Need(reg==2,"Non-float CTAB default outside profile");Bound(def,checked(cnt*16));defaults=ResourceWords(b+def,cnt*4);}constants.Add(new(Name(Int(q)),reg,idx,cnt,H(type),H(type+2),H(type+4),H(type+6),H(type+8),defaults));}
                }}else{instructions++;if(op is 47 or 48 or 81)defs.Add(new(op,ResourceWords(a+4,n)));}a=next;
            }
        }catch(InvalidDataException){return null;}catch(OverflowException){return null;}
        return null;
    }
    public IReadOnlyList<ShaderEffectMetadata> ReadShaderEffectCatalog(){
        var groups=Directory.ToLookup(e=>e.Parent);var result=new List<ShaderEffectMetadata>();
        foreach(var container in Directory.Where(e=>e.Tag=="GPCH")){
            var group=groups[container.Offset];Entry One(string name){var rows=group.Where(e=>e.Tag==name).ToArray();Need(rows.Length==1,"Missing/ambiguous effect chunk: "+name);return rows[0];}
            var id=One("GPCI");var vd=One("GPVD");var pm=One("GPPM");var ts=One("GPTS");var us=One("GPUS");Need(id.Length==8&&vd.Length>=4&&pm.Length>=16&&ts.Length>=4&&vd.Length%4==0&&ts.Length%4==0&&us.Length%4==0,"Invalid effect metadata extent");
            uint[] v=ResourceWords(vd.Offset,vd.Length/4),h=ResourceWords(pm.Offset,4),t=ResourceWords(ts.Offset,ts.Length/4);Need(v[0]<=1024&&v.Length==1+4*v[0]&&h[0]==1&&h[1]==64&&h[2]<=4096&&pm.Length==16+64*h[2]&&t[0]==12&&(t.Length-1)%3==0,"Unsupported GPVD/GPPM/GPTS shape");
            var pars=new List<EffectParameter>();for(int p=pm.Offset+16;p<pm.Offset+pm.Length;p+=64)pars.Add(new(ShaderName(p+36,28,false),ResourceWords(p,9)));
            var programs=new List<ShaderProgramMetadata>();for(int p=us.Offset;p<=us.Offset+us.Length-4;){var row=ReadProgramMetadata(p,us.Offset+us.Length);if(row==null){p+=4;continue;}programs.Add(row);p+=row.Bytes;Need(programs.Count<=64,"Program scan budget");}
            Need(programs.Count==2&&programs.Count(s=>s.Stage=="VS")==1&&programs.Count(s=>s.Stage=="PS")==1,"Unsupported effect program profile");result.Add(new(Hex(id.Offset,8),container.Offset,container.Length,ResourceSha(container.Offset,container.Length),v,h,pars,t,programs));
        }return result;
    }
    public static string DescribeMaterialPassShape(MaterialPass p){
        var raw=p.Parameters.Where(x=>x.Type==11&&x.Words.Length==4&&x.Words[0]==0&&x.Words[2]==0&&x.Words[3]==0).ToLookup(x=>x.Name,StringComparer.Ordinal);
        bool Is(string name,uint value)=>raw[name].Count()==1&&raw[name].Single().Words[1]==value;
        return Is("rs_colorwriteenable",0)&&Is("rs_stencilenable",1)?"stencil-write-shaped":Is("rs_stencilfunc",2)?"stencil-test-shaped":"ordinary-shaped";
    }
    public IReadOnlyList<MaterialPassBinding> ReadMaterialPassBindings(){
        var effects=ReadShaderEffectCatalog().ToLookup(x=>x.Uid,StringComparer.Ordinal);var result=new List<MaterialPassBinding>();
        foreach(var m in ReadMaterialCatalog())foreach(var p in m.Passes){var bindings=new List<MaterialRegisterBinding>();var unmapped=new List<string>();var e=effects[p.Effect].Count()==1?effects[p.Effect].Single():null;
            foreach(var param in p.Parameters){bool found=false;if(e!=null&&param.Words.Length==4&&p.Parameters.Count(x=>x.Name==param.Name)==1){
                var metadata=e.Parameters.Where(x=>x.Name==param.Name).ToArray();
                // Direct float4 binding: exact material and effect name plus a
                // unique matching CTAB register, never a preshader output.
                if(param.Type==3&&metadata.Length==1)foreach(var program in e.Programs){var matches=program.Constants.Where(c=>c.Name==param.Name&&c.RegisterSet==2&&c.Count==1&&c.Rows==1&&c.Columns==4&&c.Elements==1).ToArray();if(matches.Length==1){var c=matches[0];bindings.Add(new(param.Name,program.Stage,c.RegisterSet,c.Register,c.Count,"float4-direct",param.Words,null));found=true;}}
                // GPPM texture record's first word links to the sampler's name
                // hash (record word 8). Require unique sampler and exact CTAB
                // name; raw UID is exposed, not silently bound to an image.
                if(param.Type==9&&metadata.Length==1&&metadata[0].Words[4]==12&&param.Words[2]==0&&param.Words[3]==0){var samplers=e.Parameters.Where(x=>x.Words[4]==8&&x.Words[8]==metadata[0].Words[0]).ToArray();if(samplers.Length==1)foreach(var program in e.Programs){var matches=program.Constants.Where(c=>c.Name==samplers[0].Name&&c.RegisterSet==3&&c.Count==1).ToArray();if(matches.Length==1){var c=matches[0];string uid=Convert.ToHexString(BitConverter.GetBytes(param.Words[0]).Concat(BitConverter.GetBytes(param.Words[1])).ToArray()).ToLowerInvariant();bindings.Add(new(param.Name,program.Stage,c.RegisterSet,c.Register,c.Count,"texture-to-sampler",param.Words,uid));found=true;}}}
            }if(!found)unmapped.Add(param.Name);}
            result.Add(new(m.Uid,m.Offset,p.Offset,p.Technique,p.Effect,DescribeMaterialPassShape(p),e!=null,bindings,unmapped));
        }return result;
    }
}
