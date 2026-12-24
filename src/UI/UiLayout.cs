using System;

namespace ValheimModCore.UI
{
    // Logical units, before Canvas scale. Shared geometry has no Unity dependency.
    public static class UiLayout
    {
        public const int PanelPadding=12, PanelGap=6;
        public const int CompactPadding=8, CompactGap=4;
        public const int ButtonHeight=30, LargeIconButton=48, LargeIcon=32;
        public const int FrameOutset=10;
        public static float StackHeight(int count,float rowHeight,int padding=PanelPadding,int gap=PanelGap)
        {
            if(count<0||rowHeight<0||padding<0||gap<0)throw new ArgumentOutOfRangeException();
            return 2*padding+count*rowHeight+Math.Max(0,count-1)*gap;
        }
        public static float StackHeight(float[] heights,int padding=PanelPadding,int gap=PanelGap)
        {
            if(heights==null)throw new ArgumentNullException(nameof(heights));
            if(padding<0||gap<0)throw new ArgumentOutOfRangeException();
            float result=2*padding+Math.Max(0,heights.Length-1)*gap;
            foreach(float h in heights){if(h<0||float.IsNaN(h)||float.IsInfinity(h))throw new ArgumentOutOfRangeException(nameof(heights));result+=h;}
            return result;
        }
        public static float NormalizeProgress(float value)=>float.IsNaN(value)?0f:Math.Max(0f,Math.Min(1f,value));
        public static int ProgressPercent(float value)=>(int)Math.Round(NormalizeProgress(value)*100,MidpointRounding.AwayFromZero);
        public static float ContentWidth(float preferred,float extra,float min,float max)
        {
            if(min<0||max<min||extra<0)throw new ArgumentOutOfRangeException();
            return Math.Max(min,Math.Min(max,(float)Math.Ceiling(preferred)+extra));
        }
    }
}
