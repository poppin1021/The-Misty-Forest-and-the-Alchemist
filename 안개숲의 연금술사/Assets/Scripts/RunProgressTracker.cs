using UnityEngine;
using System;

public class RunProgressTracker : MonoBehaviour
{
    void Update()
    {
        var run=GameSession.CurrentSave?.forestRun;
        if(run==null||!run.initialized||run.phase==ForestPhase.Cleared||Time.timeScale<=0f)return;
        if(run.statistics==null)run.statistics=new RunStatistics();run.statistics.elapsedSeconds+=Time.unscaledDeltaTime;
    }
    public static string Summary(GameSaveData d)
    {
        var r=d.forestRun;var s=r.statistics??new RunStatistics();
        var time=TimeSpan.FromSeconds(Math.Max(0,s.elapsedSeconds));
        string relics=string.Join(", ",Array.ConvertAll(r.relics??new string[0],id=>RelicCatalog.Find(id)?.name??id));
        return "안개뿔 사슴을 물리치고 첫 구역의 탐험을 마쳤습니다.\n난이도: "+DifficultyRules.Name(DifficultyRules.ModeOf(d))+"\n\n"
            +"완료한 장소 "+r.completedRounds+" / "+ForestJourney.RoundsFor(r)+"    남은 체력 "+d.playerHP+" / "+d.playerMaxHP+"\n"
            +"기록된 플레이 시간 "+(int)time.TotalMinutes+"분 "+time.Seconds+"초\n"
            +"전투 승리 "+s.battlesWon+"회 (정예 "+s.eliteWins+"회)    물약 제조 "+s.potionsMade+"개\n"
            +"차 끓이기 "+s.teasBrewed+"회    보유 코인 "+d.coins+"    유물 "+(r.relics?.Length??0)+"개\n"
            +RunGrowthText.Describe(r.growth)+"\n"
            +(string.IsNullOrEmpty(relics)?"획득한 유물 없음":"획득 유물: "+relics)
            +(DifficultyProgress.IsNormalClear(d)?"\n\n노말 모드 클리어! 하드 모드를 플레이할 수 있습니다.":"");
    }
}
