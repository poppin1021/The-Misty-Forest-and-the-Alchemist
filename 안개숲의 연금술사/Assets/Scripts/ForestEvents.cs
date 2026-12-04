using System;
using System.Collections.Generic;
using System.Linq;

[Serializable]
public class ForestEventState
{
    public int version = 1, nodeId, roll, quantity;
    public string id, baseReward, additiveReward, result;
    public bool resolved, startsBattle;
}

public class ForestEventView
{
    public string title, description;
    public string[] choices;
}

// 이벤트의 내용과 임시 밸런스. 주사위는 장소 진입 때 저장해 불러와도 바뀌지 않는다.
public static class ForestEvents
{
    public static readonly string[] Ids = { "grove", "bag", "spring", "hollow", "wanderer", "altar", "tea" };
    static readonly string[] WeightedIds = { "grove", "grove", "grove", "bag", "bag", "spring", "spring", "hollow", "hollow", "wanderer", "wanderer", "altar", "tea" };
    public static bool IsEvent(ForestPath path) => path != null && (path.kind == ForestNodeKind.Event || path.kind == ForestNodeKind.Forage);
    static int Seed(int seed, int id) => unchecked(seed ^ id * 486187739 ^ 0x45b913);
    static void UpgradePath(ForestPath path, int seed)
    {
        if (!IsEvent(path)) return;
        if (path.kind == ForestNodeKind.Forage)
        {
            path.kind = ForestNodeKind.Event; path.eventId = "grove";
            path.title = "안개 속 군락지"; path.clue = "안개 아래에 재료가 자라고 있습니다.\n이벤트 · 안전 채집 또는 깊이 탐색";
        }
        if (string.IsNullOrEmpty(path.eventId)) path.eventId = WeightedIds[new Random(Seed(seed, path.id)).Next(WeightedIds.Length)];
    }
    public static void Upgrade(ForestRunData run)
    {
        if (run == null) return;
        foreach (var path in run.mapNodes ?? new ForestPath[0]) UpgradePath(path, run.seed);
        foreach (var path in run.paths ?? new ForestPath[0]) UpgradePath(path, run.seed);
        UpgradePath(run.activePath, run.seed);
        if (!run.eventVarietyReady && run.mapNodes != null && run.mapNodes.Length > 0)
        {
            var used = new HashSet<string>();
            foreach (var visit in run.visits ?? new ForestVisit[0])
            {
                var visited = Array.Find(run.mapNodes, p => p.id == visit.nodeId);
                string id = visit.eventId ?? visited?.eventId; if (!string.IsNullOrEmpty(id)) used.Add(id);
            }
            if (run.activePath != null && IsEvent(run.activePath)) used.Add(run.activePath.eventId);
            foreach (var p in run.mapNodes.Where(IsEvent).OrderBy(p => p.round).ThenBy(p => p.id))
            {
                if (p.round <= run.completedRounds || run.activePath?.id == p.id) continue;
                var candidates = WeightedIds.Where(id => !used.Contains(id)).ToArray();
                if (candidates.Length == 0) { used.Clear(); candidates = WeightedIds; }
                p.eventId = candidates[new Random(Seed(run.seed, p.id)).Next(candidates.Length)]; used.Add(p.eventId);
            }
            foreach (var p in run.paths ?? new ForestPath[0])
            { var match = Array.Find(run.mapNodes, n => n.id == p.id); if (match != null) p.eventId = match.eventId; }
            run.eventVarietyReady = true;
        }
    }
    public static ForestEventState Prepare(GameSaveData data)
    {
        var run = data?.forestRun;
        if (run == null || !IsEvent(run.activePath)) return null;
        UpgradePath(run.activePath, run.seed);
        if (!run.eventVarietyReady && run.mapNodes != null && run.mapNodes.Length > 0)
        {
            var used = new HashSet<string>();
            foreach (var visit in run.visits ?? new ForestVisit[0])
            {
                var visited = Array.Find(run.mapNodes, p => p.id == visit.nodeId);
                string id = visit.eventId ?? visited?.eventId; if (!string.IsNullOrEmpty(id)) used.Add(id);
            }
            if (run.activePath != null && IsEvent(run.activePath)) used.Add(run.activePath.eventId);
            foreach (var p in run.mapNodes.Where(IsEvent).OrderBy(p => p.round).ThenBy(p => p.id))
            {
                if (p.round <= run.completedRounds || run.activePath?.id == p.id) continue;
                var candidates = WeightedIds.Where(id => !used.Contains(id)).ToArray();
                if (candidates.Length == 0) { used.Clear(); candidates = WeightedIds; }
                p.eventId = candidates[new Random(Seed(run.seed, p.id)).Next(candidates.Length)]; used.Add(p.eventId);
            }
            foreach (var p in run.paths ?? new ForestPath[0])
            { var match = Array.Find(run.mapNodes, n => n.id == p.id); if (match != null) p.eventId = match.eventId; }
            run.eventVarietyReady = true;
        }
        if (run.eventState != null && run.eventState.nodeId == run.activePath.id) return run.eventState;
        var random = new Random(Seed(run.seed, run.activePath.id) ^ 0x137ab);
        var state = new ForestEventState {
            nodeId = run.activePath.id, id = run.activePath.eventId, roll = random.Next(100), quantity = 2 + random.Next(2),
            baseReward = IngredientCatalog.BaseIngredients[random.Next(IngredientCatalog.BaseIngredients.Length)],
            additiveReward = IngredientCatalog.Additives[random.Next(IngredientCatalog.Additives.Length)]
        };
        run.eventState = state; run.activePath.title = View(data).title;
        return state;
    }
    static ForestEventState State(GameSaveData d) => d?.forestRun?.eventState;
    static string Base(ForestEventState e) => IngredientCatalog.DisplayName(e.baseReward);
    static string Additive(ForestEventState e) => IngredientCatalog.DisplayName(e.additiveReward);
    public static ForestEventView View(GameSaveData d)
    {
        var e = State(d); if (e == null) { Prepare(d); e = State(d); }
        if (e == null) return new ForestEventView { title = "숲속의 흔적", description = "지나갈 수 있는 장소입니다.", choices = new string[0] };
        var view = new ForestEventView();
        switch (e.id)
        {
            case "grove":
                view.title = "안개 속 군락지";
                view.description = "덤불 사이에서 재료가 자라는 군락지를 발견했습니다.\n깊이 들어가면 더 많이 얻지만 가시에 찔릴 수 있습니다.\n채집 재료: " + Base(e);
                view.choices = new[] { "가까운 재료 채집\n" + Base(e) + " 1개", "깊이 들어가기\n재료 2~3개\n35% 확률로 체력 -5" }; break;
            case "bag":
                view.title = "버려진 연금술 가방";
                view.description = "나무뿌리 아래에 누군가의 가방이 남아 있습니다.\n겉주머니에는 코인이 보이지만 안쪽은 보랏빛 안개에 젖어 있습니다.";
                view.choices = new[] { "겉주머니만 확인\n16코인 획득", "안쪽까지 뒤지기\n40% 첨가제 / 40% 재료 2개\n20% 체력 -4" }; break;
            case "spring":
                view.title = "마기에 잠식된 샘";
                view.description = "맑은 물 사이로 보랏빛 기운이 번지고 있습니다.\n갑각잎으로 물을 걸러내면 안전하게 마실 수 있을 것 같습니다.";
                view.choices = new[] { "그대로 마시기\n70% 체력 +12\n30% 체력 -6", "갑각잎으로 거르기\n갑각잎 1개 소모\n체력 +10" }; break;
            case "hollow":
                view.title = "속삭이는 나무 구멍";
                view.description = "커다란 나무 구멍에서 바스락거리는 소리가 납니다.\n입구에는 재료가, 더 깊은 곳에는 무언가 반짝이는 것이 보입니다.";
                view.choices = new[] { "입구에서만 채집\n" + Base(e) + " 1개", "깊이 손 넣기\n40% 26코인 / 40% 첨가제\n20% 기습 전투" }; break;
            case "wanderer":
                view.title = "안개 속 떠돌이";
                view.description = "짐을 짊어진 떠돌이가 두 개의 꾸러미를 내밉니다.\n공개 재료: " + Base(e) + " 1개. 수수께끼 꾸러미는 보상 종류가 달라집니다.";
                view.choices = new[] { "공개 재료 구매\n12코인 소모\n" + Base(e) + " 1개", "수수께끼 꾸러미\n8코인 소모\n50% 재료 2개 / 50% 첨가제" }; break;
            case "tea":
                view.title = "숲속의 차 쉼터";
                view.description = "바람을 피할 수 있는 돌담 옆에 작은 주전자가 놓여 있습니다.\n가방의 재료 하나로 차를 끓여 마실 수 있습니다.\n재료마다 회복 또는 강화 효과가 다릅니다.";
                view.choices = new[] { "차 끓이기\n보유 재료 1개 선택" }; break;
            default:
                view.title = "오래된 연금술 제단";
                view.description = "무너진 돌기둥에 연금술 문양이 새겨져 있습니다.\n기본 재료를 바치면 " + Additive(e) + "를 얻거나, 코인을 바쳐 상처를 회복할 수 있습니다.";
                view.choices = new[] { "기본 재료 바치기\n가방의 첫 기본 재료 1개 소모\n" + Additive(e) + " 1개", "회복 기원\n10코인 소모\n체력 +12" }; break;
        }
        if (e.resolved) { view.description = TeaBrewing.CleanDescription(e.result); view.choices = new string[0]; }
        return view;
    }
    public static bool CanChoose(GameSaveData d, int choice)
    {
        var run = d?.forestRun; var e = State(d);
        if (run == null || run.phase != ForestPhase.Encounter || !IsEvent(run.activePath) || run.activePath.eventBattle || e == null || e.resolved || d.playerHP <= 0) return false;
        if (choice == -1) return true;
        if (choice < 0 || choice > 1) return false;
        switch (e.id)
        {
            case "tea": return choice == 0 && TeaBrewing.CanAny(d);
            case "grove": return choice == 0 || d.playerHP > 5;
            case "bag": return choice == 0 || d.playerHP > 4;
            case "spring": return choice == 0 ? d.playerHP > 6 : d.playerHP < d.playerMaxHP && Has(d, "갑각잎");
            case "wanderer": return d.coins >= (choice == 0 ? 12 : 8);
            case "altar": return choice == 0 ? (d.bagTokens ?? new string[0]).Any(IngredientCatalog.IsBase) : d.coins >= 10 && d.playerHP < d.playerMaxHP;
            default: return true;
        }
    }
    static bool Has(GameSaveData d, string name) => (d.bagTokens ?? new string[0]).Any(x => IngredientCatalog.Normalize(x) == name);
    static void Add(GameSaveData d, string name, int count = 1)
    { var list = new List<string>(d.bagTokens ?? new string[0]); for (int i = 0; i < count; i++) list.Add(IngredientCatalog.Normalize(name)); d.bagTokens = list.ToArray(); }
    static void Remove(GameSaveData d, string name)
    { var list = new List<string>(d.bagTokens ?? new string[0]); int i = list.FindIndex(x => IngredientCatalog.Normalize(x) == name); if (i >= 0) list.RemoveAt(i); d.bagTokens = list.ToArray(); }
    static int Heal(GameSaveData d, int amount)
    { int before = d.playerHP; d.playerHP = Math.Min(d.playerMaxHP, d.playerHP + amount); return d.playerHP - before; }
    public static bool Resolve(GameSaveData d, int choice)
    {
        Prepare(d); if (!CanChoose(d, choice)) return false;
        var e = State(d); if (e.id == "tea" && choice != -1) return false; string result;
        if (choice == -1) result = "무리하지 않고 장소를 떠났습니다.";
        else switch (e.id)
        {
            case "grove":
                int count = choice == 0 ? 1 : e.quantity; Add(d, e.baseReward, count);
                result = Base(e) + " " + count + "개를 채집했습니다.";
                if (choice == 1 && e.roll < 35) { d.playerHP -= 5; result += "\n가시에 찔려 체력 5를 잃었습니다."; } break;
            case "bag":
                if (choice == 0) { d.coins += 16; result = "겉주머니에서 16코인을 챙겼습니다."; }
                else if (e.roll < 40) { Add(d, e.additiveReward); result = "가방 안쪽에서 " + Additive(e) + " 1개를 발견했습니다."; }
                else if (e.roll < 80) { Add(d, e.baseReward, 2); result = "가방 안쪽에서 " + Base(e) + " 2개를 발견했습니다."; }
                else { d.playerHP -= 4; result = "새어 나온 마기에 닿아 체력 4를 잃었습니다.\n챙길 만한 물건은 없었습니다."; } break;
            case "spring":
                if (choice == 1) { Remove(d, "갑각잎"); result = "갑각잎 1개를 사용해 물을 걸렀습니다.\n체력을 " + Heal(d, 10) + " 회복했습니다."; }
                else if (e.roll < 70) result = "맑은 물을 마셔 체력을 " + Heal(d, 12) + " 회복했습니다.";
                else { d.playerHP -= 6; result = "물에 섞인 마기로 체력 6을 잃었습니다."; } break;
            case "hollow":
                if (choice == 0) { Add(d, e.baseReward); result = "입구에서 " + Base(e) + " 1개를 챙겼습니다."; }
                else if (e.roll < 40) { d.coins += 26; result = "구멍 안에서 26코인이 든 주머니를 발견했습니다."; }
                else if (e.roll < 80) { Add(d, e.additiveReward); result = "구멍 안에서 " + Additive(e) + " 1개를 발견했습니다."; }
                else { e.startsBattle = true; result = "안개에 잠식된 짐승이 나무 뒤에서 튀어나왔습니다!\n다음 버튼을 누르면 기습 전투가 시작됩니다."; } break;
            case "wanderer":
                d.coins -= choice == 0 ? 12 : 8;
                if (choice == 0 || e.roll < 50) { int n = choice == 0 ? 1 : 2; Add(d, e.baseReward, n); result = Base(e) + " " + n + "개를 구매했습니다."; }
                else { Add(d, e.additiveReward); result = "꾸러미 안에서 " + Additive(e) + " 1개를 발견했습니다."; } break;
            default:
                if (choice == 0)
                {
                    string item = (d.bagTokens ?? new string[0]).First(IngredientCatalog.IsBase); Remove(d, IngredientCatalog.Normalize(item)); Add(d, e.additiveReward);
                    result = IngredientCatalog.DisplayName(item) + " 1개를 바치고 " + Additive(e) + " 1개를 얻었습니다.";
                }
                else { d.coins -= 10; result = "10코인을 바쳐 체력을 " + Heal(d, 12) + " 회복했습니다."; } break;
        }
        e.result = result; e.resolved = true; return true;
    }
}
