using System;
using System.Linq;

public sealed class EnemyActionPlan
{
    public string name;
    public string explanation;
    public int[] hits = new int[0];
    public int shield;
    public int strengthGain;
    public int nextBonus;
    public int weakTurns;
    public int weakPotions { get=>weakTurns;set=>weakTurns=value; } // 이전 코드 연결용
    public int bleed;
    public bool bleedOncePerAction;
    public bool corrupt;
    public bool charge;
    public bool rage;
    public bool stagger;
    public bool IsPreparation => hits.Length==0;
    public int Total => hits.Sum();
    public int BleedForHit(int healthDamage, int previousHealthDamage) =>
        healthDamage > 0 && (!bleedOncePerAction || previousHealthDamage == 0) ? bleed : 0;
}
public sealed class EnemyAttackPreview
{
    public int[] hits;
    public int totalDamage,blockedDamage,healthDamage,weakRemaining,armorRemaining;
    public static EnemyAttackPreview Calculate(EnemyActionPlan plan,int weak,int armor)
    {
        var p=new EnemyAttackPreview{hits=new int[plan.hits.Length],weakRemaining=Math.Max(0,weak),armorRemaining=Math.Max(0,armor)};
        for(int i=0;i<plan.hits.Length;i++)
        {int d=EnemyPatterns.HitDamage(plan.hits[i],weak);int b=Math.Min(p.armorRemaining,d);p.armorRemaining-=b;p.hits[i]=d;p.totalDamage+=d;p.blockedDamage+=b;p.healthDamage+=d-b;}
        p.weakRemaining=Math.Max(0,p.weakRemaining-1);
        return p;
    }
    public string DamageText()
    {
        if(hits.Length==0)return "0";
        if(hits.Length==1)return hits[0].ToString();
        return hits.All(d=>d==hits[0])?hits[0]+" × "+hits.Length:string.Join(" + ",hits.Select(d=>d.ToString()));
    }
}

