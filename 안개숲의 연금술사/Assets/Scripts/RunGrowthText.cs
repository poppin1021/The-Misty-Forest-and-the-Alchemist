using System;
using System.Collections.Generic;

public static class RunGrowthText
{
    public static string Describe(RunGrowth g)
    {
        if(g==null)return "강화 효과 없음";
        var parts=new List<string>();
        Add(parts,"공격 피해",g.attack);Add(parts,"방어 물약",g.block);Add(parts,"매 턴 방어도",g.turnArmor);
        Add(parts,"시작 방어도",g.startingArmor);Add(parts,"첫 턴 추출",g.firstTurnDraw);Add(parts,"중독 피해",g.poisonDamage);
        Add(parts,"첫 턴 약화",g.firstTurnWeak);Add(parts,"첫 턴 취약",g.firstTurnVulnerable);Add(parts,"관통 피해",g.piercing);Add(parts,"화상 부여",g.burn);
        return parts.Count==0?"강화 효과 없음":string.Join(" / ",parts);
    }
    static void Add(List<string> parts,string name,int amount){if(amount>0)parts.Add(name+" +"+amount);}
}
