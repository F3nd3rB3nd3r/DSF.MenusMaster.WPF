cmake_minimum_required(VERSION 3.20)
project(DSFMenusD3D9 LANGUAGES CXX)
if(NOT WIN32)
  message(FATAL_ERROR "Direct3D 9 backend requires the Windows SDK")
endif()
add_library(DSFMenusD3D9 SHARED renderer.cpp)
target_compile_features(DSFMenusD3D9 PRIVATE cxx_std_17)
target_compile_definitions(DSFMenusD3D9 PRIVATE WIN32_LEAN_AND_MEAN NOMINMAX)
target_link_libraries(DSFMenusD3D9 PRIVATE d3d9)

# Versioned basename prevents loading a stale DLL from an older checkpoint.
set_target_properties(DSFMenusD3D9 PROPERTIES OUTPUT_NAME "DSFMenusD3D9_v2")
