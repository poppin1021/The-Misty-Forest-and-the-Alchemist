using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

public enum ForestNodeKind { Battle, Elite, Forage, Event, Merchant, Rest, Boss }
public enum ForestPhase { Paths, Encounter, Reward, Cleared }

[Serializable]
public class ForestPath
{
    public int id;
    public int round;
    public ForestNodeKind kind;
    public string title;
    public string clue;
    public string terrain;
    public string ingredient;
    public int enemyHP;
    public int enemyAttack;
    public int coinReward;
    public string enemyId;
    public string eventId;
    public bool eventBattle;
    public bool guaranteedMerchant;
    public float mapY = .5f;
    public int[] nextNodeIds = new int[0];
}

[Serializable]
public class ForestVisit
{
    public int nodeId;
    public int round;
    public string title;
    public ForestNodeKind kind;
    public string outcome;
    public string eventId;
}

[Serializable]
public class ForestRunData
{
    public bool initialized;
    public int version = 1;
    public int seed;
    public int totalRounds;
    public ForestPath[] mapNodes;
    public int completedRounds;
    public ForestPhase phase;
    public ForestPath[] paths;
    public ForestPath activePath;
    public ForestVisit[] visits = new ForestVisit[0];
    public int battleEntryHP;
    public string[] offers;
    public bool[] bought;
    public ForestEventState eventState;
    public string[] relics = new string[0];
    public RunGrowth growth = new RunGrowth();
    public RunStatistics statistics = new RunStatistics();
    public bool relicReward, siteResolved, eventVarietyReady;
    public string siteResult;
    public int lastVictoryHeal;
    public int shopStockVersion;
    public int catalystShopVersion;
    public string[] catalysts = new string[0], equippedCatalysts = new string[0];
    public int catalystEquipmentVersion;
    public bool firstCatalystRewardOffered, catalystBonusPending, catalystReward;
    public RunDifficulty difficulty;
    public int difficultyVersion;
}

// 실행 중의 화면과 저장된 진행이 같은 규칙을 사용한다. 수치 변경은 여기서 한다.
public static class ForestJourney
{
    public const string Scene = "Exploration";
    public const string BattleScene = "BattleTest";
    public const int Rounds = 10;
    public static int RoundsFor(ForestRunData run) => run == null ? Rounds : run.totalRounds > 0 ? run.totalRounds : run.version >= 4 ? Rounds : run.version >= 2 ? 8 : 7;
    public const int RestPercent = 30;
    public static bool HasRun(GameSaveData d) => d?.forestRun != null && d.forestRun.initialized;
    public static bool IsBattle(ForestPath p) => p != null && p.round > 0 &&
        (p.eventBattle || p.kind == ForestNodeKind.Battle || p.kind == ForestNodeKind.Elite || p.kind == ForestNodeKind.Boss);
    public static bool IsActiveBattle(GameSaveData d) => HasRun(d) &&
        d.forestRun.phase == ForestPhase.Encounter && IsBattle(d.forestRun.activePath);
    public static GameSaveData Copy(GameSaveData d) => JsonUtility.FromJson<GameSaveData>(JsonUtility.ToJson(d));

    public static void Start(GameSaveData d, int seed)
    {
        DifficultyRules.SetNew(d,DifficultyRules.ModeOf(d));
        d.forestRun = new ForestRunData { initialized = true, version = 5, totalRounds = Rounds, seed = seed, phase = ForestPhase.Paths, difficulty=d.difficulty,difficultyVersion=1 };
        d.forestRun.paths = MakePaths(d.forestRun);
        d.sceneName = Scene;
        ClearCombat(d);
    }

    // 옛 전투 저장을 첫 구간의 진행 중 전투로 연결한다. 기존 손패·체력은 유지한다.
    public static void AttachLegacyBattle(GameSaveData d)
    {
        if (d == null || HasRun(d)) return;
        string scene = d.sceneName;
        bool state = d.hasBattleState;
        d.forestRun = new ForestRunData { initialized = true, seed = Guid.NewGuid().GetHashCode(), phase = ForestPhase.Encounter, difficulty=DifficultyRules.ModeOf(d),difficultyVersion=1 };
        d.forestRun.paths = MakePaths(d.forestRun);
        d.forestRun.activePath = d.forestRun.paths[0];
        d.forestRun.battleEntryHP = Math.Max(1, d.playerHP);
        d.sceneName = scene;
        d.hasBattleState = state;
    }

