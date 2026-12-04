using System;
using System.IO;
using UnityEngine;

// 슬롯을 지우거나 새로 시작해도 유지하는 플레이 이력이다. 현재 첫 안내는 중단하지 않는다.
public static class TutorialHistory
{
    [Serializable]private class Record{public bool hasPlayed;}
    public static string FilePath=>Path.Combine(Path.GetDirectoryName(GameSettings.FilePath),"player_history.json");
    private static bool? cached;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]static void Reset(){cached=null;}
    public static bool HasPlayed
    {
        get{
            if(cached.HasValue)return cached.Value;
            bool played=false;
            try{if(File.Exists(FilePath))played=JsonUtility.FromJson<Record>(File.ReadAllText(FilePath))?.hasPlayed??false;}
            catch(Exception e){Debug.LogWarning("플레이 이력을 확인하지 못했습니다: "+e.Message);}
            if(!played)for(int i=1;i<=3;i++){
                var d=SaveSystem.Load(i);if(d!=null&&(d.hasBattleState||d.runEnded||ForestJourney.HasRun(d)||d.tutorial!=null&&(d.tutorial.battle||d.tutorial.completed||d.tutorial.skipped))){played=true;break;}
            }
            cached=played;if(played)Store();return played;
        }
    }
    public static void MarkPlayed(){if(cached==true)return;cached=true;Store();}
    static void Store(){try{Directory.CreateDirectory(Path.GetDirectoryName(FilePath));File.WriteAllText(FilePath,JsonUtility.ToJson(new Record{hasPlayed=true}));}catch(Exception e){Debug.LogWarning("플레이 이력을 저장하지 못했습니다: "+e.Message);}}
    public static void ApplyToLoaded(GameSaveData data)
    {
        // 새 슬롯에서의 생략은 Begin에서 판단한다. 기존 슬롯의 진행 중인 안내는 이어서 진행한다.
        if(!TutorialFlow.Active(data))return;
        data.tutorial.shopStep=Mathf.Clamp(data.tutorial.shopStep,0,TutorialFlow.ShopFreeStep);
        data.tutorial.battleStep=Mathf.Clamp(data.tutorial.battleStep,0,TutorialFlow.BattleFreeStep);
    }
}
