using System.Buffers.Binary;
using System.Security.Cryptography;

namespace DSF.MenusMaster.Core;

public sealed record PreshaderOperand(uint Kind,uint Index);
public sealed record PreshaderInstruction(uint Opcode,PreshaderOperand[] Inputs,PreshaderOperand Output);
public sealed record MeshPreshaderRegisters(bool[] Bools,float[] Thresholds);
public sealed record MeshPreshaderProfile(string Sha,double[] Literals,IReadOnlyList<PreshaderInstruction> Instructions){
    // This evaluator is deliberately limited to the exact authenticated
    // MenusMaster_2DMesh PRES ADD/CMP shape, not a general FXLC engine.
    public MeshPreshaderRegisters Evaluate(double selector){
        if(!double.IsFinite(selector))throw new InvalidDataException("Invalid mesh selector");
        var registers=new Dictionary<(uint,uint),double>();for(int i=0;i<Literals.Length;i++)registers[(1,(uint)i)]=Literals[i];registers[(2,0)]=selector;
        foreach(var instruction in Instructions){var inputs=instruction.Inputs.Select(x=>registers.TryGetValue((x.Kind,x.Index),out var inputValue)?inputValue:throw new InvalidDataException("Unbound preshader operand")).ToArray();double value=instruction.Opcode switch{0xa0400001u when inputs.Length==2=>inputs[0]+inputs[1],0x30000001u when inputs.Length==3=>inputs[0]>=0?inputs[1]:inputs[2],_=>throw new InvalidDataException("Unsupported mesh preshader instruction")};registers[(instruction.Output.Kind,instruction.Output.Index)]=value;}
        return new(new[]{registers[(5,0)]!=0,registers[(5,4)]!=0},new[]{(float)registers[(4,8)],(float)registers[(4,12)],(float)registers[(4,16)]});
    }
}
public sealed partial class Package {
    public MeshPreshaderProfile ReadMeshPreshader(){
        var ps=ReadVerifiedMeshShaders().Single(x=>x.Stage=="pixel");var code=ps.Code;uint[]? pres=null;
        for(int p=1;p<code.Length-1;){uint t=code[p],op=t&65535;int n=op==65534?(int)((t>>16)&32767):(int)((t>>24)&15);if(op==65534&&n>0&&code[p+1]==0x53455250u){Need(pres==null,"Duplicate mesh PRES");pres=code.AsSpan(p+1,n).ToArray();}p+=1+n;}
        Need(pres!=null,"Missing mesh PRES");uint[] body=pres!;byte[] bytes=new byte[body.Length*4];for(int i=0;i<body.Length;i++)BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(i*4,4),body[i]);string sha=Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();Need(sha=="909d9a395b2c623d5d2fd388f13c7945e7ff05afbc7a4c4f8388ad29bd6f0ac6"&&body[0]==0x53455250u&&body[1]==0x46580201u,"Unknown mesh preshader hash/version");
        var sections=new Dictionary<uint,uint[]>();int a=2;while(a<body.Length-1){uint token=body[a];int n=(int)((token>>16)&32767);Need((token&65535)==65534&&n>=1&&a+1+n<=body.Length-1,"Invalid PRES section extent");Need(sections.TryAdd(body[a+1],body.AsSpan(a+2,n-1).ToArray()),"Duplicate PRES section");a+=1+n;}Need(a==body.Length-1&&body[a]==0xffffu&&sections.Count==4&&sections.ContainsKey(0x42415443u)&&sections.ContainsKey(0x49535250u),"Invalid mesh PRES sections");
        var clit=sections[0x54494c43u];Need(clit.Length==25&&clit[0]==12,"Mesh PRES literal extent");var literals=new double[12];for(int i=0;i<12;i++)literals[i]=BitConverter.Int64BitsToDouble(unchecked((long)((ulong)clit[1+2*i]|(ulong)clit[2+2*i]<<32)));
        var fx=sections[0x434c5846u];Need(fx[0]==7,"Mesh PRES instruction count");var instructions=new List<PreshaderInstruction>();int q=1;for(int i=0;i<7;i++){Need(q<=fx.Length-2,"FXLC header");uint op=fx[q++],n=fx[q++];Need((op==0xa0400001u&&n==2)||(op==0x30000001u&&n==3),"Unknown mesh FXLC opcode");Need(q<=fx.Length-3*((int)n+1),"FXLC operand extent");PreshaderOperand Operand(){Need(fx[q++]==0,"Indexed FXLC operand unsupported");return new(fx[q++],fx[q++]);}var inputs=Enumerable.Range(0,(int)n).Select(_=>Operand()).ToArray();instructions.Add(new(op,inputs,Operand()));}
        Need(q==fx.Length-2&&fx[q]==0xf0f0f0f0u&&fx[q+1]==0x0f0f0f0fu,"Mesh FXLC footer");return new(sha,literals,instructions);
    }
    // Raw SM3 arithmetic, before target-format conversion, blending, or
    // partial precision. The fixed-function ShadeMesh remains clamped.
    public static double[] EvaluateMeshShaderColor(double[] vertex,double[] tint,MeshPreshaderRegisters registers){
        Need(vertex.Length==4&&tint.Length==4&&registers.Bools.Length==2&&registers.Thresholds.Length==3&&vertex.All(double.IsFinite)&&tint.All(double.IsFinite)&&registers.Thresholds.All(float.IsFinite),"Invalid raw mesh shader inputs");
        return vertex.Select((x,i)=>registers.Bools[0]?x:registers.Bools[1]?x+tint[i]:registers.Thresholds[2]<0?x-tint[i]:registers.Thresholds[1]<0?x*tint[i]:registers.Thresholds[0]<0?(x+tint[i])*.5:tint[i]).ToArray();
    }
}