    public static void CopyContext(GameSaveData source, GameSaveData target)
    {
        if (source == null) return;
        target.difficulty=DifficultyRules.ModeOf(source);target.difficultyVersion=1;
        target.forestRun = !HasRun(source) ? null
            : JsonUtility.FromJson<ForestRunData>(JsonUtility.ToJson(source.forestRun));
    }

    public static ForestPath[] MakePaths(ForestRunData run) => ForestRouteGraph.Available(run);

    public static ForestPath[] MakeLegacyPaths(ForestRunData run)
    {
        int round = run.completedRounds + 1;
        if (round > 7) return new ForestPath[0];
        var random = new System.Random(unchecked(run.seed ^ (round * 73856093)));
        ForestNodeKind[] kinds;
        switch (round)
        {
            case 1: case 3: kinds = new[] { ForestNodeKind.Battle, ForestNodeKind.Battle }; break;
            case 2: kinds = new[] { ForestNodeKind.Event, ForestNodeKind.Event }; break;
            case 4: kinds = new[] { ForestNodeKind.Battle, ForestNodeKind.Elite }; break;
            case 5: kinds = new[] { ForestNodeKind.Merchant, ForestNodeKind.Event, ForestNodeKind.Event }; break;
            case 6: kinds = new[] { ForestNodeKind.Rest }; break;
            default: kinds = new[] { ForestNodeKind.Boss }; break;
        }
        var result = new ForestPath[kinds.Length];
        int previous = run.visits == null ? 0 : run.visits.Length;
        for (int i = 0; i < result.Length; i++)
        {
            int terrain = (random.Next(3) + i + previous) % 3;
            string[] terrains = { "덤불길", "개울길", "폐허길" };
            string[] ingredients = { "홍등열매", "새살꽃", "갑각잎" };
            var p = new ForestPath {
                id = round * 10 + i, round = round, kind = kinds[i], terrain = terrains[terrain],
                ingredient = ingredients[terrain], enemyHP = 24 + round * 4 + i * 3,
                enemyAttack = 5 + round, coinReward = 10 + round * 2
            };
            DescribePath(p, i);
            ForestEnemyCatalog.AssignForEntry(p, run);
            result[i] = p;
        }
        // 장소가 저장되기 전 한 번만 순서를 정한다. 불러올 때는 저장된 배열을 사용한다.
        for (int i = result.Length - 1; i > 0; i--)
        { int j = random.Next(i + 1); ForestPath tmp = result[i]; result[i] = result[j]; result[j] = tmp; }
        return result;
    }

    public static void DescribePath(ForestPath p, int i)
    {
        switch (p.kind)
            {
                case ForestNodeKind.Battle:
                    p.title = i == 0 ? "나뭇가지가 꺾인 길" : "발자국이 이어지는 길";
                    p.clue = "짐승의 기척이 들립니다.\n일반 전투 · 코인과 재료 보상"; break;
                case ForestNodeKind.Elite:
                    p.title = "거대한 발자국"; p.clue = "나무껍질이 깊게 패여 있습니다.\n정예 전투 · 코인과 유물 선택 보상";
                    p.enemyHP = 72; p.enemyAttack = 9; p.coinReward = 28; break;
                case ForestNodeKind.Forage:
                    p.title = "약초 향기가 나는 공터"; p.clue = "안개 아래에 식물이 자라고 있습니다.\n채집 · 재료 하나 선택"; break;
                case ForestNodeKind.Event:
                    p.title = "안개 속 흔적"; p.clue = "안개 너머에 무언가 남아 있습니다.\n이벤트 · 채집, 발견, 거래와 뜻밖의 사건"; break;
                case ForestNodeKind.Merchant:
                    p.title = "나무 사이의 등불"; p.clue = "숲길 옆에 작은 수레가 서 있습니다.\n수집상의 야영지 · 재료와 유물 거래"; break;
                case ForestNodeKind.Rest:
                    p.title = "버려진 야영지"; p.clue = "불씨가 남아 있는 안전한 장소입니다.\n휴식 · 회복, 재료 보충 또는 차 끓이기"; break;
                case ForestNodeKind.Boss:
                    p.title = "안개에 잠긴 돌문"; p.clue = "문 너머에서 거친 숨소리가 들립니다.\n보스 전투 · 첫 구역의 마지막 장소";
                    p.enemyHP = 120; p.enemyAttack = 10; p.coinReward = 40; break;
            }
    }

