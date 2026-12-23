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
        private Ui U=>menuUi??(menuUi=new Ui(ModCore.UI.Theme,false));
        private void MakeEntry()
        {
            entry=new UiCanvas("ValheimModCore settings entry",300,true);
            var r=Ui.Node(entry.Root,"Entry");
            Ui.Place(r,new Vector2(.5f,0),new Vector2(.5f,0),0,65,300,42);
            var button=U.Button(r,L("Mod settings","Настройки модов","Mod-Einstellungen"),()=>{open=true;dirty=true;});
            Ui.Stretch((RectTransform)button.transform);
            entryText=button.GetComponentInChildren<TextMeshProUGUI>();
        }
        internal void Tick()
        {
            bool paused=PauseVisible();
            if(!paused)
            {
                open=false;capture=null;entry?.Visible(false);canvas?.Visible(false);return;
            }
            if(entry==null)MakeEntry();
            entry.Scale(1);
            Ui.Set(entryText,L("Mod settings","Настройки модов","Mod-Einstellungen"));
            entry.Visible(!open);
            if(!open){canvas?.Visible(false);return;}
            if(canvas==null)canvas=new UiCanvas("ValheimModCore settings",301,true);
            canvas.Visible(true);
            float factor=canvas.Scale(1);
            float w=Mathf.Min(900,Screen.width/factor-32),h=Mathf.Min(790,Screen.height/factor-32);
            if(w<360||h<200){canvas.Visible(false);return;}
            string state=ModCore.CurrentLanguage+"|"+ModCore.RegistryVersion+"|"+w+"|"+h;
            if((dirty||state!=revision)&&!Input.GetMouseButton(0))
            {
                Build(w,h);revision=state;dirty=false;
            }
            CaptureKey();
            foreach(var refresh in refreshers.ToArray())refresh();
        }
        private void Build(float w,float h)
        {
            float old=scroll==null?1:scroll.Scroll.verticalNormalizedPosition;
            Ui.Clear(canvas.Root);refreshers.Clear();
            if(selected==null||selected.Disposed||!ModCore.Mods.Contains(selected))selected=ModCore.Mods.FirstOrDefault();
            window=U.Panel(canvas.Root,"Mod settings",Surface.Window,1,true);
            Ui.Place(window,new Vector2(.5f,.5f),new Vector2(.5f,.5f),0,0,w,h);
            U.Vertical(window,16,10);
            var head=U.Row(window,"Header");
            var title=U.Text(head,L("Mod settings","Настройки модов","Mod-Einstellungen"),TextRole.Title,Tone.Accent,strong:true);
            Ui.Flexible(title.rectTransform);
            var close=U.Button(head,L("Close","Закрыть","Schließen"),()=>{open=false;capture=null;});
            Ui.Size((RectTransform)close.transform,115,36,0);
            U.Rule(window);
            var body=U.Row(window,"Body",10);Ui.Size(body,h:0,flexH:1);
            var side=U.Panel(body,"Mods",Surface.Card);Ui.Size(side,w<650?145:220,flexW:0,flexH:1);U.Vertical(side,6,5);
            var sideScroll=U.ScrollArea(side);
            nav=sideScroll.Content;
            foreach(var m in ModCore.Mods.ToArray())
            {
                var item=m;
                U.Button(nav,m.Id==ModCore.Guid?L("General","Общие","Allgemein"):m.Name,()=>{selected=item;capture=null;scroll=null;dirty=true;},m==selected);
            }
            var detail=U.Stack(body,"Settings",4,6);Ui.Flexible(detail);Ui.Size(detail,h:0,flexH:1);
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
            U.Rule(window);
            U.Text(window,L("Changes apply immediately. Hotkey conflicts are checked between registered mods.",
                "Изменения применяются сразу. Конфликты клавиш проверяются между зарегистрированными модами.",
                "Änderungen gelten sofort. Tastenkonflikte werden zwischen registrierten Mods geprüft."),TextRole.Caption,Tone.Muted);
            Canvas.ForceUpdateCanvases();scroll.Scroll.verticalNormalizedPosition=Mathf.Clamp01(old);
        }
        private void DrawSetting(Setting s)
        {
            var row=U.Panel(content,"Setting",Surface.Row);U.Vertical(row,8,4);
            U.Text(row,s.Label(),TextRole.Body,Tone.Ink,strong:true);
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
                refreshers.Add(()=>Ui.Set(text,Value()));return;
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
                    warning.gameObject.SetActive(ModCore.Conflict(s.Key));
                });return;
            }
        }
        private Slider MakeSlider(Transform parent,float min,float max,bool whole,float value,Action<float> change)
        {
            var r=Ui.Node(parent,"Slider");Ui.Size(r,h:30,flexW:1);
            var track=U.Panel(r,"Track",Surface.Track,1,true);Ui.Stretch(track,8,9,8,9);
            var fillArea=Ui.Node(r,"Fill area");Ui.Stretch(fillArea,9,10,9,10);
            var fill=U.Panel(fillArea,"Fill",Surface.Fill);Ui.Stretch(fill);
            var handles=Ui.Node(r,"Handle area");Ui.Stretch(handles,10,3,10,3);
            var handle=U.Panel(handles,"Handle",Surface.Button,1,true);handle.sizeDelta=new Vector2(18,0);
            var slider=r.gameObject.AddComponent<Slider>();slider.fillRect=fill;slider.handleRect=handle;
            slider.targetGraphic=handle.GetComponent<Image>();slider.minValue=min;slider.maxValue=max;slider.wholeNumbers=whole;
            slider.SetValueWithoutNotify(value);slider.onValueChanged.AddListener(v=>change(v));return slider;
        }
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
        public void Dispose(){open=false;capture=null;entry?.Dispose();canvas?.Dispose();entry=canvas=null;refreshers.Clear();}
    }
}
