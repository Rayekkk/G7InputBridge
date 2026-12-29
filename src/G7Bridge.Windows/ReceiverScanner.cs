using System.Runtime.InteropServices;
using System.Text;
using G7Bridge.Core;

namespace G7Bridge.Windows;

internal readonly record struct Receiver(string InstanceId,string Location,bool ControllerPresent);

// Read-only Plug and Play scan of present devices. It never opens a device or
// touches hiding rules, so the service can run it cheaply while waiting.
internal static class ReceiverScanner
{
    private const uint FilterEnumerator=0x1,FilterPresent=0x100;
    [StructLayout(LayoutKind.Sequential)] private struct DevPropKey {public Guid Category;public uint Id;}
    // DEVPKEY_Device_LocationPaths; its first entry equals the GameInput physical key.
    private static readonly DevPropKey LocationPaths=new(){Category=new("a45c254e-df1c-4efd-8020-67d146a850e0"),Id=37};
    private static readonly DevPropKey CompatibleIds=new(){Category=new("a45c254e-df1c-4efd-8020-67d146a850e0"),Id=4};
    private static readonly DevPropKey BusReportedDeviceDesc=new(){Category=new("540b947e-8b40-45bc-a8a2-6a0b894cbda2"),Id=4};
    [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)] private static extern int CM_Get_Device_ID_List_SizeW(out uint length,string filter,uint flags);
    [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)] private static extern int CM_Get_Device_ID_ListW(string filter,[Out] char[] buffer,uint length,uint flags);
    [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)] private static extern int CM_Locate_DevNodeW(out uint node,string instance,uint flags);
    [DllImport("cfgmgr32.dll")] private static extern int CM_Get_DevNode_Status(out uint status,out uint problem,uint node,uint flags);
    [DllImport("cfgmgr32.dll")] private static extern int CM_Get_Child(out uint child,uint parent,uint flags);
    [DllImport("cfgmgr32.dll")] private static extern int CM_Get_Sibling(out uint sibling,uint node,uint flags);
    [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)] private static extern int CM_Get_Device_IDW(uint node,StringBuilder id,int length,uint flags);
    [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)] private static extern int CM_Get_DevNode_PropertyW(uint node,in DevPropKey key,out uint type,[Out] byte[]? buffer,ref uint size,uint flags);

    // Null when Windows could not return the device list; callers retry instead of treating it as empty.
    internal static Receiver[]? Scan()
    {
        if(GameSirRoots() is not { } roots)return null;
        var found=new List<Receiver>();
        foreach(var id in roots) {
            if(CM_Locate_DevNodeW(out uint node,id,0)!=0)continue;
            var compatible=Strings(node,CompatibleIds);
            if(ReceiverPresence.IsReceiverRoot(id)?G7DeviceCatalog.IsOtherController(id,compatible):!G7DeviceCatalog.IsG7ProGip(Strings(node,BusReportedDeviceDesc).FirstOrDefault(),compatible))continue;
            found.Add(new(id,Strings(node,LocationPaths).FirstOrDefault()??"",ReceiverPresence.HasController(Descendants(node))));
        }
        return found.ToArray();
    }
    // A G7 Pro is connected, but in a mode without the GIP channel the bridge needs.
    internal static bool OtherModePresent()=>GameSirRoots()?.Any(G7DeviceCatalog.IsOtherModeRoot)==true;
    // As ListGipDevices in GipDevices.h: a root whose driver is still being installed is present but not usable yet.
    internal static bool Started(string instance)=>CM_Locate_DevNodeW(out uint node,instance,0)==0 &&
        CM_Get_DevNode_Status(out uint status,out uint problem,node,0)==0 && (status&0x8)!=0 && problem==0; // DN_STARTED
    // For diagnostics: every connected GameSir USB device, also the ones the bridge does not use, without serial numbers.
    internal static string[] Describe()=>(GameSirRoots()??[]).Select(id=>{
        if(CM_Locate_DevNodeW(out uint node,id,0)!=0)return id.Split('\\')[1]+" (gone)";
        return $"{id.Split('\\')[1]} \"{Strings(node,BusReportedDeviceDesc).FirstOrDefault()}\", controller={ReceiverPresence.HasController(Descendants(node))}, {string.Join(' ',Strings(node,CompatibleIds))}";
    }).ToArray();
    private static string[]? GameSirRoots()
    {
        // A device arriving between both calls makes the list larger; the next scan retries.
        if(CM_Get_Device_ID_List_SizeW(out uint length,"USB",FilterEnumerator|FilterPresent)!=0)return null;
        var buffer=new char[length];
        if(CM_Get_Device_ID_ListW("USB",buffer,length,FilterEnumerator|FilterPresent)!=0)return null;
        return new string(buffer).Split('\0',StringSplitOptions.RemoveEmptyEntries).Where(id=>G7DeviceCatalog.RootProduct(id) is not null).ToArray();
    }
    private static string[] Strings(uint node,DevPropKey key)
    {
        uint size=0;
        CM_Get_DevNode_PropertyW(node,key,out _,null,ref size,0);
        if(size==0 || size>8192)return [];
        var data=new byte[size];
        if(CM_Get_DevNode_PropertyW(node,key,out _,data,ref size,0)!=0)return [];
        return Encoding.Unicode.GetString(data,0,(int)size).Split('\0',StringSplitOptions.RemoveEmptyEntries);
    }
    private static List<string> Descendants(uint root)
    {
        var found=new List<string>();
        void Visit(uint parent,int depth)
        {
            if(depth>6 || found.Count>32 || CM_Get_Child(out uint child,parent,0)!=0)return;
            do {
                var id=new StringBuilder(1024);
                if(CM_Get_Device_IDW(child,id,id.Capacity,0)==0)found.Add(id.ToString());
                Visit(child,depth+1);
            } while(found.Count<=32 && CM_Get_Sibling(out child,child,0)==0);
        }
        Visit(root,0);
        return found;
    }
}
