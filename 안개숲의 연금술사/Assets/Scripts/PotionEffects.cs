using System;
using System.Collections.Generic;

public struct PotionDamage
{
    public int direct;
    public int burn;
    public int piercing;
    public int Total => direct + burn + piercing;
}

// UI 미리보기, 실제 적용과 테스트가 같은 계산 규칙을 사용한다.
public static class PotionEffects
{
    public const int PoisonDamagePerTurn = 2;
    public const int BleedDamagePerTurn = 3;
    public static int CalculateBleedDamage(int remainingTurns) => remainingTurns > 0 ? BleedDamagePerTurn : 0;
    public const int PoisonExplosionPercent = 150;
    public static int GetPoisonDuration(PotionData potion) => potion == null ? 0
        : potion.poisonDuration > 0 ? potion.poisonDuration
        : potion.poisonStacks > 0 ? (potion.poisonTurns > 0 ? potion.poisonTurns : EnemyPatterns.PoisonDuration) : 0;
    public static bool HasPoison(PotionData potion) => GetPoisonDuration(potion) > 0;
    public static int AddPoisonDuration(int remaining, int added)
        => (int)Math.Min(int.MaxValue, (long)Math.Max(0, remaining) + Math.Max(0, added));
    public static int CalculatePoisonExplosionDamage(int remainingTurns, int percent = PoisonExplosionPercent, int damagePerTurn = PoisonDamagePerTurn)
        => (int)Math.Min(int.MaxValue, ((long)Math.Max(0, remainingTurns) * Math.Max(0,damagePerTurn) * Math.Max(0, percent) + 99) / 100);
    public static int AddStatusDuration(int remaining,int added)=>(int)Math.Min(int.MaxValue,(long)Math.Max(0,remaining)+Math.Max(0,added));
    public static int ScaleUp(int value, int numerator, int denominator)
    {
        return value <= 0 ? 0 : (value * numerator + denominator - 1) / denominator;
    }

    public static PotionData WithAfterheat(PotionData source, bool hasAfterheat)
    {
        if (source == null) return null;
        PotionData potion = source.Copy();
        if (!hasAfterheat) return potion;

        potion.damage = ScaleUp(potion.damage, 5, 4);
        potion.piercingDamage = ScaleUp(potion.piercingDamage, 5, 4);
        potion.block = ScaleUp(potion.block, 5, 4);
        potion.healing = ScaleUp(potion.healing, 5, 4);
        if (potion.drawCount > 0) potion.drawCount++;
        if (potion.weakTurns > 0) potion.weakTurns++;
        if (potion.vulnerableTurns > 0) potion.vulnerableTurns++;
        if (HasPoison(potion)) { potion.poisonDuration=AddPoisonDuration(GetPoisonDuration(potion),1); potion.poisonStacks=0; }
        if (potion.burnStacks > 0) potion.burnStacks++;
        return potion;
    }

    public static PotionData CreateRepeat(PotionData source)
    {
        PotionData repeated = source.Copy();
        repeated.drawCount = source.delayedDrawCount;
        repeated.delayedDrawCount = 0;
        repeated.repeatNextTurn = false;
        repeated.healthCost = 0;
        repeated.chooseOneDraw = false;
        repeated.grantsAfterheat = false;
        return repeated;
    }

    public static PotionDamage CalculateDirectDamage(int baseDamage, int vulnerableTurns, int burnStacks, int piercingDamage = 0)
    {
        if (baseDamage <= 0 && piercingDamage <= 0) return new PotionDamage();
        return new PotionDamage
        {
            direct = vulnerableTurns > 0 ? ScaleUp(baseDamage, 5, 4) : baseDamage,
            burn = 0,
            piercing = vulnerableTurns > 0 ? ScaleUp(piercingDamage, 5, 4) : Math.Max(0,piercingDamage)
        };
    }

    public static int CalculatePoisonDamage(int remainingTurns)
    {
        return remainingTurns > 0 ? PoisonDamagePerTurn : 0;
    }

    public static string Describe(PotionData potion)
    {
        if (potion == null) return "제조할 수 없는 조합입니다.";
        var lines=new List<string>{ReviewedGameText.PotionName(potion.potionName)};
        if(potion.damage>0)lines.Add("적에게 기본 피해 "+potion.damage+"을 줍니다.");
        if(potion.piercingDamage>0)lines.Add("적에게 관통 피해 "+potion.piercingDamage+"을 줍니다.");
        if(potion.block>0)lines.Add("자신에게 방어도 "+potion.block+"을 부여합니다.");
        if(potion.healing>0)lines.Add("자신의 체력을 "+potion.healing+" 회복합니다.");
        if(potion.drawCount>0)lines.Add("재료를 "+potion.drawCount+"개 추출합니다."+(potion.chooseOneDraw?" 그중 1개를 직접 선택합니다.":""));
        if(potion.weakTurns>0)lines.Add("적에게 약화 "+potion.weakTurns+"을 부여합니다.");
        if(potion.vulnerableTurns>0)lines.Add("적에게 취약 "+potion.vulnerableTurns+"을 부여합니다.");
        if(HasPoison(potion))lines.Add(potion.detonatesPoison?"적에게 중독이 있으면 중독 폭발을 일으키고, 없으면 중독 "+GetPoisonDuration(potion)+"를 부여합니다.":"적에게 중독 "+GetPoisonDuration(potion)+"를 부여합니다.");
        if(potion.burnStacks>0)lines.Add("적에게 화상 "+potion.burnStacks+"를 부여합니다.");
        if(potion.healthCost>0)lines.Add("체력을 "+potion.healthCost+" 소모합니다.");
        if(potion.repeatNextTurn)lines.Add("다음 내 턴에 물약 효과가 한 번 더 발동합니다.");
        if(potion.grantsAfterheat)lines.Add("잔열 1을 얻습니다.");
        return string.Join("\n",lines);
    }
}
