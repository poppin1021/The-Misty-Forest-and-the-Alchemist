using System;

public static class ForestBalance
{
    public static int WithExtraHP(int hp)=>Math.Max(1,(hp*125+99)/100);
    public static int CoinReward(ForestPath path) => path.kind == ForestNodeKind.Boss ? 90
        : path.kind == ForestNodeKind.Elite ? 60 : path.round == 1 ? 60 : 24 + path.round * 3;
    public static void Apply(ForestPath path,RunDifficulty mode=RunDifficulty.Hard)
    {
        if(path.kind==ForestNodeKind.Battle)
        {path.enemyHP=30+path.round*5+(path.id%10)*2;path.enemyAttack=9+path.round/2;}
        else if(path.kind==ForestNodeKind.Elite){path.enemyHP=82;path.enemyAttack=12;}
        else if(path.kind==ForestNodeKind.Boss){path.enemyHP=140;path.enemyAttack=14;}
        if(ForestJourney.IsBattle(path)){path.enemyHP=DifficultyRules.EnemyHP(WithExtraHP(path.enemyHP),mode);path.coinReward=CoinReward(path);}
    }
}
