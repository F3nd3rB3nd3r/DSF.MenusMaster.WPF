// Native WPF D3DImage backend. No game code or injected DLL dependencies.
#include <windows.h>
#include <d3d9.h>
#include <cstdint>
#include <cstring>
#include <vector>
#include <memory>
#include <algorithm>
#include <new>
#include <cmath>
#include "hdr_fixture.h"
#include "hdr_chain.h"
#include "gui_sprite_blend.h"
#include "gui_mesh_state.h"
#define API extern "C" __declspec(dllexport)
API uint32_t mm_abi_version() noexcept { return 0x0002000Cu; }
template<class T> void release(T*& x) noexcept {if(x){x->Release();x=nullptr;}}
struct Context {
 IDirect3D9Ex* api=nullptr;IDirect3DDevice9Ex* device=nullptr;IDirect3DSurface9* target=nullptr;IDirect3DSurface9* depth=nullptr;IDirect3DTexture9* sceneTexture=nullptr;IDirect3DSurface9* sceneTarget=nullptr;IDirect3DTexture9* alphaSceneTexture=nullptr;IDirect3DSurface9* alphaSceneTarget=nullptr;IDirect3DSurface9* alphaCopyTarget=nullptr;int copyMode=0;bool alphaFrameComplete=false;
 IDirect3DVertexShader9* meshVS=nullptr;IDirect3DPixelShader9* meshPS=nullptr;IDirect3DVertexDeclaration9* meshDecl=nullptr;
 IDirect3DVertexShader9* spriteVS=nullptr;IDirect3DPixelShader9* spritePS=nullptr;IDirect3DVertexDeclaration9* spriteDecl=nullptr;
 IDirect3DVertexShader9* sprite2VS=nullptr;IDirect3DPixelShader9* sprite2PS=nullptr;IDirect3DVertexDeclaration9* sprite2Decl=nullptr;
 std::vector<IDirect3DTexture9*> textures;unsigned w=0,h=0;bool begun=false,stencil=false,guiMeshDepth=false;
 ~Context(){if(begun&&device)device->EndScene();for(auto& t:textures)release(t);release(sprite2Decl);release(sprite2PS);release(sprite2VS);release(spriteDecl);release(spritePS);release(spriteVS);release(meshDecl);release(meshPS);release(meshVS);release(alphaCopyTarget);release(alphaSceneTarget);release(alphaSceneTexture);release(sceneTarget);release(sceneTexture);release(depth);release(target);release(device);release(api);}
};
struct Vertex {float x,y,z,rhw;uint32_t color;float u,v;};static_assert(sizeof(Vertex)==28,"Vertex ABI");
#define TRY(x) do { HRESULT hr=(x);if(FAILED(hr))return hr; } while(0)
API HRESULT mm_create(HWND hwnd,unsigned w,unsigned h,Context** out) noexcept {
 if(!out||!hwnd||!w||!h||w>8192||h>8192)return E_INVALIDARG;*out=nullptr;
 try {auto c=std::make_unique<Context>();c->w=w;c->h=h;TRY(Direct3DCreate9Ex(D3D_SDK_VERSION,&c->api));D3DPRESENT_PARAMETERS pp{};pp.Windowed=TRUE;pp.SwapEffect=D3DSWAPEFFECT_DISCARD;pp.hDeviceWindow=hwnd;pp.BackBufferWidth=1;pp.BackBufferHeight=1;pp.BackBufferFormat=D3DFMT_UNKNOWN;pp.PresentationInterval=D3DPRESENT_INTERVAL_IMMEDIATE;
 HRESULT hr=c->api->CreateDeviceEx(D3DADAPTER_DEFAULT,D3DDEVTYPE_HAL,hwnd,D3DCREATE_HARDWARE_VERTEXPROCESSING|D3DCREATE_MULTITHREADED|D3DCREATE_FPU_PRESERVE,&pp,nullptr,&c->device);
 if(FAILED(hr))TRY(c->api->CreateDeviceEx(D3DADAPTER_DEFAULT,D3DDEVTYPE_HAL,hwnd,D3DCREATE_SOFTWARE_VERTEXPROCESSING|D3DCREATE_MULTITHREADED|D3DCREATE_FPU_PRESERVE,&pp,nullptr,&c->device));
 TRY(c->device->CreateRenderTarget(w,h,D3DFMT_X8R8G8B8,D3DMULTISAMPLE_NONE,0,FALSE,&c->target,nullptr));HRESULT depthHr=c->device->CreateDepthStencilSurface(w,h,D3DFMT_D24S8,D3DMULTISAMPLE_NONE,0,TRUE,&c->depth,nullptr);c->stencil=SUCCEEDED(depthHr);if(FAILED(depthHr))TRY(c->device->CreateDepthStencilSurface(w,h,D3DFMT_D16,D3DMULTISAMPLE_NONE,0,TRUE,&c->depth,nullptr));*out=c.release();return S_OK;}catch(...){return E_OUTOFMEMORY;}
}
API IDirect3DSurface9* mm_surface(Context* c) noexcept{return c?c->target:nullptr;}
API void mm_destroy(Context* c) noexcept{delete c;}
API void mm_clear_textures(Context* c) noexcept{if(c&&!c->begun){c->device->SetTexture(0,nullptr);for(auto& t:c->textures)release(t);c->textures.clear();}}
static uint32_t u32(const uint8_t* d,size_t a){uint32_t v;std::memcpy(&v,d+a,4);return v;}
API HRESULT mm_upload_dds(Context* c,const uint8_t* d,unsigned len,int* id) noexcept {
 if(!c||!d||!id||c->begun||len<128||len>128*1024*1024||c->textures.size()>=2048)return E_INVALIDARG;
 if(u32(d,0)!=0x20534444||u32(d,4)!=124||u32(d,76)!=32)return E_INVALIDARG;
 unsigned w=u32(d,16),h=u32(d,12),levels=std::max(1u,u32(d,28)),four=u32(d,84);if(!w||!h||w>8192||h>8192||uint64_t(w)*h>16777216||levels>14||u32(d,112)!=0)return E_INVALIDARG;
 unsigned maxLevels=1;for(unsigned n=std::max(w,h);n>1;n>>=1)++maxLevels;if(levels>maxLevels)return E_INVALIDARG;
 D3DFORMAT fmt;unsigned block=0;if(four==MAKEFOURCC('D','X','T','1')){fmt=D3DFMT_DXT1;block=8;}else if(four==MAKEFOURCC('D','X','T','5')){fmt=D3DFMT_DXT5;block=16;}else if(four==MAKEFOURCC('D','X','T','3')){fmt=D3DFMT_DXT3;block=16;}else if(four==0&&u32(d,88)==32&&u32(d,92)==0xff0000&&u32(d,96)==0xff00&&u32(d,100)==0xff&&(u32(d,104)==0||u32(d,104)==0xff000000)){fmt=u32(d,104)?D3DFMT_A8R8G8B8:D3DFMT_X8R8G8B8;}else return E_NOTIMPL;
 size_t pos=128;unsigned mw=w,mh=h;for(unsigned i=0;i<levels;i++){size_t row=block?size_t((mw+3)/4)*block:size_t(mw)*4,rows=block?(mh+3)/4:mh;size_t n=row*rows;if(pos>len||n>len-pos)return E_INVALIDARG;pos+=n;mw=std::max(1u,mw/2);mh=std::max(1u,mh/2);}
 IDirect3DTexture9* sys=nullptr;IDirect3DTexture9* gpu=nullptr;auto cleanup=[&](){release(sys);release(gpu);};
 HRESULT hr=c->device->CreateTexture(w,h,levels,0,fmt,D3DPOOL_SYSTEMMEM,&sys,nullptr);if(FAILED(hr))return hr;
 hr=c->device->CreateTexture(w,h,levels,0,fmt,D3DPOOL_DEFAULT,&gpu,nullptr);if(FAILED(hr)){cleanup();return hr;}
 pos=128;mw=w;mh=h;for(unsigned i=0;i<levels;i++){size_t row=block?size_t((mw+3)/4)*block:size_t(mw)*4,rows=block?(mh+3)/4:mh;D3DLOCKED_RECT lr{};hr=sys->LockRect(i,&lr,nullptr,0);if(FAILED(hr)){cleanup();return hr;}if(lr.Pitch<0||size_t(lr.Pitch)<row){sys->UnlockRect(i);cleanup();return E_FAIL;}for(size_t y=0;y<rows;y++)std::memcpy(static_cast<uint8_t*>(lr.pBits)+y*lr.Pitch,d+pos+y*row,row);hr=sys->UnlockRect(i);if(FAILED(hr)){cleanup();return hr;}pos+=row*rows;mw=std::max(1u,mw/2);mh=std::max(1u,mh/2);}
 hr=c->device->UpdateTexture(sys,gpu);release(sys);if(FAILED(hr)){cleanup();return hr;}try{*id=static_cast<int>(c->textures.size());c->textures.push_back(gpu);return S_OK;}catch(...){cleanup();return E_OUTOFMEMORY;}
}
// Optional separate GUI target, mirroring the observed final-copy boundary.
// This does not reconstruct the earlier world, HDR or video passes.
// Mode 0: direct X8; 1: X8 intermediate + copy; 2: captured-format A8
// intermediate + same-format copy, then a presentation conversion to X8.
// Mode 2 is experimental and must fail explicitly on unsupported devices.
API HRESULT mm_set_copy_mode(Context* c,int enabled) noexcept {
 if(!c||c->begun||enabled<0||enabled>2)return E_INVALIDARG;
 c->alphaFrameComplete=false;auto d=c->device;
 if(enabled==1&&!c->sceneTarget){release(c->sceneTexture);TRY(d->CreateTexture(c->w,c->h,1,D3DUSAGE_RENDERTARGET,D3DFMT_X8R8G8B8,D3DPOOL_DEFAULT,&c->sceneTexture,nullptr));TRY(c->sceneTexture->GetSurfaceLevel(0,&c->sceneTarget));}
 if(enabled==2){if(!c->alphaSceneTarget){release(c->alphaSceneTexture);TRY(d->CreateTexture(c->w,c->h,1,D3DUSAGE_RENDERTARGET,D3DFMT_A8R8G8B8,D3DPOOL_DEFAULT,&c->alphaSceneTexture,nullptr));TRY(c->alphaSceneTexture->GetSurfaceLevel(0,&c->alphaSceneTarget));}if(!c->alphaCopyTarget)TRY(d->CreateRenderTarget(c->w,c->h,D3DFMT_A8R8G8B8,D3DMULTISAMPLE_NONE,0,FALSE,&c->alphaCopyTarget,nullptr));}
 c->copyMode=enabled;return S_OK;
}
// Opt-in isolated comparison: only the ordinary original mesh depth state
// changes. Stencil and synthetic geometry policies remain unchanged.
API HRESULT mm_set_gui_mesh_depth(Context* c,int enabled) noexcept {
 if(!c||c->begun||(enabled!=0&&enabled!=1))return E_INVALIDARG;
 c->guiMeshDepth=enabled!=0;return S_OK;
}
API HRESULT mm_begin(Context* c) noexcept {
 if(!c||c->begun)return E_INVALIDARG;c->alphaFrameComplete=false;auto d=c->device;TRY(d->SetRenderTarget(0,c->copyMode==2?c->alphaSceneTarget:c->copyMode==1?c->sceneTarget:c->target));TRY(d->SetDepthStencilSurface(c->depth));D3DVIEWPORT9 vp{0,0,c->w,c->h,0,1};TRY(d->SetViewport(&vp));TRY(d->Clear(0,nullptr,D3DCLEAR_TARGET|D3DCLEAR_ZBUFFER|(c->stencil?D3DCLEAR_STENCIL:0),D3DCOLOR_XRGB(26,28,32),1,0));TRY(d->SetVertexShader(nullptr));TRY(d->SetPixelShader(nullptr));TRY(d->SetFVF(D3DFVF_XYZRHW|D3DFVF_DIFFUSE|D3DFVF_TEX1));TRY(d->SetRenderState(D3DRS_ZENABLE,FALSE));TRY(d->SetRenderState(D3DRS_ZWRITEENABLE,FALSE));TRY(d->SetRenderState(D3DRS_STENCILENABLE,FALSE));TRY(d->SetRenderState(D3DRS_CULLMODE,D3DCULL_NONE));TRY(d->SetRenderState(D3DRS_LIGHTING,FALSE));TRY(d->SetRenderState(D3DRS_ALPHATESTENABLE,FALSE));TRY(d->SetRenderState(D3DRS_SEPARATEALPHABLENDENABLE,FALSE));TRY(d->SetRenderState(D3DRS_SRGBWRITEENABLE,FALSE));TRY(d->SetRenderState(D3DRS_COLORWRITEENABLE,15));TRY(d->SetSamplerState(0,D3DSAMP_ADDRESSU,D3DTADDRESS_WRAP));TRY(d->SetSamplerState(0,D3DSAMP_ADDRESSV,D3DTADDRESS_WRAP));TRY(d->SetSamplerState(0,D3DSAMP_MINFILTER,D3DTEXF_LINEAR));TRY(d->SetSamplerState(0,D3DSAMP_MAGFILTER,D3DTEXF_LINEAR));TRY(d->SetSamplerState(0,D3DSAMP_MIPFILTER,D3DTEXF_LINEAR));TRY(d->SetSamplerState(0,D3DSAMP_SRGBTEXTURE,FALSE));TRY(d->SetSamplerState(0,D3DSAMP_MIPMAPLODBIAS,0));TRY(d->SetTextureStageState(1,D3DTSS_COLOROP,D3DTOP_DISABLE));TRY(d->SetTextureStageState(1,D3DTSS_ALPHAOP,D3DTOP_DISABLE));TRY(d->BeginScene());c->begun=true;return S_OK;
}
// Depth-only dispatch boundary: preserve color and stencil even if the first draw is skipped.
API HRESULT mm_clear_depth(Context* c) noexcept {
 if(!c||!c->begun)return E_INVALIDARG;
 return c->device->Clear(0,nullptr,D3DCLEAR_ZBUFFER,0,1,0);
}
// Explicit editor layer boundary; preserve both color and depth.
API HRESULT mm_clear_stencil(Context* c) noexcept {
 if(!c||!c->begun)return E_INVALIDARG;if(!c->stencil)return E_NOTIMPL;
 return c->device->Clear(0,nullptr,D3DCLEAR_STENCIL,0,1,0);
}
API HRESULT mm_draw(Context* c,const Vertex* v,unsigned n,int tex,int mode,int flags,int drawing,int applied) noexcept {
 if(!c||!c->begun||!v||!n||n%3||n>400000||tex< -1||(tex>=0&&size_t(tex)>=c->textures.size())||mode<0||mode>5||flags<0||flags>7||drawing<0||drawing>255||applied<0||applied>255||(drawing&&applied))return E_INVALIDARG;if((drawing||applied)&&!c->stencil)return E_NOTIMPL;auto d=c->device;
 TRY(d->SetVertexShader(nullptr));TRY(d->SetPixelShader(nullptr));TRY(d->SetFVF(D3DFVF_XYZRHW|D3DFVF_DIFFUSE|D3DFVF_TEX1));TRY(d->SetSamplerState(0,D3DSAMP_MIPMAPLODBIAS,0));TRY(d->SetRenderState(D3DRS_SEPARATEALPHABLENDENABLE,FALSE));
 if(flags&4)TRY(d->Clear(0,nullptr,D3DCLEAR_ZBUFFER,0,1,0));TRY(d->SetRenderState(D3DRS_ZENABLE,(flags&1)?D3DZB_TRUE:D3DZB_FALSE));TRY(d->SetRenderState(D3DRS_ZWRITEENABLE,(flags&1)!=0));TRY(d->SetRenderState(D3DRS_ZFUNC,D3DCMP_LESSEQUAL));TRY(d->SetRenderState(D3DRS_ALPHATESTENABLE,(flags&2)!=0));TRY(d->SetRenderState(D3DRS_ALPHAFUNC,D3DCMP_GREATEREQUAL));TRY(d->SetRenderState(D3DRS_ALPHAREF,13));TRY(d->SetRenderState(D3DRS_COLORWRITEENABLE,drawing?0:15));TRY(d->SetRenderState(D3DRS_STENCILENABLE,drawing||applied));if(drawing||applied){TRY(d->SetRenderState(D3DRS_STENCILREF,drawing?drawing:applied));TRY(d->SetRenderState(D3DRS_STENCILMASK,drawing?drawing:applied));TRY(d->SetRenderState(D3DRS_STENCILWRITEMASK,drawing?drawing:0));TRY(d->SetRenderState(D3DRS_STENCILFUNC,drawing?D3DCMP_ALWAYS:D3DCMP_EQUAL));TRY(d->SetRenderState(D3DRS_STENCILFAIL,D3DSTENCILOP_KEEP));TRY(d->SetRenderState(D3DRS_STENCILZFAIL,D3DSTENCILOP_KEEP));TRY(d->SetRenderState(D3DRS_STENCILPASS,drawing?D3DSTENCILOP_REPLACE:D3DSTENCILOP_KEEP));if(drawing){TRY(d->SetRenderState(D3DRS_ALPHATESTENABLE,TRUE));TRY(d->SetRenderState(D3DRS_ALPHAREF,1));}}
 const DWORD src[]={D3DBLEND_ONE,D3DBLEND_ONE,D3DBLEND_SRCALPHA,D3DBLEND_INVSRCALPHA,D3DBLEND_ONE,D3DBLEND_DESTCOLOR};const DWORD dst[]={D3DBLEND_ONE,D3DBLEND_ONE,D3DBLEND_INVSRCALPHA,D3DBLEND_SRCALPHA,D3DBLEND_ZERO,D3DBLEND_ZERO};TRY(d->SetRenderState(D3DRS_ALPHABLENDENABLE,mode!=4));TRY(d->SetRenderState(D3DRS_SRCBLEND,src[mode]));TRY(d->SetRenderState(D3DRS_DESTBLEND,dst[mode]));TRY(d->SetRenderState(D3DRS_BLENDOP,mode==1?D3DBLENDOP_SUBTRACT:D3DBLENDOP_ADD));TRY(d->SetTexture(0,tex<0?nullptr:c->textures[tex]));TRY(d->SetTextureStageState(0,D3DTSS_COLOROP,tex<0?D3DTOP_SELECTARG2:D3DTOP_MODULATE));TRY(d->SetTextureStageState(0,D3DTSS_COLORARG1,D3DTA_TEXTURE));TRY(d->SetTextureStageState(0,D3DTSS_COLORARG2,D3DTA_DIFFUSE));TRY(d->SetTextureStageState(0,D3DTSS_ALPHAOP,tex<0?D3DTOP_SELECTARG2:D3DTOP_MODULATE));TRY(d->SetTextureStageState(0,D3DTSS_ALPHAARG1,D3DTA_TEXTURE));TRY(d->SetTextureStageState(0,D3DTSS_ALPHAARG2,D3DTA_DIFFUSE));return d->DrawPrimitiveUP(D3DPT_TRIANGLELIST,n/3,v,sizeof(Vertex));
}
API HRESULT mm_end(Context* c) noexcept{if(!c||!c->begun)return E_INVALIDARG;c->begun=false;auto d=c->device;TRY(d->EndScene());if(c->copyMode){TRY(d->SetRenderTarget(0,c->target));if(c->copyMode==2){TRY(d->StretchRect(c->alphaSceneTarget,nullptr,c->alphaCopyTarget,nullptr,D3DTEXF_NONE));TRY(d->StretchRect(c->alphaCopyTarget,nullptr,c->target,nullptr,D3DTEXF_NONE));c->alphaFrameComplete=true;}else TRY(d->StretchRect(c->sceneTarget,nullptr,c->target,nullptr,D3DTEXF_NONE));}return S_OK;}
// Diagnostic only. Creates and releases exact authenticated shader objects.
// Does not bind programs, run draws, or claim recovered constant/declaration semantics.
API HRESULT mm_probe_shader(Context* c,const uint32_t* code,unsigned count,int stage) noexcept {
 if(!c||!code||c->begun||count<2||count>16384||(stage!=0&&stage!=1))return E_INVALIDARG;
 if(code[0]!=(stage==0?0xfffe0300u:0xffff0300u)||code[count-1]!=0x0000ffffu)return E_INVALIDARG;
 unsigned p=1;while(p<count-1){uint32_t token=code[p],op=token&0xffffu;if(op==0xffffu)return E_INVALIDARG;unsigned n=op==0xfffeu?(token>>16)&0x7fffu:(token>>24)&15u;if(n>count-2-p)return E_INVALIDARG;p+=1+n;}if(p!=count-1)return E_INVALIDARG;
 if(stage==0){IDirect3DVertexShader9* shader=nullptr;HRESULT hr=c->device->CreateVertexShader(reinterpret_cast<const DWORD*>(code),&shader);release(shader);return hr;}
 IDirect3DPixelShader9* shader=nullptr;HRESULT hr=c->device->CreatePixelShader(reinterpret_cast<const DWORD*>(code),&shader);release(shader);return hr;
}

