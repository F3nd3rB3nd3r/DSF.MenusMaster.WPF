#pragma once
#include <cstdint>
// Active D3D9 states shared by the two captured ordinary mesh profiles.
// This does not claim per-material native Default-pass dispatch.
inline bool mm_valid_mesh_state(const uint32_t* states,unsigned count) noexcept {
    constexpr uint32_t expected[]={1,0,4,0,1,0,15,1,5,6,1,1,5,6,1};
    if(!states||count!=sizeof(expected)/sizeof(*expected))return false;
    for(unsigned i=0;i<count;i++)if(states[i]!=expected[i])return false;
    return true;
}
