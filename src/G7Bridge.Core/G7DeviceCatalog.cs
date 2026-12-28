namespace G7Bridge.Core;

public static class G7DeviceCatalog
{
    public const ushort Vendor=0x3537;
    public const ushort XInputProduct=0x100A;
    // 106B was observed after the documented handshake on an original
    // dongle, on the same physical port; no guess based on adjacent product IDs.
    // 1004: GIP dock receiver; 1003: the same controller on its USB cable (same serial, same GIP channel);
    // 10A8/10A7: Wuchang edition receiver/cable; 10C3: Amber Flame receiver after the 100A handshake (reported in #5).
    // The only C# list; SessionProducts in GipDevices.h must match (tested).
    public static readonly ushort[] SessionProducts=[0x106B,0x1004,0x1003,0x10A8,0x10A7,0x10C3];
    public static bool IsSessionIdentity(ushort vendor,ushort product)=>vendor==Vendor && SessionProducts.Contains(product);
    public static bool IsSupported(ushort vendor,ushort product)
        =>vendor==Vendor && (product==XInputProduct || IsSessionIdentity(vendor,product));
}
