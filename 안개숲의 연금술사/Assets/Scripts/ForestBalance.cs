using System;

public static class ForestBalance
{
    public static int WithExtraHP(int hp)=>Math.Max(1,(hp*110+99)/100);
    public static void Apply(ForestPath path)
    {
        if(path.kind==ForestNodeKind.Battle)
        {path.enemyHP=30+path.round*5+(path.id%10)*2;path.enemyAttack=7+path.round/2;}
        else if(path.kind==ForestNodeKind.Elite){path.enemyHP=82;path.enemyAttack=10;}
        else if(path.kind==ForestNodeKind.Boss){path.enemyHP=140;path.enemyAttack=12;}
        if(ForestJourney.IsBattle(path))path.enemyHP=WithExtraHP(path.enemyHP);
    }
}
