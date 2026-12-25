using System;
using System.Linq;

namespace ValheimModCore
{
    internal static class AchievementPolicy
    {
        internal static bool IsExternal(string value)
        {
            if(string.IsNullOrEmpty(value))return false;
            var id=new string(value.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
            return id.Contains("achievementenabler")||id.Contains("enableachievements")||
                id.Contains("enableachievments")||id.Contains("keepachievements")||
                id.Contains("fixachievements")||id.Contains("achievementsync")||
                id.Contains("unshamed")||id.Contains("cheaterbypass")||
                id.Contains("cheatingallowed")||id.Contains("nocheattext")||
                id=="ismodded"||id=="djcdevelopmentismodded";
        }
        internal static bool Override(bool requested,bool ready,bool conflict,bool original)
            =>original||(requested&&ready&&!conflict);
    }
}
