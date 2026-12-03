using System;
using UnityEngine;

// 새 물약 그림은 이름에 맞는 칸에 연결한다. 비워 두면 기존 4종 이미지를 사용한다.
[CreateAssetMenu(menuName="안개숲/물약 이미지 목록")]
public class PotionVisualLibrary:ScriptableObject
{
    [Serializable]public class Entry{public string potionName;public Sprite sprite;}
    public Entry[] entries=new Entry[0];
    public Sprite Get(string potionName,Sprite fallback)
    {
        var entry=Array.Find(entries??new Entry[0],e=>e!=null&&e.potionName==potionName);
        return entry!=null&&entry.sprite!=null?entry.sprite:fallback;
    }
}
