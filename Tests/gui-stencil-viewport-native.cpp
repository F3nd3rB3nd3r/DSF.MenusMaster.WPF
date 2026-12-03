#include "../Native/gui_sprite_blend.h"
#include <cassert>
#include <cstdio>
#include <algorithm>
int main(){
    const uint32_t expected[6][8]={{1,2,2,1,1,5,6,1},{1,2,2,2,1,5,6,1},{1,5,6,1,1,5,6,1},{1,6,5,1,1,5,6,1},{0,5,6,1,0,5,6,1},{1,9,1,1,1,5,6,1}};
    unsigned accepted=0,rejected=0;
    for(int m=0;m<6;m++){
        for(int bit=-1;bit<=256;bit++){
            bool valid=bit==1||bit==2||bit==4||bit==8||bit==16||bit==32||bit==64||bit==128;
            assert(mm_valid_masked_sprite_blend(m,bit,expected[m],8)==valid);
            if(valid){accepted++;for(unsigned i=0;i<8;i++){uint32_t altered[8];std::copy(expected[m],expected[m]+8,altered);altered[i]^=1;assert(!mm_valid_masked_sprite_blend(m,bit,altered,8));rejected++;}
                assert(!mm_valid_masked_sprite_blend(m,bit,nullptr,8));assert(!mm_valid_masked_sprite_blend(m,bit,expected[m],7));assert(!mm_valid_masked_sprite_blend(m,bit,expected[m],9));rejected+=3;
            }else rejected++;
        }
    }
    assert(!mm_valid_masked_sprite_blend(-1,1,expected[0],8));assert(!mm_valid_masked_sprite_blend(6,1,expected[0],8));rejected+=2;
    std::printf("PASS %u accepted masked profiles, %u rejected malformed profiles\n",accepted,rejected);
}
