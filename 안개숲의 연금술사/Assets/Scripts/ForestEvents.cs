using System;
using System.Collections.Generic;
using System.Linq;

[Serializable]
public class ForestEventState
{
    public int version = 1, nodeId, roll, quantity;
    public string id, baseReward, additiveReward, result;
    public bool resolved, startsBattle;
    public bool rewardsReady;
    public string[] materialRewards;
    public string chosenRelic;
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
        if (run.eventState != null && run.eventState.nodeId == run.activePath.id) {EnsureOutcomes(data,run.eventState);return run.eventState;}
        var random = new Random(Seed(run.seed, run.activePath.id) ^ 0x137ab);
        var state = new ForestEventState {
            nodeId = run.activePath.id, id = run.activePath.eventId, roll = random.Next(100), quantity = 2 + random.Next(2),
            baseReward = IngredientCatalog.BaseIngredients[random.Next(IngredientCatalog.BaseIngredients.Length)],
            additiveReward = IngredientCatalog.Additives[random.Next(IngredientCatalog.Additives.Length)]
        };
        run.eventState = state;EnsureOutcomes(data,state);run.activePath.title = View(data).title;
        return state;
    }
    static ForestEventState State(GameSaveData d) => d?.forestRun?.eventState;
    static void EnsureOutcomes(GameSaveData d,ForestEventState e)
    {
        if(e==null||e.resolved||e.rewardsReady)return;
        var random=new Random(Seed(d.forestRun.seed,e.nodeId)^0x55101);
        e.materialRewards=new[]{IngredientCatalog.AllIngredients[random.Next(IngredientCatalog.Count)],IngredientCatalog.AllIngredients[random.Next(IngredientCatalog.Count)]};
        var relics=RelicCatalog.All.Where(x=>!RelicCatalog.Has(d.forestRun,x.id)).Select(x=>x.id).ToArray();
        e.chosenRelic=relics.Length==0?null:relics[random.Next(relics.Length)];e.rewardsReady=true;
    }
    public static string BundleDescription(bool purple)=>purple
        ?"35% 코인 35개 / 30% 재료 2개 / 15% 미보유 유물 1개 / 20% 체력 10 소모"
        :"50% 코인 10개 / 30% 재료 1개 / 20% 체력 6 회복";
    public static ForestEventView View(GameSaveData d)
    {
        var e=State(d);if(e==null){Prepare(d);e=State(d);}
        if(e==null)return new ForestEventView{title="숲속의 흔적",description="지나갈 수 있는 장소입니다.",choices=Array.Empty<string>()};
        EnsureOutcomes(d,e);
        string title;
        switch(e.id){case "grove":title="안개 속 군락지";break;case "bag":title="버려진 연금술 가방";break;case "spring":title="마기에 잠식된 샘";break;case "hollow":title="속삭이는 나무 구멍";break;case "wanderer":title="안개 속 떠돌이";break;case "tea":title="숲속의 차 쉼터";break;default:title="오래된 연금술 제단";break;}
        var v=new ForestEventView{title=title,description=ReviewedGameText.Get("EVT-"+e.id),choices=Array.Empty<string>()};
        switch(e.id){
            case "grove":v.choices=new[]{"가까운 재료 채집\n무작위 재료 1개 획득","깊이 들어가기\n무작위 재료 2개 획득\n35% 확률로 체력 5 소모"};break;
            case "bag":v.choices=new[]{"겉주머니 확인\n코인 15개 획득","안까지 확인\n체력 5 소모\n코인 15개와 재료 1개 획득"};break;
            case "spring":v.choices=new[]{"그대로 마시기\n70% 체력 10 회복\n30% 체력 6 소모","갑각잎으로 걸러 마시기\n갑각잎 1개 소모\n체력 15 회복"};break;
            case "hollow":v.choices=new[]{"둘러보기\n40% 재료 / 40% 아무 일 없음\n20% 기습 전투","지나가기\n아무 일도 일어나지 않습니다."};break;
            case "wanderer":v.description+="\n노란색: "+BundleDescription(false)+"\n보라색: "+BundleDescription(true);if(string.IsNullOrEmpty(e.chosenRelic))v.description+="\n미보유 유물이 없으면 코인 45개를 받습니다.";v.choices=new[]{"노란색 꾸러미\n소량의 무작위 보상","보라색 꾸러미\n큰 무작위 보상\n20% 확률로 체력 10 소모"};break;
            case "tea":v.choices=new[]{"차 끓이기\n보유 재료 1개 선택"};break;
            default:v.choices=new[]{"재료 바치기\n보유 재료와 보상 직접 확인","유물 연성\n50% 무작위 미보유 유물 1개\n50% 체력 10 소모"};break;
        }
        if(e.resolved){v.description=TeaBrewing.CleanDescription(e.result);v.choices=Array.Empty<string>();}
        return v;
    }
    public static bool CanChoose(GameSaveData d,int choice)
    {
        var r=d?.forestRun;var e=State(d);
        if(r==null||r.phase!=ForestPhase.Encounter||!IsEvent(r.activePath)||r.activePath.eventBattle||e==null||e.resolved||d.playerHP<=0)return false;
        if(choice==-1)return true;if(choice<0||choice>1)return false;
        switch(e.id){
            case "tea":return choice==0&&TeaBrewing.CanAny(d);
            case "grove":return choice==0||d.playerHP>5;
            case "bag":return choice==0||d.playerHP>5;
            case "spring":return choice==0?d.playerHP>6:d.playerHP<d.playerMaxHP&&Has(d,"갑각잎");
            case "wanderer":return choice==0||d.playerHP>10;
            case "altar":return choice==0?AltarOfferings.CanAny(d):d.playerHP>10&&!string.IsNullOrEmpty(e.chosenRelic)&&!RelicCatalog.Has(r,e.chosenRelic);
            default:return true;
        }
    }
    static bool Has(GameSaveData d,string name)=>(d.bagTokens??Array.Empty<string>()).Any(x=>IngredientCatalog.Normalize(x)==name);
    static void Add(GameSaveData d,string name,int count=1){var list=new List<string>(d.bagTokens??Array.Empty<string>());for(int i=0;i<count;i++)list.Add(IngredientCatalog.Normalize(name));d.bagTokens=list.ToArray();}
    static void Remove(GameSaveData d,string name){var list=new List<string>((d.bagTokens??Array.Empty<string>()).Select(IngredientCatalog.Normalize));list.Remove(name);d.bagTokens=list.ToArray();}
    static int Heal(GameSaveData d,int amount){int hp=d.playerHP;d.playerHP=Math.Min(d.playerMaxHP,d.playerHP+amount);return d.playerHP-hp;}
    static string GiveMaterials(GameSaveData d,ForestEventState e,int count){var received=e.materialRewards.Take(count).ToArray();foreach(var item in received)Add(d,item);return string.Join(", ",received.GroupBy(x=>x).Select(g=>IngredientCatalog.DisplayName(g.Key)+" "+g.Count()+"개"))+"를 얻었습니다.";}
    public static bool Resolve(GameSaveData d,int choice)
    {
        Prepare(d);if(!CanChoose(d,choice))return false;var e=State(d);if(e.id=="tea"&&choice!=-1||e.id=="altar"&&choice==0)return false;
        string result;
        if(choice==-1)result="무리하지 않고 장소를 떠났습니다.";
        else switch(e.id){
            case "grove":result=GiveMaterials(d,e,choice==0?1:2);if(choice==1&&e.roll<35){d.playerHP-=5;result+="\n가시에 찔려 체력을 5 잃었습니다.";}break;
            case "bag":d.coins+=15;result="가방에서 코인 15개를 얻었습니다.";if(choice==1){d.playerHP-=5;result+="\n마기에 닿아 체력을 5 잃었습니다.\n"+GiveMaterials(d,e,1);}break;
            case "spring":if(choice==1){Remove(d,"갑각잎");result="갑각잎 1개로 물을 걸러 체력을 "+Heal(d,15)+" 회복했습니다.";}else if(e.roll<70)result="물을 마셔 체력을 "+Heal(d,10)+" 회복했습니다.";else{d.playerHP-=6;result="물에 섞인 마기로 체력을 6 잃었습니다.";}break;
            case "hollow":if(choice==1)result="나무 구멍을 지나쳤습니다. 아무 일도 일어나지 않았습니다.";else if(e.roll<40)result="나무 구멍에서 "+GiveMaterials(d,e,1);else if(e.roll<80)result="나무 구멍을 살펴봤지만 아무것도 발견하지 못했습니다.";else{e.startsBattle=true;result="마기에 잠식된 짐승이 튀어나왔습니다!\n다음 버튼을 누르면 기습 전투가 시작됩니다.";}break;
            case "wanderer":
                if(choice==0){if(e.roll<50){d.coins+=10;result="노란색 꾸러미에서 코인 10개를 얻었습니다.";}else if(e.roll<80)result="노란색 꾸러미에서 "+GiveMaterials(d,e,1);else{int hp=Heal(d,6);if(hp>0)result="노란색 꾸러미의 약초로 체력을 "+hp+" 회복했습니다.";else{d.coins+=6;result="이미 최대 체력이어서 약초 대신 코인 6개를 받았습니다.";}}}
                else if(e.roll<35){d.coins+=35;result="보라색 꾸러미에서 코인 35개를 얻었습니다.";}
                else if(e.roll<65)result="보라색 꾸러미에서 "+GiveMaterials(d,e,2);
                else if(e.roll<80){if(RelicCatalog.Gain(d,e.chosenRelic))result="보라색 꾸러미에서 "+RelicCatalog.Find(e.chosenRelic).name+" 유물을 얻었습니다.";else{d.coins+=45;result="새로 얻을 유물이 없어 코인 45개를 받았습니다.";}}
                else{d.playerHP-=10;result="보라색 꾸러미에서 마기가 새어 나와 체력을 10 잃었습니다.";}
                break;
            default:if(e.roll<50){if(!RelicCatalog.Gain(d,e.chosenRelic))return false;result="유물 연성에 성공해 "+RelicCatalog.Find(e.chosenRelic).name+" 유물을 얻었습니다.";}else{d.playerHP-=10;result="유물 연성에 실패해 체력을 10 잃었습니다.";}break;
        }
        e.result=result;e.resolved=true;return true;
    }
}
