using System;
using System.IO;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace ValheimModCore
{
    // No cheat flag writes, command changes or direct Steam unlock calls.
    // Optional backfill only merges recorded general achievement statistics.
    internal sealed class AchievementSupport:IDisposable
    {
        private const string Owner=ModCore.Guid+".achievements";
        private static AchievementSupport active;
        private readonly ConfigEntry<bool> setting,restore;
        private object restoredProfile;
        private bool restoreFailed;
        private int restoredEntries;
        private float nextRestore;
        private MethodInfo profileGetter;
        private readonly ManualLogSource log;
        private readonly Harmony harmony=new Harmony(Owner);
        private MethodInfo gate;
        private MethodInfo[] related=Array.Empty<MethodInfo>();
        private bool installed,checkedOnce,previous,failed;
        private string conflict;
        private float nextCheck;
        internal AchievementSupport(ConfigEntry<bool> setting,ConfigEntry<bool> restore,ManualLogSource log)
        {this.setting=setting;this.restore=restore;this.log=log;}
        internal bool CanChange=>setting.Value||(!failed&&conflict==null);
        internal string Status()
        {
            if(conflict!=null)return ModCore.Translate("Inactive: another achievement mod was detected. Disable it and restart to use Core.",
                "Неактивно: обнаружен другой мод достижений. Отключите его и перезапустите игру для использования Core.",
                "Inaktiv: anderer Achievement-Mod erkannt. Deaktivieren und neu starten, um Core zu verwenden.");
            if(failed)return ModCore.Translate("Unavailable: game API unsupported or patch failed. See BepInEx log.",
                "Недоступно: игровой API не поддерживается или произошла ошибка. См. лог BepInEx.",
                "Nicht verfügbar: Spiel-API oder Patch fehlgeschlagen. Siehe BepInEx-Log.");
            if(!checkedOnce)return ModCore.Translate("Checking compatibility…","Проверка совместимости…","Kompatibilität wird geprüft…");
            return installed&&setting.Value?ModCore.Translate("Active: achievement restrictions bypassed","Активно: ограничения достижений обходятся","Aktiv: Achievement-Beschränkungen umgangen"):
                ModCore.Translate("Inactive: Core does not change achievement eligibility","Неактивно: Core не меняет доступность достижений","Inaktiv: Core ändert die Achievement-Berechtigung nicht");
        }
        internal bool CanRestoreChange=>restore.Value||(setting.Value&&installed&&conflict==null&&!failed);
        internal string RestoreStatus()
        {
            if(!restore.Value)return ModCore.Translate("Off: historical progress unchanged","Выключено: прежний прогресс не изменяется","Aus: bisheriger Fortschritt unverändert");
            if(!setting.Value||!installed||conflict!=null||failed)return ModCore.Translate("Waiting: Core achievement support must be active","Ожидание: поддержка достижений Core должна быть активна","Warten: Core-Achievement-Unterstützung muss aktiv sein");
            if(restoreFailed)return ModCore.Translate("Restore unavailable: statistics API unsupported. See log.","Восстановление недоступно: формат статистики не поддерживается. См. лог.","Wiederherstellung nicht verfügbar: Statistik-API nicht unterstützt. Siehe Log.");
            if(restoredProfile==null)return ModCore.Translate("Waiting for your character","Ожидание загрузки персонажа","Warte auf deinen Charakter");
            return ModCore.Translate("Updated entries: ","Обновлено записей: ","Aktualisierte Einträge: ")+restoredEntries+
                ModCore.Translate(". Game checks unlocks; rejoin if needed.",". Достижения проверяет игра; при необходимости перезайдите.",". Das Spiel prüft Erfolge; falls nötig neu beitreten.");
        }
        internal void TickRestore()
        {
            if(!restore.Value||!setting.Value||!installed||conflict!=null||failed||Player.m_localPlayer==null||Game.instance==null)
            {restoredProfile=null;restoreFailed=false;restoredEntries=0;nextRestore=0;return;}
            if(Time.realtimeSinceStartup<nextRestore)return;
            nextRestore=Time.realtimeSinceStartup+1;
            try
            {
                if(profileGetter==null)profileGetter=AccessTools.Method(typeof(Game),"GetPlayerProfile",Type.EmptyTypes);
                if(profileGetter==null)throw new MissingMethodException("Game.GetPlayerProfile");
                object profile=profileGetter.Invoke(Game.instance,null);
                if(profile==null||ReferenceEquals(profile,restoredProfile)||restoreFailed)return;
                // Recheck foreign patches immediately before changing statistics.
                if(ExternalPlugin()!=null||ExternalPatch()!=null)return;
                restoredEntries=AchievementBackfill.Restore(profile);
                restoredProfile=profile;
                log.LogInfo("Core restored "+restoredEntries+" existing general achievement statistic entries. Vanilla checks determine unlocks; no difficulty buckets or cheat flags changed.");
            }
            catch(Exception e)
            {
                restoreFailed=true;
                log.LogWarning("Core achievement history restore unavailable: "+e.Message);
            }
        }
        private void Resolve()
        {
            var type=AccessTools.TypeByName("Achievements");
            if(type==null)throw new MissingMemberException("Achievements");
            gate=AccessTools.Method(type,"CanGetAchievements",new[]{typeof(bool)});
            if(gate==null||gate.ReturnType!=typeof(bool))throw new MissingMethodException("Achievements.CanGetAchievements(bool)");
            related=new[]{gate,AccessTools.Method(type,"IsCheatedAtAll",Type.EmptyTypes),
                AccessTools.Method(type,"IsWorldCheated",Type.EmptyTypes)}.Where(m=>m!=null).Distinct().ToArray();
        }
        private static string ExternalPlugin()
        {
            foreach(var pair in Chainloader.PluginInfos)
            {
                var info=pair.Value;
                if(AchievementPolicy.IsExternal(pair.Key)||AchievementPolicy.IsExternal(info.Metadata.Name))
                    return info.Metadata.Name+" ("+pair.Key+")";
            }
            return null;
        }
        private static string LegacyPatcher()
        {
            string root=Path.Combine(Paths.BepInExRootPath,"patchers");
            if(!Directory.Exists(root))return null;
            foreach(string path in Directory.EnumerateFiles(root,"*.dll",SearchOption.AllDirectories))
                if(AchievementPolicy.IsExternal(Path.GetFileNameWithoutExtension(path))||
                   AchievementPolicy.IsExternal(Path.GetFileName(Path.GetDirectoryName(path))))
                    return Path.GetFileName(path);
            return null;
        }
        private string ExternalPatch()
        {
            foreach(var method in related)
            {
                var info=Harmony.GetPatchInfo(method);
                if(info==null)continue;
                // Even an unknown owner may implement its own eligibility policy.
                var owner=info.Owners.FirstOrDefault(id=>id!=Owner);
                if(owner!=null)return owner;
            }
            return null;
        }
        internal void Tick()
        {
            float now=Time.realtimeSinceStartup;
            bool changed=!checkedOnce||previous!=setting.Value;
            if(!changed&&(!setting.Value||failed||now<nextCheck))return;
            nextCheck=now+5;
            previous=setting.Value;
            try
            {
                string found=ExternalPlugin();
                // Old BepInEx preloader patchers are not registered plugins.
                if(found==null&&changed)found=LegacyPatcher();
                else if(found==null&&conflict!=null&&checkedOnce&&!changed)found=conflict;
                if(found==null&&!failed)
                {
                    if(gate==null)Resolve();
                    found=ExternalPatch();
                }
                if(found!=conflict)
                {
                    conflict=found;
                    if(found!=null)log.LogWarning("Core achievement option suspended: "+found);
                }
                checkedOnce=true;
                if(!setting.Value||conflict!=null||failed){Remove();return;}
                if(!installed)
                {
                    active=this;
                    harmony.Patch(gate,postfix:new HarmonyMethod(typeof(AchievementSupport),nameof(EligibilityPostfix)));
                    installed=true;
                    log.LogWarning("Core achievement option enabled: cheated actions may count toward achievements. No cheat flags are cleared.");
                }
            }
            catch(Exception e)
            {
                checkedOnce=true;failed=true;Remove();
                log.LogWarning("Core achievement option unavailable: "+e.Message);
            }
        }
        private static void EligibilityPostfix(ref bool __result)
        {
            var self=active;
            if(self==null)return;
            __result=AchievementPolicy.Override(self.setting.Value,self.installed,self.conflict!=null,__result);
        }
        private void Remove()
        {
            if(active==this)active=null;
            if(!installed&&gate==null)return;
            try{if(gate!=null)harmony.Unpatch(gate,HarmonyPatchType.All,Owner);}
            catch(Exception e){log.LogWarning("Core achievement unpatch: "+e.Message);}
            installed=false;
        }
        public void Dispose(){Remove();}
    }
}
