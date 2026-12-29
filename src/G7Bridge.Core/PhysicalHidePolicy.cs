using System.Text.RegularExpressions;

namespace G7Bridge.Core;

public static class PhysicalHidePolicy
{
    // Any GameSir product except 100A: the caller already verified the session, and a stored rule of an
    // unlisted edition must stay recoverable while that controller is unplugged.
    public static bool IsSelectedModel(string instanceId)
    {
        if(string.IsNullOrWhiteSpace(instanceId) || instanceId.Length>1023 || instanceId.Any(char.IsControl))return false;
        return Regex.IsMatch(instanceId,@"^(USB|HID)\\VID_3537&PID_(?!100A)[0-9A-F]{4}[\\&]",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
    }
    public static bool CanActivate(bool active,bool inverted,IEnumerable<string> blocked,string selected)
        =>CanActivate(active,inverted,blocked,selected,[selected]);
    public static bool CanActivate(bool active,bool inverted,IEnumerable<string> blocked,string selected,IReadOnlyList<string> verifiedInstances)
        =>IsSelectedModel(selected) && verifiedInstances.Count is >0 and <=16 && !inverted && (active || !blocked.Except(verifiedInstances,StringComparer.OrdinalIgnoreCase).Any());
}
