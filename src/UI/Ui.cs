using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ValheimModCore.UI
{
    // Source-linked library: it is independent of FarmChunk, networking and BepInEx.
    // The host chooses one IUiTheme. All components consume that same contract.
    public sealed class Ui
    {
        public readonly IUiTheme Theme;
        public Metrics M { get; private set; }
        public Ui(IUiTheme theme,bool compact){Theme=theme;M=theme.Measure(compact);}
        public void Density(bool compact)=>M=Theme.Measure(compact);
        public Color C(Tone tone)=>Theme.Color(tone);
        public static RectTransform Node(Transform parent,string name)
        {
            var go=new GameObject(name,typeof(RectTransform));
            var r=(RectTransform)go.transform;
            if(parent!=null) r.SetParent(parent,false);
            r.localScale=Vector3.one;return r;
        }
        public static void Stretch(RectTransform r,float l=0,float b=0,float right=0,float top=0)
        {r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=new Vector2(l,b);r.offsetMax=new Vector2(-right,-top);}
        public static void Place(RectTransform r,Vector2 anchor,Vector2 pivot,float x,float y,float w,float h)
        {r.anchorMin=r.anchorMax=anchor;r.pivot=pivot;r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);}
        public static LayoutElement Size(RectTransform r,float w=-1,float h=-1,float flexW=-1,float flexH=-1)
        {
            var e=r.GetComponent<LayoutElement>()??r.gameObject.AddComponent<LayoutElement>();
            if(w>=0){e.minWidth=w;e.preferredWidth=w;}
            if(h>=0){e.minHeight=h;e.preferredHeight=h;}
            if(flexW>=0)e.flexibleWidth=flexW;
            if(flexH>=0)e.flexibleHeight=flexH;
            return e;
        }
        public static void Flexible(RectTransform r)
        {var e=Size(r,flexW:1);e.minWidth=0;e.preferredWidth=0;}
        public static void Clear(RectTransform r)
        {
            if(r==null)return;
            for(int i=r.childCount-1;i>=0;i--)
            {
                var child=r.GetChild(i);child.gameObject.SetActive(false);child.SetParent(null,false);
                UnityEngine.Object.Destroy(child.gameObject);
            }
        }
        public Image Paint(RectTransform r,Surface surface,float alpha=1f,bool raycast=false)
        {
            var img=r.GetComponent<Image>()??r.gameObject.AddComponent<Image>();
            img.sprite=Theme.Art(surface);img.type=surface==Surface.Fill||surface==Surface.Marker?Image.Type.Simple:Image.Type.Sliced;
            img.color=new Color(1,1,1,alpha);img.raycastTarget=raycast;return img;
        }
        public RectTransform Panel(Transform parent,string name,Surface surface,float alpha=1f,bool raycast=false)
        {var r=Node(parent,name);Paint(r,surface,alpha,raycast);return r;}
        public RectTransform Stack(Transform parent,string name,int pad=0,int gap=-1)
        {
            var r=Node(parent,name);Vertical(r,pad,gap);return r;
        }
        public VerticalLayoutGroup Vertical(RectTransform r,int pad=0,int gap=-1)
        {
            var g=r.gameObject.AddComponent<VerticalLayoutGroup>();
            g.padding=new RectOffset(pad,pad,pad,pad);g.spacing=gap<0?M.Gap:gap;
            g.childAlignment=TextAnchor.UpperLeft;g.childControlWidth=g.childControlHeight=true;
            g.childForceExpandWidth=true;g.childForceExpandHeight=false;return g;
        }
        public RectTransform Row(Transform parent,string name,int gap=-1,int pad=0)
        {
            var r=Node(parent,name);Horizontal(r,gap,pad);return r;
        }
        public HorizontalLayoutGroup Horizontal(RectTransform r,int gap=-1,int pad=0)
        {
            var g=r.gameObject.AddComponent<HorizontalLayoutGroup>();
            g.padding=new RectOffset(pad,pad,pad,pad);g.spacing=gap<0?M.Gap:gap;
            g.childAlignment=TextAnchor.MiddleLeft;g.childControlWidth=g.childControlHeight=true;
            g.childForceExpandWidth=false;g.childForceExpandHeight=false;return g;
        }
        public TextMeshProUGUI Text(Transform parent,string text,TextRole role=TextRole.Body,Tone tone=Tone.Ink,
            TextAlignmentOptions align=TextAlignmentOptions.MidlineLeft,bool wrap=true,bool strong=false)
        {
            var r=Node(parent,"Text");var t=r.gameObject.AddComponent<TextMeshProUGUI>();
            var font=Theme.Font(role);if(font!=null)t.font=font;
            t.fontSize=role==TextRole.Title?M.Title:role==TextRole.Caption?M.Caption:M.Body;
            t.color=C(tone);t.alignment=align;t.enableWordWrapping=wrap;
            t.overflowMode=wrap?TextOverflowModes.Overflow:TextOverflowModes.Ellipsis;
            t.richText=false;t.raycastTarget=false;t.fontStyle=strong?FontStyles.Bold:FontStyles.Normal;
            t.text=text??"";return t;
        }
        public static void Set(TextMeshProUGUI t,string value)
        {if(t!=null && t.text!=value)t.text=value;}
        public RectTransform Rule(Transform parent,Tone tone=Tone.Border)
        {
            var r=Node(parent,"Divider");var img=r.gameObject.AddComponent<Image>();
            img.color=C(tone);img.raycastTarget=false;Size(r,h:1,flexW:1);return r;
        }
        public Button Button(Transform parent,string label,Action action,bool selected=false)
        {
            var r=Panel(parent,"Button "+label,Surface.Button,1,true);
            var b=r.gameObject.AddComponent<Button>();b.targetGraphic=r.GetComponent<Image>();
            var colors=b.colors;colors.normalColor=selected?C(Tone.Hover):Color.white;
            colors.highlightedColor=C(Tone.Hover);colors.selectedColor=colors.normalColor;
            colors.pressedColor=C(Tone.Pressed);colors.disabledColor=new Color(.65f,.65f,.65f,1);
            colors.colorMultiplier=1;colors.fadeDuration=.10f;b.colors=colors;
            // A button is one layout leaf. Its label is anchored inside it, not
            // another layout group that can leak flexible height to the parent.
            var text=Text(r,label,TextRole.Body,selected?Tone.Accent:Tone.Ink,TextAlignmentOptions.Center,false,true);
            float inset=label!=null&&label.Length<=1?2:6;
            Stretch(text.rectTransform,inset,1,inset,1);
            text.margin=Vector4.zero;
            text.enableAutoSizing=true;
            text.fontSizeMin=12;
            text.fontSizeMax=M.Body;
            text.overflowMode=TextOverflowModes.Ellipsis;
            // Icons and short glyph labels must not vanish on a tight height.
            if(label!=null&&label.Length<=1)text.overflowMode=TextOverflowModes.Overflow;
            // Fixed vertical size, flexible horizontal size. Callers may set
            // exact dimensions for close/fold buttons using Ui.Size.
            Size(r,w:0,h:M.Control,flexW:1,flexH:0);
            b.onClick.AddListener(()=>action());return b;
        }
        /// <summary>A compact value tile. Its two anchored text regions are
        /// independent of the surrounding layout's preferred-size negotiation.</summary>
        public RectTransform Metric(Transform parent,string label,string value,Tone tone=Tone.Ink)
        {
            var tile=Panel(parent,"Metric",Surface.Card);
            float height=M.Row+48;
            Size(tile,w:0,h:height,flexW:1,flexH:0);

            var caption=Text(tile,label,TextRole.Caption,Tone.Muted,TextAlignmentOptions.TopLeft,true);
            caption.rectTransform.anchorMin=new Vector2(0,1);
            caption.rectTransform.anchorMax=new Vector2(1,1);
            caption.rectTransform.pivot=new Vector2(.5f,1);
            caption.rectTransform.offsetMin=new Vector2(7,-38);
            caption.rectTransform.offsetMax=new Vector2(-7,-7);
            caption.margin=Vector4.zero;
            caption.enableAutoSizing=true;
            caption.fontSizeMin=11;
            caption.fontSizeMax=M.Caption;
            caption.overflowMode=TextOverflowModes.Ellipsis;

            // Prefer the data face rather than the decorative title face. Use
            // the complete lower region, with no one-line ellipsis height cutoff.
            var number=Text(tile,value,TextRole.Data,tone,TextAlignmentOptions.MidlineLeft,false,true);
            number.rectTransform.anchorMin=Vector2.zero;
            number.rectTransform.anchorMax=Vector2.one;
            number.rectTransform.offsetMin=new Vector2(7,6);
            number.rectTransform.offsetMax=new Vector2(-7,-39);
            number.margin=Vector4.zero;
            number.fontSize=M.Title;
            number.enableAutoSizing=true;
            number.fontSizeMin=12;
            number.fontSizeMax=M.Title;
            number.overflowMode=TextOverflowModes.Overflow;
            return tile;
        }
        public void Icon(Transform parent,Sprite sprite,bool reserve)
        {
            if(!reserve)return;
            var r=Node(parent,"Icon slot");Size(r,M.Icon,M.Icon);
            if(sprite==null)return;
            var img=r.gameObject.AddComponent<Image>();img.sprite=sprite;img.preserveAspect=true;img.raycastTarget=false;
        }
        public void Progress(Transform parent,int percent)
        {
            var track=Panel(parent,"Progress",Surface.Track);Size(track,h:8,flexW:1);
            var fill=Panel(track,"Fill",Surface.Fill);
            fill.anchorMin=Vector2.zero;fill.anchorMax=new Vector2(Mathf.Clamp01(percent/100f),1);
            fill.offsetMin=new Vector2(1,1);fill.offsetMax=new Vector2(-1,-1);
            fill.gameObject.SetActive(percent>0);
        }
        public sealed class Scrolling
        {
            public RectTransform Root,Content,Viewport;
            public ScrollRect Scroll;
        }
        public Scrolling ScrollArea(Transform parent)
        {
            var root=Node(parent,"Scroll");Size(root,h:0,flexH:1);
            var scroll=root.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal=false;scroll.vertical=true;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=30;
            var view=Node(root,"Viewport");Stretch(view);
            var transparent=view.gameObject.AddComponent<Image>();transparent.color=new Color(0,0,0,0);transparent.raycastTarget=true;
            view.gameObject.AddComponent<RectMask2D>();
            var content=Stack(view,"Content",0);
            content.anchorMin=new Vector2(0,1);content.anchorMax=new Vector2(1,1);content.pivot=new Vector2(0,1);
            content.anchoredPosition=Vector2.zero;content.sizeDelta=Vector2.zero;
            var fitter=content.gameObject.AddComponent<ContentSizeFitter>();fitter.verticalFit=ContentSizeFitter.FitMode.PreferredSize;
            var bar=Panel(root,"Scrollbar",Surface.Track,1,true);
            bar.anchorMin=new Vector2(1,0);bar.anchorMax=new Vector2(1,1);bar.pivot=new Vector2(1,.5f);bar.sizeDelta=new Vector2(10,0);bar.anchoredPosition=Vector2.zero;
            var slide=Node(bar,"Sliding area");Stretch(slide,1,2,1,2);
            var thumb=Panel(slide,"Handle",Surface.Fill,1,false);Stretch(thumb);
            var sb=bar.gameObject.AddComponent<Scrollbar>();sb.handleRect=thumb;sb.targetGraphic=thumb.GetComponent<Image>();sb.direction=Scrollbar.Direction.BottomToTop;
            scroll.viewport=view;scroll.content=content;scroll.verticalScrollbar=sb;
            scroll.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;scroll.verticalScrollbarSpacing=4;
            return new Scrolling{Root=root,Content=content,Viewport=view,Scroll=scroll};
        }
    }
    /// <summary>Shared ordering policy for all Core windows. The modal is always
    /// above the normal mod windows. HUD is deliberately kept non-modal.</summary>
    public static class UiLayers
    {
        public const int Hud=105;
        public const int Window=32760;
        public const int PauseEntry=32765;
        public const int Modal=32767;
    }

    public sealed class UiCanvas : IDisposable
    {
        public readonly RectTransform Root;
        private readonly Canvas canvas;
        private readonly GraphicRaycaster raycaster;
        private readonly int order;
        private static readonly HashSet<UiCanvas> Instances=new HashSet<UiCanvas>();
        private static UiCanvas modal;

        public UiCanvas(string name,int order,bool interactive)
        {
            this.order=Mathf.Clamp(order,-32768,32767);
            Root=Ui.Node(null,name);
            canvas=Root.gameObject.AddComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting=true;
            canvas.sortingOrder=this.order;
            canvas.referencePixelsPerUnit=100;
            if(interactive)
            {
                raycaster=Root.gameObject.AddComponent<GraphicRaycaster>();
                raycaster.blockingObjects=GraphicRaycaster.BlockingObjects.None;
            }
            UnityEngine.Object.DontDestroyOnLoad(Root.gameObject);
            Root.gameObject.SetActive(false);
            Instances.Add(this);
            ApplyInput();
            ApplyOrder();
        }
        private void ApplyOrder()
        {
            if(canvas==null)return;
            canvas.sortingOrder=order;
            // Respect the highest actual sorting layer as well as sortingOrder.
            // Do not change any game/third-party Canvas or its parent.
            if(order>=UiLayers.Window)
            {
                var layers=SortingLayer.layers;
                if(layers.Length>0)
                {
                    var top=layers[0];
                    for(int i=1;i<layers.Length;i++)if(layers[i].value>top.value)top=layers[i];
                    canvas.sortingLayerID=top.id;
                }
            }
        }
        private void ApplyInput()
        {
            if(raycaster!=null)raycaster.enabled=modal==null||ReferenceEquals(modal,this);
        }
        /// <summary>Only the modal Core canvas can receive pointer input while
        /// it is open. Other Core windows remain visible for live previews.</summary>
        public void SetModal(bool active)
        {
            if(active)
            {
                if(ReferenceEquals(modal,this))return;
                modal=this;
            }
            else
            {
                if(!ReferenceEquals(modal,this))return;
                modal=null;
            }
            foreach(var instance in Instances)instance.ApplyInput();
        }
        /// <summary>Apply the actual Canvas scale synchronously, rather than
        /// waiting for CanvasScaler.Update after the views have been positioned.</summary>
        public float Scale(float requested)
        {
            float s=Mathf.Clamp(requested,.45f,3f);
            float factor=Mathf.Max(.01f,Screen.height/1080f*s);
            if(canvas!=null && Mathf.Abs(canvas.scaleFactor-factor)>.0001f)
                canvas.scaleFactor=factor;
            return factor;
        }
        public void Visible(bool value)
        {
            if(Root==null)return;
            if(!value)SetModal(false);
            if(Root.gameObject.activeSelf!=value)
            {
                Root.gameObject.SetActive(value);
                if(value){ApplyOrder();ApplyInput();}
            }
        }
        public void Dispose()
        {
            SetModal(false);Instances.Remove(this);
            if(Root!=null){Root.gameObject.SetActive(false);UnityEngine.Object.Destroy(Root.gameObject);}
        }
    }
}