    public static bool ChoosePath(GameSaveData d, int pathId)
    {
        ForestRunData r = d?.forestRun;
        if (r == null || r.phase != ForestPhase.Paths || r.completedRounds >= RoundsFor(r)) return false;
        if (!ForestRouteGraph.CanChoose(r, pathId)) return false;
        ForestPath p = Array.Find(r.mapNodes, x => x != null && x.id == pathId);
        if (p == null) return false;
        // 새로 입장하는 전투에 최신 적 배정과 수치를 적용한다.
        ForestEnemyCatalog.AssignForEntry(p, r);
        if (IsBattle(p)) ForestBalance.Apply(p,DifficultyRules.ModeOf(r));
        r.activePath = p; r.phase = ForestPhase.Encounter; r.battleEntryHP = d.playerHP;
        r.offers = MakeOffers(r); r.bought = new bool[r.offers.Length];
        if (p.kind == ForestNodeKind.Merchant) ForestMerchant.Prepare(d);
        r.eventState = null; r.siteResolved = false; r.siteResult = null; r.relicReward = false;
        if (ForestEvents.IsEvent(p)) ForestEvents.Prepare(d);
        d.sceneName = IsBattle(p) ? BattleScene : Scene;
        ClearCombat(d);
        if (IsBattle(p))
        { d.battleNumber = p.round; d.enemyHP = d.enemyMaxHP = p.enemyHP; d.enemyAttackDamage = p.enemyAttack; }
        return true;
    }

    private static string[] MakeOffers(ForestRunData r)
    {
        var random = new System.Random(unchecked(r.seed + r.activePath.id * 19349663));
        string first = IngredientCatalog.Normalize(r.activePath.ingredient);
        if (!IngredientCatalog.IsBase(first)) first = "홍등열매";
        var others = Array.FindAll(IngredientCatalog.BaseIngredients, item => item != first);
        string second = others[random.Next(others.Length)];
        var remaining = Array.FindAll(IngredientCatalog.Additives, item => item != first && item != second);
        string additive = remaining[random.Next(remaining.Length)];
        return new[] { first, second, additive };
    }

    // 저장된 중복 후보만 수정하고 정상적인 보상은 유지한다.
    public static void EnsureMaterialRewards(ForestRunData run)
    {
        if(run==null||run.phase!=ForestPhase.Reward||run.activePath==null||run.relicReward||run.catalystReward)return;
        var seen=new HashSet<string>();bool valid=run.offers!=null&&run.offers.Length==3;
        if(valid)foreach(string item in run.offers)
            if(!IngredientCatalog.IsIngredient(item)||!seen.Add(IngredientCatalog.Normalize(item))){valid=false;break;}
        if(!valid)run.offers=MakeOffers(run);
    }

    public static bool CompleteBattle(GameSaveData d, int hp)
    {
        if (!IsActiveBattle(d) || hp <= 0) return false;
        ForestRunData r = d.forestRun;
        d.playerHP = Math.Min(d.playerMaxHP, hp);
        int beforeRecovery = d.playerHP;
        if (RelicCatalog.Has(r,"herbal_cup")) d.playerHP = Math.Min(d.playerMaxHP, d.playerHP + 6);
        r.lastVictoryHeal = d.playerHP - beforeRecovery;
        r.activePath.coinReward = ForestBalance.CoinReward(r.activePath);
        d.coins = Math.Max(0, d.coins) + r.activePath.coinReward + (RelicCatalog.Has(r,"merchant_seal") ? 6 : 0);
        if (r.statistics == null) r.statistics = new RunStatistics();
        r.statistics.battlesWon++; if (r.activePath.kind == ForestNodeKind.Elite) r.statistics.eliteWins++;
        d.sceneName = Scene; ClearCombat(d);
        if (r.activePath.kind == ForestNodeKind.Boss)
        {
            string id = ForestEnemyCatalog.Resolve(r.activePath, r.seed);
            string name = id == "stag" ? "마기에 잠식된 안개뿔 사슴" : ForestEnemyCatalog.Name(id);
            Finish(d, name + "을 물리쳤습니다.");
            return true;
        }
        CatalystCatalog.PrepareBonus(r);
        r.phase = ForestPhase.Reward;
        r.offers = MakeOffers(r);
        if(CatalystCatalog.ShowBonus(r))return true;
        if (r.activePath.kind == ForestNodeKind.Elite)
        {
            r.relicReward = true;
            r.offers = RelicCatalog.Offers(r);
        }
        return true;
    }

