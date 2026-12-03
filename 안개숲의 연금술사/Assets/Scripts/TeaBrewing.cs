using System;
using System.Linq;
using System.Collections.Generic;

public static class TeaBrewing
{
    // 이전 저장의 결과 문장도 현재 표시 문구에 맞춘다. 저장된 수치에는 영향을 주지 않는다.
    public static string CleanDescription(string text)
    {
        if (string.IsNullOrEmpty(text)) return text;
        return text.Replace("\n영구 강화는 이번 탐험 동안 유지됩니다.", "")
            .Replace("\n이번 탐험 동안 유지", "")
            .Replace("강화는 이번 탐험 동안 유지됩니다.", "")
            .Replace("이번 탐험 공격 물약", "공격 물약")
            .Replace("이번 탐험 방어 물약", "방어 물약").Trim();
    }
    public static string Effect(string name)
    {
        switch(IngredientCatalog.Normalize(name))
        {
            case "홍등열매":return "공격 물약 피해 +1";
            case "갑각잎":return "매 전투 시작 방어도 +2";
            case "새살꽃":return "체력 12 회복";
            case IngredientCatalog.Mushroom:return "최대 체력과 현재 체력 +3";
            case "바람씨앗":return "매 전투 첫 턴 추출 +1 (최대 +2)";
            case IngredientCatalog.Powder:return "체력 18 회복";
            case IngredientCatalog.Slime:return "최대 체력과 현재 체력 +5";
            case IngredientCatalog.Thorn:return "체력 4 소모, 공격 물약 피해 +2";
            case IngredientCatalog.Scale:return "방어 물약 방어도 +1";
            default:return "";
        }
    }
    public static bool HasAttackRecipe(IEnumerable<string> source)
    {
        var items=source.Select(IngredientCatalog.Normalize).ToArray();
        for(int i=0;i<items.Length;i++)for(int j=i+1;j<items.Length;j++)
        {
            var p=PotionRecipes.Create(new List<string>{items[i],items[j]});
            if(p!=null&&(p.damage>0||p.poisonStacks>0))return true;
            for(int k=j+1;k<items.Length;k++)
            {
                p=PotionRecipes.Create(new List<string>{items[i],items[j],items[k]});
                if(p!=null&&(p.damage>0||p.poisonStacks>0))return true;
            }
        }
        return false;
    }
    public static bool CanBrew(GameSaveData d,string ingredient,out string reason)
    {
        ingredient=IngredientCatalog.Normalize(ingredient);var run=d?.forestRun;
        reason="";
        if(run==null||run.phase!=ForestPhase.Encounter||run.activePath==null||ForestJourney.IsBattle(run.activePath)||run.siteResolved
            ||run.activePath.kind!=ForestNodeKind.Rest&&run.eventState?.id!="tea"||run.eventState?.resolved==true)
        {reason="지금은 차를 끓일 수 없습니다.";return false;}
        var items=new List<string>((d.bagTokens??new string[0]).Select(IngredientCatalog.Normalize));
        if(!items.Remove(ingredient)||string.IsNullOrEmpty(Effect(ingredient))){reason="보유한 재료가 없습니다.";return false;}
        if(!HasAttackRecipe(items)){reason="공격 가능한 재료 조합은 남겨야 합니다.";return false;}
        if(d.playerHP<=0||ingredient==IngredientCatalog.Thorn&&d.playerHP<=4){reason="체력이 부족합니다.";return false;}
        if((ingredient=="새살꽃"||ingredient==IngredientCatalog.Powder)&&d.playerHP>=d.playerMaxHP){reason="이미 최대 체력입니다.";return false;}
        if(ingredient=="바람씨앗"&&(run.growth?.firstTurnDraw??0)>=2){reason="첫 턴 추가 추출이 최대입니다.";return false;}
        return true;
    }
    public static bool CanAny(GameSaveData d)=>IngredientCatalog.AllIngredients.Any(i=>CanBrew(d,i,out _));
    public static bool Brew(GameSaveData d,string ingredient,out string result)
    {
        if(!CanBrew(d,ingredient,out result))return false;
        ingredient=IngredientCatalog.Normalize(ingredient);var run=d.forestRun;
        if(run.growth==null)run.growth=new RunGrowth();if(run.statistics==null)run.statistics=new RunStatistics();
        var list=new List<string>((d.bagTokens??new string[0]).Select(IngredientCatalog.Normalize));list.Remove(ingredient);d.bagTokens=list.ToArray();
        int healing=0;
        switch(ingredient)
        {
            case "홍등열매":run.growth.attack++;break;
            case "갑각잎":run.growth.startingArmor+=2;break;
            case "새살꽃":healing=12;break;
            case IngredientCatalog.Mushroom:d.playerMaxHP+=3;d.playerHP+=3;break;
            case "바람씨앗":run.growth.firstTurnDraw++;break;
            case IngredientCatalog.Powder:healing=18;break;
            case IngredientCatalog.Slime:d.playerMaxHP+=5;d.playerHP+=5;break;
            case IngredientCatalog.Thorn:d.playerHP-=4;run.growth.attack+=2;break;
            case IngredientCatalog.Scale:run.growth.block++;break;
        }
        int before=d.playerHP;d.playerHP=Math.Min(d.playerMaxHP,d.playerHP+healing);
        result=IngredientCatalog.DisplayName(ingredient)+" 1개로 차를 끓여 마셨습니다.\n"+Effect(ingredient);
        if(healing>0)result+="\n실제 체력 회복 "+(d.playerHP-before);
        run.statistics.teasBrewed++;
        if(run.activePath.kind==ForestNodeKind.Rest){run.siteResolved=true;run.siteResult=result;}
        else{run.eventState.resolved=true;run.eventState.result=result;}
        return true;
    }
}
