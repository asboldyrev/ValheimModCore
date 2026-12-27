using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using UnityEngine;
using UnityEngine.SceneManagement;
using ValheimModCore.UI;

namespace ValheimModCore
{
    public static class ModCore
    {
        public const string Guid="asboldyrev.valheim.modcore", Version="0.2.4";
        public enum DensityMode { Regular, Compact }
        public enum LabelLanguage { Auto, English, Russian, German }
        internal static readonly List<ModRegistration> Mods=new List<ModRegistration>();
        internal static int RegistryVersion;
        internal static ConfigEntry<DensityMode> Density;
        internal static ConfigEntry<LabelLanguage> Language;
        internal static ConfigEntry<int> Scale,Opacity,MenuScale;
        internal static ConfigEntry<bool> DeveloperGallery;
        internal static AchievementSupport Achievements;
        private static IUiTheme theme;
        private static Ui ui;
        private static string gameLanguage="English";
        private static float nextLanguage;
        private static readonly System.Reflection.MethodInfo Selected=HarmonyLib.AccessTools.Method(typeof(Localization),"GetSelectedLanguage",Type.EmptyTypes);
        internal static ManualLogSource Log;
        public static bool Ready=>ui!=null;
        public static Ui UI
        {
            get
            {
                if(ui==null)throw new InvalidOperationException("ValheimModCore is not initialized");
                ui.Density(Density.Value==DensityMode.Compact);return ui;
            }
        }
        public static float InterfaceScale=>Scale.Value/100f;
        public static float PanelAlpha=>theme.PanelAlpha(Opacity.Value);
        public static bool SettingsOpen {get;internal set;}
        public static string Revision=>Density.Value+"|"+CurrentLanguage+"|"+Opacity.Value;
        public static string CurrentLanguage
        {
            get
            {
                if(Language.Value!=LabelLanguage.Auto)return Language.Value.ToString();
                if(Time.realtimeSinceStartup>=nextLanguage)
                {
                    nextLanguage=Time.realtimeSinceStartup+1;
                    try
                    {
                        var loc=Localization.instance;
                        var result=Selected==null?null:Selected.Invoke(Selected.IsStatic?null:loc,null) as string;
                        gameLanguage=string.IsNullOrEmpty(result)?PlayerPrefs.GetString("language","English"):result;
                    }
                    catch{gameLanguage=PlayerPrefs.GetString("language","English");}
                }
                return gameLanguage;
            }
        }
        public static string Translate(string en,string ru,string de)
        {
            var lang=CurrentLanguage.ToLowerInvariant();
            return lang=="russian"||lang=="ru"||lang.StartsWith("ru-")||lang=="русский"?ru:
                lang=="german"||lang=="de"||lang.StartsWith("de-")||lang=="deutsch"?de:en;
        }
        public static ModRegistration RegisterMod(string id,string name)
        {
            if(!Ready)throw new InvalidOperationException("Core must be loaded first");
            if(string.IsNullOrWhiteSpace(id)||string.IsNullOrWhiteSpace(name)||Mods.Any(m=>m.Id==id))
                throw new ArgumentException("Invalid or duplicate mod id: "+id);
            var result=new ModRegistration(id,name);Mods.Add(result);RegistryChanged();return result;
        }
        internal static void RegistryChanged(){RegistryVersion++;}
        internal static void Unregister(ModRegistration registration){Mods.Remove(registration);RegistryChanged();}
        internal static bool Conflict(ConfigEntry<KeyboardShortcut> entry)=>Mods.SelectMany(m=>m.Hotkeys)
            .Any(h=>!ReferenceEquals(h.Entry,entry)&&Shortcuts.Conflict(h.Entry.Value,entry.Value));
        internal static void Start(ConfigFile config,ManualLogSource log)
        {
            Log=log;
            Density=config.Bind("Interface","Density",DensityMode.Regular);
            Language=config.Bind("Interface","LabelLanguage",LabelLanguage.Auto);
            Scale=config.Bind("Interface","InterfaceScale",80,new ConfigDescription("Global scale at 1080p",new AcceptableValueRange<int>(60,150)));
            Opacity=config.Bind("Interface","PanelOpacity",94,new ConfigDescription("Panel background opacity",new AcceptableValueRange<int>(80,100)));
            MenuScale=config.Bind("Interface","SettingsMenuScale",80,new ConfigDescription("Independent settings window scale. Applied after releasing the slider.",new AcceptableValueRange<int>(60,125)));
            DeveloperGallery=config.Bind("Developer","ShowUiPlayground",false,"Show the UI component gallery in General settings.");
            theme=new ValheimTheme();ui=new Ui(theme,false);
            var core=RegisterMod(Guid,"ValheimModCore");
            var general=core.AddSection(()=>Translate("Interface","Интерфейс","Oberfläche"));
            general.AddSlider(Scale,()=>Translate("Interface scale","Масштаб интерфейса","Oberflächengröße"),60,150,v=>v+"%");
            general.AddSlider(MenuScale,()=>Translate("Settings menu scale","Масштаб меню настроек","Größe des Einstellungsmenüs"),60,125,v=>v+"%");
            general.AddSlider(Opacity,()=>Translate("Panel opacity","Непрозрачность фона","Deckkraft"),80,100,v=>v+"%");
            general.AddChoice(Density,()=>Translate("Density","Плотность","Dichte"),new[]{DensityMode.Regular,DensityMode.Compact},
                v=>v==DensityMode.Regular?Translate("Regular","Обычная","Normal"):Translate("Compact","Компактная","Kompakt"));
            general.AddChoice(Language,()=>Translate("Language","Язык","Sprache"),new[]{LabelLanguage.Auto,LabelLanguage.English,LabelLanguage.Russian,LabelLanguage.German},
                v=>v==LabelLanguage.Auto?Translate("Game language","Язык игры","Spielsprache"):v==LabelLanguage.English?"English":v==LabelLanguage.Russian?"Русский":"Deutsch");
            general.AddAction(()=>Translate("Reset interface settings","Сбросить настройки интерфейса","Oberfläche zurücksetzen"),()=>{
                Scale.Value=80;MenuScale.Value=80;Opacity.Value=94;Density.Value=DensityMode.Regular;Language.Value=LabelLanguage.Auto;});
            var allow=config.Bind("Achievements","EnableAchievements",false,"Allow achievement progress even with mods or cheats. This can make cheated actions count; unlocked achievements cannot be undone by disabling this setting.");
            var restore=config.Bind("Achievements","RestoreRecordedProgress",false,"Restore previously recorded general achievement statistics once per character session while Core achievement support is active. May include cheated actions; progress persists.");
            Achievements=new AchievementSupport(allow,restore,log);
            var achievements=core.AddSection(()=>Translate("Achievements","Достижения","Erfolge"));
            achievements.AddGuardedToggle(allow,()=>Translate("Enable achievements with mods","Разрешить достижения с модами","Erfolge mit Mods erlauben"),
                ()=>Achievements.CanChange,()=>Translate("Warning: this bypasses achievement restrictions, including cheat checks. Cheated actions may count. Disabling does not revoke achievements already unlocked.",
                "Внимание: настройка обходит ограничения достижений, включая проверку читов. Получать достижения можно и с использованием читов. Отключение не отменяет уже полученные достижения.",
                "Warnung: Achievement-Sperren einschließlich Cheat-Prüfungen werden umgangen. Cheats können zählen. Bereits freigeschaltete Erfolge bleiben erhalten."),()=>Achievements.Status());
            achievements.AddGuardedToggle(restore,()=>Translate("Restore recorded achievement progress","Восстановить записанный прогресс достижений","Gespeicherten Achievement-Fortschritt wiederherstellen"),
                ()=>Achievements.CanRestoreChange,()=>Translate("Copies only recorded statistics into general achievement progress. May include cheated actions. Does not grant difficulty-specific progress. Changes persist in the character save; back up first.",
                "Переносит только записанную статистику в общий прогресс достижений. Могут учитываться действия с читами. Прогресс за повышенную сложность не добавляется. Изменения сохраняются в персонаже; сделайте резервную копию.",
                "Überträgt nur gespeicherte Statistiken in allgemeine Erfolge. Cheats können zählen. Kein schwierigkeitsbezogener Fortschritt. Änderungen bleiben im Charakterstand; zuerst sichern."),()=>Achievements.RestoreStatus());
            core.AddSection(()=>Translate("Developer","Разработчик","Entwickler"))
                .AddToggle(DeveloperGallery,()=>Translate("Show UI component gallery","Показывать галерею компонентов UI","UI-Komponentengalerie anzeigen"));
        }
        internal static void Dispatch()
        {
            foreach(var h in Mods.SelectMany(m=>m.Hotkeys).ToArray())
            {
                try
                {
                    if(h.Entry.Value.MainKey!=KeyCode.None&&!Conflict(h.Entry)&&h.Entry.Value.IsDown())h.Action();
                }
                catch(Exception e){Log.LogWarning("Hotkey "+h.Id+": "+e.Message);}
            }
        }
        internal static void Stop(){Achievements?.Dispose();Achievements=null;SettingsOpen=false;Mods.Clear();ui=null;theme?.Dispose();theme=null;nextLanguage=0;}
    }