// Experimental original mesh pair, bound only to the
// authenticated material resource profile. Screen-space constants and
// recovered seven-instruction PRES ADD/CMP thresholds; native selector input
// and material dispatch remain unverified.
struct MeshVertex {float x,y,r,g,b,a;};static_assert(sizeof(MeshVertex)==24,"Mesh vertex ABI");
API HRESULT mm_load_mesh_shaders(Context* c,const uint32_t* vs,unsigned vn,const uint32_t* ps,unsigned pn) noexcept {
 if(!c||c->begun||!vs||!ps)return E_INVALIDARG;
 TRY(mm_probe_shader(c,vs,vn,0));TRY(mm_probe_shader(c,ps,pn,1));
 if(c->meshVS&&c->meshPS&&c->meshDecl)return S_OK;
 auto d=c->device;
 release(c->meshVS);release(c->meshPS);release(c->meshDecl);
 TRY(d->CreateVertexShader(reinterpret_cast<const DWORD*>(vs),&c->meshVS));
 TRY(d->CreatePixelShader(reinterpret_cast<const DWORD*>(ps),&c->meshPS));
 const D3DVERTEXELEMENT9 decl[]={{0,0,D3DDECLTYPE_FLOAT2,D3DDECLMETHOD_DEFAULT,D3DDECLUSAGE_POSITION,0},{0,8,D3DDECLTYPE_FLOAT4,D3DDECLMETHOD_DEFAULT,D3DDECLUSAGE_COLOR,0},D3DDECL_END()};
 return d->CreateVertexDeclaration(decl,&c->meshDecl);
}
static bool single_bit(int bit) noexcept {return bit>0&&bit<=128&&(bit&(bit-1))==0;}
// Use the editor mask-bit policy, not the unverified native state mapping.
static HRESULT shader_stencil(Context* c,int drawing,int applied) noexcept {
 if((drawing&&applied)||(drawing&&!single_bit(drawing))||(applied&&!single_bit(applied)))return E_INVALIDARG;
 if((drawing||applied)&&!c->stencil)return E_NOTIMPL;auto d=c->device;
 TRY(d->SetRenderState(D3DRS_STENCILENABLE,drawing||applied));TRY(d->SetRenderState(D3DRS_COLORWRITEENABLE,drawing?0:15));
 if(drawing||applied){DWORD bit=drawing?drawing:applied;TRY(d->SetRenderState(D3DRS_STENCILREF,bit));TRY(d->SetRenderState(D3DRS_STENCILMASK,bit));TRY(d->SetRenderState(D3DRS_STENCILWRITEMASK,drawing?bit:0));TRY(d->SetRenderState(D3DRS_STENCILFUNC,drawing?D3DCMP_ALWAYS:D3DCMP_EQUAL));TRY(d->SetRenderState(D3DRS_STENCILFAIL,D3DSTENCILOP_KEEP));TRY(d->SetRenderState(D3DRS_STENCILZFAIL,D3DSTENCILOP_KEEP));TRY(d->SetRenderState(D3DRS_STENCILPASS,drawing?D3DSTENCILOP_REPLACE:D3DSTENCILOP_KEEP));}
 TRY(d->SetRenderState(D3DRS_ALPHATESTENABLE,drawing!=0));if(drawing){TRY(d->SetRenderState(D3DRS_ALPHAFUNC,D3DCMP_GREATEREQUAL));TRY(d->SetRenderState(D3DRS_ALPHAREF,1));}return S_OK;
}
static HRESULT draw_mesh_shader(Context* c,const MeshVertex* v,unsigned n,int mode,const float* tint,int applied,const uint32_t* material=nullptr) noexcept {
 if(!c||!c->begun||!c->meshVS||!c->meshPS||!c->meshDecl||!v||!tint||!n||n%3||n>400000||mode<0||mode>5)return E_INVALIDARG;
 for(unsigned i=0;i<4;i++)if(!std::isfinite(tint[i])||tint[i]<0||tint[i]>1)return E_INVALIDARG;
 for(unsigned i=0;i<n;i++)if(!std::isfinite(v[i].x)||!std::isfinite(v[i].y)||!std::isfinite(v[i].r)||!std::isfinite(v[i].g)||!std::isfinite(v[i].b)||!std::isfinite(v[i].a))return E_INVALIDARG;
 auto d=c->device;
 TRY(d->SetRenderState(D3DRS_ZENABLE,c->guiMeshDepth&&!applied?D3DZB_TRUE:D3DZB_FALSE));TRY(d->SetRenderState(D3DRS_ZWRITEENABLE,FALSE));if(c->guiMeshDepth&&!applied)TRY(d->SetRenderState(D3DRS_ZFUNC,D3DCMP_LESSEQUAL));TRY(shader_stencil(c,0,applied));
 TRY(d->SetRenderState(D3DRS_ALPHABLENDENABLE,TRUE));TRY(d->SetRenderState(D3DRS_SRCBLEND,D3DBLEND_SRCALPHA));TRY(d->SetRenderState(D3DRS_DESTBLEND,D3DBLEND_INVSRCALPHA));TRY(d->SetRenderState(D3DRS_BLENDOP,D3DBLENDOP_ADD));TRY(d->SetTexture(0,nullptr));
 const float projection[]={1.f/c->w,0,0,0, 0,1.f/c->h,0,0, 0,0,0,.5f, 0,0,0,1};
 // Exact threshold outputs of the authenticated PRES program for the candidate integer selector.
 const BOOL branches[]={mode<0.5f?TRUE:FALSE,mode<1.5f?TRUE:FALSE};
 const float signs[]={mode-4.5f,0,0,0, mode-3.5f,0,0,0, mode-2.5f,0,0,0};
 TRY(d->SetRenderState(D3DRS_SEPARATEALPHABLENDENABLE,TRUE));TRY(d->SetRenderState(D3DRS_SRCBLENDALPHA,D3DBLEND_SRCALPHA));TRY(d->SetRenderState(D3DRS_DESTBLENDALPHA,D3DBLEND_INVSRCALPHA));TRY(d->SetRenderState(D3DRS_BLENDOPALPHA,D3DBLENDOP_ADD));TRY(d->SetVertexDeclaration(c->meshDecl));TRY(d->SetVertexShader(c->meshVS));TRY(d->SetPixelShader(c->meshPS));TRY(d->SetVertexShaderConstantF(0,projection,4));TRY(d->SetPixelShaderConstantB(0,branches,2));TRY(d->SetPixelShaderConstantF(2,signs,3));TRY(d->SetPixelShaderConstantF(5,tint,1));
 if(material){
  constexpr D3DRENDERSTATETYPE order[]={D3DRS_ZENABLE,D3DRS_ZWRITEENABLE,D3DRS_ZFUNC,D3DRS_ALPHATESTENABLE,D3DRS_CULLMODE,D3DRS_STENCILENABLE,D3DRS_COLORWRITEENABLE,D3DRS_ALPHABLENDENABLE,D3DRS_SRCBLEND,D3DRS_DESTBLEND,D3DRS_BLENDOP,D3DRS_SEPARATEALPHABLENDENABLE,D3DRS_SRCBLENDALPHA,D3DRS_DESTBLENDALPHA,D3DRS_BLENDOPALPHA};
  for(unsigned i=0;i<sizeof(order)/sizeof(*order);i++)TRY(d->SetRenderState(order[i],material[i]));
 }
 return d->DrawPrimitiveUP(D3DPT_TRIANGLELIST,n/3,v,sizeof(MeshVertex));
}