    public static bool ClaimReward(GameSaveData d, int index,string replaceCatalyst=null)
    {
        ForestRunData r = d?.forestRun;
        if (r == null || r.phase != ForestPhase.Reward) return false;
        RelicCatalog.EnsureReward(r);EnsureMaterialRewards(r);
        if (index < -1 || (index >= 0 && (r.offers == null || index >= r.offers.Length))) return false;
        if (r.catalystReward)
        {
            string result="촉매제를 받지 않고 이동";
            if(index>=0){string id=r.offers[index];if(!CatalystCatalog.Gain(d,id,replaceCatalyst))return false;result=CatalystCatalog.Find(id).name+" 획득";}
            Finish(d,result);return true;
        }
        string outcome = r.relicReward ? "유물을 받지 않고 이동" : "재료를 받지 않고 이동";
        if (index >= 0)
        {
            if (index >= r.offers.Length) return false;
            if (r.relicReward)
            {
                if (!RelicCatalog.Gain(d, r.offers[index])) return false;
                outcome = RelicCatalog.Find(r.offers[index]).name + " 유물 획득";
            }
            else { int count = RewardAmount(r.offers[index]); for(int n=0;n<count;n++) Add(d, r.offers[index]); outcome = IngredientCatalog.DisplayName(r.offers[index]) + " " + count + "개 획득"; }
        }
        Finish(d, outcome); return true;
    }

    public static int RewardAmount(string ingredient) => 1;

    public static int Price(int index) => index == 2 ? 18 : 12;
    public static bool Buy(GameSaveData d, int index,string replaceCatalyst=null)
    {
        ForestMerchant.Prepare(d);
        ForestRunData r = d?.forestRun;
        if (r == null || r.phase != ForestPhase.Encounter || r.activePath?.kind != ForestNodeKind.Merchant
            || r.offers == null || r.bought == null || index < 0 || index >= r.offers.Length || index >= r.bought.Length
            || r.bought[index]) return false;
        int cost = ForestMerchant.Price(d, index);
        if (d.coins < cost) return false;
        if (CatalystCatalog.Find(r.offers[index])!=null) { if(!CatalystCatalog.Gain(d,r.offers[index],replaceCatalyst))return false; }
        else if (index >= 3) { if (!RelicCatalog.Gain(d, r.offers[index])) return false; }
        else Add(d, r.offers[index]);
        d.coins -= cost; r.bought[index] = true; return true;
    }

    public static bool ResolveSite(GameSaveData d, int choice)
    {
        ForestRunData r = d?.forestRun;
        if (r == null || r.phase != ForestPhase.Encounter || r.activePath == null || IsBattle(r.activePath)) return false;
        if (r.activePath.kind == ForestNodeKind.Rest && r.siteResolved)
        { if (choice != -1) return false; Finish(d, r.siteResult); return true; }
        if (ForestEvents.IsEvent(r.activePath))
        {
            var e = ForestEvents.Prepare(d);
            if (!e.resolved) return ForestEvents.Resolve(d, choice);
            if (choice != -1) return false;
            if (e.startsBattle)
            {
                var p = r.activePath; p.eventBattle = true;
                p.enemyHP = DifficultyRules.EnemyHP(ForestBalance.WithExtraHP(30 + p.round * 4),DifficultyRules.ModeOf(r)); p.enemyAttack = 9 + p.round / 2; p.coinReward = ForestBalance.CoinReward(p);
                ForestEnemyCatalog.Assign(p, r.seed); r.battleEntryHP = d.playerHP;
                ClearCombat(d); d.battleNumber = p.round;
                d.enemyHP = d.enemyMaxHP = p.enemyHP; d.enemyAttackDamage = p.enemyAttack;
                d.sceneName = BattleScene; return true;
            }
            Finish(d, e.result); return true;
        }
        string outcome;
        switch (r.activePath.kind)
        {
            case ForestNodeKind.Rest:
                if (choice == 0)
                { int before = d.playerHP; d.playerHP = Math.Min(d.playerMaxHP, d.playerHP + RestAmount(d)); outcome = "야영지에서 체력 " + (d.playerHP - before) + " 회복"; }
                else if (choice == 1) { var random=new System.Random(unchecked(r.seed^r.activePath.id*73856093^0x3471));string ingredient=IngredientCatalog.AllIngredients[random.Next(IngredientCatalog.Count)];Add(d,ingredient);outcome="야영지에서 "+IngredientCatalog.DisplayName(ingredient)+" 1개를 얻었습니다."; }
                else return false;
                break;
            case ForestNodeKind.Merchant:
                if (choice != -1) return false; outcome = "수집상의 수레를 떠남"; break;
            default: return false;
        }
        Finish(d, outcome); return true;
    }

    public static int RestAmount(GameSaveData d) => Math.Max(1, (int)Math.Ceiling(d.playerMaxHP * RestPercent / 100f)) + (RelicCatalog.Has(d.forestRun,"camp_twig") ? 6 : 0);
    private static void Add(GameSaveData d, string name)
    { var items = new List<string>(d.bagTokens ?? new string[0]); items.Add(IngredientCatalog.Normalize(name)); d.bagTokens = items.ToArray(); }

