using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using ValheimModCore.UI;

namespace ValheimModCore
{
    internal sealed class SettingsMenu : IDisposable
    {
        private static readonly MethodInfo VisibleMethod=AccessTools.Method(typeof(Menu),"IsVisible",Type.EmptyTypes);
        private static readonly FieldInfo InstanceField=AccessTools.Field(typeof(Menu),"m_instance");
        private static readonly FieldInfo DialogField=AccessTools.Field(typeof(Menu),"m_menuDialog");
        private static readonly PropertyInfo NativeSettingsInstanceProperty=AccessTools.Property(typeof(Settings),"instance");
        private static readonly FieldInfo NativeSettingsInstanceField=AccessTools.Field(typeof(Settings),"m_instance") ??
            AccessTools.Field(typeof(Settings),"instance");
        private static readonly FieldInfo NativeSettingsDialogField=AccessTools.Field(typeof(Menu),"m_settingsInstance");
        // These are the members in the current native reference assembly.
        // Resolve them reflectively because the runtime fields may be private.
        private static readonly FieldInfo LoadingScreenField=AccessTools.Field(typeof(Hud),"m_loadingScreen");
        private static readonly FieldInfo PlayerLoadingField=AccessTools.Field(typeof(Player),"m_isLoading");
        private static readonly MethodInfo ShutdownMethod=AccessTools.Method(typeof(Game),"IsShuttingDown",Type.EmptyTypes);
        private static readonly MethodInfo RespawnMethod=AccessTools.Method(typeof(Game),"WaitingForRespawn",Type.EmptyTypes);
        private static readonly MethodInfo ConnectingMethod=AccessTools.Method(typeof(ZNet),"InConnectingScreen",Type.EmptyTypes);
        private UiCanvas entry,canvas;
        private TextMeshProUGUI entryText;
        private Ui menuUi;
        private RectTransform window,nav,content;
        private Ui.Scrolling scroll;
        private ModRegistration selected;
        private ConfigEntry<KeyboardShortcut> capture;
        private int captureFrame;
        private readonly List<Action> refreshers=new List<Action>();
        private string revision="";
        private bool open,dirty=true;
        private float appliedMenuScale=.8f;
        private GameObject previousSelection;
        internal bool IsOpen=>open;
        private static string L(string a,string b,string c)=>ModCore.Translate(a,b,c);
        internal static bool PauseVisible()
        {
            try
            {
                if(VisibleMethod!=null&&VisibleMethod.IsStatic&&VisibleMethod.ReturnType==typeof(bool))
                    return (bool)VisibleMethod.Invoke(null,null);
                var instance=InstanceField?.GetValue(null);
                if(instance==null)return false;
                if(VisibleMethod!=null&&VisibleMethod.ReturnType==typeof(bool))return (bool)VisibleMethod.Invoke(instance,null);
                var dialog=DialogField?.GetValue(instance);
                if(dialog is GameObject go)return go.activeInHierarchy;
                if(dialog is Component co)return co.gameObject.activeInHierarchy;
            }
            catch{}
            return false;
        }
        // IsVisible alone describes the menu, not the current game/loading
        // lifecycle. Our independently sorted canvas persists across scenes.
        private static bool PauseDialogVisible()
        {
            if(InstanceField==null||DialogField==null)return true; // older API: native IsVisible is the fallback
            var instance=InstanceField.GetValue(null);
            if(instance==null||instance is UnityEngine.Object obj&&obj==null)return false;
            var dialog=DialogField.GetValue(instance);
            if(dialog==null)return false;
            if(dialog is GameObject go)return go!=null&&go.activeInHierarchy;
            if(dialog is Component co)return co!=null&&co.gameObject.activeInHierarchy;
            // Do not assume the shape of an unrecognized menu field.
            return true;
        }

        private static bool ActiveDialog(object value)
        {
            if(value is GameObject go)return go!=null&&go.activeInHierarchy;
            if(value is Component co)return co!=null&&co.gameObject.activeInHierarchy;
            return false;
        }