API HRESULT mm_draw_mesh_shader(Context* c,const MeshVertex* v,unsigned n,int mode,const float* tint) noexcept {return draw_mesh_shader(c,v,n,mode,tint,0);}
API HRESULT mm_draw_mesh_material(Context* c,const MeshVertex* v,unsigned n,int mode,const float* tint,const uint32_t* states,unsigned count) noexcept {
 if(!mm_valid_mesh_state(states,count))return E_INVALIDARG;
 return draw_mesh_shader(c,v,n,mode,tint,0,states);
}
API HRESULT mm_draw_masked_mesh_shader(Context* c,const MeshVertex* v,unsigned n,int mode,const float* tint,int applied) noexcept {if(!single_bit(applied))return E_INVALIDARG;return draw_mesh_shader(c,v,n,mode,tint,applied);}

// Read back the actual D3D9 render target, excluding WPF overlays. X8R8G8B8
// is returned as BGRX bytes. No screen capture or desktop access is needed.
static HRESULT read_surface(Context* c,IDirect3DSurface9* surface,D3DFORMAT format,uint8_t* bytes,unsigned len) noexcept {
 if(!c||!surface||!bytes||c->begun||uint64_t(c->w)*c->h*4!=len)return E_INVALIDARG;
 IDirect3DSurface9* sys=nullptr;auto d=c->device;
 HRESULT hr=d->CreateOffscreenPlainSurface(c->w,c->h,format,D3DPOOL_SYSTEMMEM,&sys,nullptr);if(FAILED(hr))return hr;
 hr=d->GetRenderTargetData(surface,sys);if(FAILED(hr)){release(sys);return hr;}
 D3DLOCKED_RECT lr{};hr=sys->LockRect(&lr,nullptr,D3DLOCK_READONLY);if(FAILED(hr)){release(sys);return hr;}
 size_t row=size_t(c->w)*4;
 if(lr.Pitch<0||size_t(lr.Pitch)<row){sys->UnlockRect();release(sys);return E_FAIL;}
 for(unsigned y=0;y<c->h;y++)std::memcpy(bytes+y*row,static_cast<const uint8_t*>(lr.pBits)+size_t(y)*lr.Pitch,row);
 hr=sys->UnlockRect();release(sys);return hr;
}
API HRESULT mm_readback(Context* c,uint8_t* bytes,unsigned len) noexcept {
 return c?read_surface(c,c->target,D3DFMT_X8R8G8B8,bytes,len):E_INVALIDARG;
}
// Mode 2 only: read the actual A8 source or same-format copy. All four bytes
// are meaningful. Do not expose a stale or partially copied frame.
API HRESULT mm_readback_gui(Context* c,int copied,uint8_t* bytes,unsigned len) noexcept {
 if(!c||c->copyMode!=2||!c->alphaFrameComplete||(copied!=0&&copied!=1))return E_INVALIDARG;
 return read_surface(c,copied?c->alphaCopyTarget:c->alphaSceneTarget,D3DFMT_A8R8G8B8,bytes,len);
}

