namespace G7Bridge.Core;

// A GameSir receiver is a USB root. A connected controller adds synthesized
// XInput/GIP children (IG_); interface children (MI_) exist without a controller.
public static class ReceiverPresence
{
    public static bool IsReceiverRoot(string instanceId)=>G7DeviceCatalog.RootProduct(instanceId) is {} product && G7DeviceCatalog.IsSupported(G7DeviceCatalog.Vendor,product);
    // For a root ReceiverScanner accepted, which can be an unlisted edition: every one except 100A is a GIP session.
    // The paired hiding rule lists the session identity's children; it does not cover 100A.
    public static bool IsSessionRoot(string instanceId)=>G7DeviceCatalog.RootProduct(instanceId) is {} product && product!=G7DeviceCatalog.XInputProduct;
    // Several GameSir roots (a dock next to the cabled controller): keep the ones with a controller,
    // unless none has one. A 100A dock can keep a stale &IG_ child, so with several connected the single
    // session root (the cabled controller's real GIP session) wins; anything else stays ambiguous.
    public static T[] Choose<T>(T[] receivers,Func<T,bool> hasController,Func<T,bool>? isSession=null)
    {
        if(receivers.Length<2)return receivers;
        var connected=receivers.Where(hasController).ToArray();
        if(connected.Length==0)return receivers.Take(1).ToArray();
        T[] sessions=isSession is null?[]:connected.Where(isSession).ToArray();
        return connected.Length>1 && sessions.Length==1?sessions:connected;
    }
    public static bool HasController(IEnumerable<string> presentDescendants)=>presentDescendants.Any(id=>id.Contains("&IG_",StringComparison.OrdinalIgnoreCase));
}