        // Native Settings is a separate modal and can be active while the
        // pause dialog underneath it still reports visible. Never inspect a
        // settings prefab: only the live dialog instance is relevant.
        private static bool NativeSettingsVisible()
        {
            var getter=NativeSettingsInstanceProperty?.GetGetMethod(true);
            bool hasSingleton=getter!=null&&getter.IsStatic&&
                typeof(Component).IsAssignableFrom(NativeSettingsInstanceProperty.PropertyType);
            if(hasSingleton&&ActiveDialog(NativeSettingsInstanceProperty.GetValue(null,null)))return true;
            bool hasField=NativeSettingsInstanceField!=null&&NativeSettingsInstanceField.IsStatic&&
                typeof(Component).IsAssignableFrom(NativeSettingsInstanceField.FieldType);
            if(hasField&&ActiveDialog(NativeSettingsInstanceField.GetValue(null)))return true;
            bool hasMenuDialog=NativeSettingsDialogField!=null&&!NativeSettingsDialogField.IsStatic&&
                (typeof(GameObject).IsAssignableFrom(NativeSettingsDialogField.FieldType)||
                 typeof(Component).IsAssignableFrom(NativeSettingsDialogField.FieldType));
            if(hasMenuDialog)
            {
                var menu=InstanceField?.GetValue(null);
                if(menu!=null&&!(menu is UnityEngine.Object obj&&obj==null)&&
                    ActiveDialog(NativeSettingsDialogField.GetValue(menu)))return true;
            }
            // Older versions may lack the singleton/instance members.
            // Search only while paused and only when no fast path exists.
            return !hasSingleton&&!hasField&&!hasMenuDialog&&
                ActiveDialog(UnityEngine.Object.FindObjectOfType(typeof(Settings)));
        }

        private static bool NativeFlag(MethodInfo method,object owner)
            => method!=null && owner!=null && method.ReturnType==typeof(bool) &&
                method.Invoke(method.IsStatic?null:owner,null) is bool result && result;

        private static bool LoadingScreenVisible(Hud hud)
        {
            var value=LoadingScreenField?.GetValue(hud);
            var screen=value as GameObject ?? (value as Component)?.gameObject;
            if(screen==null||!screen.activeInHierarchy)return false;
            if(value is Behaviour behaviour && !behaviour.isActiveAndEnabled)return false;
            // HUD loading visuals can stay active while fading out. A
            // zero-alpha CanvasGroup is not an on-screen loading overlay.
            var group=value as CanvasGroup ?? screen.GetComponent<CanvasGroup>();
            if(group!=null && group.isActiveAndEnabled)
                return SettingsVisibilityPolicy.ScreenVisible(true,group.alpha);
            var graphic=value as Graphic ?? screen.GetComponent<Graphic>();
            if(graphic!=null)
                return SettingsVisibilityPolicy.ScreenVisible(graphic.isActiveAndEnabled,
                    graphic.color.a*graphic.canvasRenderer.GetAlpha());
            return true;
        }

        private static bool CanShowSettings()
        {
            try
            {
                var player=Player.m_localPlayer;
                var game=Game.instance;
                var hud=Hud.instance;
                if(game==null||hud==null||player==null)return false;
                bool loading=LoadingScreenVisible(hud) ||
                    PlayerLoadingField?.GetValue(player) is bool playerLoading && playerLoading;
                bool pause=PauseVisible(),dialog=pause&&PauseDialogVisible();
                return SettingsVisibilityPolicy.CanShow(true,true,true,loading,
                    NativeFlag(ShutdownMethod,game),NativeFlag(RespawnMethod,game),
                    NativeFlag(ConnectingMethod,ZNet.instance),player.IsDead(),player.IsTeleporting(),
                    pause,dialog,pause&&dialog&&NativeSettingsVisible());
            }
            catch { return false; }
        }

