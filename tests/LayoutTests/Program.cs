using System;
using System.Collections.Generic;
using ValheimModCore.UI;
static class Program
{
    static void Check(bool value,string label){if(!value)throw new Exception(label);}
    static void Main()
    {
        Check(UiLayout.StackHeight(0,30)==24,"empty");
        Check(UiLayout.StackHeight(1,30)==54,"one button equal padding");
        Check(UiLayout.StackHeight(3,34)==138,"three rows");
        Check(UiLayout.StackHeight(new float[]{36,36,36,36})==186,"four info rows");
        Check(UiLayout.StackHeight(new float[]{24,48,48,48,48,48})==318,"selector");
        Check(UiLayout.StackHeight(2,30,8,4)==80,"compact");
        Check(UiLayout.ContentWidth(49.2f,22,64,200)==72,"preferred width");
        Check(UiLayout.ContentWidth(1,22,64,200)==64,"min width");
        Check(UiLayout.ContentWidth(400,22,64,200)==200,"max width");
        Check(ValheimDesign.Density(false).Padding==12,"legacy regular");
        Check(ValheimDesign.Density(true).Gap==4,"legacy compact");
        Check(UiLayout.NormalizeProgress(-.1f)==0,"progress lower clamp");
        Check(UiLayout.NormalizeProgress(1.2f)==1,"progress upper clamp");
        Check(UiLayout.NormalizeProgress(float.NaN)==0,"progress invalid value");
        Check(UiLayout.NormalizeProgress(float.PositiveInfinity)==1,"progress infinity");
        Check(UiLayout.ProgressPercent(0)==0&&UiLayout.ProgressPercent(1)==100,"progress endpoints");
        Check(UiLayout.ProgressPercent(.73f)==73,"progress live value");
        Check(UiLayout.ProgressPercent(.734f)==73&&UiLayout.ProgressPercent(.736f)==74,"progress rounding");
        Check(ValheimModCore.AchievementPolicy.IsExternal("MidnightsFX.AchievementEnabler"),"known achievement plugin");
        Check(ValheimModCore.AchievementPolicy.IsExternal("AchievementEnabler.Patcher.dll"),"legacy patcher");
        Check(ValheimModCore.AchievementPolicy.IsExternal("vsp.AchievementEnabler"),"alternative plugin");
        Check(!ValheimModCore.AchievementPolicy.IsExternal("asboldyrev.valheim.navigation"),"normal plugin unaffected");
        Check(!ValheimModCore.AchievementPolicy.Override(false,true,false,false),"disabled");
        Check(!ValheimModCore.AchievementPolicy.Override(true,false,false,false),"not installed");
        Check(!ValheimModCore.AchievementPolicy.Override(true,true,true,false),"conflict");
        Check(ValheimModCore.AchievementPolicy.Override(true,true,false,false),"enabled");
        Check(ValheimModCore.AchievementPolicy.Override(false,false,true,true),"preserve vanilla true");
        var profile=new TestProfile();
        var raw=profile.m_playerStats[0];var any=profile.m_playerStats[1];var hard=profile.m_playerStats[3];
        raw.m_stats["BossKills"]=3;any.m_stats["BossKills"]=1;
        raw.m_stats["Wood"]=10;any.m_stats["Wood"]=12;
        raw.m_stats["Cheats"]=4;raw.m_stats["CommandCount"]=8;
        raw.m_enemyStats[0]["$enemy_seekerqueen"]=1;
        raw.m_itemCraftStats["sword"]=2;
        raw.m_foodEatenStats["invalid"]=float.NaN;
        raw.m_knownCommands["devcommands"]=1;
        hard.m_stats["BossKills"]=1;
        Check(ValheimModCore.AchievementBackfill.Restore(profile)==3,"restore actual saved entries");
        Check(any.m_stats["BossKills"]==3&&any.m_enemyStats[0]["$enemy_seekerqueen"]==1,"boss history");
        Check(any.m_stats["Wood"]==12,"no reduction or sum");
        Check(!any.m_stats.ContainsKey("Cheats")&&!any.m_stats.ContainsKey("CommandCount")&&any.m_knownCommands.Count==0,"cheat and command history untouched");
        Check(hard.m_stats["BossKills"]==1&&raw.m_stats["BossKills"]==3,"difficulty and raw unaffected");
        Check(!any.m_foodEatenStats.ContainsKey("invalid"),"invalid entry ignored");
        Check(ValheimModCore.AchievementBackfill.Restore(profile)==0,"idempotent");
        var bad=new TestProfile();bad.m_playerStats[0].m_stats["BossKills"]=1;bad.m_playerStats[1].m_enemyStats=null;
        bool rejected=false;try{ValheimModCore.AchievementBackfill.Restore(bad);}catch(InvalidOperationException){rejected=true;}
        Check(rejected&&bad.m_playerStats[1].m_stats.Count==0,"schema validation before mutation");
        // Exhaust the visibility matrix: only a ready world, live player,
        // ready HUD, no loading or teleport, real pause dialog and no native settings can show.
        for(int bits=0;bits<4096;bits++)
        {
            bool world=(bits&1)!=0, player=(bits&2)!=0, hud=(bits&4)!=0, loading=(bits&8)!=0;
            bool shuttingDown=(bits&16)!=0, respawning=(bits&32)!=0, connecting=(bits&64)!=0;
            bool dead=(bits&128)!=0, teleport=(bits&256)!=0, pause=(bits&512)!=0, dialog=(bits&1024)!=0, nativeSettings=(bits&2048)!=0;
            bool allowed=ValheimModCore.SettingsVisibilityPolicy.CanShow(world,player,hud,loading,
                shuttingDown,respawning,connecting,dead,teleport,pause,dialog,nativeSettings);
            Check(allowed==(bits==1543),"Settings overlay visibility state "+bits);
        }
        Check(ValheimModCore.SettingsVisibilityPolicy.CanShow(true,true,true,false,false,false,false,false,false,true,true,false),"Ordinary in-world pause");
        Check(!ValheimModCore.SettingsVisibilityPolicy.CanShow(true,true,true,true,false,false,false,false,false,true,true,false),"Loading wins over stale pause visibility");
        Check(!ValheimModCore.SettingsVisibilityPolicy.CanShow(true,true,true,false,false,false,false,false,false,true,false,false),"Menu flag without actual dialog");
        Check(!ValheimModCore.SettingsVisibilityPolicy.CanShow(true,true,true,false,true,false,false,false,false,true,true,false),"Logout has priority over stale pause");
        Check(!ValheimModCore.SettingsVisibilityPolicy.CanShow(true,true,true,false,false,false,false,false,true,true,true,false),"Teleport transition");
        Check(!ValheimModCore.SettingsVisibilityPolicy.CanShow(true,true,true,false,false,false,false,false,false,true,true,true),"Native settings cover the pause menu");
        Check(ValheimModCore.SettingsVisibilityPolicy.CanShow(true,true,true,false,false,false,false,false,false,true,true,false),"Return from native settings to pause");
        Check(!ValheimModCore.SettingsVisibilityPolicy.CanShow(true,true,true,false,false,false,false,false,false,false,false,false),"Closing pause does not restore entry");
        Check(!ValheimModCore.SettingsVisibilityPolicy.ScreenVisible(true,0),"Transparent loading canvas is not visible");
        Check(!ValheimModCore.SettingsVisibilityPolicy.ScreenVisible(false,1),"Inactive loading canvas is not visible");
        Check(ValheimModCore.SettingsVisibilityPolicy.ScreenVisible(true,.3f),"Loading fade still blocks settings");
        Console.WriteLine("Layout, progress, achievement restoration and settings visibility tests passed.");
    }
}

sealed class TestProfile
{
    public TestStats[] m_playerStats=new TestStats[10];
    public TestProfile(){for(int i=0;i<m_playerStats.Length;i++)m_playerStats[i]=new TestStats();}
}
sealed class TestStats
{
    public Dictionary<string,float> m_stats=new Dictionary<string,float>();
    public Dictionary<string,float>[] m_enemyStats={new Dictionary<string,float>(),new Dictionary<string,float>(),new Dictionary<string,float>(),new Dictionary<string,float>(),new Dictionary<string,float>()};
    public Dictionary<string,float> m_itemPickupStats=new Dictionary<string,float>(),m_itemCraftStats=new Dictionary<string,float>(),
        m_pickableStats=new Dictionary<string,float>(),m_foodEatenStats=new Dictionary<string,float>(),
        m_piecesPlacedStats=new Dictionary<string,float>(),m_knownWorlds=new Dictionary<string,float>(),
        m_knownWorldKeys=new Dictionary<string,float>(),m_knownCommands=new Dictionary<string,float>();
}