// Captured GUI 3D pair: 457596DD / 139B9A67. The source programs are
// authenticated by the managed loader. Local quad, constant matrix slot zero,
// native clip-space transform and alpha discard. No guessed material passes.
struct SpriteVertex {float x,y,z,index,u,v;uint32_t color;};static_assert(sizeof(SpriteVertex)==28,"Sprite vertex ABI");
API HRESULT mm_load_sprite_shaders(Context* c,const uint32_t* vs,unsigned vn,const uint32_t* ps,unsigned pn) noexcept {
 if(!c||c->begun||!vs||!ps)return E_INVALIDARG;
 TRY(mm_probe_shader(c,vs,vn,0));TRY(mm_probe_shader(c,ps,pn,1));
 if(c->spriteVS&&c->spritePS&&c->spriteDecl)return S_OK;
 auto d=c->device;release(c->spriteDecl);release(c->spritePS);release(c->spriteVS);
 TRY(d->CreateVertexShader(reinterpret_cast<const DWORD*>(vs),&c->spriteVS));
 TRY(d->CreatePixelShader(reinterpret_cast<const DWORD*>(ps),&c->spritePS));
 const D3DVERTEXELEMENT9 decl[]={{0,0,D3DDECLTYPE_FLOAT4,D3DDECLMETHOD_DEFAULT,D3DDECLUSAGE_POSITION,0},{0,16,D3DDECLTYPE_FLOAT2,D3DDECLMETHOD_DEFAULT,D3DDECLUSAGE_TEXCOORD,0},{0,24,D3DDECLTYPE_D3DCOLOR,D3DDECLMETHOD_DEFAULT,D3DDECLUSAGE_COLOR,0},D3DDECL_END()};
 return d->CreateVertexDeclaration(decl,&c->spriteDecl);
}
API HRESULT mm_draw_sprite_shader(Context* c,const SpriteVertex* v,unsigned n,int tex,const float* matrix,int clearDepth) noexcept {
 if(!c||!c->begun||!c->spriteVS||!c->spritePS||!c->spriteDecl||!v||!matrix||n!=6||tex<0||size_t(tex)>=c->textures.size()||(clearDepth!=0&&clearDepth!=1))return E_INVALIDARG;
 for(int i=0;i<16;i++)if(!std::isfinite(matrix[i]))return E_INVALIDARG;
 for(unsigned i=0;i<n;i++)if(!std::isfinite(v[i].x)||!std::isfinite(v[i].y)||!std::isfinite(v[i].z)||v[i].index!=0||!std::isfinite(v[i].u)||!std::isfinite(v[i].v))return E_INVALIDARG;
 auto d=c->device;
 if(clearDepth)TRY(d->Clear(0,nullptr,D3DCLEAR_ZBUFFER,0,1,0));
 TRY(d->SetRenderState(D3DRS_ZENABLE,D3DZB_TRUE));TRY(d->SetRenderState(D3DRS_ZWRITEENABLE,TRUE));TRY(d->SetRenderState(D3DRS_ZFUNC,D3DCMP_LESSEQUAL));
 TRY(d->SetRenderState(D3DRS_STENCILENABLE,FALSE));TRY(d->SetRenderState(D3DRS_ALPHATESTENABLE,FALSE));TRY(d->SetRenderState(D3DRS_COLORWRITEENABLE,15));
 TRY(d->SetRenderState(D3DRS_ALPHABLENDENABLE,TRUE));TRY(d->SetRenderState(D3DRS_SRCBLEND,D3DBLEND_SRCALPHA));TRY(d->SetRenderState(D3DRS_DESTBLEND,D3DBLEND_INVSRCALPHA));TRY(d->SetRenderState(D3DRS_BLENDOP,D3DBLENDOP_ADD));TRY(d->SetTexture(0,c->textures[tex]));
 TRY(d->SetSamplerState(0,D3DSAMP_MIPMAPLODBIAS,0));TRY(d->SetRenderState(D3DRS_SEPARATEALPHABLENDENABLE,TRUE));TRY(d->SetRenderState(D3DRS_SRCBLENDALPHA,D3DBLEND_SRCALPHA));TRY(d->SetRenderState(D3DRS_DESTBLENDALPHA,D3DBLEND_INVSRCALPHA));TRY(d->SetRenderState(D3DRS_BLENDOPALPHA,D3DBLENDOP_ADD));TRY(d->SetVertexDeclaration(c->spriteDecl));TRY(d->SetVertexShader(c->spriteVS));TRY(d->SetPixelShader(c->spritePS));TRY(d->SetVertexShaderConstantF(0,matrix,4));
 return d->DrawPrimitiveUP(D3DPT_TRIANGLELIST,n/3,v,sizeof(SpriteVertex));
}

