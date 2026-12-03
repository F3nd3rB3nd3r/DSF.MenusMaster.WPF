// Actual portable native HDG1 parser regression test.
#include "../Native/hdr_chain.h"
#include <iostream>
#include <fstream>
#include <iterator>
#include <algorithm>
using hdr_chain::Node;
static void put(std::vector<uint8_t>& b,size_t pos,uint32_t v){for(int i=0;i<4;i++)b.at(pos+i)=uint8_t(v>>(i*8));}
int main(int argc,char** argv){
 if(argc!=3)return 2;
 std::ifstream f(argv[1],std::ios::binary);if(!f)return 3;std::vector<uint8_t> b((std::istreambuf_iterator<char>(f)),{});size_t out=std::stoull(argv[2]);std::vector<Node> nodes;
 if(!hdr_chain::parse(b.data(),b.size(),out,nodes)||nodes.size()!=8)return 4;
 unsigned checks=0;auto reject=[&](const std::vector<uint8_t>& m,size_t n,size_t o){std::vector<Node> q;if(hdr_chain::parse(m.data(),n,o,q)){std::cerr<<"accepted invalid graph at "<<checks<<"\n";return false;}checks++;return true;};
 auto change=[&](size_t pos,uint32_t v){auto copy=b;put(copy,pos,v);return reject(copy,copy.size(),out);};
 if(!reject(b,7,out)||!reject(b,b.size()-1,out)||!reject(b,b.size(),out-1)||!reject(b,b.size(),out+1)||!change(0,0)||!change(4,0)||!change(4,33))return 5;
 auto trailing=b;trailing.push_back(0);if(!reject(trailing,trailing.size(),out))return 6;
 size_t pos=8,offset=0;unsigned edges=0;
 for(size_t i=0;i<nodes.size();i++){
  const auto& node=nodes[i];uint32_t n=hdr_fixture::word(b.data()+pos),o=hdr_fixture::word(b.data()+pos+4),k=hdr_fixture::word(b.data()+pos+8);size_t body=pos+12,links=body+n;
  if(node.outputOffset!=offset||node.outputBytes!=o||node.fixture.format!=114||node.fixture.w!=(128u>>i)||node.fixture.h!=(128u>>i)||k!=(i?1u:0u))return 7;
  if(!reject(b,body-1,out)||!change(pos,39)||!change(pos,0xffffffffu)||!change(pos+4,o+4)||!change(pos+8,21)||!change(body,0)||!change(body+4,0)||!change(body+12,116))return 8;
  if(i){if(node.links.size()!=1||node.links[0].input!=0||node.links[0].source!=i-1)return 9;edges++;
   if(!change(links,20)||!change(links+4,static_cast<uint32_t>(i))||!change(links+4,static_cast<uint32_t>(i+1))||!change(links+4,0xffffffffu))return 10;
   if(i>1&&!change(links+4,0))return 11; // earlier but incompatible extent
   // A duplicate destination link cannot be interpreted as a second input.
   auto duplicate=b;duplicate.insert(duplicate.begin()+links+8,b.begin()+links,b.begin()+links+8);put(duplicate,pos+8,2);if(!reject(duplicate,duplicate.size(),out))return 12;
   // Valid embedded request with an input of the same byte size but different format.
   size_t tex=body+40+(node.fixture.vs.size()+node.fixture.ps.size())*4+(node.fixture.constants[0].size()+node.fixture.constants[1].size())*20;
   if(!change(tex+16,21))return 13;
  }
  offset+=o;pos=links+8*k;
 }
 if(offset!=out||pos!=b.size()||edges!=7)return 14;
 std::cout<<nodes.size()<<" "<<edges<<" "<<checks<<"\n";return 0;
}
