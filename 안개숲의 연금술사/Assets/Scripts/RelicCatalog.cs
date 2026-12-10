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
        new RelicDefinition("ember_charm","불씨석 부적",ReviewedGameText.Get("REL-01")),
        new RelicDefinition("bark_brooch","나무껍질 브로치",ReviewedGameText.Get("REL-02")),
        new RelicDefinition("dew_vial","이슬 보관병",ReviewedGameText.Get("REL-03")),
        new RelicDefinition("moth_lantern","나방 등불",ReviewedGameText.Get("REL-04")),
        new RelicDefinition("merchant_seal","떠돌이의 인장",ReviewedGameText.Get("REL-05")),
        new RelicDefinition("moss_heart","이끼 심장석",ReviewedGameText.Get("REL-06")),
        new RelicDefinition("herbal_cup","약초 찻잔",ReviewedGameText.Get("REL-07")),
        new RelicDefinition("camp_twig","야영지의 불씨",ReviewedGameText.Get("REL-08")),
        new RelicDefinition("glass_hourglass","유리 모래시계",ReviewedGameText.Get("REL-09")),
        new RelicDefinition("alchemy_spoon","연금술사의 나무 숟가락",ReviewedGameText.Get("REL-10")),
        new RelicDefinition("obsidian_needle","흑요석 바늘","물약의 관통 피해 +2"),
        new RelicDefinition("venom_bead","독안개 구슬","중독을 부여할 때 지속 시간 +1턴"),
        new RelicDefinition("spore_fuse","포자 점화석","중독 폭발 피해를 남은 중독 총피해의 200%로 강화"),
        new RelicDefinition("charred_wick","그을린 심지","물약으로 부여하는 화상 +1"),
        new RelicDefinition("moth_dust_pouch","나방가루 주머니","물약으로 부여하는 적 약화 +1턴"),
        new RelicDefinition("cracked_lens","금 간 렌즈","물약으로 부여하는 적 취약 +1턴"),
        new RelicDefinition("bloodroot_bandage","붉은뿌리 붕대","최대 체력을 넘는 물약 회복량을 방어도로 전환"),
        new RelicDefinition("clear_mind_charm","맑은 정신 부적","같은 재료 2개로 제조하면 사용한 재료 1개를 손으로 반환 · 매 턴 1회"),
        new RelicDefinition("purifying_bell","정화의 방울","재료 오염 무효"),
        new RelicDefinition("scout_compass","길잡이 나침반","매 전투 첫 턴에 가방의 남은 재료 중 원하는 1개를 선택해 손으로 가져옵니다")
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
        int growthAttack=run?.growth?.attack??0;
        bool attack=p.damage>0||p.piercingDamage>0;
        if(attack)p.piercingDamage+=Math.Max(0,run?.growth?.piercing??0);
        if(p.piercingDamage>0)p.piercingDamage+=(p.damage==0?growthAttack:0)+(Has(run,"obsidian_needle")?2:0);
        if(p.damage>0)p.damage+=growthAttack+(Has(run,"ember_charm")?3:0);
        if(PotionEffects.HasPoison(p)&&Has(run,"venom_bead")){p.poisonDuration=PotionEffects.AddPoisonDuration(PotionEffects.GetPoisonDuration(p),1);p.poisonStacks=0;}
        if(p.burnStacks>0)p.burnStacks+=Math.Max(0,run?.growth?.burn??0)+(Has(run,"charred_wick")?1:0);
        if(p.weakTurns>0&&Has(run,"moth_dust_pouch"))p.weakTurns++;
        if(p.vulnerableTurns>0&&Has(run,"cracked_lens"))p.vulnerableTurns++;
        if(p.block>0)p.block+=(run?.growth?.block??0)+(Has(run,"bark_brooch")?3:0);
        if(p.healing>0)p.healing+=Has(run,"dew_vial")?3:0;
        return p;
    }
    public static int OverhealArmor(int healing,int currentHP,int maxHP,ForestRunData run)
        => healing<=0||maxHP<=0||!Has(run,"bloodroot_bandage")?0:Math.Max(0,healing-Math.Max(0,maxHP-currentHP));
    public static string MatchingRefundIngredient(IList<string> materials)
    {
        if(materials==null||materials.Count!=2)return null;
        string a=IngredientCatalog.Normalize(materials[0]),b=IngredientCatalog.Normalize(materials[1]);
        return a==b&&Array.IndexOf(IngredientCatalog.AllIngredients,a)>=0?a:null;
    }
    public static int PoisonExplosionDamage(int turns,ForestRunData run)
        =>PotionEffects.CalculatePoisonExplosionDamage(turns,Has(run,"spore_fuse")?200:PotionEffects.PoisonExplosionPercent,PoisonDamage(run));
    public static int PoisonDamage(ForestRunData run)=>PotionEffects.PoisonDamagePerTurn+Math.Max(0,run?.growth?.poisonDamage??0);
    public static EnemyActionPlan PrepareEnemyAction(EnemyActionPlan action,ForestRunData run)
    {
        if(action.corrupt&&Has(run,"purifying_bell")){action.corrupt=false;action.explanation="정화의 방울로 재료 오염을 막습니다.";}
        return action;
    }
    public static void EnsureReward(ForestRunData run)
    {
        if(run?.phase==ForestPhase.Reward&&run.activePath?.kind==ForestNodeKind.Elite&&!run.relicReward&&!run.catalystReward)
        {run.relicReward=true;run.offers=Offers(run);}
    }
}

[Serializable]
public class RunGrowth { public int attack,block,startingArmor,firstTurnDraw; public int turnArmor,poisonDamage,firstTurnWeak,firstTurnVulnerable,piercing,burn; }
[Serializable]
public class RunStatistics
{
    public float elapsedSeconds;
    public int battlesWon,eliteWins,potionsMade,playerTurns,teasBrewed;
}

