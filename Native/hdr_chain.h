#pragma once
#include "hdr_fixture.h"
namespace hdr_chain {
// HDG1: header magic/count, then per node requestLength/outputLength/linkCount,
// HDP1 request, link rows (input ordinal, earlier node ordinal). The linked
// upload data in HDP1 is ignored; the GPU texture must match its descriptor.
// HDG3 retains HDG2 layout and permits descriptor-matched vertex-stage links.
// HDG2 adds one u32 seed after linkCount: UINT_MAX = overwrite, otherwise
// copy an earlier matching FP16 destination then blend ONE + ONE.
struct Link {unsigned input,source;};
struct Node {hdr_fixture::View fixture;std::vector<Link> links;size_t outputOffset=0,outputBytes=0;unsigned seed=0xffffffffu;};
inline bool parse(const uint8_t* bytes,size_t length,size_t outputLength,std::vector<Node>& result){
 if(!bytes||length<8||length>128u*1024u*1024u||outputLength>128u*1024u*1024u)return false;
 size_t pos=0,output=0;auto read=[&](uint32_t& v){if(pos>length||length-pos<4)return false;v=hdr_fixture::word(bytes+pos);pos+=4;return true;};
 uint32_t magic,count;if(!read(magic)||!read(count)||(magic!=0x31474448u&&magic!=0x32474448u&&magic!=0x33474448u)||count<1||count>32)return false;
 std::vector<Node> nodes;nodes.reserve(count);
 for(unsigned i=0;i<count;i++){
  uint32_t n,o,k;if(!read(n)||!read(o)||!read(k)||n<40||n>length-pos||o>outputLength-output||k>20)return false;
  Node node;if(magic!=0x31474448u){if(!read(node.seed)||n>length-pos)return false;}if(!hdr_fixture::parse(bytes+pos,n,o,node.fixture))return false;pos+=n;if(node.seed!=0xffffffffu){if(node.seed>=i)return false;const auto& prior=nodes[node.seed].fixture;if(prior.w!=node.fixture.w||prior.h!=node.fixture.h||prior.format!=node.fixture.format||node.fixture.format!=113)return false;}node.outputOffset=output;node.outputBytes=o;output+=o;
  bool used[20]={};for(unsigned j=0;j<k;j++){uint32_t input,source;if(!read(input)||!read(source)||input>=node.fixture.inputs.size()||source>=i||used[input])return false;const auto& t=node.fixture.inputs[input];const auto& s=nodes[source].fixture;if((t.stage!=0&&magic!=0x33474448u)||t.w!=s.w||t.h!=s.h||t.format!=s.format)return false;used[input]=true;node.links.push_back({input,source});}
  nodes.push_back(std::move(node));
 }
 if(pos!=length||output!=outputLength)return false;
 result=std::move(nodes);return true;
}
}
