using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

public static class OptionsPanel
{
    static UITheme T => UITheme.Main;

    public static GameObject Open(Transform parent, Action close)
    {
        var root = DeckUI.ScreenPanel(parent,UITheme.Alpha(T.background,T.settingsOpacity));
        var panel = DeckUI.Box(root,"Settings",0,0,T.width,900);
        DeckUI.Label(panel,"НАСТРОЙКИ",0,365,T.width,84,T.headingSize,T.paper).font = T.Heading;
        var accordion = panel.gameObject.AddComponent<SettingsAccordion>();
        var audio = accordion.Add(0,"ЗВУК",3);
        var video = accordion.Add(1,"ВИДЕО",3);
        var controls = accordion.Add(2,"УПРАВЛЕНИЕ",1);
        SliderRow(audio,"ОБЩАЯ ГРОМКОСТЬ",T.row,"Master",Preferences.Master);
        SliderRow(audio,"МУЗЫКА",0,"MenuMusicVolume",PlayerPrefs.GetFloat("MenuMusicVolume",.55f));
        SliderRow(audio,"ЭФФЕКТЫ",-T.row,"Effects",Preferences.Effects);
        SliderRow(controls,"ЧУВСТВИТЕЛЬНОСТЬ",0,"Sensitivity",Preferences.Sensitivity,.2f,3f);
        Cycle(video,"ГРАФИКА",T.row,new[]{"НИЗКАЯ","СРЕДНЯЯ","ВЫСОКАЯ"},Preferences.Detail,i=>{
            PlayerPrefs.SetInt("Detail",i);
            Preferences.ApplyGraphics();
        });
        Cycle(video,"ЛИМИТ КАДРОВ",0,new[]{"30","60","120","БЕЗ ЛИМИТА"},Preferences.Limit,i=>{
            PlayerPrefs.SetInt("Limit",i);
            Application.targetFrameRate = Preferences.Limits[i];
        });
        Cycle(video,"НА ВЕСЬ ЭКРАН",-T.row,new[]{"ВЫКЛ","ВКЛ"},PlayerPrefs.GetInt("Fullscreen",Screen.fullScreen?1:0),i=>{
            PlayerPrefs.SetInt("Fullscreen",i);
            if (!Application.isEditor) Screen.fullScreen = i == 1;
        });
        DeckUI.Action(panel,"НАЗАД",0,-367,320,()=>{ PlayerPrefs.Save(); close(); });
        accordion.Initialize();
        return root.gameObject;
    }

    static void Caption(Transform parent,string text,float y) =>
        DeckUI.Label(parent,text,-T.width/2+T.indent+165,y,330,52,T.bodySize,T.ink,TextAlignmentOptions.Left);

    static void SliderRow(Transform parent,string title,float y,string key,float start,float min=0,float max=1)
    {
        Caption(parent,title,y);
        var value = DeckUI.Label(parent,"",375,y,110,50,T.bodySize,T.ink,TextAlignmentOptions.Right);
        value.font = T.Numbers;
        var track = DeckUI.Widget(T.slider,parent,key,110,y,300,48,Color.clear);
        DeckUI.Panel(track,"Rail",0,0,300,3,T.ink);
        var handle = DeckUI.Box(track,"Thumb",0,0,20,-28);
        handle.gameObject.AddComponent<SliderThumb>().color = T.ink;
        var slider = track.GetComponent<Slider>();
        slider.handleRect = handle;
        Focus(slider,track.GetComponent<Image>());
        slider.minValue = min;
        slider.maxValue = max;
        slider.SetValueWithoutNotify(start);
        void Display(float v) => value.text = Mathf.RoundToInt(v*100)+"%";
        Display(start);
        slider.onValueChanged.AddListener(v=>{
            Display(v);
            PlayerPrefs.SetFloat(key,v);
            if (key == "MenuMusicVolume" && MenuAudio.Instance) MenuAudio.Instance.SetVolume(v);
            AudioListener.volume = Preferences.Level;
        });
    }

    static void Cycle(Transform parent,string title,float y,string[] names,int index,Action<int> change)
    {
        Caption(parent,title,y);
        var value = DeckUI.Label(parent,names[index],230,y,270,50,T.bodySize,T.ink);
        if (title=="ЛИМИТ КАДРОВ") value.font = T.Numbers;
        void Step(int step)
        {
            index = (index+step+names.Length)%names.Length;
            value.text = names[index];
            change(index);
        }
        foreach(int sign in new[]{-1,1})
        {
            var arrow = DeckUI.Widget(T.selector,parent,sign<0?"Previous":"Next",230+sign*175,y,60,54,Color.white);
            DeckUI.Label(arrow,sign<0?"<":">",0,0,60,54,T.buttonSize,T.ink).font = T.Numbers;
            var button = arrow.GetComponent<Button>();
            button.onClick.AddListener(()=>Step(sign));
            Focus(button,arrow.GetComponent<Image>());
        }
    }

    static void Focus(Selectable control,Image image)
    {
        image.color = Color.white;
        control.targetGraphic = image;
        control.transition = Selectable.Transition.ColorTint;
        var colors = control.colors;
        colors.normalColor = colors.disabledColor = Color.clear;
        colors.highlightedColor = colors.selectedColor = T.hover;
        colors.pressedColor = T.pressed;
        colors.fadeDuration = T.highlightTime;
        control.colors = colors;
        image.canvasRenderer.SetColor(Color.clear);
    }
}

