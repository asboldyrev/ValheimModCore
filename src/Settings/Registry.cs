using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;

namespace ValheimModCore
{
    internal enum SettingKind { Toggle, Choice, Range, Action, Shortcut }
    internal sealed class Setting
    {
        internal SettingKind Kind;
        internal Func<string> Label, Read;
        internal Func<bool> Bool,Enabled;
        internal Func<string> Warning,Status;
        internal Action<bool> SetBool;
        internal Func<int> Index;
        internal Func<string[]> Options;
        internal Action<int> SetIndex;
        internal Func<float> Number;
        internal Action<float> SetNumber;
        internal float Min,Max;
        internal bool Whole;
        internal Action Action;
        internal ConfigEntry<KeyboardShortcut> Key;
    }
    public sealed class ModRegistration : IDisposable
    {
        public string Id {get;}
        public string Name {get;}
        internal readonly List<SettingsSection> Sections=new List<SettingsSection>();
        internal readonly List<Hotkey> Hotkeys=new List<Hotkey>();
        internal bool Disposed;
        internal ModRegistration(string id,string name){Id=id;Name=name;}
        public SettingsSection AddSection(Func<string> title)
        {
            if(Disposed)throw new ObjectDisposedException(Id);
            var result=new SettingsSection(this,title??throw new ArgumentNullException(nameof(title)));
            Sections.Add(result);ModCore.RegistryChanged();return result;
        }
        public SettingsSection AddSection(string title)=>AddSection(()=>title);
        public void Dispose()
        {
            if(Disposed)return;Disposed=true;ModCore.Unregister(this);
        }
    }
    public sealed class SettingsSection
    {
        internal readonly Func<string> Title;
        internal readonly List<Setting> Entries=new List<Setting>();
        private readonly ModRegistration owner;
        internal SettingsSection(ModRegistration mod,Func<string> title){owner=mod;Title=title;}
        private void Add(Setting s)
        {
            if(owner.Disposed)throw new ObjectDisposedException(owner.Id);
            if(s.Label==null)throw new ArgumentNullException("label");
            Entries.Add(s);ModCore.RegistryChanged();
        }
        public void AddToggle(ConfigEntry<bool> entry,Func<string> label)
        {
            if(entry==null)throw new ArgumentNullException(nameof(entry));
            Add(new Setting{Kind=SettingKind.Toggle,Label=label,Bool=()=>entry.Value,SetBool=v=>entry.Value=v});
        }
        internal void AddGuardedToggle(ConfigEntry<bool> entry,Func<string> label,Func<bool> enabled,Func<string> warning,Func<string> status)
        {
            Add(new Setting{Kind=SettingKind.Toggle,Label=label,Bool=()=>entry.Value,Enabled=enabled,Warning=warning,Status=status,
                SetBool=v=>{if(enabled())entry.Value=v;}});
        }
        public void AddChoice<T>(ConfigEntry<T> entry,Func<string> label,T[] values,Func<T,string> display)
        {
            if(entry==null||values==null||values.Length==0||display==null)throw new ArgumentException("Choice requires values and entry");
            var list=values.ToArray();
            Add(new Setting{Kind=SettingKind.Choice,Label=label,Options=()=>list.Select(display).ToArray(),
                Index=()=>Array.IndexOf(list,entry.Value),SetIndex=i=>{if(i>=0&&i<list.Length)entry.Value=list[i];}});
        }
        public void AddSlider(ConfigEntry<int> entry,Func<string> label,int min,int max,Func<int,string> format=null)
        {
            if(entry==null||min>=max)throw new ArgumentException("Invalid range");
            Add(new Setting{Kind=SettingKind.Range,Label=label,Min=min,Max=max,Whole=true,
                Number=()=>entry.Value,SetNumber=v=>entry.Value=Mathf.Clamp(Mathf.RoundToInt(v),min,max),
                Read=()=>format==null?entry.Value.ToString():format(entry.Value)});
        }
        public void AddSlider(ConfigEntry<float> entry,Func<string> label,float min,float max,Func<float,string> format=null)
        {
            if(entry==null||!(min<max))throw new ArgumentException("Invalid range");
            Add(new Setting{Kind=SettingKind.Range,Label=label,Min=min,Max=max,Number=()=>entry.Value,
                SetNumber=v=>entry.Value=Mathf.Clamp(v,min,max),Read=()=>format==null?entry.Value.ToString("0.00"):format(entry.Value)});
        }
        public void AddAction(Func<string> label,Action action)
        {Add(new Setting{Kind=SettingKind.Action,Label=label,Action=action??throw new ArgumentNullException(nameof(action))});}
        // Registered shortcuts can be None. Exact duplicate bindings in the registry are blocked.
        public void AddHotkey(string id,ConfigEntry<KeyboardShortcut> entry,Func<string> label,Action action)
        {
            if(string.IsNullOrEmpty(id)||entry==null||action==null||owner.Hotkeys.Any(k=>k.Id==id))throw new ArgumentException("Invalid or duplicate hotkey");
            owner.Hotkeys.Add(new Hotkey{Id=id,Entry=entry,Action=action,Label=label});
            Add(new Setting{Kind=SettingKind.Shortcut,Label=label,Key=entry});
        }
    }
    internal sealed class Hotkey
    {
        internal string Id;internal ConfigEntry<KeyboardShortcut> Entry;internal Action Action;internal Func<string> Label;
    }
    internal static class Shortcuts
    {
        internal static string Identity(KeyboardShortcut k)
        {
            if(k.MainKey==KeyCode.None)return "";
            return ((int)k.MainKey)+":"+string.Join(",",k.Modifiers.Select(x=>((int)x).ToString()).Distinct().OrderBy(x=>x));
        }
        internal static bool Conflict(KeyboardShortcut a,KeyboardShortcut b)
        {
            if(a.MainKey==KeyCode.None||a.MainKey!=b.MainKey)return false;
            // BepInEx may permit extra held modifiers. Treat same-main-key bindings as overlapping.
            return true;
        }
    }
}
