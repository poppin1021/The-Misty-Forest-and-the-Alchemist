using System;
using System.IO;
using UnityEngine;

public enum RunDifficulty { Normal, Hard }

public static class DifficultyRules
{
    // 하드는 기존 수치를 사용한다. 노말의 비율만 여기서 조정한다.
    public const int NormalEnemyHPPercent=90;
    public const int NormalEnemyDamagePercent=85;
    public static RunDifficulty ModeOf(GameSaveData data)
        =>data?.difficultyVersion>0?Valid(data.difficulty):ModeOf(data?.forestRun);
    public static RunDifficulty ModeOf(ForestRunData run)
        =>run?.difficultyVersion>0?Valid(run.difficulty):RunDifficulty.Hard;
    public static RunDifficulty CombatMode(GameSaveData data)
        =>TutorialFlow.IsBattle(data)?RunDifficulty.Hard:ModeOf(data);
    static RunDifficulty Valid(RunDifficulty mode)=>mode==RunDifficulty.Normal?RunDifficulty.Normal:RunDifficulty.Hard;
    public static string Name(RunDifficulty mode)=>mode==RunDifficulty.Normal?"노말":"하드";
    public static GameSaveData CreateSave(RunDifficulty mode)
    {
        var data=new GameSaveData();SetNew(data,mode);TutorialFlow.Begin(data);
        if(mode==RunDifficulty.Hard){data.hasSeenPrologue=true;data.sceneName="Preparation";data.tutorial.enabled=false;data.tutorial.skipped=true;}
        return data;
    }
    public static void SetNew(GameSaveData data,RunDifficulty mode)
    {data.difficulty=Valid(mode);data.difficultyVersion=1;}
    public static void Migrate(GameSaveData data)
    {
        if(data==null)return;var mode=ModeOf(data);data.difficulty=mode;data.difficultyVersion=1;
        if(data.forestRun!=null){data.forestRun.difficulty=mode;data.forestRun.difficultyVersion=1;}
    }
    public static bool CanStart(RunDifficulty mode)=>mode==RunDifficulty.Normal||mode==RunDifficulty.Hard&&DifficultyProgress.HardUnlocked;
    public static int EnemyHP(int hardHP,RunDifficulty mode)
        =>mode==RunDifficulty.Normal?(int)Math.Max(1,((long)Math.Max(1,hardHP)*NormalEnemyHPPercent+99)/100):Math.Max(1,hardHP);
    public static int EnemyDamage(int hardDamage,RunDifficulty mode)
        =>hardDamage<=0?0:mode==RunDifficulty.Normal?(int)Math.Max(1,((long)hardDamage*NormalEnemyDamagePercent+50)/100):hardDamage;
    public static EnemyActionPlan ApplyDamage(EnemyActionPlan plan,RunDifficulty mode)
    {
        if(plan==null||mode!=RunDifficulty.Normal)return plan;
        for(int i=0;i<plan.hits.Length;i++)plan.hits[i]=EnemyDamage(plan.hits[i],mode);
        return plan;
    }
}

// 슬롯 삭제와 사망에도 유지하는 난이도 해금 기록이다.
public static class DifficultyProgress
{
    [Serializable]
    private class Record
    {
        public bool normalCleared;
        public bool hardUnlocked;
    }

    public static string FilePath=>Path.Combine(Path.GetDirectoryName(GameSettings.FilePath),"difficulty_progress.json");
    private static Record cached;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]static void Reset(){cached=null;}
    public static bool IsNormalClear(GameSaveData data)=>data!=null&&!RunLifecycle.HasEnded(data)&&data.playerHP>0
        &&DifficultyRules.ModeOf(data)==RunDifficulty.Normal&&ForestJourney.HasRun(data)
        &&data.forestRun.phase==ForestPhase.Cleared&&data.forestRun.completedRounds>=ForestJourney.RoundsFor(data.forestRun);
    public static bool HardUnlocked
    {
        get
        {
            var record = Load();
            return record.normalCleared || record.hardUnlocked;
        }
    }

    public static void UnlockHard()
    {
        var record = Load();
        if (record.normalCleared) return;
        record.hardUnlocked = true;
        Store(record);
    }

    public static void RecordClear(GameSaveData data)
    {
        if (!IsNormalClear(data)) return;
        var record = Load();
        record.normalCleared = true;
        Store(record);
    }

    private static Record Load()
    {
        if (cached != null) return cached;
        try
        {
            if (File.Exists(FilePath)) cached = JsonUtility.FromJson<Record>(File.ReadAllText(FilePath));
        }
        catch (Exception e)
        {
            Debug.LogWarning("난이도 해금 기록을 확인하지 못했습니다: " + e.Message);
        }

        cached ??= new Record();
        if (cached.normalCleared || cached.hardUnlocked) return cached;
        for (int slot = 1; slot <= 3; slot++)
        {
            if (!IsNormalClear(SaveSystem.Load(slot))) continue;
            cached.normalCleared = true;
            Store(cached);
            break;
        }
        return cached;
    }

    private static void Store(Record record)
    {
        string temp=FilePath+".tmp";
        try{
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));File.WriteAllText(temp,JsonUtility.ToJson(record));
            if(File.Exists(FilePath)){File.Copy(temp,FilePath,true);File.Delete(temp);}else File.Move(temp,FilePath);
        }catch(Exception e){Debug.LogWarning("난이도 해금 기록을 저장하지 못했습니다: "+e.Message);}
    }
}