// Original 2D GUI sprite pair AB61FBE9 / B3A294A7. Input position is
// normalized screen coordinates (with half-pixel correction applied by host).
// Shader maps [0,1] to clip space then multiplies by a four-row page matrix.
// This candidate is restricted to unmasked, standard-alpha textured draws.
API HRESULT mm_load_sprite2_shaders(Context* c,const uint32_t* vs,unsigned vn,const uint32_t* ps,unsigned pn) noexcept {
 if(!c||c->begun||!vs||!ps)return E_INVALIDARG;
 TRY(mm_probe_shader(c,vs,vn,0));TRY(mm_probe_shader(c,ps,pn,1));
 if(c->sprite2VS&&c->sprite2PS&&c->sprite2Decl)return S_OK;
 auto d=c->device;release(c->sprite2Decl);release(c->sprite2PS);release(c->sprite2VS);
 TRY(d->CreateVertexShader(reinterpret_cast<const DWORD*>(vs),&c->sprite2VS));
 TRY(d->CreatePixelShader(reinterpret_cast<const DWORD*>(ps),&c->sprite2PS));
 // Vertex elements must be ordered by stream offset.
 const D3DVERTEXELEMENT9 ordered[]={{0,0,D3DDECLTYPE_FLOAT2,D3DDECLMETHOD_DEFAULT,D3DDECLUSAGE_POSITION,0},{0,16,D3DDECLTYPE_D3DCOLOR,D3DDECLMETHOD_DEFAULT,D3DDECLUSAGE_COLOR,0},{0,20,D3DDECLTYPE_FLOAT2,D3DDECLMETHOD_DEFAULT,D3DDECLUSAGE_TEXCOORD,0},D3DDECL_END()};
 return d->CreateVertexDeclaration(ordered,&c->sprite2Decl);
}
static HRESULT draw_sprite2_shader(Context* c,const Vertex* v,unsigned n,int tex,int drawing,int applied,const uint32_t* blend=nullptr) noexcept {
 if(!c||!c->begun||!c->sprite2VS||!c->sprite2PS||!c->sprite2Decl||!v||!n||n%3||n>400000||tex<0||size_t(tex)>=c->textures.size())return E_INVALIDARG;
 for(unsigned i=0;i<n;i++)if(!std::isfinite(v[i].x)||!std::isfinite(v[i].y)||!std::isfinite(v[i].u)||!std::isfinite(v[i].v))return E_INVALIDARG;
 auto d=c->device;const float matrix[]={1,0,0,0, 0,1,0,0, 0,0,1,0, 0,0,0,1};
 TRY(d->SetRenderState(D3DRS_ZENABLE,(drawing||applied)?D3DZB_FALSE:D3DZB_TRUE));TRY(d->SetRenderState(D3DRS_ZWRITEENABLE,FALSE));TRY(d->SetRenderState(D3DRS_ZFUNC,D3DCMP_LESSEQUAL));TRY(shader_stencil(c,drawing,applied));
 TRY(d->SetRenderState(D3DRS_ALPHABLENDENABLE,TRUE));TRY(d->SetRenderState(D3DRS_SRCBLEND,D3DBLEND_SRCALPHA));TRY(d->SetRenderState(D3DRS_DESTBLEND,D3DBLEND_INVSRCALPHA));TRY(d->SetRenderState(D3DRS_BLENDOP,D3DBLENDOP_ADD));TRY(d->SetTexture(0,c->textures[tex]));TRY(d->SetSamplerState(0,D3DSAMP_MIPMAPLODBIAS,0xbf000000u));TRY(d->SetRenderState(D3DRS_SEPARATEALPHABLENDENABLE,TRUE));TRY(d->SetRenderState(D3DRS_SRCBLENDALPHA,D3DBLEND_SRCALPHA));TRY(d->SetRenderState(D3DRS_DESTBLENDALPHA,D3DBLEND_INVSRCALPHA));TRY(d->SetRenderState(D3DRS_BLENDOPALPHA,D3DBLENDOP_ADD));
 if(blend){const D3DRENDERSTATETYPE slots[]={D3DRS_ALPHABLENDENABLE,D3DRS_SRCBLEND,D3DRS_DESTBLEND,D3DRS_BLENDOP,D3DRS_SEPARATEALPHABLENDENABLE,D3DRS_SRCBLENDALPHA,D3DRS_DESTBLENDALPHA,D3DRS_BLENDOPALPHA};for(unsigned i=0;i<8;i++)TRY(d->SetRenderState(slots[i],blend[i]));}
 TRY(d->SetVertexDeclaration(c->sprite2Decl));TRY(d->SetVertexShader(c->sprite2VS));TRY(d->SetPixelShader(c->sprite2PS));TRY(d->SetVertexShaderConstantF(0,matrix,4));
 return d->DrawPrimitiveUP(D3DPT_TRIANGLELIST,n/3,v,sizeof(Vertex));
}
API HRESULT mm_draw_sprite2_shader(Context* c,const Vertex* v,unsigned n,int tex) noexcept {return draw_sprite2_shader(c,v,n,tex,0,0);}
API HRESULT mm_draw_masked_sprite2_shader(Context* c,const Vertex* v,unsigned n,int tex,int drawing,int applied) noexcept {if((drawing==0)==(applied==0))return E_INVALIDARG;return draw_sprite2_shader(c,v,n,tex,drawing,applied);}
// Only normal, unmasked 2D candidates may use authenticated blend rows.
API HRESULT mm_draw_sprite2_material(Context* c,const Vertex* v,unsigned n,int tex,int mode,const uint32_t* states,unsigned count) noexcept {
 if(!mm_valid_sprite_blend(mode,states,count))return E_INVALIDARG;
 return draw_sprite2_shader(c,v,n,tex,0,0,states);
}
// Masked consumers use Normal + blend + Test; retain the editor's
// stencil EQUAL/KEEP policy and disabled 2D depth writes. Not native mask parity.
API HRESULT mm_draw_masked_sprite2_material(Context* c,const Vertex* v,unsigned n,int tex,int mode,int applied,const uint32_t* states,unsigned count) noexcept {
 if(!mm_valid_masked_sprite_blend(mode,applied,states,count))return E_INVALIDARG;
 return draw_sprite2_shader(c,v,n,tex,0,applied,states);
}
// Isolated native render-target copy diagnostic. No modification of the live
// target and no assumption about the game's unobserved texture bindings.
API HRESULT mm_copy_readback(Context* c,uint8_t* bytes,unsigned len) noexcept {
 if(!c||!bytes||c->begun||uint64_t(c->w)*c->h*4!=len)return E_INVALIDARG;
 auto d=c->device;IDirect3DSurface9* copy=nullptr;IDirect3DSurface9* sys=nullptr;
 HRESULT hr=d->CreateRenderTarget(c->w,c->h,D3DFMT_X8R8G8B8,D3DMULTISAMPLE_NONE,0,FALSE,&copy,nullptr);
 if(SUCCEEDED(hr))hr=d->StretchRect(c->target,nullptr,copy,nullptr,D3DTEXF_NONE);
 if(SUCCEEDED(hr))hr=d->CreateOffscreenPlainSurface(c->w,c->h,D3DFMT_X8R8G8B8,D3DPOOL_SYSTEMMEM,&sys,nullptr);
 if(SUCCEEDED(hr))hr=d->GetRenderTargetData(copy,sys);
 if(SUCCEEDED(hr)){D3DLOCKED_RECT lr{};hr=sys->LockRect(&lr,nullptr,D3DLOCK_READONLY);if(SUCCEEDED(hr)){size_t row=size_t(c->w)*4;if(lr.Pitch<0||size_t(lr.Pitch)<row)hr=E_FAIL;else for(unsigned y=0;y<c->h;y++)std::memcpy(bytes+y*row,static_cast<const uint8_t*>(lr.pBits)+size_t(y)*lr.Pitch,row);HRESULT unlock=sys->UnlockRect();if(SUCCEEDED(hr))hr=unlock;}}
 release(sys);release(copy);return hr;
}

