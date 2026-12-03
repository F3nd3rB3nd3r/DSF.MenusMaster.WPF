#include "../Native/hdr_chain.h"
#include <iostream>
#include <fstream>
#include <iterator>
static void put(std::vector<uint8_t>& b,size_t p,uint32_t v){for(int i=0;i<4;i++)b.at(p+i)=uint8_t(v>>(i*8));}
int main(int argc,char** argv){
 if(argc!=3)return 2;
 std::ifstream f(argv[1],std::ios::binary);if(!f)return 3;std::vector<uint8_t> b((std::istreambuf_iterator<char>(f)),{});size_t out=std::stoull(argv[2]);std::vector<hdr_chain::Node> nodes;
 if(!hdr_chain::parse(b.data(),b.size(),out,nodes)||nodes.size()!=31)return 4;
 unsigned checks=0,edges=0,seeds=0,vertex=0,external=0;size_t p=8,offset=0;
 auto reject=[&](size_t n,size_t o){std::vector<hdr_chain::Node> q;if(hdr_chain::parse(b.data(),n,o,q)){std::cerr<<"accepted invalid graph "<<checks<<'\n';return false;}checks++;return true;};
 auto change=[&](size_t pos,uint32_t v){auto old=hdr_fixture::word(b.data()+pos);put(b,pos,v);bool ok=reject(b.size(),out);put(b,pos,old);return ok;};
 if(!reject(7,out)||!reject(b.size()-1,out)||!reject(b.size(),out-1)||!change(0,0x32474448u)||!change(0,0)||!change(4,33))return 5;
 for(unsigned i=0;i<nodes.size();i++){
  const auto& node=nodes[i];uint32_t n=hdr_fixture::word(b.data()+p),o=hdr_fixture::word(b.data()+p+4),k=hdr_fixture::word(b.data()+p+8);size_t body=p+16,links=body+n;
  if(node.outputOffset!=offset||node.outputBytes!=o||node.seed!=(i>=23&&i<=27?i-1:0xffffffffu)||k!=node.links.size())return 6;
  if(!reject(body-1,out)||!change(p,39)||!change(p+4,o+8)||!change(p+8,21)||!change(p+12,i))return 7;
  if(node.seed!=0xffffffffu)seeds++;
  external+=static_cast<unsigned>(node.fixture.inputs.size()-node.links.size());
  for(unsigned j=0;j<k;j++){const auto& link=node.links[j];const auto& input=node.fixture.inputs[link.input];edges++;if(!change(links+j*8,20)||!change(links+j*8+4,i))return 8;if(j>0&&!change(links+j*8,node.links[0].input))return 9;
   if(input.stage){vertex++;if((i!=14&&i!=28)||link.source!=13||input.slot!=0||input.format!=114||!change(links+j*8+4,12))return 10;}
  }
  offset+=o;p=links+8*k;
 }
 if(p!=b.size()||offset!=out||seeds!=5||vertex!=2||edges!=32||external!=5)return 11;
 std::cout<<nodes.size()<<' '<<edges<<' '<<seeds<<' '<<vertex<<' '<<external<<' '<<checks<<'\n';
}
