#pragma once
#include <cstdint>
// Portable ABI guard for the six authenticated normal 2D blend templates.
// D3D9 enum values, in the same order as GuiViewportMaterial.StateOrder.
inline bool mm_valid_sprite_blend(int mode,const uint32_t* states,unsigned count) noexcept {
    constexpr uint32_t rows[6][8]={{1,2,2,1,1,5,6,1},{1,2,2,2,1,5,6,1},{1,5,6,1,1,5,6,1},{1,6,5,1,1,5,6,1},{0,5,6,1,0,5,6,1},{1,9,1,1,1,5,6,1}};
    if(mode<0||mode>=6||!states||count!=8)return false;
    for(unsigned i=0;i<8;i++)if(states[i]!=rows[mode][i])return false;
    return true;
}

// The only new role is a consumer with one authored bit; no producer or composite masks.
inline bool mm_valid_masked_sprite_blend(int mode,int bit,const uint32_t* states,unsigned count) noexcept {
    return bit>0&&bit<=128&&(bit&(bit-1))==0&&mm_valid_sprite_blend(mode,states,count);
}
