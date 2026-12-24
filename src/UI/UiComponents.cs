using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ValheimModCore.UI
{
    public enum ButtonAppearance { Normal, Selected, Inactive }
    // "Inactive" means an off filter, not a disabled Unity control.
    // These are additive extensions; the original Ui API stays intact.
    public static class UiComponents
    {
        public static RectTransform PanelStack(this Ui u,Transform parent,string name,float alpha=1,
            bool raycast=true,int padding=UiLayout.PanelPadding,int gap=UiLayout.PanelGap)
        {
            var r=u.Panel(parent,name,Surface.Window,alpha,raycast);
            u.Vertical(r,padding,gap);return r;
        }
        public static RectTransform FlatRow(this Ui u,Transform parent,string name,float height=36,int padding=6,int gap=5)
        {
            var r=Ui.Node(parent,name);var image=r.gameObject.AddComponent<Image>();
            image.color=u.C(Tone.Well);image.raycastTarget=false;
            Ui.Size(r,h:height,flexW:1,flexH:0);u.Horizontal(r,gap,padding);return r;
        }
        public static void FitLabel(this Ui u,TextMeshProUGUI t,float minSize=10)
        {
            Ui.Flexible(t.rectTransform);t.margin=Vector4.zero;
            t.enableAutoSizing=true;t.fontSizeMin=Mathf.Min(minSize,u.M.Body);t.fontSizeMax=u.M.Body;
            t.overflowMode=TextOverflowModes.Ellipsis;
        }
        public static Button StyledButton(this Ui u,Transform parent,string label,Action action,
            ButtonAppearance appearance=ButtonAppearance.Normal,float height=UiLayout.ButtonHeight)
        {
            var b=u.Button(parent,label,action,appearance==ButtonAppearance.Selected);
            Ui.Size((RectTransform)b.transform,h:height,flexH:0);
            u.ApplyAppearance(b,appearance);return b;
        }
        public static void ApplyAppearance(this Ui u,Button b,ButtonAppearance appearance)
        {
            var bg=b.targetGraphic as Image;
            if(bg==null)return;
            var text=b.GetComponentInChildren<TextMeshProUGUI>();
            var colors=b.colors;
            if(appearance==ButtonAppearance.Selected)
            {
                bg.sprite=null;bg.type=Image.Type.Simple;
                colors.normalColor=u.C(Tone.Accent);colors.highlightedColor=u.C(Tone.Focus);
                colors.pressedColor=u.C(Tone.Pressed);
                if(text!=null)text.color=u.C(Tone.Well);
            }
            else
            {
                bg.sprite=u.Theme.Art(Surface.Button);bg.type=Image.Type.Sliced;
                colors.normalColor=appearance==ButtonAppearance.Inactive?new Color(.55f,.55f,.55f,.65f):Color.white;
                colors.highlightedColor=u.C(Tone.Hover);colors.pressedColor=u.C(Tone.Pressed);
                if(text!=null)text.color=u.C(appearance==ButtonAppearance.Inactive?Tone.Muted:Tone.Ink);
            }
            colors.selectedColor=colors.normalColor;b.colors=colors;
            bg.color=Color.white;bg.CrossFadeColor(b.interactable?colors.normalColor:colors.disabledColor,0,true,true);
            var icon=b.transform.Find("Component icon");
            if(icon!=null){var im=icon.GetComponent<Image>();if(im!=null)im.color=u.C(appearance==ButtonAppearance.Selected?Tone.Well:appearance==ButtonAppearance.Inactive?Tone.Muted:Tone.Ink);}
        }
        public static Button IconButton(this Ui u,Transform parent,Sprite icon,Action action,
            ButtonAppearance appearance=ButtonAppearance.Normal,float size=UiLayout.LargeIconButton,
            float iconSize=UiLayout.LargeIcon,string fallback="")
        {
            var b=u.StyledButton(parent,icon==null?fallback:"",action,appearance,size);
            Ui.Size((RectTransform)b.transform,w:size,h:size,flexW:0,flexH:0);
            if(icon!=null)
            {
                var node=Ui.Node(b.transform,"Component icon");
                Ui.Place(node,new Vector2(.5f,.5f),new Vector2(.5f,.5f),0,0,iconSize,iconSize);
                var img=node.gameObject.AddComponent<Image>();img.sprite=icon;img.preserveAspect=true;img.raycastTarget=false;
                img.color=u.C(appearance==ButtonAppearance.Selected?Tone.Well:appearance==ButtonAppearance.Inactive?Tone.Muted:Tone.Ink);
            }
            return b;
        }
        public static Button CopyButton(this Ui u,Transform parent,Action action,float width=30,float height=27)
        {
            var b=u.StyledButton(parent,"",action,ButtonAppearance.Normal,height);
            Ui.Size((RectTransform)b.transform,w:width,h:height,flexW:0,flexH:0);
            for(int i=0;i<2;i++)
            {
                var sheet=Ui.Node(b.transform,"Copy sheet");
                Ui.Place(sheet,new Vector2(.5f,.5f),new Vector2(.5f,.5f),i==0?-2:2,i==0?2:-2,11,14);
                var im=sheet.gameObject.AddComponent<Image>();im.color=u.C(Tone.Muted);im.raycastTarget=false;
                var inside=u.Panel(sheet,"Paper",Surface.Button,1,false);Ui.Stretch(inside,1,1,1,1);
            }
            return b;
        }
        public static Button Chip(this Ui u,Transform parent,string label,bool active,Action action,
            float minWidth=64,float maxWidth=200,float height=31)
        {
            var b=u.StyledButton(parent,(active?"":"× ")+label,action,
                active?ButtonAppearance.Normal:ButtonAppearance.Inactive,height);
            var t=b.GetComponentInChildren<TextMeshProUGUI>();
            if(active)t.color=u.C(Tone.Accent);
            float width=UiLayout.ContentWidth(t.GetPreferredValues(t.text,10000,0).x,22,minWidth,maxWidth);
            Ui.Size((RectTransform)b.transform,w:width,h:height,flexW:0,flexH:0);
            return b;
        }
        public sealed class SwitchControl
        {
            private readonly Ui ui;
            public Button Button {get;}
            public TextMeshProUGUI Label {get;}
            private readonly Image track,knobImage;
            private readonly RectTransform knob;
            internal SwitchControl(Ui ui,Button button,TextMeshProUGUI label,Image track,RectTransform knob,Image knobImage)
            {this.ui=ui;Button=button;Label=label;this.track=track;this.knob=knob;this.knobImage=knobImage;}
            public void SetState(bool on,bool interactable=true)
            {
                Button.interactable=interactable;
                track.color=on?Color.Lerp(ui.C(Tone.Well),ui.C(Tone.Success),.36f):ui.C(Tone.Well);
                knob.anchoredPosition=new Vector2(on?21:3,0);
                knobImage.color=ui.C(on?Tone.Ink:Tone.Muted);
            }
        }
        public static SwitchControl Switch(this Ui u,Transform parent,string label,Action action,bool on=false,float height=34)
        {
            var b=u.StyledButton(parent,label,action,ButtonAppearance.Normal,height);
            var text=b.GetComponentInChildren<TextMeshProUGUI>();
            Ui.Stretch(text.rectTransform,56,1,7,1);text.alignment=TextAlignmentOptions.MidlineLeft;
            var r=Ui.Node(b.transform,"Switch outline");Ui.Place(r,new Vector2(0,.5f),new Vector2(0,.5f),8,0,38,20);
            var outline=r.gameObject.AddComponent<Image>();outline.color=u.C(Tone.Border);outline.raycastTarget=false;
            var inner=Ui.Node(r,"Switch track");Ui.Stretch(inner,1,1,1,1);
            var track=inner.gameObject.AddComponent<Image>();track.raycastTarget=false;
            var knob=Ui.Node(r,"Switch knob");Ui.Place(knob,new Vector2(0,.5f),new Vector2(0,.5f),3,0,14,14);
            var image=knob.gameObject.AddComponent<Image>();image.raycastTarget=false;
            var result=new SwitchControl(u,b,text,track,knob,image);result.SetState(on);return result;
        }
        // Explicit fit, no recursive ContentSizeFitter on a controlled layout child.
        // Width and height are returned for absolute-positioned overlays.
        public static RectTransform FittedLabel(this Ui u,Transform parent,string name,string value,float maxWidth,
            out Vector2 size,float minHeight=32,int padX=12,int padY=8)
        {
            maxWidth=Mathf.Max(maxWidth,2*padX+1);
            var r=u.Panel(parent,name,Surface.Window,1,false);
            var t=u.Text(r,value,TextRole.Caption,Tone.Ink,TextAlignmentOptions.Center,true);
            float width=Mathf.Min(maxWidth,Mathf.Ceil(t.GetPreferredValues(t.text,10000,0).x)+2*padX);
            float height=Mathf.Max(minHeight,Mathf.Ceil(t.GetPreferredValues(t.text,Mathf.Max(1,width-2*padX),0).y)+2*padY+2);
            size=new Vector2(width,height);Ui.Size(r,w:width,h:height,flexW:0,flexH:0);
            r.sizeDelta=size;Ui.Stretch(t.rectTransform,padX,padY,padX,padY);return r;
        }
        private static void Rail(Transform parent,float x,float y,float w,float h,Color c)
        {
            var r=Ui.Node(parent,"Frame rail");Ui.Place(r,Vector2.zero,Vector2.zero,x,y,w,h);
            var im=r.gameObject.AddComponent<Image>();im.color=c;im.raycastTarget=false;
        }
        private static void Ring(Transform parent,float x,float y,float w,float h,float t,Color c)
        {
            Rail(parent,x,y,w,t,c);Rail(parent,x,y+h-t,w,t,c);
            Rail(parent,x,y+t,t,Mathf.Max(0,h-2*t),c);Rail(parent,x+w-t,y+t,t,Mathf.Max(0,h-2*t),c);
        }
        public static RectTransform Frame(this Ui u,Transform parent,string name,Rect area)
        {
            var r=Ui.Node(parent,name);Ui.Place(r,Vector2.zero,Vector2.zero,area.x,area.y,area.width,area.height);
            Ring(r,-10,-10,area.width+20,area.height+20,12,u.C(Tone.Well));
            Ring(r,-9,-9,area.width+18,area.height+18,2,u.C(Tone.Border));
            Ring(r,-3,-3,area.width+6,area.height+6,2,u.C(Tone.Accent));
            return r;
        }
        public static Slider Slider(this Ui u,Transform parent,float min,float max,bool whole,float value,Action<float> change)
        {
            if(!(min<max))throw new ArgumentException("Invalid range");
            var r=Ui.Node(parent,"Slider");Ui.Size(r,h:28,flexW:1,flexH:0);
            var hit=r.gameObject.AddComponent<Image>();hit.color=Color.clear;hit.raycastTarget=true;
            var track=u.Panel(r,"Track",Surface.Track);Ui.Stretch(track,8,9,8,9);
            var fillArea=Ui.Node(r,"Fill area");Ui.Stretch(fillArea,9,10,9,10);
            var fill=u.Panel(fillArea,"Fill",Surface.Fill);Ui.Stretch(fill);
            var handles=Ui.Node(r,"Handle area");Ui.Stretch(handles,10,3,10,3);
            var handle=u.Panel(handles,"Handle",Surface.Button);handle.sizeDelta=new Vector2(18,0);
            var slider=r.gameObject.AddComponent<Slider>();slider.fillRect=fill;slider.handleRect=handle;
            slider.targetGraphic=handle.GetComponent<Image>();slider.minValue=min;slider.maxValue=max;slider.wholeNumbers=whole;
            slider.SetValueWithoutNotify(value);slider.onValueChanged.AddListener(v=>change(v));return slider;
        }
        public static TMP_InputField TextInput(this Ui u,Transform parent,string value,Action<string> change,int limit=80,float height=36)
        {
            var r=u.Panel(parent,"Text input",Surface.Card,1,true);Ui.Size(r,h:height,flexW:1,flexH:0);
            var clip=Ui.Node(r,"Text viewport");Ui.Stretch(clip,7,3,7,3);clip.gameObject.AddComponent<RectMask2D>();
            var text=u.Text(clip,value,TextRole.Body,Tone.Ink,TextAlignmentOptions.MidlineLeft,false);
            text.overflowMode=TextOverflowModes.Overflow;Ui.Stretch(text.rectTransform);
            var field=r.gameObject.AddComponent<TMP_InputField>();field.targetGraphic=r.GetComponent<Image>();
            field.textViewport=clip;field.textComponent=text;field.characterLimit=limit;field.lineType=TMP_InputField.LineType.SingleLine;
            field.SetTextWithoutNotify(value??"");if(change!=null)field.onValueChanged.AddListener(v=>change(v));return field;
        }
    }
}