// 2x MSAA A8R8G8B8 resolve probe, matching the captured target format.
// Clear only; this checks format support, target switching and resolve/readback,
// not actual edge coverage or the native minimap/world shader content.
API HRESULT mm_resolve_readback(Context* c,uint8_t* bytes,unsigned len) noexcept {
 if(!c||!bytes||c->begun||uint64_t(c->w)*c->h*4!=len)return E_INVALIDARG;
 auto d=c->device;IDirect3DSurface9* msaa=nullptr;IDirect3DSurface9* resolved=nullptr;IDirect3DSurface9* sys=nullptr;IDirect3DSurface9* oldRT=nullptr;IDirect3DSurface9* oldDS=nullptr;D3DVIEWPORT9 oldVP{};
 HRESULT hr=d->GetRenderTarget(0,&oldRT);if(FAILED(hr))return hr;hr=d->GetViewport(&oldVP);if(FAILED(hr)){release(oldRT);return hr;}HRESULT depthHr=d->GetDepthStencilSurface(&oldDS);if(FAILED(depthHr)&&depthHr!=D3DERR_NOTFOUND){release(oldRT);return depthHr;}
 hr=d->CreateRenderTarget(c->w,c->h,D3DFMT_A8R8G8B8,D3DMULTISAMPLE_2_SAMPLES,0,FALSE,&msaa,nullptr);
 if(SUCCEEDED(hr))hr=d->CreateRenderTarget(c->w,c->h,D3DFMT_A8R8G8B8,D3DMULTISAMPLE_NONE,0,FALSE,&resolved,nullptr);
 if(SUCCEEDED(hr))hr=d->SetDepthStencilSurface(nullptr);
 if(SUCCEEDED(hr))hr=d->SetRenderTarget(0,msaa);
 if(SUCCEEDED(hr))hr=d->Clear(0,nullptr,D3DCLEAR_TARGET,D3DCOLOR_ARGB(127,17,42,99),1,0);
 // Restore original render and depth surfaces even after a failure.
 HRESULT restore=d->SetRenderTarget(0,oldRT);if(SUCCEEDED(hr)&&FAILED(restore))hr=restore;
 restore=d->SetDepthStencilSurface(oldDS);if(SUCCEEDED(hr)&&FAILED(restore))hr=restore;
 restore=d->SetViewport(&oldVP);if(SUCCEEDED(hr)&&FAILED(restore))hr=restore;
 if(SUCCEEDED(hr))hr=d->StretchRect(msaa,nullptr,resolved,nullptr,D3DTEXF_NONE);
 if(SUCCEEDED(hr))hr=d->CreateOffscreenPlainSurface(c->w,c->h,D3DFMT_A8R8G8B8,D3DPOOL_SYSTEMMEM,&sys,nullptr);
 if(SUCCEEDED(hr))hr=d->GetRenderTargetData(resolved,sys);
 if(SUCCEEDED(hr)){D3DLOCKED_RECT lr{};hr=sys->LockRect(&lr,nullptr,D3DLOCK_READONLY);if(SUCCEEDED(hr)){size_t row=size_t(c->w)*4;if(lr.Pitch<0||size_t(lr.Pitch)<row)hr=E_FAIL;else for(unsigned y=0;y<c->h;y++)std::memcpy(bytes+y*row,static_cast<const uint8_t*>(lr.pBits)+size_t(y)*lr.Pitch,row);HRESULT unlock=sys->UnlockRect();if(SUCCEEDED(hr))hr=unlock;}}
 release(sys);release(resolved);release(msaa);release(oldDS);release(oldRT);return hr;
}

