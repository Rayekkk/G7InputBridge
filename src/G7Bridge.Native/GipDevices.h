#pragma once
#include <windows.h>
#include <cfgmgr32.h>
#include <initguid.h>
#include <devpkey.h>
#include <string>
#include <vector>
#include <algorithm>
#include <iterator>

namespace G7Native {
// GIP session identities of the known G7 Pro editions; G7DeviceCatalog.cs names them.
// The only native list; G7DeviceCatalog.SessionProducts must match (tested).
inline constexpr uint16_t SessionProducts[]={0x106B,0x106A,0x1004,0x1003,0x109C,0x109B,0x10BB,0x10BA,0x10A8,0x10A7,0x105E,0x105D,
    0x10C3,0x10C2,0x0924,0x0923,0x0926,0x0925,0x10DF,0x10DE,0x10C1,0x10BF,0x10F7,0x10F6,0x10FA,0x10F9,
    0x0931,0x0930,0x092F,0x092E,0x10E3,0x10E2,0x1021,0x1019,0x1085,0x090C,0x090B,0x0920,0x091F,0x10CC,0x10CB};
constexpr bool IsListedProduct(uint16_t product) {return std::find(std::begin(SessionProducts),std::end(SessionProducts),product)!=std::end(SessionProducts);}
inline bool IsRootOf(const wchar_t* id,uint16_t product) {
    wchar_t prefix[32]{};swprintf_s(prefix,L"USB\\VID_3537&PID_%04X\\",product);
    return _wcsnicmp(id,prefix,wcslen(prefix))==0;
}
inline bool IsSessionRoot(const wchar_t* id) {
    return std::any_of(std::begin(SessionProducts),std::end(SessionProducts),[&](uint16_t product) {return IsRootOf(id,product);});
}
// An edition that is not listed yet; must match G7DeviceCatalog.IsG7ProGip. compatibleIds is a double-null-terminated list.
inline bool IsG7ProGip(const wchar_t* usbName,const wchar_t* compatibleIds) {
    if(wcscmp(usbName,L"GameSir-G7 Pro")!=0)return false;
    for(;*compatibleIds;compatibleIds+=wcslen(compatibleIds)+1)if(_wcsicmp(compatibleIds,L"USB\\MS_COMP_XGIP10")==0)return true;
    return false;
}
inline bool IsUnlistedG7Pro(const wchar_t* id,DEVINST node) {
    if(_wcsnicmp(id,L"USB\\VID_3537&PID_",17)!=0 || wcslen(id)<22 || id[21]!=L'\\')return false;
    wchar_t name[128]{},compatible[2048]{};DEVPROPTYPE type{};
    ULONG bytes=sizeof(name)-sizeof(wchar_t);
    if(CM_Get_DevNode_PropertyW(node,&DEVPKEY_Device_BusReportedDeviceDesc,&type,reinterpret_cast<PBYTE>(name),&bytes,0)!=CR_SUCCESS || type!=DEVPROP_TYPE_STRING)return false;
    bytes=sizeof(compatible)-2*sizeof(wchar_t);
    if(CM_Get_DevNode_PropertyW(node,&DEVPKEY_Device_CompatibleIds,&type,reinterpret_cast<PBYTE>(compatible),&bytes,0)!=CR_SUCCESS || type!=DEVPROP_TYPE_STRING_LIST)return false;
    return IsG7ProGip(name,compatible);
}
struct GipUsbDevice {std::wstring instance,location;};
inline std::vector<GipUsbDevice> ListGipDevices() {
    constexpr ULONG flags=CM_GETIDLIST_FILTER_ENUMERATOR|CM_GETIDLIST_FILTER_PRESENT;
    std::vector<wchar_t> ids;
    // The list can grow between the size and list calls while USB re-enumerates
    // (the 100A -> 106B switch); retry instead of reporting no device.
    for(int attempt=0;;++attempt) {
        ULONG count{};
        if(CM_Get_Device_ID_List_SizeW(&count,L"USB",flags)!=CR_SUCCESS || count<2 || count>1'000'000)return {};
        ids.assign(count,L'\0');
        CONFIGRET result=CM_Get_Device_ID_ListW(L"USB",ids.data(),count,flags);
        if(result==CR_SUCCESS)break;
        if(result!=CR_BUFFER_SMALL || attempt>=4)return {};
    }
    std::vector<GipUsbDevice> result;
    for(const wchar_t* id=ids.data();*id;id+=wcslen(id)+1) {
        if(_wcsnicmp(id,L"USB\\VID_3537&",13)!=0)continue;
        DEVINST node{};if(CM_Locate_DevNodeW(&node,const_cast<wchar_t*>(id),CM_LOCATE_DEVNODE_NORMAL)!=CR_SUCCESS)continue;
        if(!IsSessionRoot(id) && !IsUnlistedG7Pro(id,node))continue;
        ULONG state{},problem{};
        if(CM_Get_DevNode_Status(&state,&problem,node,0)!=CR_SUCCESS || !(state&DN_STARTED) || problem)continue;
        wchar_t location[2048]{};ULONG bytes=sizeof(location);DEVPROPTYPE type{};
        if(CM_Get_DevNode_PropertyW(node,&DEVPKEY_Device_LocationPaths,&type,reinterpret_cast<PBYTE>(location),&bytes,0)!=CR_SUCCESS || type!=DEVPROP_TYPE_STRING_LIST || !location[0])continue;
        result.push_back({id,location});
    }
    return result;
}
// Only an unlisted product costs a device scan.
inline bool IsSessionProduct(uint16_t product) {
    if(IsListedProduct(product))return true;
    const auto devices=ListGipDevices();
    return std::any_of(devices.begin(),devices.end(),[&](auto const& d){return IsRootOf(d.instance.c_str(),product);});
}
inline bool HasGipDeviceAt(std::vector<GipUsbDevice> const& devices,const wchar_t* location) {
    return std::any_of(devices.begin(),devices.end(),[&](auto const& d){return d.location==location;});
}
}