        private Ui U=>menuUi??(menuUi=new Ui(ModCore.UI.Theme,true));
        private void MakeEntry()
        {
            entry=new UiCanvas("ValheimModCore settings entry",UiLayers.PauseEntry,true);
            var r=Ui.Node(entry.Root,"Entry");
            Ui.Place(r,new Vector2(.5f,0),new Vector2(.5f,0),0,65,270,38);
            var button=U.Button(r,L("Mod settings","Настройки модов","Mod-Einstellungen"),Open);
            Ui.Stretch((RectTransform)button.transform);
            entryText=button.GetComponentInChildren<TextMeshProUGUI>();
        }
        private void Open()
        {
            // The game can start loading between the last Tick and a click.
            if(open||!CanShowSettings())return;
            previousSelection=EventSystem.current!=null?EventSystem.current.currentSelectedGameObject:null;
            if(EventSystem.current!=null)EventSystem.current.SetSelectedGameObject(null);
            open=true;dirty=true;appliedMenuScale=ModCore.MenuScale.Value/100f;
            ModCore.SettingsOpen=true;
        }
        private void Close()=>Close(CanShowSettings());
        private void Close(bool restoreSelection)
        {
            bool wasOpen=open;
            open=false;capture=null;ModCore.SettingsOpen=false;
            canvas?.Visible(false);
            if(wasOpen&&EventSystem.current!=null)
            {
                var selectedObject=EventSystem.current.currentSelectedGameObject;
                if(selectedObject!=null && canvas!=null && selectedObject.transform.IsChildOf(canvas.Root))
                    EventSystem.current.SetSelectedGameObject(null);
                if(restoreSelection && previousSelection!=null && previousSelection.activeInHierarchy)
                    EventSystem.current.SetSelectedGameObject(previousSelection);
            }
            previousSelection=null;
        }
        internal void Hide()
        {
            // Loading/scene transitions must release modal input and never
            // restore focus to a menu belonging to a disappearing world.
            Close(false);
            if(entry!=null && EventSystem.current!=null)
            {
                var selectedObject=EventSystem.current.currentSelectedGameObject;
                if(selectedObject!=null && selectedObject.transform.IsChildOf(entry.Root))
                    EventSystem.current.SetSelectedGameObject(null);
            }
            entry?.Visible(false);
        }