// Isolated two-pass filter diagnostic. Both source programs are authenticated
// by the managed loader. This uses a synthetic constant input, not a game
// frame; the intermediate is the original HDR target format. It exercises
// real render-to-texture hazards, captured VS constants, texture filtering and
// original PS arithmetic without inventing the game's pixel constants.
API HRESULT mm_filter_chain(Context* c,int input,const uint32_t* vs1,unsigned vn1,const uint32_t* ps1,unsigned pn1,const uint32_t* vs2,unsigned vn2,const uint32_t* ps2,unsigned pn2,const float* const1,const float* const2) noexcept {
 if(!c||c->begun||input<0||size_t(input)>=c->textures.size()||!const1||!const2)return E_INVALIDARG;
 for(int i=0;i<16;i++)if(!std::isfinite(const1[i])||!std::isfinite(const2[i]))return E_INVALIDARG;
 TRY(mm_probe_shader(c,vs1,vn1,0));TRY(mm_probe_shader(c,ps1,pn1,1));TRY(mm_probe_shader(c,vs2,vn2,0));TRY(mm_probe_shader(c,ps2,pn2,1));
 auto d=c->device;IDirect3DVertexShader9* vs[2]={};IDirect3DPixelShader9* ps[2]={};IDirect3DVertexDeclaration9* decl=nullptr;IDirect3DTexture9* intermediate=nullptr;IDirect3DSurface9* rt=nullptr;
 struct FilterVertex{float x,y,u,v;};static_assert(sizeof(FilterVertex)==16,"Filter vertex ABI");
 const D3DVERTEXELEMENT9 elements[]={{0,0,D3DDECLTYPE_FLOAT2,D3DDECLMETHOD_DEFAULT,D3DDECLUSAGE_POSITION,0},{0,8,D3DDECLTYPE_FLOAT2,D3DDECLMETHOD_DEFAULT,D3DDECLUSAGE_TEXCOORD,0},D3DDECL_END()};
 const float dx=.5f/c->w,dy=.5f/c->h;const FilterVertex quad[]={{-dx,-dy,0,0},{1-dx,-dy,1,0},{-dx,1-dy,0,1},{-dx,1-dy,0,1},{1-dx,-dy,1,0},{1-dx,1-dy,1,1}};
 // A lambda permits early HRESULT exit but guarantees cleanup below.
 HRESULT hr=[&]() noexcept -> HRESULT {
  TRY(d->CreateVertexShader(reinterpret_cast<const DWORD*>(vs1),&vs[0]));TRY(d->CreatePixelShader(reinterpret_cast<const DWORD*>(ps1),&ps[0]));TRY(d->CreateVertexShader(reinterpret_cast<const DWORD*>(vs2),&vs[1]));TRY(d->CreatePixelShader(reinterpret_cast<const DWORD*>(ps2),&ps[1]));TRY(d->CreateVertexDeclaration(elements,&decl));
  TRY(d->CreateTexture(c->w,c->h,1,D3DUSAGE_RENDERTARGET,D3DFMT_A16B16G16R16F,D3DPOOL_DEFAULT,&intermediate,nullptr));TRY(intermediate->GetSurfaceLevel(0,&rt));
  TRY(d->SetDepthStencilSurface(nullptr));TRY(d->SetRenderState(D3DRS_ZENABLE,FALSE));TRY(d->SetRenderState(D3DRS_ZWRITEENABLE,FALSE));TRY(d->SetRenderState(D3DRS_STENCILENABLE,FALSE));TRY(d->SetRenderState(D3DRS_ALPHATESTENABLE,FALSE));TRY(d->SetRenderState(D3DRS_ALPHABLENDENABLE,FALSE));TRY(d->SetRenderState(D3DRS_SEPARATEALPHABLENDENABLE,FALSE));TRY(d->SetRenderState(D3DRS_CULLMODE,D3DCULL_NONE));TRY(d->SetRenderState(D3DRS_COLORWRITEENABLE,15));TRY(d->SetRenderState(D3DRS_SRGBWRITEENABLE,FALSE));
  TRY(d->SetSamplerState(0,D3DSAMP_ADDRESSU,D3DTADDRESS_CLAMP));TRY(d->SetSamplerState(0,D3DSAMP_ADDRESSV,D3DTADDRESS_CLAMP));TRY(d->SetSamplerState(0,D3DSAMP_SRGBTEXTURE,FALSE));TRY(d->SetSamplerState(0,D3DSAMP_MIPMAPLODBIAS,0));TRY(d->SetSamplerState(0,D3DSAMP_MIPFILTER,D3DTEXF_NONE));
  for(int step=0;step<2;step++){
   TRY(d->SetTexture(0,nullptr));TRY(d->SetRenderTarget(0,step?c->target:rt));D3DVIEWPORT9 vp{0,0,c->w,c->h,0,1};TRY(d->SetViewport(&vp));TRY(d->Clear(0,nullptr,D3DCLEAR_TARGET,D3DCOLOR_XRGB(0,0,0),1,0));
   TRY(d->SetTexture(0,step?intermediate:c->textures[input]));TRY(d->SetSamplerState(0,D3DSAMP_MINFILTER,step?D3DTEXF_LINEAR:D3DTEXF_POINT));TRY(d->SetSamplerState(0,D3DSAMP_MAGFILTER,step?D3DTEXF_LINEAR:D3DTEXF_POINT));
   TRY(d->SetVertexDeclaration(decl));TRY(d->SetVertexShader(vs[step]));TRY(d->SetPixelShader(ps[step]));TRY(d->SetVertexShaderConstantF(0,step?const2:const1,4));
   TRY(d->BeginScene());c->begun=true;HRESULT draw=d->DrawPrimitiveUP(D3DPT_TRIANGLELIST,2,quad,sizeof(FilterVertex));HRESULT end=d->EndScene();c->begun=false;if(FAILED(draw))return draw;if(FAILED(end))return end;
  }return S_OK;
 }();
 d->SetTexture(0,nullptr);d->SetVertexShader(nullptr);d->SetPixelShader(nullptr);d->SetVertexDeclaration(nullptr);HRESULT reset=d->SetRenderTarget(0,c->target);if(SUCCEEDED(hr)&&FAILED(reset))hr=reset;reset=d->SetDepthStencilSurface(c->depth);if(SUCCEEDED(hr)&&FAILED(reset))hr=reset;
 release(rt);release(intermediate);release(decl);for(int i=0;i<2;i++){release(vs[i]);release(ps[i]);}return hr;
}

