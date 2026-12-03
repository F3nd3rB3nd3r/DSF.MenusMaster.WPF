#pragma once
// Portable HDP1 request decoder, shared by the D3D entry point and offline tests.
// This validates extents, stage/register/slot domains, token boundaries and
// upload layout. It does not authenticate shader bytes (managed loader does).
#include <cstdint>
#include <cstddef>
#include <cstring>
#include <cmath>
#include <vector>
#include <utility>
namespace hdr_fixture {
inline uint32_t word(const uint8_t* d){return uint32_t(d[0])|(uint32_t(d[1])<<8)|(uint32_t(d[2])<<16)|(uint32_t(d[3])<<24);}
inline unsigned bpp(unsigned f){switch(f){case 21:return 4;case 23:return 2;case 113:return 8;case 114:return 4;case 116:return 16;default:return 0;}}
struct Constant {unsigned reg;float values[4];};
struct Input {unsigned stage,slot,w,h,format,u,v,filter,size;const uint8_t* data;};
struct View {unsigned w=0,h=0,format=0,flip=0;std::vector<uint32_t> vs,ps;std::vector<Constant> constants[2];std::vector<Input> inputs;};
inline bool tokens(const std::vector<uint32_t>& code,bool vertex){
 if(code.size()<2||code.size()>16384||code.front()!=(vertex?0xfffe0300u:0xffff0300u)||code.back()!=0xffffu)return false;
 size_t p=1;while(p<code.size()-1){uint32_t token=code[p],op=token&0xffffu;if(op==0xffffu)return false;unsigned n=op==0xfffeu?(token>>16)&0x7fffu:(token>>24)&15u;if(n>code.size()-2-p)return false;p+=1+n;}return p==code.size()-1;
}
inline bool parse(const uint8_t* request,size_t length,size_t outputLength,View& result){
 if(!request||length<40||length>128u*1024u*1024u)return false;
 View parsed;size_t cursor=0;auto read=[&](uint32_t& v){if(cursor>length||length-cursor<4)return false;v=word(request+cursor);cursor+=4;return true;};
 uint32_t h[10];for(auto& v:h)if(!read(v))return false;
 const unsigned w=h[1],height=h[2],format=h[3],flip=h[4],vn=h[5],pn=h[6],vc=h[7],pc=h[8],tc=h[9];
 const unsigned targetBpp=bpp(format);if(h[0]!=0x31504448u||!w||!height||w>4096||height>4096||!targetBpp||format==116||flip>1||vn<2||pn<2||vn>16384||pn>16384||vc>256||pc>224||tc>20||uint64_t(w)*height*targetBpp!=outputLength)return false;
 parsed.w=w;parsed.h=height;parsed.format=format;parsed.flip=flip;parsed.vs.resize(vn);parsed.ps.resize(pn);for(auto& v:parsed.vs)if(!read(v))return false;for(auto& v:parsed.ps)if(!read(v))return false;if(!tokens(parsed.vs,true)||!tokens(parsed.ps,false))return false;
 for(unsigned stage=0;stage<2;stage++){bool used[256]={};unsigned n=stage?pc:vc;for(unsigned i=0;i<n;i++){Constant v{};uint32_t reg;if(!read(reg)||reg>=(stage?224u:256u)||used[reg])return false;used[reg]=true;v.reg=reg;for(float& f:v.values){uint32_t bits;if(!read(bits))return false;std::memcpy(&f,&bits,4);if(!std::isfinite(f))return false;}parsed.constants[stage].push_back(v);}}
 bool used[2][16]={};for(unsigned i=0;i<tc;i++){uint32_t t[9];for(auto& v:t)if(!read(v))return false;unsigned pixelBytes=bpp(t[4]);if(t[0]>1||t[1]>=(t[0]?4u:16u)||used[t[0]][t[1]]||!t[2]||!t[3]||t[2]>4096||t[3]>4096||!pixelBytes||uint64_t(t[2])*t[3]*pixelBytes!=t[8]||(t[5]!=1&&t[5]!=3)||(t[6]!=1&&t[6]!=3)||(t[7]!=1&&t[7]!=2)||(t[0]&&(t[2]!=1||t[3]!=1||t[7]!=1||(t[4]!=114&&t[4]!=116)))||(!t[0]&&t[4]==116))return false;
  size_t padded=(size_t(t[8])+3)&~size_t(3);if(cursor>length||padded>length-cursor)return false;for(size_t pad=t[8];pad<padded;pad++)if(request[cursor+pad])return false;used[t[0]][t[1]]=true;parsed.inputs.push_back({t[0],t[1],t[2],t[3],t[4],t[5],t[6],t[7],t[8],request+cursor});cursor+=padded;
 }
 if(cursor!=length)return false;
 result=std::move(parsed);return true;
}
}
