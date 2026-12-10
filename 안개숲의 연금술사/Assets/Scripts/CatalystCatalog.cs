using System;
using System.Linq;
using System.Collections.Generic;

[Serializable]
public class CatalystDefinition
{
    public string id,name,description;public int cooldown;
    public CatalystDefinition(string id,string name,string description,int cooldown){this.id=id;this.name=name;this.description=description;this.cooldown=cooldown;}
}
public static class CatalystCatalog
{
    public static readonly CatalystDefinition[] All={
        new CatalystDefinition("catalyst_heat","잔열 촉매제","피해·방어·회복 +3",2),
        new CatalystDefinition("catalyst_amplify","증폭 촉매제","상태이상 +1",3),
        new CatalystDefinition("catalyst_draw","추출 촉매제","제조 시 추출 1",2),
        new CatalystDefinition("catalyst_guard","보호 촉매제","제조 시 방어도 8",2)
    };
    public static CatalystDefinition Find(string id)=>Array.Find(All,x=>x.id==id);
    public static bool Has(ForestRunData r,string id)=>Find(id)!=null&&Array.IndexOf(r?.catalysts??Array.Empty<string>(),id)>=0;
    public static bool Equipped(ForestRunData r,string id)=>Has(r,id)&&Array.IndexOf(r.equippedCatalysts??Array.Empty<string>(),id)>=0;
    public static void Normalize(ForestRunData r)
    {
        if(r==null)return;
        var equipped=(r.equippedCatalysts??Array.Empty<string>()).Where(id=>Find(id)!=null).Distinct().Take(2).ToArray();
        if(r.catalystEquipmentVersion==0)
            equipped=equipped.Concat((r.catalysts??Array.Empty<string>()).Where(id=>Find(id)!=null)).Distinct().Take(2).ToArray();
        r.equippedCatalysts=equipped;r.catalysts=(string[])equipped.Clone();r.catalystEquipmentVersion=1;
    }
    public static bool NeedsReplacement(ForestRunData r,string id)
    {Normalize(r);return r!=null&&Find(id)!=null&&!Has(r,id)&&r.equippedCatalysts.Length>=2;}
    public static bool Gain(GameSaveData d,string id,string replaceId=null)
    {
        var r=d?.forestRun;if(r==null||Find(id)==null)return false;Normalize(r);if(Has(r,id))return false;
        var slots=r.equippedCatalysts.ToList();
        if(slots.Count<2)slots.Add(id);
        else {int index=slots.IndexOf(replaceId);if(index<0)return false;slots[index]=id;}
        r.equippedCatalysts=slots.ToArray();r.catalysts=slots.ToArray();return true;
    }
    // 자유 장착/해제는 지원하지 않는다. 새 촉매제를 얻을 때만 교체한다.
    public static bool ToggleEquip(GameSaveData d,string id)=>false;
    public static string[] Offers(ForestRunData r,int count=2)
    {
        if(r==null)return Array.Empty<string>();Normalize(r);
        var pool=All.Where(x=>!Has(r,x.id)).Select(x=>x.id).ToList();
        var random=new Random(unchecked(r.seed^(r.activePath?.id??0)*397^0x22A617));
        for(int i=pool.Count-1;i>0;i--){int j=random.Next(i+1);string x=pool[i];pool[i]=pool[j];pool[j]=x;}
        return pool.Take(count).ToArray();
    }
    public static void PrepareBonus(ForestRunData r)
    {
        r.catalystBonusPending=!r.firstCatalystRewardOffered&&r.statistics?.battlesWon==1&&r.activePath?.round==1&&Offers(r).Length>0;
        r.firstCatalystRewardOffered=true;
    }
    public static bool ShowBonus(ForestRunData r)
    {
        if(!r.catalystBonusPending)return false;r.catalystBonusPending=false;
        var offers=Offers(r);if(offers.Length==0)return false;
        r.catalystReward=true;r.relicReward=false;r.offers=offers;return true;
    }
    static int Index(string id)=>Array.FindIndex(All,x=>x.id==id);
    public static int ReadyTurn(CombatState c,string id)
    {int i=Index(id);return i<0||c?.catalystReadyTurns==null||i>=c.catalystReadyTurns.Length?0:c.catalystReadyTurns[i];}
    public static bool Ready(CombatState c,string id,int turn)=>Find(id)!=null&&turn>=ReadyTurn(c,id);
    public static bool Consume(CombatState c,string id,int turn)
    {
        if(c==null||c.lastCatalystTurn==turn||!Ready(c,id,turn))return false;
        if(c.catalystReadyTurns==null||c.catalystReadyTurns.Length!=All.Length)Array.Resize(ref c.catalystReadyTurns,All.Length);
        c.catalystReadyTurns[Index(id)]=turn+Find(id).cooldown+1;c.lastCatalystTurn=turn;return true;
    }
    public static int RemainingCooldown(CombatState c,string id,int turn)
    {
        var d=Find(id);if(d==null)return 0;int ready=ReadyTurn(c,id),used=ready-d.cooldown-1;
        return Math.Max(0,ready-Math.Max(turn,used+1));
    }
    public static bool Applies(string id,PotionData p,int remaining,int poisonTurns=0)
    {
        if(p==null)return false;
        switch(id){case "catalyst_heat":return p.damage>0||p.piercingDamage>0||p.block>0||p.healing>0;
            case "catalyst_amplify":return p.weakTurns>0||p.vulnerableTurns>0||PotionEffects.HasPoison(p)&&(!p.detonatesPoison||poisonTurns<=0)||p.burnStacks>0;
            case "catalyst_draw":return remaining>0;case "catalyst_guard":return true;default:return false;}
    }
    public static PotionData Enhance(PotionData source,string id)
    {
        if(source==null)return null;var p=source.Copy();
        switch(id){case "catalyst_heat":if(p.damage>0)p.damage+=3;if(p.piercingDamage>0)p.piercingDamage+=3;if(p.block>0)p.block+=3;if(p.healing>0)p.healing+=3;break;
            case "catalyst_amplify":if(p.weakTurns>0)p.weakTurns++;if(p.vulnerableTurns>0)p.vulnerableTurns++;if(p.burnStacks>0)p.burnStacks++;
                if(PotionEffects.HasPoison(p)){p.poisonDuration=PotionEffects.GetPoisonDuration(p)+1;p.poisonStacks=0;}break;
            case "catalyst_draw":p.drawCount++;break;
            case "catalyst_guard":p.block+=8;break;}
        return p;
    }
}