// Isolated original HDR pass. HDP1 request is built by authenticated managed
// HdrPassLab. Explicit test textures, no game texture pointers, no fallback.
// This entry point requires a throwaway context; it intentionally does not
// preserve all viewport state. The managed caller always destroys the context.
static HRESULT hdr_execute(Context* c,const hdr_fixture::View& fixture,const std::vector<IDirect3DTexture9*>& linked,uint8_t* output,int* phase,IDirect3DTexture9** retained,IDirect3DTexture9* seed=nullptr) noexcept {
 try {
  const unsigned w=fixture.w,height=fixture.h,format=fixture.format,flip=fixture.flip,targetBpp=hdr_fixture::bpp(format);
  const auto& vs=fixture.vs;const auto& ps=fixture.ps;const unsigned vn=static_cast<unsigned>(vs.size()),pn=static_cast<unsigned>(ps.size());
  const auto& inputs=fixture.inputs;const auto& constants=fixture.constants;
  auto d=c->device;
  // Resource ownership is local to this call. Unbind before releasing all
  // resources on every return path, including failed BeginScene/Draw/Readback.
  struct Local {IDirect3DDevice9Ex* d;IDirect3DSurface9* restore;IDirect3DVertexShader9* vs=nullptr;IDirect3DPixelShader9* ps=nullptr;IDirect3DVertexDeclaration9* decl=nullptr;IDirect3DTexture9* target=nullptr;IDirect3DSurface9* rt=nullptr;IDirect3DSurface9* seedSurface=nullptr;IDirect3DSurface9* sys=nullptr;IDirect3DTexture9* staging=nullptr;std::vector<IDirect3DTexture9*> textures;bool begun=false;
   ~Local(){if(begun)d->EndScene();for(DWORD i=0;i<16;i++)d->SetTexture(i,nullptr);for(DWORD i=0;i<4;i++)d->SetTexture(D3DVERTEXTEXTURESAMPLER0+i,nullptr);d->SetVertexShader(nullptr);d->SetPixelShader(nullptr);d->SetVertexDeclaration(nullptr);d->SetDepthStencilSurface(nullptr);d->SetRenderTarget(0,restore);release(staging);release(sys);release(seedSurface);release(rt);release(target);release(decl);release(ps);release(vs);for(auto& t:textures)release(t);}
  } local{d,c->target};local.textures.reserve(inputs.size());
  *phase=1;D3DCAPS9 caps{};TRY(d->GetDeviceCaps(&caps));if(caps.VertexShaderVersion<D3DVS_VERSION(3,0)||caps.PixelShaderVersion<D3DPS_VERSION(3,0))return E_NOTIMPL;
  D3DDISPLAYMODE display{};TRY(c->api->GetAdapterDisplayMode(D3DADAPTER_DEFAULT,&display));
  TRY(c->api->CheckDeviceFormat(D3DADAPTER_DEFAULT,D3DDEVTYPE_HAL,display.Format,D3DUSAGE_RENDERTARGET,D3DRTYPE_TEXTURE,static_cast<D3DFORMAT>(format)));
  if(seed)TRY(c->api->CheckDeviceFormat(D3DADAPTER_DEFAULT,D3DDEVTYPE_HAL,display.Format,D3DUSAGE_RENDERTARGET|D3DUSAGE_QUERY_POSTPIXELSHADER_BLENDING,D3DRTYPE_TEXTURE,static_cast<D3DFORMAT>(format)));
  for(const auto& t:inputs){DWORD usage=t.stage?D3DUSAGE_QUERY_VERTEXTEXTURE:(t.filter==2?D3DUSAGE_QUERY_FILTER:0);TRY(c->api->CheckDeviceFormat(D3DADAPTER_DEFAULT,D3DDEVTYPE_HAL,display.Format,usage,D3DRTYPE_TEXTURE,static_cast<D3DFORMAT>(t.format)));}
  *phase=2;TRY(mm_probe_shader(c,vs.data(),vn,0));TRY(mm_probe_shader(c,ps.data(),pn,1));TRY(d->CreateVertexShader(reinterpret_cast<const DWORD*>(vs.data()),&local.vs));TRY(d->CreatePixelShader(reinterpret_cast<const DWORD*>(ps.data()),&local.ps));
  const D3DVERTEXELEMENT9 elements[]={{0,0,D3DDECLTYPE_FLOAT2,D3DDECLMETHOD_DEFAULT,D3DDECLUSAGE_POSITION,0},{0,8,D3DDECLTYPE_FLOAT2,D3DDECLMETHOD_DEFAULT,D3DDECLUSAGE_TEXCOORD,0},D3DDECL_END()};TRY(d->CreateVertexDeclaration(elements,&local.decl));
  *phase=3;for(size_t ti=0;ti<inputs.size();ti++){const auto& t=inputs[ti];if(linked[ti]){linked[ti]->AddRef();local.textures.push_back(linked[ti]);continue;}auto f=static_cast<D3DFORMAT>(t.format);TRY(d->CreateTexture(t.w,t.h,1,0,f,D3DPOOL_SYSTEMMEM,&local.staging,nullptr));IDirect3DTexture9* gpu=nullptr;TRY(d->CreateTexture(t.w,t.h,1,0,f,D3DPOOL_DEFAULT,&gpu,nullptr));local.textures.push_back(gpu);
   D3DLOCKED_RECT lr{};TRY(local.staging->LockRect(0,&lr,nullptr,0));size_t row=size_t(t.w)*hdr_fixture::bpp(t.format);if(lr.Pitch<0||size_t(lr.Pitch)<row){local.staging->UnlockRect(0);return E_FAIL;}for(unsigned y=0;y<t.h;y++)std::memcpy(static_cast<uint8_t*>(lr.pBits)+size_t(y)*lr.Pitch,t.data+size_t(y)*row,row);TRY(local.staging->UnlockRect(0));TRY(d->UpdateTexture(local.staging,gpu));release(local.staging);
  }
  *phase=4;TRY(d->CreateTexture(w,height,1,D3DUSAGE_RENDERTARGET,static_cast<D3DFORMAT>(format),D3DPOOL_DEFAULT,&local.target,nullptr));TRY(local.target->GetSurfaceLevel(0,&local.rt));TRY(d->SetDepthStencilSurface(nullptr));if(seed){TRY(seed->GetSurfaceLevel(0,&local.seedSurface));TRY(d->StretchRect(local.seedSurface,nullptr,local.rt,nullptr,D3DTEXF_NONE));}TRY(d->SetRenderTarget(0,local.rt));D3DVIEWPORT9 vp{0,0,w,height,0,1};TRY(d->SetViewport(&vp));if(!seed)TRY(d->Clear(0,nullptr,D3DCLEAR_TARGET,D3DCOLOR_ARGB(0,0,0,0),1,0));
  *phase=5;const D3DRENDERSTATETYPE disabled[]={D3DRS_ZENABLE,D3DRS_ZWRITEENABLE,D3DRS_STENCILENABLE,D3DRS_ALPHATESTENABLE,D3DRS_ALPHABLENDENABLE,D3DRS_SEPARATEALPHABLENDENABLE,D3DRS_SRGBWRITEENABLE,D3DRS_DITHERENABLE,D3DRS_SCISSORTESTENABLE,D3DRS_FOGENABLE};for(auto state:disabled)TRY(d->SetRenderState(state,FALSE));TRY(d->SetRenderState(D3DRS_CULLMODE,D3DCULL_NONE));TRY(d->SetRenderState(D3DRS_COLORWRITEENABLE,15));
  if(seed){TRY(d->SetRenderState(D3DRS_SRCBLEND,D3DBLEND_ONE));TRY(d->SetRenderState(D3DRS_DESTBLEND,D3DBLEND_ONE));TRY(d->SetRenderState(D3DRS_BLENDOP,D3DBLENDOP_ADD));TRY(d->SetRenderState(D3DRS_SEPARATEALPHABLENDENABLE,TRUE));TRY(d->SetRenderState(D3DRS_SRCBLENDALPHA,D3DBLEND_ONE));TRY(d->SetRenderState(D3DRS_DESTBLENDALPHA,D3DBLEND_ONE));TRY(d->SetRenderState(D3DRS_BLENDOPALPHA,D3DBLENDOP_ADD));TRY(d->SetRenderState(D3DRS_ALPHABLENDENABLE,TRUE));}
  for(size_t i=0;i<inputs.size();i++){const auto& t=inputs[i];DWORD slot=t.stage?D3DVERTEXTEXTURESAMPLER0+t.slot:t.slot;TRY(d->SetTexture(slot,local.textures[i]));TRY(d->SetSamplerState(slot,D3DSAMP_ADDRESSU,t.u));TRY(d->SetSamplerState(slot,D3DSAMP_ADDRESSV,t.v));TRY(d->SetSamplerState(slot,D3DSAMP_MINFILTER,t.filter));TRY(d->SetSamplerState(slot,D3DSAMP_MAGFILTER,t.filter));TRY(d->SetSamplerState(slot,D3DSAMP_MIPFILTER,D3DTEXF_NONE));if(!t.stage){TRY(d->SetSamplerState(slot,D3DSAMP_SRGBTEXTURE,FALSE));TRY(d->SetSamplerState(slot,D3DSAMP_MIPMAPLODBIAS,0));}}
  TRY(d->SetVertexDeclaration(local.decl));TRY(d->SetVertexShader(local.vs));TRY(d->SetPixelShader(local.ps));for(const auto& v:constants[0])TRY(d->SetVertexShaderConstantF(v.reg,v.values,1));for(const auto& v:constants[1])TRY(d->SetPixelShaderConstantF(v.reg,v.values,1));
  struct V{float x,y,u,v;};static_assert(sizeof(V)==16,"HDR vertex ABI");float dx=.5f/w,dy=.5f/height;auto vert=[&](float x,float y){return V{x-dx,flip?1-y+dy:y-dy,x,y};};V quad[]={vert(0,0),vert(1,0),vert(0,1),vert(0,1),vert(1,0),vert(1,1)};
  *phase=6;TRY(d->BeginScene());local.begun=true;HRESULT draw=d->DrawPrimitiveUP(D3DPT_TRIANGLELIST,2,quad,sizeof(V));HRESULT end=d->EndScene();local.begun=false;if(FAILED(draw))return draw;if(FAILED(end))return end;
  *phase=7;TRY(d->CreateOffscreenPlainSurface(w,height,static_cast<D3DFORMAT>(format),D3DPOOL_SYSTEMMEM,&local.sys,nullptr));TRY(d->GetRenderTargetData(local.rt,local.sys));D3DLOCKED_RECT lr{};TRY(local.sys->LockRect(&lr,nullptr,D3DLOCK_READONLY));size_t row=size_t(w)*targetBpp;if(lr.Pitch<0||size_t(lr.Pitch)<row){local.sys->UnlockRect();return E_FAIL;}for(unsigned y=0;y<height;y++)std::memcpy(output+size_t(y)*row,static_cast<const uint8_t*>(lr.pBits)+size_t(y)*lr.Pitch,row);TRY(local.sys->UnlockRect());*phase=8;if(retained){*retained=local.target;local.target=nullptr;}return S_OK;
 }catch(const std::bad_alloc&){return E_OUTOFMEMORY;}catch(...){return E_FAIL;}
}

API HRESULT mm_hdr_pass(Context* c,const uint8_t* request,unsigned length,uint8_t* output,unsigned outputLength,int* phase) noexcept {
 if(!phase)return E_INVALIDARG;*phase=0;if(!c||!c->device||c->begun||!request||!output)return E_INVALIDARG;
 try {hdr_fixture::View fixture;if(!hdr_fixture::parse(request,length,outputLength,fixture))return E_INVALIDARG;return hdr_execute(c,fixture,std::vector<IDirect3DTexture9*>(fixture.inputs.size(),nullptr),output,phase,nullptr);}catch(...){return E_OUTOFMEMORY;}
}
// All nodes execute on the SAME isolated device. Earlier targets remain GPU
// textures until the graph finishes. Readbacks are diagnostic only, never fed back.
API HRESULT mm_hdr_chain(Context* c,const uint8_t* request,unsigned length,uint8_t* output,unsigned outputLength,int* nodeIndex,int* phase) noexcept {
 if(!phase||!nodeIndex)return E_INVALIDARG;*phase=0;*nodeIndex=-1;if(!c||!c->device||c->begun||!request||!output)return E_INVALIDARG;
 try {std::vector<hdr_chain::Node> nodes;if(!hdr_chain::parse(request,length,outputLength,nodes))return E_INVALIDARG;
  struct Targets{std::vector<IDirect3DTexture9*> v;~Targets(){for(auto& t:v)release(t);}} targets;targets.v.resize(nodes.size(),nullptr);
  for(size_t i=0;i<nodes.size();i++){*nodeIndex=static_cast<int>(i);*phase=0;const auto& node=nodes[i];std::vector<IDirect3DTexture9*> linked(node.fixture.inputs.size(),nullptr);for(auto link:node.links)linked[link.input]=targets.v[link.source];HRESULT hr=hdr_execute(c,node.fixture,linked,output+node.outputOffset,phase,&targets.v[i],node.seed==0xffffffffu?nullptr:targets.v[node.seed]);if(FAILED(hr))return hr;}
  return S_OK;
 }catch(const std::bad_alloc&){return E_OUTOFMEMORY;}catch(...){return E_FAIL;}
}
