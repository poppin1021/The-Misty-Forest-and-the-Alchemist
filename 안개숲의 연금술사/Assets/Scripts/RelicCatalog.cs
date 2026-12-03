using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;

public sealed class RelicDefinition
{
    public string id, name, description;
    public RelicDefinition(string id,string name,string description){this.id=id;this.name=name;this.description=description;}
}
public static class RelicCatalog
{
    public static readonly RelicDefinition[] All = {
        new RelicDefinition("ember_charm","불씨석 부적","공격 물약의 직접 피해 +2"),
        new RelicDefinition("bark_brooch","나무껍질 브로치","방어 물약의 방어도 +3"),
        new RelicDefinition("dew_vial","이슬 보관병","회복 물약의 회복량 +3"),
        new RelicDefinition("moth_lantern","나방 등불","전투 시작 시 방어도 6 획득"),
        new RelicDefinition("merchant_seal","떠돌이의 인장","전투 승리 시 코인 6 추가 획득"),
        new RelicDefinition("moss_heart","이끼 심장석","획득 시 최대 체력과 현재 체력 +8"),
        new RelicDefinition("herbal_cup","약초 찻잔","전투 승리 시 체력 4 회복"),
        new RelicDefinition("camp_twig","야영지의 불씨","휴식의 쉬어가기 회복량 +6"),
        new RelicDefinition("glass_hourglass","유리 모래시계","매 전투 첫 물약을 제조하면 재료 1개 추가 추출"),
        new RelicDefinition("alchemy_spoon","연금술사의 나무 숟가락","한 전투에서 물약 3개를 제조할 때마다 방어도 3 획득")
    };
    public static RelicDefinition Find(string id)=>Array.Find(All,r=>r.id==id);
    public static bool Has(ForestRunData run,string id)=>run?.relics!=null&&Array.IndexOf(run.relics,id)>=0;
    public static string[] Offers(ForestRunData run)
    {
        var pool=All.Where(r=>!Has(run,r.id)).Select(r=>r.id).ToList();
        var random=new System.Random(unchecked(run.seed^run.activePath.id*19491001));
        for(int i=pool.Count-1;i>0;i--){int j=random.Next(i+1);var t=pool[i];pool[i]=pool[j];pool[j]=t;}
        return pool.Take(3).ToArray();
    }
    public static bool Gain(GameSaveData data,string id)
    {
        var run=data?.forestRun;if(run==null||Find(id)==null||Has(run,id))return false;
        var owned=new List<string>(run.relics??new string[0]);owned.Add(id);run.relics=owned.ToArray();
        if(id=="moss_heart"){data.playerMaxHP+=8;data.playerHP+=8;}
        return true;
    }
    public static PotionData Enhance(PotionData source,ForestRunData run)
    {
        if(source==null)return null;var p=source.Copy();
        if(p.damage>0)p.damage+=(run?.growth?.attack??0)+(Has(run,"ember_charm")?2:0);
        if(p.block>0)p.block+=(run?.growth?.block??0)+(Has(run,"bark_brooch")?3:0);
        if(p.healing>0)p.healing+=Has(run,"dew_vial")?3:0;
        return p;
    }
    public static void EnsureReward(ForestRunData run)
    {
        if(run?.phase==ForestPhase.Reward&&run.activePath?.kind==ForestNodeKind.Elite&&!run.relicReward)
        {run.relicReward=true;run.offers=Offers(run);}
    }
}

[Serializable]
public class RunGrowth { public int attack,block,startingArmor,firstTurnDraw; }
[Serializable]
public class RunStatistics
{
    public float elapsedSeconds;
    public int battlesWon,eliteWins,potionsMade,playerTurns,teasBrewed;
}

