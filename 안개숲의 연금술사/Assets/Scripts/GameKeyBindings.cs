using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

public enum GameHotkey { Map, Bag, EndTurn, Craft, Pouch, Codex, Relics }
[Serializable]public class GameKeyBindingsData
{
    public int map=(int)Key.M,bag=(int)Key.B,endTurn=(int)Key.E,craft=(int)Key.R,pouch=(int)Key.I,codex=(int)Key.P,relics=(int)Key.L;
    public GameKeyBindingsData Copy()=>(GameKeyBindingsData)MemberwiseClone();
    public Key Get(GameHotkey action){switch(action){case GameHotkey.Map:return (Key)map;case GameHotkey.Bag:return (Key)bag;case GameHotkey.EndTurn:return (Key)endTurn;case GameHotkey.Craft:return (Key)craft;case GameHotkey.Pouch:return (Key)pouch;case GameHotkey.Codex:return (Key)codex;default:return (Key)relics;}}
    public void Set(GameHotkey action,Key key){switch(action){case GameHotkey.Map:map=(int)key;break;case GameHotkey.Bag:bag=(int)key;break;case GameHotkey.EndTurn:endTurn=(int)key;break;case GameHotkey.Craft:craft=(int)key;break;case GameHotkey.Pouch:pouch=(int)key;break;case GameHotkey.Codex:codex=(int)key;break;case GameHotkey.Relics:relics=(int)key;break;}}
}
public static class GameKeyBindings
{
    public static readonly GameHotkey[] All=(GameHotkey[])Enum.GetValues(typeof(GameHotkey));
    private static readonly Key[] Modifiers={Key.LeftCtrl,Key.RightCtrl,Key.LeftAlt,Key.RightAlt,Key.LeftShift,Key.RightShift,Key.LeftMeta,Key.RightMeta};
    public static string FilePath=>Path.Combine(Path.GetDirectoryName(GameSettings.FilePath),"key_bindings.json");
    private static GameKeyBindingsData current;
    public static GameKeyBindingsData Current=>current??(current=Load());
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]static void Reset(){current=null;}
    public static GameKeyBindingsData Defaults()=>new GameKeyBindingsData();
    public static string Name(GameHotkey action){switch(action){case GameHotkey.Map:return "지도";case GameHotkey.Bag:return "가방 · 남은 재료";case GameHotkey.EndTurn:return "턴 종료";case GameHotkey.Craft:return "제조";case GameHotkey.Pouch:return "주머니 · 전체 재료";case GameHotkey.Codex:return "물약 도감";default:return "보유 유물";}}
    public static bool Allowed(Key key)=>Enum.IsDefined(typeof(Key),key)&&key!=Key.None&&key!=Key.Escape&&key!=Key.LeftShift&&key!=Key.RightShift&&key!=Key.LeftCtrl&&key!=Key.RightCtrl&&key!=Key.LeftAlt&&key!=Key.RightAlt&&key!=Key.LeftMeta&&key!=Key.RightMeta;
    public static string KeyName(Key key){var control=Keyboard.current==null?null:Keyboard.current[key];return string.IsNullOrEmpty(control?.displayName)?key.ToString():control.displayName.ToUpperInvariant();}
    public static bool TryAssign(GameKeyBindingsData data,GameHotkey action,Key key,out string message)
    {
        if(data==null||!Allowed(key)){message="Esc는 닫기 전용입니다. 조합키가 아닌 다른 키를 눌러주세요.";return false;}
        foreach(var other in All)if(other!=action&&data.Get(other)==key){message=KeyName(key)+" 키는 '"+Name(other)+"'에 사용 중입니다. 다른 키를 눌러주세요.";return false;}
        data.Set(action,key);message=Name(action)+" → "+KeyName(key);return true;
    }
    static bool Valid(GameKeyBindingsData data){if(data==null)return false;var used=new HashSet<Key>();foreach(var action in All)if(!Allowed(data.Get(action))||!used.Add(data.Get(action)))return false;return true;}
    public static GameKeyBindingsData Load()
    {
        try{if(File.Exists(FilePath)){var data=JsonUtility.FromJson<GameKeyBindingsData>(File.ReadAllText(FilePath));if(Valid(data))return data;}}
        catch(Exception e){Debug.LogWarning("조작키 설정을 읽지 못해 기본값을 사용합니다: "+e.Message);}
        return Defaults();
    }
    public static bool Save(GameKeyBindingsData data,out string message)
    {
        if(!Valid(data)){message="중복 키 또는 사용할 수 없는 키가 있습니다.";return false;}
        string temp=FilePath+".tmp";
        try{Directory.CreateDirectory(Path.GetDirectoryName(FilePath));File.WriteAllText(temp,JsonUtility.ToJson(data,true));if(File.Exists(FilePath)){File.Copy(temp,FilePath,true);File.Delete(temp);}else File.Move(temp,FilePath);current=data.Copy();message="조작키를 저장했습니다.";return true;}
        catch(Exception e){message="조작키를 저장하지 못했습니다. 다시 시도해주세요.";Debug.LogWarning(message+" "+e.Message);return false;}
    }
    public static bool ModifiersHeld=>Keyboard.current!=null&&Modifiers.Any(k=>Keyboard.current[k].isPressed);
    public static bool Pressed(GameHotkey action)=>Keyboard.current!=null&&!ModifiersHeld&&Keyboard.current[Current.Get(action)].wasPressedThisFrame;
}
