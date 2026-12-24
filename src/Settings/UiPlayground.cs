using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ValheimModCore.UI;

namespace ValheimModCore
{
    // Sample state is local and never writes gameplay or mod configuration.
    internal static class UiPlayground
    {
        private static string L(string en,string ru,string de)=>ModCore.Translate(en,ru,de);
        internal static void Build(Ui u,Transform parent)
        {
            u.Text(parent,L("UI component gallery","Галерея компонентов UI","UI-Komponentengalerie"),TextRole.Title,Tone.Accent);
            u.Rule(parent);
            u.Text(parent,L("Interactive samples; settings are not changed.","Интерактивные образцы; настройки не изменяются.","Interaktive Beispiele; Einstellungen bleiben unverändert."),TextRole.Caption,Tone.Muted);
            var panel=u.PanelStack(parent,"Gallery buttons");Ui.Size(panel,flexW:1);
            u.Text(panel,L("Buttons and states","Кнопки и состояния","Schaltflächen und Zustände"),TextRole.Body,Tone.Accent);
            var row=u.Row(panel,"Buttons",UiLayout.PanelGap);Ui.Size(row,h:34,flexH:0);
            var status=u.Text(panel,"—",TextRole.Caption,Tone.Muted);Ui.Size(status.rectTransform,h:24,flexH:0);
            u.StyledButton(row,L("Normal","Обычная","Normal"),()=>Ui.Set(status,L("Clicked","Нажато","Angeklickt")),height:34);
            u.StyledButton(row,L("Selected","Выбрана","Ausgewählt"),()=>Ui.Set(status,L("Selected","Выбрана","Ausgewählt")),ButtonAppearance.Selected,34);
            var disabled=u.StyledButton(row,L("Disabled","Недоступна","Deaktiviert"),()=>{},height:34);disabled.interactable=false;
            var icons=u.Row(panel,"Icon buttons",UiLayout.PanelGap);Ui.Size(icons,h:48,flexH:0);
            u.IconButton(icons,u.Theme.Art(Surface.Marker),()=>Ui.Set(status,L("Icon clicked","Иконка нажата","Symbol angeklickt")));
            u.IconButton(icons,u.Theme.Art(Surface.Marker),()=>Ui.Set(status,L("Selected icon","Выбранная иконка","Ausgewähltes Symbol")),ButtonAppearance.Selected);
            u.CopyButton(icons,()=>{GUIUtility.systemCopyBuffer="ValheimModCore UI Playground";Ui.Set(status,L("Sample copied","Образец скопирован","Beispiel kopiert"));});
            var chips=u.Row(panel,"Filters",UiLayout.PanelGap);Ui.Size(chips,h:31,flexH:0);
            bool active=true;Button chip=null;
            chip=u.Chip(chips,L("Filter 12","Фильтр 12","Filter 12"),active,()=>{
                active=!active;u.ApplyAppearance(chip,active?ButtonAppearance.Normal:ButtonAppearance.Inactive);
                var text=chip.GetComponentInChildren<TextMeshProUGUI>();Ui.Set(text,(active?"":"× ")+L("Filter 12","Фильтр 12","Filter 12"));if(active)text.color=u.C(Tone.Accent);
            },96,150);
            u.Chip(chips,L("Hidden 3","Скрыто 3","Verborgen 3"),false,()=>Ui.Set(status,L("Filter clicked","Фильтр нажат","Filter angeklickt")),96,150);
            var controls=u.PanelStack(parent,"Gallery controls");Ui.Size(controls,flexW:1);
            u.Text(controls,L("Controls","Управление","Steuerelemente"),TextRole.Body,Tone.Accent);
            bool on=true;UiComponents.SwitchControl sw=null;
            sw=u.Switch(controls,L("Sample switch","Пример переключателя","Beispielschalter"),()=>{on=!on;sw.SetState(on);},true);
            var off=u.Switch(controls,L("Disabled switch","Недоступный переключатель","Deaktivierter Schalter"),()=>{},false);off.SetState(false,false);
            var value=u.Text(controls,"50%",TextRole.Data,Tone.Accent);
            u.Slider(controls,0,100,true,50,v=>Ui.Set(value,Mathf.RoundToInt(v)+"%"));
            var inputStatus=u.Text(controls,L("Click a field to edit","Нажмите на поле для ввода","Zum Bearbeiten in ein Feld klicken"),TextRole.Caption,Tone.Muted);
            Action<string> inputChanged=v=>Ui.Set(inputStatus,L("Characters: ","Символов: ","Zeichen: ")+v.Length);
            u.TextInput(controls,L("Editable text","Редактируемый текст","Bearbeitbarer Text"),inputChanged);
            u.TextInput(controls,"",inputChanged,L("Enter text…","Введите текст…","Text eingeben…"));
            var progress=u.PanelStack(parent,"Gallery progress");
            u.Text(progress,L("Progress bars","Индикаторы прогресса","Fortschrittsanzeigen"),TextRole.Body,Tone.Accent);
            u.ProgressBar(progress,0);
            var live=u.ProgressBar(progress,.73f,L("Taming example","Пример приручения","Zähmungsbeispiel"),
                L("Sample status","Пример статуса","Beispielstatus"));
            u.ProgressBar(progress,1,L("Complete","Завершено","Abgeschlossen"),fillTone:Tone.Success);
            u.Text(progress,L("Change demo progress","Изменить демонстрационный прогресс","Beispielfortschritt ändern"),TextRole.Caption,Tone.Muted);
            u.Slider(progress,0,100,true,73,v=>live.SetValue(v/100f));
            var layout=u.PanelStack(parent,"Gallery layout");
            u.Text(layout,L("Layout and spacing","Компоновка и отступы","Layout und Abstände"),TextRole.Body,Tone.Accent);
            for(int i=0;i<3;i++)
            {
                var flat=u.FlatRow(layout,"Sample row");
                var label=u.Text(flat,L("Information row","Информационная строка","Informationszeile")+" "+(i+1),TextRole.Body);
                u.FitLabel(label);
            }
            u.FittedLabel(layout,"Fitted short",L("Short","Короткий","Kurz"),240,out var shortSize);
            u.FittedLabel(layout,"Fitted sample",L("Fits its content","По размеру текста","An Inhalt angepasst"),240,out var size);
            u.FittedLabel(layout,"Fitted wrapped",L("A longer label wraps within the maximum width.","Длинная подпись переносится в пределах максимальной ширины.","Ein längerer Text wird innerhalb der maximalen Breite umgebrochen."),240,out var wrappedSize);
            u.Text(layout,shortSize.x.ToString("0")+" × "+shortSize.y.ToString("0")+" / "+size.x.ToString("0")+" × "+size.y.ToString("0")+" / "+wrappedSize.x.ToString("0")+" × "+wrappedSize.y.ToString("0"),TextRole.Caption,Tone.Muted);
            var frameSample=Ui.Node(layout,"Frame example");Ui.Size(frameSample,h:100,flexW:1,flexH:0);
            // Use a fixed demonstration region inside a flexible parent.
            var content=u.Panel(frameSample,"Frame interior",Surface.Card);Ui.Place(content,Vector2.zero,Vector2.zero,12,12,180,76);
            u.Frame(frameSample,"Sample frame",new Rect(12,12,180,76));
        }
    }
}
