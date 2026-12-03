#include "../Native/hdr_chain.h"
#include <iostream>
#include <fstream>
#include <iterator>
static void put(std::vector<uint8_t>& b,size_t p,uint32_t v){for(int i=0;i<4;i++)b.at(p+i)=uint8_t(v>>(i*8));}
int main(int argc,char** argv){
 if(argc!=3)return 2;
 std::ifstream f(argv[1],std::ios::binary);if(!f)return 3;std::vector<uint8_t> b((std::istreambuf_iterator<char>(f)),{});size_t out=std::stoull(argv[2]);std::vector<hdr_chain::Node> nodes;
 if(!hdr_chain::parse(b.data(),b.size(),out,nodes)||nodes.size()!=14)return 4;
 unsigned checks=0,edges=0,seeds=0;auto reject=[&](const std::vector<uint8_t>& m,size_t n,size_t o){std::vector<hdr_chain::Node> q;if(hdr_chain::parse(m.data(),n,o,q)){std::cerr<<"accepted invalid graph "<<checks<<'\n';return false;}checks++;return true;};
 auto change=[&](size_t p,uint32_t v){auto copy=b;put(copy,p,v);return reject(copy,copy.size(),out);};
 if(!reject(b,7,out)||!reject(b,b.size()-1,out)||!reject(b,b.size(),out-1)||!change(0,0)||!change(4,33)||!change(0,0x31474448u))return 5;
 const int source[]={-1,0,1,2,3,4,5,6,7,6,5,4,3,2};size_t p=8,offset=0;
 for(unsigned i=0;i<nodes.size();i++){
  const auto& node=nodes[i];uint32_t n=hdr_fixture::word(b.data()+p),o=hdr_fixture::word(b.data()+p+4),k=hdr_fixture::word(b.data()+p+8);size_t body=p+16,links=body+n;
  if(node.outputOffset!=offset||node.outputBytes!=o||node.fixture.format!=113||node.seed!=(i>=9?i-1:0xffffffffu)||k!=(i?1u:0u))return 6;
  if(!reject(b,body-1,out)||!change(p,39)||!change(p+4,o+8)||!change(p+8,21)||!change(p+12,i)||!change(p+12,14))return 7;
  if(i>=9){seeds++;if(!change(p+12,2))return 8;}
  if(i){if(node.links.size()!=1||node.links[0].input!=0||node.links[0].source!=unsigned(source[i]))return 9;edges++;if(!change(links,20)||!change(links+4,i))return 10;auto copy=b;copy.insert(copy.begin()+links+8,b.begin()+links,b.begin()+links+8);put(copy,p+8,2);if(!reject(copy,copy.size(),out))return 11;}
  offset+=o;p=links+8*k;
 }
 if(p!=b.size()||offset!=out||seeds!=5||edges!=13)return 12;
 std::cout<<nodes.size()<<' '<<edges<<' '<<seeds<<' '<<checks<<'\n';
}
