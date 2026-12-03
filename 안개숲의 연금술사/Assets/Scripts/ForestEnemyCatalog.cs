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
            case "roe": return "마기에 잠식된 숲노루";
            case "fox": return "마기에 잠식된 붉은 여우";
            case "bear": return "마기에 잠식된 이끼 큰곰";
            case "stag": return "안개뿔 사슴";
            default: return "마기에 잠식된 멧돼지";
        }
    }
}