    private static void Finish(GameSaveData d, string outcome)
    {
        ForestRunData r = d.forestRun;
        if(r.catalystReward&&!string.IsNullOrEmpty(r.siteResult))outcome=r.siteResult+" · "+outcome;
        r.catalystReward=r.catalystBonusPending=false;
        if (r.activePath.eventBattle && r.eventState != null) outcome = "나무 구멍에서 기습 전투 발생 · 승리\n" + outcome;
        var visits = new List<ForestVisit>(r.visits ?? new ForestVisit[0]);
        visits.Add(new ForestVisit { nodeId = r.activePath.id, round = r.activePath.round, title = r.activePath.title, kind = r.activePath.kind, outcome = outcome, eventId = r.activePath.eventId });
        r.visits = visits.ToArray(); r.completedRounds++;
        r.phase = r.completedRounds >= RoundsFor(r) ? ForestPhase.Cleared : ForestPhase.Paths;
        r.activePath = null; r.offers = null; r.bought = null; r.eventState = null; r.relicReward = false; r.siteResolved = false; r.siteResult = null;
        r.paths = MakePaths(r); d.sceneName = Scene; ClearCombat(d);
    }

    private static void ClearCombat(GameSaveData d)
    {
        d.combatState = null;
        d.hasBattleState = false; d.turnNumber = 1; d.hasDrawn = false; d.playerArmor = 0;
        d.enemyWeakTurns = d.enemyVulnerableTurns = d.enemyPoisonStacks = d.enemyBurnStacks = 0;
        d.hasAfterheat = false; d.remainingTokens = d.handTokens = d.cauldronTokens = new string[0];
        d.delayedPotions = new PotionData[0];
    }

    public static int AttackDamage(ForestPath p, int turn, int normalDamage,RunDifficulty mode=RunDifficulty.Hard)
    { return DifficultyRules.ApplyDamage(EnemyPatterns.Build(ForestEnemyCatalog.Resolve(p, 0), turn, normalDamage),mode).Total; }
    public static string EnemyName(ForestPath p) => ForestEnemyCatalog.Name(ForestEnemyCatalog.Resolve(p, GameSession.CurrentSave?.forestRun?.seed ?? 0));
    public static string KindName(ForestNodeKind kind)
    {
        switch (kind) { case ForestNodeKind.Battle:return "일반 전투"; case ForestNodeKind.Elite:return "정예 전투";
            case ForestNodeKind.Forage:return "이벤트"; case ForestNodeKind.Event:return "이벤트";
            case ForestNodeKind.Merchant:return "상인"; case ForestNodeKind.Rest:return "휴식"; default:return "보스 전투"; }
    }
    public static string Journal(ForestRunData run, bool compact = false)
    {
        if (run == null || !run.initialized) return "현재 위치\n안개숲 · 숲 입구";
        var text = new StringBuilder("안개숲 · 탐험 기록\n");
        text.AppendLine("완료한 장소 " + run.completedRounds + " / " + RoundsFor(run));
        ForestVisit[] visits = run.visits ?? new ForestVisit[0];
        int first = compact ? Math.Max(0, visits.Length - 3) : 0;
        for (int i = first; i < visits.Length; i++)
        { var v = visits[i]; text.AppendLine("\n" + v.round + ". " + v.title + " (" + KindName(v.kind) + ")\n" + TeaBrewing.CleanDescription(v.outcome)); }
        if (first > 0) text.AppendLine("\n이전 기록은 탐험 화면에서 확인할 수 있습니다.");
        if ((run.phase == ForestPhase.Encounter || run.phase == ForestPhase.Reward) && run.activePath != null)
            text.AppendLine("\n현재 장소: " + run.activePath.title);
        if (run.phase == ForestPhase.Paths) text.Append("\n다음 길은 탐험 화면에서 선택합니다.");
        return text.ToString();
    }

    // 복사본을 먼저 저장한 뒤 세션을 교체하므로 실패한 선택은 현재 상태를 바꾸지 않는다.
    public static bool Commit(GameSaveData next, out string message)
    {
        int slot = GameSession.SlotNumber;
        if (slot >= 1 && slot <= 3 && !SaveSystem.Save(slot, next))
        { message = "진행을 저장하지 못했습니다. 다시 시도해주세요."; return false; }
        GameSession.SelectSave(slot, next); if(slot>=1&&slot<=3)DifficultyProgress.RecordClear(next); message = "진행을 저장했습니다."; return true;
    }
}
