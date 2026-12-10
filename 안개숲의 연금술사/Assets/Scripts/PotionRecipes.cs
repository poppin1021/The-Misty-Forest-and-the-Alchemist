using System;
using System.Collections.Generic;

// 수치는 시험용 기본값. 상태이상 세부 규칙과 스킬은 별도로 조정한다.
public static class PotionRecipes
{
    public const int BerryDamage=6,LeafBlock=4,FlowerHealing=3,SeedDraw=1;
    public const int MushroomPoisonDuration=2,PowderWeak=1,SlimeVulnerable=1,ThornPiercing=3,ScaleBurn=2;
    public static PotionData Create(List<string> ingredients)
    {
        if(ingredients==null||ingredients.Count!=2)return null;
        var p=new PotionData();
        foreach(string item in ingredients)
        {
            switch(IngredientCatalog.Normalize(item))
            {
                case "홍등열매":p.damage+=BerryDamage;break;
                case "갑각잎":p.block+=LeafBlock;break;
                case "새살꽃":p.healing+=FlowerHealing;break;
                case "바람씨앗":p.drawCount+=SeedDraw;break;
                case IngredientCatalog.Mushroom:p.poisonDuration+=MushroomPoisonDuration;break;
                case IngredientCatalog.Powder:p.weakTurns+=PowderWeak;break;
                case IngredientCatalog.Slime:p.vulnerableTurns+=SlimeVulnerable;break;
                case IngredientCatalog.Thorn:p.piercingDamage+=ThornPiercing;break;
                case IngredientCatalog.Scale:p.burnStacks+=ScaleBurn;break;
                default:return null;
            }
        }
        if(IngredientCatalog.Normalize(ingredients[0])==IngredientCatalog.Normalize(ingredients[1]))
        {
            if(p.damage>0)p.damage+=2;if(p.piercingDamage>0)p.piercingDamage+=2;
            if(p.block>0)p.block+=2;if(p.healing>0)p.healing+=2;
            if(p.drawCount>0)p.drawCount++;if(p.weakTurns>0)p.weakTurns++;
            if(p.vulnerableTurns>0)p.vulnerableTurns++;if(p.poisonDuration>0)p.poisonDuration++;if(p.burnStacks>0)p.burnStacks++;
        }
        p.detonatesPoison=ingredients.TrueForAll(x=>IngredientCatalog.Normalize(x)==IngredientCatalog.Mushroom);
        p.potionName=GetBaseName(ingredients);
        p.target=p.damage>0||p.piercingDamage>0||p.weakTurns>0||p.vulnerableTurns>0||PotionEffects.HasPoison(p)||p.burnStacks>0?PotionTarget.Enemy:PotionTarget.Self;
        return p;
    }
    public static string GetBaseName(IList<string> items)
    {
        if(items==null||items.Count!=2)return "";
        int a=Array.IndexOf(IngredientCatalog.AllIngredients,IngredientCatalog.Normalize(items[0]));
        int b=Array.IndexOf(IngredientCatalog.AllIngredients,IngredientCatalog.Normalize(items[1]));
        if(a<0||b<0)return "";if(a>b){int c=a;a=b;b=c;}
        int index=a*9-a*(a-1)/2+(b-a);
        return ReviewedGameText.PotionNames[index];
    }
    public static List<List<string>> AllPairs()
    {
        var result=new List<List<string>>();var all=IngredientCatalog.AllIngredients;
        for(int i=0;i<all.Length;i++)for(int j=i;j<all.Length;j++)result.Add(new List<string>{all[i],all[j]});
        return result;
    }
}
