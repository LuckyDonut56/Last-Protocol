using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

public static class OptionsPanel
{
    public static GameObject Open(Transform parent, Action close)
    {
        var root = DeckUI.ScreenPanel(parent,new Color(.01f,.025f,.04f,.78f));
        var panel = DeckUI.Panel(root,"Settings",0,0,850,860,DeckUI.Ink);
        DeckUI.Label(panel,"SETTINGS",-130,350,420,74,48,DeckUI.Paper,TextAlignmentOptions.Left);
        DeckUI.Panel(panel,"Rule",0,296,680,2,DeckUI.Gold);
        SliderRow(panel,"MASTER",235,"Master",Preferences.Master);
        SliderRow(panel,"MUSIC",150,"MenuMusicVolume",PlayerPrefs.GetFloat("MenuMusicVolume",.55f));
        SliderRow(panel,"EFFECTS",65,"Effects",Preferences.Effects);
        SliderRow(panel,"SENSITIVITY",-20,"Sensitivity",Preferences.Sensitivity,.2f,3f);
        Cycle(panel,"GRAPHICS",-115,new[]{"LOW","MEDIUM","HIGH"},Preferences.Detail,i=>{
            PlayerPrefs.SetInt("Detail",i);
            Preferences.ApplyGraphics();
        });
        Cycle(panel,"FRAME LIMIT",-195,new[]{"30","60","120","UNLIMITED"},Preferences.Limit,i=>{
            PlayerPrefs.SetInt("Limit",i);
            Application.targetFrameRate = Preferences.Limits[i];
        });
        Cycle(panel,"FULLSCREEN",-275,new[]{"OFF","ON"},PlayerPrefs.GetInt("Fullscreen",Screen.fullScreen?1:0),i=>{
            PlayerPrefs.SetInt("Fullscreen",i);
            if (!Application.isEditor) Screen.fullScreen = i == 1;
        });
        DeckUI.Action(panel,"BACK",0,-367,320,()=>{ PlayerPrefs.Save(); close(); });
        return root.gameObject;
    }

    static void Caption(Transform parent,string text,float y) =>
        DeckUI.Label(parent,text,-215,y,250,52,24,DeckUI.Paper,TextAlignmentOptions.Left);

    static void SliderRow(Transform parent,string title,float y,string key,float start,float min=0,float max=1)
    {
        Caption(parent,title,y);
        var value = DeckUI.Label(parent,"",285,y,110,50,23,DeckUI.Gold,TextAlignmentOptions.Right);
        var track = DeckUI.Panel(parent,key,72,y,300,46,Color.clear);
        track.GetComponent<Image>().raycastTarget = true;
        var rail = DeckUI.Panel(track,"Rail",0,0,300,4,new Color(.22f,.3f,.33f));
        var fill = DeckUI.Panel(rail,"Fill",0,0,0,0,DeckUI.Gold);
        var handle = DeckUI.Panel(track,"Thumb",0,0,12,-16,DeckUI.Paper);
        var slider = track.gameObject.AddComponent<Slider>();
        slider.targetGraphic = handle.GetComponent<Image>();
        slider.fillRect = fill;
        slider.handleRect = handle;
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
        var value = DeckUI.Label(parent,names[index],130,y,270,50,24,DeckUI.Gold);
        void Step(int step)
        {
            index = (index+step+names.Length)%names.Length;
            value.text = names[index];
            change(index);
        }
        foreach(int sign in new[]{-1,1})
        {
            var b=DeckUI.Action(parent,sign<0?"<":">",130+sign*175,y,70,()=>Step(sign));
            UnityEngine.Object.Destroy(b.GetComponent<MenuButtonHover>());
            b.transition = Selectable.Transition.ColorTint;
            b.targetGraphic = b.GetComponentInChildren<TMP_Text>();
            b.targetGraphic.raycastTarget = true;
        }
    }
}
