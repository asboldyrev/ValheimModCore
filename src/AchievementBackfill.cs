using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;

namespace ValheimModCore
{
    // Only copy recorded progress into the general eligibility bucket.
    // No summation, no difficulty inference, no cheat flags or world writes.
    internal static class AchievementBackfill
    {
        private static readonly string[] Tables={"m_stats","m_enemyStats","m_itemPickupStats",
            "m_itemCraftStats","m_pickableStats","m_foodEatenStats","m_piecesPlacedStats",
            "m_knownWorlds","m_knownWorldKeys"};
        private sealed class Change
        {
            internal IDictionary Table;
            internal object Key,Before,After;
            internal bool Existed;
        }
        private static FieldInfo Field(Type type,string name)
        {
            for(;type!=null;type=type.BaseType)
            {
                var field=type.GetField(name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly);
                if(field!=null)return field;
            }
            return null;
        }
        private static bool Excluded(object key)
        {
            var name=key==null?"":key.ToString();
            return name.IndexOf("cheat",StringComparison.OrdinalIgnoreCase)>=0||
                name.IndexOf("command",StringComparison.OrdinalIgnoreCase)>=0||
                name.IndexOf("bypass",StringComparison.OrdinalIgnoreCase)>=0;
        }
        private static bool Number(object value,out double number)
        {
            number=0;
            if(!(value is float)&&!(value is double)&&!(value is int)&&!(value is long)&&!(value is uint)&&!(value is ulong))return false;
            number=Convert.ToDouble(value,System.Globalization.CultureInfo.InvariantCulture);
            return !double.IsNaN(number)&&!double.IsInfinity(number)&&number>=0;
        }
        private static void Plan(object source,object destination,List<Change> changes,bool filterKeys)
        {
            if(source==null||destination==null||ReferenceEquals(source,destination)||source.GetType()!=destination.GetType())
                throw new InvalidOperationException("Unexpected or aliased statistic table.");
            if(source is Array src&&destination is Array dst)
            {
                if(src.Rank!=1||dst.Rank!=1||src.Length!=dst.Length)throw new InvalidOperationException("Statistic array shape changed.");
                for(int i=0;i<src.Length;i++)Plan(src.GetValue(i),dst.GetValue(i),changes,filterKeys);
                return;
            }
            if(!(source is IDictionary raw)||!(destination is IDictionary eligible)||eligible.IsReadOnly||eligible.IsFixedSize)
                throw new InvalidOperationException("Unsupported statistic dictionary: "+source.GetType().FullName);
            foreach(DictionaryEntry pair in raw)
            {
                if(pair.Key==null||(filterKeys&&Excluded(pair.Key))||!Number(pair.Value,out double value)||value==0)continue;
                bool exists=eligible.Contains(pair.Key);
                object previous=exists?eligible[pair.Key]:null;
                if(exists)
                {
                    if(!Number(previous,out double old)||previous.GetType()!=pair.Value.GetType())throw new InvalidOperationException("Invalid eligible statistic value.");
                    if(old>=value)continue;
                }
                changes.Add(new Change{Table=eligible,Key=pair.Key,Before=previous,After=pair.Value,Existed=exists});
            }
        }
        internal static int Restore(object profile)
        {
            if(profile==null)throw new ArgumentNullException(nameof(profile));
            var stats=Field(profile.GetType(),"m_playerStats")?.GetValue(profile) as Array;
            // Known game layout: raw=0, general eligibility=1, difficulty tiers elsewhere.
            if(stats==null||stats.Rank!=1||stats.Length!=10)throw new InvalidOperationException("Unsupported player statistics layout.");
            object raw=stats.GetValue(0),eligible=stats.GetValue(1);
            if(raw==null||eligible==null||ReferenceEquals(raw,eligible)||raw.GetType()!=eligible.GetType())
                throw new InvalidOperationException("Invalid player statistics buckets.");
            var changes=new List<Change>();
            foreach(string name in Tables)
            {
                var field=Field(raw.GetType(),name);
                if(field==null)throw new MissingFieldException(raw.GetType().FullName,name);
                Plan(field.GetValue(raw),field.GetValue(eligible),changes,true);
            }
            int applied=0;
            try
            {
                foreach(var c in changes){c.Table[c.Key]=c.After;applied++;}
                return applied;
            }
            catch
            {
                // All dictionaries were validated before mutation; roll back
                // already applied entries if an unexpected setter fails.
                for(int i=applied-1;i>=0;i--)
                {
                    var c=changes[i];
                    if(c.Existed)c.Table[c.Key]=c.Before;else c.Table.Remove(c.Key);
                }
                throw;
            }
        }
    }
}
