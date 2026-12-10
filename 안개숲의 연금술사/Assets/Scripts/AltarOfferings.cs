using System;
using System.Collections.Generic;
using System.Linq;

// 제단에 바칠 재료와 보상을 선택 전에 함께 보여준다. 차와 별도의 보상 표다.
public static class AltarOfferings
{
    public static string RewardText(string item)
    {
        switch(IngredientCatalog.Normalize(item)){
            case "홍등열매":return "코인 20개를 얻습니다.";
            case "갑각잎":return "체력을 12 회복합니다.";
            case "새살꽃":return "최대 체력과 현재 체력이 3 증가합니다.";
            case IngredientCatalog.Mushroom:return "중독의 턴당 피해가 1 증가합니다.";
            case "바람씨앗":return "다른 재료를 무작위로 2개 얻습니다.";
            case IngredientCatalog.Powder:return "코인 18개를 얻고 체력을 6 회복합니다.";
            case IngredientCatalog.Slime:return "방어 물약의 방어도가 1 증가합니다.";
            case IngredientCatalog.Thorn:return "공격 물약의 피해가 1 증가합니다.";
            case IngredientCatalog.Scale:return "화상을 부여하는 수치가 1 증가합니다.";
            default:return "";
        }
    }
    public static bool CanOffer(GameSaveData d,string item,out string reason)
    {
        reason="";var r=d?.forestRun;var e=r?.eventState;
        if(r==null||r.phase!=ForestPhase.Encounter||r.activePath?.eventBattle==true||e?.id!="altar"||e.resolved||d.playerHP<=0)
        {reason="지금은 재료를 바칠 수 없습니다.";return false;}
        if(string.IsNullOrEmpty(RewardText(item))||!TeaBrewing.CanRemove(d,item,out reason))return false;
        if(IngredientCatalog.Normalize(item)=="갑각잎"&&d.playerHP>=d.playerMaxHP){reason="이미 최대 체력입니다.";return false;}
        return true;
    }
    public static bool CanAny(GameSaveData d)=>IngredientCatalog.AllIngredients.Any(i=>CanOffer(d,i,out _));
    public static bool Offer(GameSaveData d,string item)
    {
        if(!CanOffer(d,item,out _))return false;
        item=IngredientCatalog.Normalize(item);var r=d.forestRun;var e=r.eventState;
        if(r.growth==null)r.growth=new RunGrowth();
        var bag=new List<string>((d.bagTokens??Array.Empty<string>()).Select(IngredientCatalog.Normalize));bag.Remove(item);
        string result=IngredientCatalog.DisplayName(item)+" 1개를 제단에 바쳤습니다.\n";
        switch(item){
            case "홍등열매":d.coins+=20;result+="코인 20개를 얻었습니다.";break;
            case "갑각잎":int hp=d.playerHP;d.playerHP=Math.Min(d.playerMaxHP,d.playerHP+12);result+="체력을 "+(d.playerHP-hp)+" 회복했습니다.";break;
            case "새살꽃":d.playerMaxHP+=3;d.playerHP+=3;result+="최대 체력과 현재 체력이 3 증가했습니다.";break;
            case IngredientCatalog.Mushroom:r.growth.poisonDamage++;result+=RewardText(item);break;
            case "바람씨앗":var random=new Random(unchecked(r.seed^e.nodeId*19349663^0x5711));var pool=IngredientCatalog.AllIngredients.Where(x=>x!=item).ToArray();var found=new[]{pool[random.Next(pool.Length)],pool[random.Next(pool.Length)]};bag.AddRange(found);result+=string.Join(", ",found.GroupBy(x=>x).Select(g=>IngredientCatalog.DisplayName(g.Key)+" "+g.Count()+"개"))+"를 얻었습니다.";break;
            case IngredientCatalog.Powder:d.coins+=18;int before=d.playerHP;d.playerHP=Math.Min(d.playerMaxHP,d.playerHP+6);result+="코인 18개를 얻고 체력을 "+(d.playerHP-before)+" 회복했습니다.";break;
            case IngredientCatalog.Slime:r.growth.block++;result+=RewardText(item);break;
            case IngredientCatalog.Thorn:r.growth.attack++;result+=RewardText(item);break;
            case IngredientCatalog.Scale:r.growth.burn++;result+=RewardText(item);break;
        }
        d.bagTokens=bag.ToArray();e.result=result;e.resolved=true;return true;
    }
}
