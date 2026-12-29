using System.Globalization;
using System.Text.RegularExpressions;

namespace G7Bridge.Core;

public static class G7DeviceCatalog
{
    public const ushort Vendor=0x3537;
    public const ushort XInputProduct=0x100A;
    // GIP identities, receiver then cable. First line, seen on real controllers: 106B/106A Dragon's Dogma 2 / black and yellow,
    // 1004/1003 white, 109C/109B Shadow Ember, 10BB/10BA Golden Ombre (Amazon), 10A8/10A7 Wuchang,
    // 105E/105D Zenless Zone Zero.
    // The other lines are from the device table in GameSir Nexus 2.6.7, with its edition names. Orange (Amber Flame) 10C3/10C2,
    // Sunset Boulevard 0924/0923, Ocean Breeze 0926/0925, Aimlabs 10DF/10DE, Purple 10C1/10BF, Silver 10F7/10F6, Blue 10FA/10F9;
    // BlackRed 0931/0930, BlackPink 092F/092E, Gradient Silver 10E3/10E2, Pink 1021/1019, Gray 090C/090B, RuLong 0920/091F,
    // MechaBreak 10CC/10CB. Of these only 10C3 and 0924 were also reported by owners. Nexus has a second Gradient Pink, 1085/107D;
    // its cable ID is left to the name rule below, because the T7 Pro uses 107D too.
    // The only C# list; SessionProducts in GipDevices.h must match (tested).
    public static readonly ushort[] SessionProducts=[0x106B,0x106A,0x1004,0x1003,0x109C,0x109B,0x10BB,0x10BA,0x10A8,0x10A7,0x105E,0x105D,
        0x10C3,0x10C2,0x0924,0x0923,0x0926,0x0925,0x10DF,0x10DE,0x10C1,0x10BF,0x10F7,0x10F6,0x10FA,0x10F9,
        0x0931,0x0930,0x092F,0x092E,0x10E3,0x10E2,0x1021,0x1019,0x1085,0x090C,0x090B,0x0920,0x091F,0x10CC,0x10CB];
    // The same controllers in a mode without the GIP channel: 6700-68FF is GameSir's advanced
    // driver (HID) mode, seen as 6700 on the cable and 6701 on the receiver; 1022 is its native HID mode; 10A9 is the Wuchang
    // receiver in XInput mode at 1000 Hz, and Nexus lists the rest as the same mode of other editions.
    // The player has to switch the mode.
    private static bool IsOtherMode(ushort product)=>product is >=0x6700 and <=0x68FF or 0x1022 or 0x10A9 or 0x109D or 0x105F or 0x106C or 0x10E1 or 0x10E4 or 0x10F8;
    public static bool IsSessionIdentity(ushort vendor,ushort product)=>vendor==Vendor && SessionProducts.Contains(product);
    public static bool IsSupported(ushort vendor,ushort product)
        =>vendor==Vendor && (product==XInputProduct || IsSessionIdentity(vendor,product));
    // Every edition has its own product IDs, but all name themselves "GameSir-G7 Pro" and carry the GIP compatible ID,
    // so an edition that is not listed yet is recognized by those. The G7 Pro 8K and G7 SE have other names.
    // Must match IsG7ProGip in GipDevices.h.
    public static bool IsG7ProGip(string? usbName,IEnumerable<string> compatibleIds)
        =>usbName=="GameSir-G7 Pro" && HasGip(compatibleIds);
    // 1004 is also the ID of the GameSir T4 Kaleid, an Xbox 360 type controller without GIP.
    public static bool IsOtherController(string instanceId,IEnumerable<string> compatibleIds)=>RootProduct(instanceId)==0x1004 && !HasGip(compatibleIds);
    private static bool HasGip(IEnumerable<string> compatibleIds)=>compatibleIds.Contains(@"USB\MS_COMP_XGIP10",StringComparer.OrdinalIgnoreCase);
    public static bool IsOtherModeRoot(string instanceId)=>RootProduct(instanceId) is {} product && IsOtherMode(product);
    // The product ID of a GameSir USB root; null for interfaces, children and other vendors.
    public static ushort? RootProduct(string instanceId)
        =>Regex.Match(instanceId,@"^USB\\VID_3537&PID_([0-9A-F]{4})\\",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant) is {Success:true} match
            ?ushort.Parse(match.Groups[1].Value,NumberStyles.HexNumber,CultureInfo.InvariantCulture):null;
}
