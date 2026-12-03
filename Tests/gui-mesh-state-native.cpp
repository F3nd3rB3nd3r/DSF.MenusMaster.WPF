#include "../Native/gui_mesh_state.h"
#include <cassert>
#include <cstdio>
#include <algorithm>
#include <initializer_list>
int main(){
    const uint32_t expected[]={1,0,4,0,1,0,15,1,5,6,1,1,5,6,1};
    assert(mm_valid_mesh_state(expected,15));unsigned rejected=0;
    for(unsigned i=0;i<15;i++)for(uint32_t value:{0u,1u,2u,4u,5u,6u,15u,0xffffffffu}){
        if(value==expected[i])continue;
        uint32_t altered[15];std::copy(expected,expected+15,altered);altered[i]=value;assert(!mm_valid_mesh_state(altered,15));rejected++;
    }
    for(unsigned n=0;n<15;n++){assert(!mm_valid_mesh_state(expected,n));rejected++;}
    assert(!mm_valid_mesh_state(expected,16));assert(!mm_valid_mesh_state(nullptr,15));rejected+=2;
    std::printf("PASS 1 captured profile, %u malformed states rejected\n",rejected);
}
