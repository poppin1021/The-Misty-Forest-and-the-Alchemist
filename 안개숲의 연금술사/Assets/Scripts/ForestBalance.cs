using System;

public static class ForestBalance
{
    private const int TigerHP = 200;
    private const int PreviousTigerHP = 175;
    public static int WithExtraHP(int hp)=>Math.Max(1,(hp*125+99)/100);
    public static int CoinReward(ForestPath path) => path.kind == ForestNodeKind.Boss ? 90
        : path.kind == ForestNodeKind.Elite ? 60 : path.round == 1 ? 60 : 24 + path.round * 3;
    public static void Apply(ForestPath path,RunDifficulty mode=RunDifficulty.Hard)
    {
        if(path.kind==ForestNodeKind.Battle)
        {path.enemyHP=30+path.round*5+(path.id%10)*2;path.enemyAttack=9+path.round/2;}
        else if(path.kind==ForestNodeKind.Elite){path.enemyHP=82;path.enemyAttack=12;}
        else if(path.kind==ForestNodeKind.Boss){path.enemyHP=140;path.enemyAttack=14;}
        if(ForestJourney.IsBattle(path))
        {
            path.enemyHP=mode==RunDifficulty.Hard&&path.enemyId=="tiger"
                ? TigerHP : DifficultyRules.EnemyHP(WithExtraHP(path.enemyHP),mode);
            if(mode==RunDifficulty.Normal&&ForestEnemyCatalog.Resolve(path,0)=="bear")
                path.enemyHP=Math.Max(1,(path.enemyHP*90+99)/100);
            path.coinReward=CoinReward(path);
        }
    }

    public static void UpdateSavedTigerHealth(GameSaveData data, ForestPath path)
    {
        if (path.enemyId != "tiger") return;
        if (path.enemyHP == PreviousTigerHP) path.enemyHP = TigerHP;
        if (!data.hasBattleState || data.enemyMaxHP != PreviousTigerHP) return;
        data.enemyMaxHP = TigerHP;
        if (data.enemyHP > 0) data.enemyHP += TigerHP - PreviousTigerHP;
    }
}
