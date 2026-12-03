// Build on Linux or Windows, without Direct3D. Exercises the exact native HDP1 parser.
#include "../Native/hdr_fixture.h"
#include <iostream>
#include <fstream>
#include <iterator>
#include <algorithm>
using hdr_fixture::View;
static void put(std::vector<uint8_t>& b,size_t pos,uint32_t v){for(int i=0;i<4;i++)b.at(pos+i)=uint8_t(v>>(i*8));}
int main(int argc,char** argv){
 if(argc!=3)return 2;
 std::ifstream f(argv[1],std::ios::binary);if(!f)return 3;std::vector<uint8_t> b((std::istreambuf_iterator<char>(f)),{});size_t out=std::stoull(argv[2]);View v;if(!hdr_fixture::parse(b.data(),b.size(),out,v)){std::cerr<<"valid fixture rejected\n";return 4;}
 unsigned checks=0;auto reject=[&](const std::vector<uint8_t>& m,size_t n,size_t o){View q;if(hdr_fixture::parse(m.data(),n,o,q)){std::cerr<<"invalid fixture accepted at test "<<checks<<"\n";return false;}checks++;return true;};
 auto change=[&](size_t pos,uint32_t value){auto copy=b;put(copy,pos,value);return reject(copy,copy.size(),out);};
 if(!reject(b,39,out)||!reject(b,b.size()-1,out)||!reject(b,b.size(),out+1)||!change(0,0)||!change(4,0)||!change(8,4097)||!change(12,116)||!change(16,2)||!change(20,16385)||!change(24,0)||!change(28,257)||!change(32,225)||!change(36,21)||!change(40,0))return 5;
 size_t vsEnd=40+v.vs.size()*4;if(!change(vsEnd-4,0)||!change(vsEnd,0))return 6;
 size_t constOff=vsEnd+v.ps.size()*4;if(!v.constants[0].empty()&&(!change(constOff,256)||!change(constOff+4,0x7fc00000)))return 7;
 if(v.constants[0].size()>1&&!change(constOff+20,v.constants[0][0].reg))return 8;
 size_t texOff=constOff+(v.constants[0].size()+v.constants[1].size())*20;
 if(!v.inputs.empty()&&(!change(texOff,2)||!change(texOff+4,16)||!change(texOff+8,0)||!change(texOff+16,999)||!change(texOff+20,2)||!change(texOff+28,3)||!change(texOff+32,0xffffffff)))return 9;
 if(v.inputs.size()>1&&v.inputs[0].stage==v.inputs[1].stage){size_t off=texOff+36+((size_t(v.inputs[0].size)+3)&~size_t(3));if(!change(off+4,v.inputs[0].slot))return 10;}
 auto trailing=b;trailing.push_back(0);if(!reject(trailing,trailing.size(),out))return 11;
 std::cout<<v.w<<" "<<v.h<<" "<<v.format<<" "<<v.inputs.size()<<" "<<checks<<"\n";return 0;
}