        private void KeepFocus()
        {
            if(!open||canvas==null||EventSystem.current==null)return;
            var go=EventSystem.current.currentSelectedGameObject;
            if(go!=null&&!go.transform.IsChildOf(canvas.Root))
                EventSystem.current.SetSelectedGameObject(null);
        }
        internal void Tick()
        {
            if(!CanShowSettings())
            {
                Hide();return;
            }
            if(entry==null)MakeEntry();
            entry.Scale(1);
            Ui.Set(entryText,L("Mod settings","Настройки модов","Mod-Einstellungen"));
            entry.Visible(!open);
            if(!open){canvas?.Visible(false);return;}
            if(canvas==null)canvas=new UiCanvas("ValheimModCore settings",UiLayers.Modal,true);
            canvas.SetModal(true);
            canvas.Visible(true);
            // Do not move the slider while the user is dragging it.
            // Other HUD/window scales still preview immediately.
            if(!Input.GetMouseButton(0))appliedMenuScale=ModCore.MenuScale.Value/100f;
            float factor=canvas.Scale(appliedMenuScale);
            float w=Mathf.Min(840,Screen.width/factor-32),h=Mathf.Min(720,Screen.height/factor-32);
            if(w<360||h<200){Close();return;}
            string state=ModCore.CurrentLanguage+"|"+ModCore.RegistryVersion+"|"+w+"|"+h+"|"+ModCore.DeveloperGallery.Value;
            if((dirty||state!=revision)&&!Input.GetMouseButton(0))
            {
                Build(w,h);revision=state;dirty=false;
            }
            CaptureKey();
            KeepFocus();
            foreach(var refresh in refreshers.ToArray())refresh();
        }
        private void Build(float w,float h)
        {
            float old=scroll==null?1:scroll.Scroll.verticalNormalizedPosition;
            if(EventSystem.current!=null)
            {
                var focus=EventSystem.current.currentSelectedGameObject;
                if(focus!=null&&focus.transform.IsChildOf(canvas.Root))
                    EventSystem.current.SetSelectedGameObject(null);
            }
            Ui.Clear(canvas.Root);refreshers.Clear();
            // The full-screen scrim is behind the window and in front of game UI.
            // A GraphicRaycaster hit on it prevents pointer/scroll events from
            // reaching the pause menu or unrelated windows underneath.
            var scrim=Ui.Node(canvas.Root,"Modal input blocker");
            Ui.Stretch(scrim);
            var blocker=scrim.gameObject.AddComponent<Image>();
            blocker.color=new Color(0,0,0,.12f);
            blocker.raycastTarget=true;
            if(selected==null||selected.Disposed||!ModCore.Mods.Contains(selected))selected=ModCore.Mods.FirstOrDefault();
            window=U.Panel(canvas.Root,"Mod settings",Surface.Window,1,true);
            Ui.Place(window,new Vector2(.5f,.5f),new Vector2(.5f,.5f),0,0,w,h);
            U.Vertical(window,12,7);
            var head=U.Row(window,"Header");
            Ui.Size(head,h:Mathf.Max(36,U.M.Control),flexH:0);
            var title=U.Text(head,L("Mod settings","Настройки модов","Mod-Einstellungen"),TextRole.Title,Tone.Accent,wrap:false,strong:true);
            Ui.Flexible(title.rectTransform);
            Ui.Size(title.rectTransform,h:Mathf.Max(32,U.M.Control),flexH:0);
            title.enableAutoSizing=true;title.fontSizeMin=14;title.fontSizeMax=U.M.Title;
            var close=U.Button(head,L("Close","Закрыть","Schließen"),Close);
            Ui.Size((RectTransform)close.transform,105,30,0,0);
            U.Rule(window);
            var body=U.Row(window,"Body",7);Ui.Size(body,h:0,flexH:1);
            var side=U.Panel(body,"Mods",Surface.Card);Ui.Size(side,w<650?130:170,flexW:0,flexH:1);U.Vertical(side,5,4);
            var sideScroll=U.ScrollArea(side);
            nav=sideScroll.Content;
            foreach(var m in ModCore.Mods.ToArray())
            {
                var item=m;
                U.Button(nav,m.Id==ModCore.Guid?L("General","Общие","Allgemein"):m.Name,()=>{selected=item;capture=null;scroll=null;dirty=true;},m==selected);
            }
            var detail=U.Stack(body,"Settings",3,5);Ui.Flexible(detail);Ui.Size(detail,h:0,flexH:1);
            scroll=U.ScrollArea(detail);content=scroll.Content;
            if(selected!=null)foreach(var section in selected.Sections.ToArray())
            {
                try
                {
                    U.Text(content,section.Title(),TextRole.Title,Tone.Accent);
                    U.Rule(content);
                    foreach(var s in section.Entries.ToArray())try{DrawSetting(s);}catch(Exception e){ModCore.Log.LogWarning("Setting "+selected.Id+": "+e.Message);}
                }
                catch(Exception e){ModCore.Log.LogWarning("Settings section "+selected.Id+": "+e.Message);}
            }
            if(selected!=null&&selected.Id==ModCore.Guid&&ModCore.DeveloperGallery.Value)UiPlayground.Build(ModCore.UI,content);
            U.Rule(window);
            U.Text(window,L("Changes apply immediately. Hotkey conflicts are checked between registered mods.",
                "Изменения применяются сразу. Конфликты клавиш проверяются между зарегистрированными модами.",
                "Änderungen gelten sofort. Tastenkonflikte werden zwischen registrierten Mods geprüft."),TextRole.Caption,Tone.Muted);
            Canvas.ForceUpdateCanvases();scroll.Scroll.verticalNormalizedPosition=Mathf.Clamp01(old);
        }
        private void DrawSetting(Setting s)
        {
            var row=U.Panel(content,"Setting",Surface.Row);U.Vertical(row,6,3);
            U.Text(row,s.Label(),TextRole.Body,Tone.Ink,strong:true);
            if(s.Warning!=null)U.Text(row,s.Warning(),TextRole.Caption,Tone.Warning);
            if(s.Kind==SettingKind.Action)
            {
                U.Button(row,L("Run","Выполнить","Ausführen"),()=>Safe(s.Action));return;
            }
            if(s.Kind==SettingKind.Toggle||s.Kind==SettingKind.Choice)
            {
                string Value()
                {
                    if(s.Kind==SettingKind.Toggle)return s.Bool()?L("On","Включено","An"):L("Off","Выключено","Aus");
                    var a=s.Options();int i=s.Index();return i>=0&&i<a.Length?a[i]:"—";
                }
                var b=U.Button(row,Value(),()=>Safe(()=>{
                    if(s.Kind==SettingKind.Toggle)s.SetBool(!s.Bool());
                    else {var a=s.Options();s.SetIndex((s.Index()+1)%a.Length);}
                }));
                var text=b.GetComponentInChildren<TextMeshProUGUI>();
                var status=s.Status==null?null:U.Text(row,s.Status(),TextRole.Caption,Tone.Muted);
                Action refresh=()=>{Ui.Set(text,Value());if(s.Enabled!=null)b.interactable=s.Enabled();if(status!=null)Ui.Set(status,s.Status());};
                refresh();refreshers.Add(refresh);return;
            }
            if(s.Kind==SettingKind.Range)
            {
                var value=U.Text(row,s.Read(),TextRole.Data,Tone.Accent);
                var slider=MakeSlider(row,s.Min,s.Max,s.Whole,s.Number(),v=>Safe(()=>s.SetNumber(v)));
                refreshers.Add(()=>{Ui.Set(value,s.Read());if(!Input.GetMouseButton(0))slider.SetValueWithoutNotify(s.Number());});
                return;
            }
            if(s.Kind==SettingKind.Shortcut)
            {
                var buttons=U.Row(row,"Shortcut");
                string Value()=>ReferenceEquals(capture,s.Key)?L("Press key…","Нажми клавишу…","Taste drücken…"):
                    s.Key.Value.MainKey==KeyCode.None?L("Unassigned","Не назначено","Nicht belegt"):s.Key.Value.ToString();
                var change=U.Button(buttons,Value(),()=>{capture=s.Key;captureFrame=Time.frameCount;});
                var label=change.GetComponentInChildren<TextMeshProUGUI>();
                var clear=U.Button(buttons,L("Clear","Сбросить","Löschen"),()=>{capture=null;s.Key.Value=new KeyboardShortcut(KeyCode.None);});
                Ui.Size((RectTransform)clear.transform,100,flexW:0);
                var warning=U.Text(row,"",TextRole.Caption,Tone.Warning);
                refreshers.Add(()=>{
                    Ui.Set(label,Value());
                    Ui.Set(warning,ModCore.Conflict(s.Key)?L("Conflicting key — actions disabled","Конфликт клавиш — действия отключены","Tastenkonflikt — Aktionen deaktiviert"):"");
                    bool conflict=ModCore.Conflict(s.Key);
                    if(warning.gameObject.activeSelf!=conflict)warning.gameObject.SetActive(conflict);
                });return;
            }
        }
        private Slider MakeSlider(Transform parent,float min,float max,bool whole,float value,Action<float> change)
            =>U.Slider(parent,min,max,whole,value,change);
        private static void Safe(Action a){try{a();}catch(Exception e){ModCore.Log.LogWarning("Setting action: "+e.Message);}}
        private static readonly KeyCode[] Keys=Enum.GetValues(typeof(KeyCode)).Cast<KeyCode>().Distinct()
            .Where(k=>k!=KeyCode.None&&(int)k<323&&k!=KeyCode.LeftShift&&k!=KeyCode.RightShift&&
                k!=KeyCode.LeftControl&&k!=KeyCode.RightControl&&k!=KeyCode.LeftAlt&&k!=KeyCode.RightAlt&&
                k!=KeyCode.LeftCommand&&k!=KeyCode.RightCommand&&k!=KeyCode.LeftWindows&&k!=KeyCode.RightWindows).ToArray();
        private void CaptureKey()
        {
            if(capture==null||Time.frameCount<=captureFrame||!Input.anyKeyDown)return;
            if(Input.GetKeyDown(KeyCode.Escape)){capture=null;return;}
            foreach(var k in Keys)
            {
                if(!Input.GetKeyDown(k))continue;
                var mods=new[]{KeyCode.LeftControl,KeyCode.RightControl,KeyCode.LeftShift,KeyCode.RightShift,KeyCode.LeftAlt,KeyCode.RightAlt}
                    .Where(Input.GetKey).ToArray();
                var target=capture;capture=null;Safe(()=>target.Value=new KeyboardShortcut(k,mods));return;
            }
        }
        public void Dispose(){Hide();entry?.Dispose();canvas?.Dispose();entry=canvas=null;refreshers.Clear();}
    }
}