// 임시 밸런스 수치는 이 파일에서 함께 관리한다.
public static class EnemyPatterns
{
    public const int RoeBonus=4, WolfGrowth=2, BearRage=3, BearBonus=4, BossBonus=6, PoisonDuration=3;
    private const int TigerCycleLength = 6, TigerRoarBonus = 4, TigerStrengthGain = 2, TigerBleed = 2;
    public static int HitDamage(int raw,int weak)=>weak>0?(int)Math.Floor(Math.Max(0,raw)*.75d):Math.Max(0,raw);
    static EnemyActionPlan Hit(string name,int damage,CombatState state,int count=1)
        =>new EnemyActionPlan{name=name,hits=Enumerable.Repeat(Math.Max(1,damage+state.strength+state.nextAttackBonus),count).ToArray()};
    private static EnemyActionPlan TigerHit(string name, int damage, CombatState state, int count = 1)
    {
        var action = Hit(name, damage, state, count);
        action.bleed = TigerBleed;
        action.bleedOncePerAction = true;
        return action;
    }
    public static EnemyActionPlan Build(string id,CombatState s,int baseDamage)
    {
        int scale=Math.Max(0,baseDamage-6);
        EnemyActionPlan a;
        switch(id)
        {
            case "roe":
                switch(s.step%3)
                {
                    case 1:return new EnemyActionPlan{name="돌진 준비",nextBonus=RoeBonus,shield=4+scale,explanation="방어도를 얻고 다음 공격 1회에 피해 +4를 얻습니다."};
                    case 2:return Hit("돌진",9+scale,s);
                    default:return Hit("앞발 공격",5+scale,s);
                }
            case "wolf":
                a=Hit("연속 할퀴기",4+scale,s,2);
                if((s.actionsCompleted+1)%3==0)a.strengthGain=WolfGrowth;
                a.explanation="2회 공격합니다. 3번째 행동을 마칠 때마다 힘 +2가 전투 내내 누적됩니다.";return a;
            case "fox":
                if(s.step%3==2)return new EnemyActionPlan{name="몸 숨기기",shield=8+scale,nextBonus=2,explanation="방어도와 다음 공격 피해 +2를 얻습니다. 방어도는 다음 자기 행동 시작 시 사라집니다."};
                if(s.step%3==0)return Hit("날카로운 물기",6+scale,s);
                a=Hit("출혈 물기",6+scale,s);a.bleed=3;a.explanation="체력에 피해를 주면 출혈 3턴을 추가합니다.";return a;
            case "owl":
                switch(s.step%3)
                {
                    case 0:return new EnemyActionPlan{name="불길한 울음",weakTurns=2,explanation="2턴 동안 플레이어의 모든 공격 물약을 약화시킵니다. 회복과 방어는 그대로 유지됩니다."};
                    case 1:return Hit("급강하",8+scale,s);
                    default:return Hit("연속 급강하",4+scale/2,s,3);
                }
            case "bear":
                if(s.ragePending)return new EnemyActionPlan{name="분노",rage=true,strengthGain=BearRage,explanation="예고된 행동을 취소하고 힘 +3을 얻습니다. 이후 2페이즈의 첫 행동부터 시작합니다."};
                if(!s.bearPhaseTwo)
                {
                    switch(s.step%4)
                    {
                        case 0:return Hit("앞발 내려치기",9+Math.Max(0,baseDamage-9),s);
                        case 1:return new EnemyActionPlan{name="웅크리기",shield=12+Math.Max(0,baseDamage-9)};
                        case 2:return Hit("양발 휘두르기",6+Math.Max(0,baseDamage-9)/2,s,2);
                        default:return new EnemyActionPlan{name="위협적인 포효",weakTurns=3};
                    }
                }
                switch(s.step%4)
                {
                    case 0:return Hit("광폭 할퀴기",4+Math.Max(0,baseDamage-9)/2,s,3);
                    case 1:return new EnemyActionPlan{name="마기 포효",nextBonus=BearBonus};
                    case 2:return Hit("몸통 들이받기",12+Math.Max(0,baseDamage-9),s);
                    default:a=Hit("거친 물어뜯기",7+Math.Max(0,baseDamage-9),s);a.bleed=2;return a;
                }
            case "stag":
                switch(s.step%4)
                {
                    case 0:return Hit("뿔 공격",baseDamage,s);
                    case 1:return new EnemyActionPlan{name="오염된 돌진 준비",nextBonus=BossBonus,shield=6,corrupt=true,explanation="방어도 6과 다음 공격 강화 효과를 얻고 다음 손패의 재료 1개를 돌진이 끝날 때까지 잠급니다."};
                    case 2:a=Hit("마기 돌진",baseDamage,s);a.charge=true;a.explanation="방어도로 피해를 모두 막으면 다음 플레이어 턴에 취약해지고 다음 행동은 그로기로 바뀝니다.";return a;
                    default:return s.bossGuarded?new EnemyActionPlan{name="그로기",stagger=true,explanation="완전 방어로 균형을 잃었습니다. 이번에는 행동하지 못합니다."}:Hit("추격 연타",Math.Max(1,baseDamage/2-1),s,2);
                }
            case "tiger":
                switch (s.step % TigerCycleLength)
                {
                    case 0: return TigerHit("앞발 강타", 8, s);
                    case 1: return TigerHit("발톱 연타", 4, s, 2);
                    case 2: return new EnemyActionPlan { name = "위압의 포효", shield = 10, nextBonus = TigerRoarBonus };
                    case 3: return TigerHit("도약 물어뜯기", 12, s);
                    case 4: return TigerHit("사나운 할퀴기", 3, s, 3);
                    default: return new EnemyActionPlan { name = "숨 고르기", shield = 8, strengthGain = TigerStrengthGain };
                }
            case "boar":
                switch(s.step%3)
                {
                    case 1:return Hit("연속 들이받기",Math.Max(2,baseDamage/2),s,2);
                    case 2:return new EnemyActionPlan{name="거친 숨 고르기",shield=5,strengthGain=2,explanation="방어도 5와 힘 +2를 얻습니다. 힘은 계속 누적됩니다."};
                    default:return Hit("들이받기",Math.Max(1,baseDamage),s);
                }
            default:return Hit("들이받기",Math.Max(1,baseDamage),s);
        }
    }
    public static EnemyActionPlan Build(string id,CombatState state,int damage,RunDifficulty mode)
        =>DifficultyRules.ApplyDamage(Build(id,state,damage),mode);
    public static EnemyActionPlan Build(string id,int turn,int damage)
        => Build(id, StateForTurn(id, turn), damage);

    public static CombatState StateForTurn(string id, int turn)
    {
        var s=CombatState.New(turn);
        if(id=="roe"&&s.step%3==2)s.nextAttackBonus=RoeBonus;
        if(id=="stag"&&s.step%4==2)s.nextAttackBonus=BossBonus;
        if(id=="wolf")s.strength=(s.actionsCompleted/3)*WolfGrowth;
        if (id == "tiger")
        {
            s.strength = (s.actionsCompleted / TigerCycleLength) * TigerStrengthGain;
            if (s.step % TigerCycleLength == 3) s.nextAttackBonus = TigerRoarBonus;
        }
        return s;
    }
}
