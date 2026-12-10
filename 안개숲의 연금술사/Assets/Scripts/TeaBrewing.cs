using System;
using System.Linq;
using System.Collections.Generic;

public static class TeaBrewing
{
    public static string CleanDescription(string text)
    {
        if(string.IsNullOrEmpty(text))return text;
        return text.Replace("\n영구 강화는 이번 탐험 동안 유지됩니다.","").Replace("\n이번 탐험 동안 유지","")
            .Replace("강화는 이번 탐험 동안 유지됩니다.","").Replace("이번 탐험 공격 물약","공격 물약").Replace("이번 탐험 방어 물약","방어 물약").Trim();
    }
    public static string Effect(string name)
    {int i=Array.IndexOf(IngredientCatalog.AllIngredients,IngredientCatalog.Normalize(name));return i<0?"":ReviewedGameText.Get("TEA-"+(i+1).ToString("00"));}
    public static bool HasAttackRecipe(IEnumerable<string> source)
    {
        var items=(source??Array.Empty<string>()).Select(IngredientCatalog.Normalize).ToArray();
        for(int i=0;i<items.Length;i++)for(int j=i+1;j<items.Length;j++){
            var p=PotionRecipes.Create(new List<string>{items[i],items[j]});
            if(p!=null&&(p.damage>0||p.piercingDamage>0||PotionEffects.HasPoison(p)||p.burnStacks>0))return true;
        }
        return false;
    }
    public static bool CanRemove(GameSaveData d,string ingredient,out string reason)
    {
        reason="";var items=new List<string>((d?.bagTokens??Array.Empty<string>()).Select(IngredientCatalog.Normalize));
        if(!items.Remove(IngredientCatalog.Normalize(ingredient))){reason="보유한 재료가 없습니다.";return false;}
        if(!HasAttackRecipe(items)){reason="공격 가능한 재료 조합은 남겨야 합니다.";return false;}
        return true;
    }
    public static bool CanBrew(GameSaveData d,string ingredient,out string reason)
    {
        reason="";ingredient=IngredientCatalog.Normalize(ingredient);var r=d?.forestRun;
        if(r==null||r.phase!=ForestPhase.Encounter||r.activePath==null||ForestJourney.IsBattle(r.activePath)||r.siteResolved
            ||r.activePath.kind!=ForestNodeKind.Rest&&r.eventState?.id!="tea"||r.eventState?.resolved==true||d.playerHP<=0)
        {reason="지금은 차를 끓일 수 없습니다.";return false;}
        if(!CanRemove(d,ingredient,out reason)||string.IsNullOrEmpty(Effect(ingredient)))return false;
        if(ingredient=="새살꽃"&&d.playerHP>=d.playerMaxHP){reason="이미 최대 체력입니다.";return false;}
        return true;
    }
    public static bool CanAny(GameSaveData d)=>IngredientCatalog.AllIngredients.Any(i=>CanBrew(d,i,out _));
    public static bool Brew(GameSaveData d,string ingredient,out string result)
    {
        if(!CanBrew(d,ingredient,out result))return false;
        ingredient=IngredientCatalog.Normalize(ingredient);var r=d.forestRun;
        if(r.growth==null)r.growth=new RunGrowth();if(r.statistics==null)r.statistics=new RunStatistics();
        var list=new List<string>(d.bagTokens.Select(IngredientCatalog.Normalize));list.Remove(ingredient);d.bagTokens=list.ToArray();
        int healed=0;
        switch(ingredient){
            case "홍등열매":r.growth.attack++;break;
            case "갑각잎":r.growth.turnArmor+=2;break;
            case "새살꽃":int before=d.playerHP;d.playerHP=Math.Min(d.playerMaxHP,d.playerHP+12);healed=d.playerHP-before;break;
            case IngredientCatalog.Mushroom:r.growth.poisonDamage++;break;
            case "바람씨앗":r.growth.firstTurnDraw++;break;
            case IngredientCatalog.Powder:r.growth.firstTurnWeak++;break;
            case IngredientCatalog.Slime:r.growth.firstTurnVulnerable++;break;
            case IngredientCatalog.Thorn:r.growth.piercing++;break;
            case IngredientCatalog.Scale:r.growth.burn++;break;
        }
        result=IngredientCatalog.DisplayName(ingredient)+" 1개로 차를 끓여 마셨습니다.\n"+Effect(ingredient);
        if(healed>0)result+="\n체력을 "+healed+" 회복했습니다.";
        r.statistics.teasBrewed++;
        if(r.activePath.kind==ForestNodeKind.Rest){r.siteResolved=true;r.siteResult=result;}
        else{r.eventState.resolved=true;r.eventState.result=result;}
        return true;
    }
}
