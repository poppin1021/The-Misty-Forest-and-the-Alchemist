using System;
using UnityEngine;
[CreateAssetMenu(menuName="안개숲/유물 이미지 목록")]
public class RelicVisualLibrary : ScriptableObject
{
    [Serializable]public class Entry{public string id;public Sprite sprite;}
    public Entry[] entries;
    public Sprite Get(string id)=>Array.Find(entries??new Entry[0],e=>e.id==id)?.sprite;
}
