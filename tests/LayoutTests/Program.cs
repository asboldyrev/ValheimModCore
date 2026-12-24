using System;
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
        Console.WriteLine("Layout tests passed.");
    }
}