    [BepInPlugin(ModCore.Guid,"ValheimModCore",ModCore.Version)]
    public sealed class CorePlugin : BaseUnityPlugin
    {
        private SettingsMenu menu;
        private bool failed;
        private void Awake()
        {
            if(Application.isBatchMode){enabled=false;return;}
            ModCore.Start(Config,Logger);menu=new SettingsMenu();
            SceneManager.activeSceneChanged+=OnSceneChanged;
            Logger.LogInfo("ValheimModCore "+ModCore.Version+" ready");
        }
        private void Update()
        {
            if(menu==null)return;
            ModCore.Achievements?.Tick();
            ModCore.Achievements?.TickRestore();
            bool blocked=SettingsMenu.PauseVisible()||menu.IsOpen||
                (Chat.instance!=null&&Chat.instance.HasFocus())||Player.m_localPlayer==null;
            if(!blocked)ModCore.Dispatch();
        }
        // Native Menu/Hud have updated their loading/dialog state before
        // we decide whether the independent overlay should be rendered.
        private void LateUpdate()
        {
            if(menu==null||failed)return;
            try{menu.Tick();ModCore.SettingsOpen=menu.IsOpen;}
            catch(Exception e){failed=true;ModCore.SettingsOpen=false;menu.Dispose();Logger.LogError("Settings menu disabled: "+e);}
        }
        private void OnSceneChanged(Scene previous,Scene next){menu?.Hide();}
        private void OnDisable(){menu?.Hide();}
        private void OnDestroy()
        {
            SceneManager.activeSceneChanged-=OnSceneChanged;
            menu?.Dispose();if(ModCore.Ready)ModCore.Stop();
        }
    }
}
