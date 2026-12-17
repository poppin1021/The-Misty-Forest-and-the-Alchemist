using System;

// 적 종류 선택은 저장된 탐험 시드와 장소 ID만 사용하므로 이어하기에도 같다.
public static class ForestEnemyCatalog
{
    public static readonly string[] NormalIds = { "boar", "roe", "fox" };
    public static string Resolve(ForestPath path, int seed)
    {
        if (path == null) return "boar";
        if (!string.IsNullOrEmpty(path.enemyId)) return ActiveId(path.enemyId);
        if (path.kind == ForestNodeKind.Boss) return "stag";
        if (path.kind == ForestNodeKind.Elite) return "bear";
        return NormalIds[new Random(unchecked(seed ^ path.id * 486187739)).Next(NormalIds.Length)];
    }
    public static void Assign(ForestPath path, int seed)
    { if (ForestJourney.IsBattle(path)) path.enemyId = Resolve(path, seed); }

    public static void AssignForEntry(ForestPath path, ForestRunData run)
    {
        if (!ForestJourney.IsBattle(path)) return;
        if (DifficultyRules.ModeOf(run) == RunDifficulty.Hard)
        {
            if (path.kind == ForestNodeKind.Boss)
            {
                path.enemyId = "tiger";
                return;
            }
            if (path.kind == ForestNodeKind.Elite)
            {
                int seed = unchecked(run.seed ^ (path.id * 486187739) ^ 0x4D3B2A1F);
                path.enemyId = new Random(seed).Next(2) == 0 ? "bear" : "stag";
                return;
            }
        }
        Assign(path, run.seed);
    }
    // 이전 저장과 직접 지정된 미리보기에서도 제외한 종이 다시 나오지 않게 한다.
    public static string ActiveId(string id)
    {
        if (id == "wolf") return "roe";
        if (id == "owl") return "fox";
        return id;
    }
    public static string Name(string id)
    {
        switch (ActiveId(id))
        {
            case "roe": return "마기에 잠식된 노루";
            case "fox": return "마기에 잠식된 붉은 여우";
            case "bear": return "마기에 잠식된 이끼 큰곰";
            case "stag": return "안개뿔 사슴";
            case "tiger": return "마기에 잠식된 호랑이";
            default: return "마기에 잠식된 멧돼지";
        }
    }
}
