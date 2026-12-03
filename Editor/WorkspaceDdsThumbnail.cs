using System.Buffers.Binary;
using System.IO;
using System.Text;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DSF.MenusMaster.Core;

namespace DSF.MenusMaster.Editor;

/// <summary>Read-only top-mip preview for legacy 2D DXT1/3/5 and packed RGB DDS. Never used for game rendering or authoring.</summary>
internal static class WorkspaceDdsThumbnail {
    public static BitmapSource Decode(TextureSource source){
        if(source.Texture.Length>32*1024*1024)throw new InvalidDataException("Texture exceeds the thumbnail read budget.");
        return Decode(source.Package.ReadTexture(source.Texture));
    }
    public static BitmapSource Decode(byte[] dds){
        if(dds.Length<128||Encoding.ASCII.GetString(dds,0,4)!="DDS ")throw new InvalidDataException("Invalid DDS header.");
        uint U(int i)=>BinaryPrimitives.ReadUInt32LittleEndian(dds.AsSpan(i,4));
        uint width=U(16),height=U(12);string fmt=Encoding.ASCII.GetString(dds,84,4);
        if(U(4)!=124||U(76)!=32||(U(112)&0x20fe00)!=0||width is 0 or >4096||height is 0 or >4096)throw new InvalidDataException("Invalid or unsupported 2D DDS header/dimensions (maximum 4096 × 4096).");
        uint flags=U(80);
        if((flags&4)==0){
            if((flags&0x40)!=0)return DecodeRgb(dds,(int)width,(int)height);
            throw new InvalidDataException($"Unsupported DDS pixel flags 0x{flags:X}, {U(88)} bits per pixel.");
        }
        if(fmt is not ("DXT1" or "DXT3" or "DXT5"))throw new InvalidDataException($"Unsupported DDS FourCC 0x{U(84):X8}; supported compressed formats: DXT1/3/5.");
        int w=(int)width,h=(int)height,bw=(w+3)/4,bh=(h+3)/4,block=fmt=="DXT1"?8:16;
        if(128L+(long)bw*bh*block>dds.Length)throw new InvalidDataException("Truncated DDS top mip.");
        // Sample at a bounded integer step; allocate at most a 512 × 512 BGRA thumbnail.
        int step=Math.Max(1,(Math.Max(w,h)+511)/512),tw=(w+step-1)/step,th=(h+step-1)/step;
        var pixels=new byte[tw*th*4];int last=-1;var palette=new uint[4];var alpha=new byte[8];uint selectors=0;ulong alphaBits=0;
        static uint RGB565(ushort x){uint r=(uint)((x>>11)&31),g=(uint)((x>>5)&63),b=(uint)(x&31);return 0xff000000u|((r<<3|r>>2)<<16)|((g<<2|g>>4)<<8)|(b<<3|b>>2);}
        static uint Mix(uint a,uint b,int wa,int wb,int div){uint val=0xff000000u;for(int shift=0;shift<24;shift+=8)val|=(uint)(((int)((a>>shift)&255)*wa+(int)((b>>shift)&255)*wb)/div)<<shift;return val;}
        for(int y=0;y<th;y++)for(int x=0;x<tw;x++){
            int sx=x*step,sy=y*step,at=128+((sy/4)*bw+sx/4)*block,k=(sy%4)*4+sx%4;
            if(at!=last){last=at;int c=at+(block==8?0:8);ushort c0=BinaryPrimitives.ReadUInt16LittleEndian(dds.AsSpan(c,2)),c1=BinaryPrimitives.ReadUInt16LittleEndian(dds.AsSpan(c+2,2));
                palette[0]=RGB565(c0);palette[1]=RGB565(c1);bool four=block!=8||c0>c1;palette[2]=Mix(palette[0],palette[1],four?2:1,1,four?3:2);palette[3]=four?Mix(palette[0],palette[1],1,2,3):0;selectors=U(c+4);
                if(fmt=="DXT3")alphaBits=BinaryPrimitives.ReadUInt64LittleEndian(dds.AsSpan(at,8));
                if(fmt=="DXT5"){alpha[0]=dds[at];alpha[1]=dds[at+1];bool seven=alpha[0]>alpha[1];int n=seven?7:5;for(int i=1;i<n;i++)alpha[i+1]=(byte)(((n-i)*alpha[0]+i*alpha[1])/n);if(!seven){alpha[6]=0;alpha[7]=255;}alphaBits=BinaryPrimitives.ReadUInt64LittleEndian(dds.AsSpan(at,8))>>16;}
            }
            uint color=palette[(int)((selectors>>(k*2))&3)];int dst=(y*tw+x)*4;pixels[dst]=(byte)color;pixels[dst+1]=(byte)(color>>8);pixels[dst+2]=(byte)(color>>16);pixels[dst+3]=fmt=="DXT3"?(byte)(((alphaBits>>(k*4))&15)*17):fmt=="DXT5"?alpha[(int)((alphaBits>>(k*3))&7)]:(byte)(color>>24);
        }
        var bitmap=BitmapSource.Create(tw,th,96,96,PixelFormats.Bgra32,null,pixels,tw*4);bitmap.Freeze();return bitmap;
    }
    static BitmapSource DecodeRgb(byte[] dds,int w,int h){
        uint U(int i)=>BinaryPrimitives.ReadUInt32LittleEndian(dds.AsSpan(i,4));
        uint bits=U(88),r=U(92),g=U(96),b=U(100),a=U(104),flags=U(80);
        if(bits is not (24 or 32))throw new InvalidDataException($"Unsupported packed RGB DDS: {bits} bits per pixel.");
        // Only byte-aligned 8-bit RGB(A) layouts; do not guess unknown bitfields.
        static bool ByteMask(uint mask)=>mask is 0xffu or 0xff00u or 0xff0000u or 0xff000000u;
        uint used=r|g|b|a;
        if(!ByteMask(r)||!ByteMask(g)||!ByteMask(b)||(a!=0&&!ByteMask(a))||(r&g)!=0||(r&b)!=0||(g&b)!=0||((r|g|b)&a)!=0||(bits==24&&(used&0xff000000u)!=0)||((flags&1)!=0&&a==0))
            throw new InvalidDataException($"Unsupported RGB masks: R={r:X8} G={g:X8} B={b:X8} A={a:X8}.");
        int bytes=(int)bits/8;long row=(long)w*bytes;
        long pitch=(U(8)&8)!=0?U(20):row;
        if(pitch<row||pitch>int.MaxValue||128L+(h-1)*pitch+row>dds.Length)throw new InvalidDataException("Invalid or truncated RGB DDS top mip/pitch.");
        int step=Math.Max(1,(Math.Max(w,h)+511)/512),tw=(w+step-1)/step,th=(h+step-1)/step;
        var pixels=new byte[tw*th*4];
        static byte Channel(uint pixel,uint mask)=>(byte)((pixel&mask)>>System.Numerics.BitOperations.TrailingZeroCount(mask));
        for(int y=0;y<th;y++)for(int x=0;x<tw;x++){
            int src=checked((int)(128L+y*step*pitch+x*step*bytes));
            uint pixel=bytes==4?U(src):(uint)(dds[src]|dds[src+1]<<8|dds[src+2]<<16);
            int dst=(y*tw+x)*4;pixels[dst]=Channel(pixel,b);pixels[dst+1]=Channel(pixel,g);pixels[dst+2]=Channel(pixel,r);pixels[dst+3]=a==0||(flags&1)==0?(byte)255:Channel(pixel,a);
        }
        var bitmap=BitmapSource.Create(tw,th,96,96,PixelFormats.Bgra32,null,pixels,tw*4);bitmap.Freeze();return bitmap;
    }
}
