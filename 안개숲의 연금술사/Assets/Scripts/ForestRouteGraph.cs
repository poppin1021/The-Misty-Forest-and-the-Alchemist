using System;
using System.Collections.Generic;
using System.Linq;

// 탐험 시작 시 한 번 만든 모든 장소와 연결을 저장한다. 화면을 열 때 다시 뽑지 않는다.
public static class ForestRouteGraph
{
    public static void Generate(ForestRunData run)
    {
        var random=new Random(run.seed);var nodes=new List<ForestPath>();
        int total=run.version>=4?10:8;
        bool current=run.version>=5;int firstRest=current?5:4;
        int firstShop=current?random.Next(2,5):-1,secondShop=current?random.Next(6,9):-1;
        for(int round=1;round<=total;round++)
        {
            int count=round==1||round==firstRest||round==total-1||round==total?1:random.Next(2,4);
            var pool=new List<ForestNodeKind>{ForestNodeKind.Battle,ForestNodeKind.Battle,ForestNodeKind.Event,ForestNodeKind.Event,ForestNodeKind.Merchant};
            if(round>=3)pool.Add(ForestNodeKind.Elite);
            bool shopColumn=round==firstShop||round==secondShop;
            if(shopColumn)pool.RemoveAll(k=>k==ForestNodeKind.Merchant);
            for(int lane=0;lane<count;lane++)
            {
                ForestNodeKind kind;
                if(round==1)kind=ForestNodeKind.Battle;
                else if(round==firstRest||round==total-1)kind=ForestNodeKind.Rest;
                else if(round==total)kind=ForestNodeKind.Boss;
                else if(shopColumn&&lane==count/2)kind=ForestNodeKind.Merchant;
                else {int pick=random.Next(pool.Count);kind=pool[pick];pool.RemoveAll(k=>k==kind);}
                int terrain=random.Next(3);
                var node=new ForestPath{id=round*100+lane,round=round,kind=kind,
                    terrain=new[]{"덤불길","개울길","폐허길"}[terrain],ingredient=new[]{"홍등열매","새살꽃","갑각잎"}[terrain],
                    guaranteedMerchant=shopColumn&&lane==count/2,
                    enemyHP=24+round*4+lane*3,enemyAttack=5+round,coinReward=10+round*2,
                    mapY=.5f+(lane-(count-1)/2f)*.27f+(count==1?0f:(float)(random.NextDouble()-.5)*.035f)};
                ForestJourney.DescribePath(node,lane);
                ForestEnemyCatalog.AssignForEntry(node,run);
                ForestBalance.Apply(node,DifficultyRules.ModeOf(run));
                nodes.Add(node);
            }
        }
        run.totalRounds=total;run.mapNodes=nodes.ToArray();Connect(run,random,false);ForestEvents.Upgrade(run);
    }
    public static void Ensure(ForestRunData run)
    {
        if(run==null||!run.initialized)return;
        if(run.mapNodes!=null&&run.mapNodes.Length>0){ForestEvents.Upgrade(run);return;}
        if(run.version>=2){Generate(run);return;}
        // 이전 7구간 저장은 당시의 현재 장소·선택지·보상을 그대로 보존한다.
        var nodes=new List<ForestPath>();
        for(int round=1;round<=7;round++)
        {
            var temp=new ForestRunData{seed=run.seed,completedRounds=round-1,visits=new ForestVisit[round-1],
                difficulty=run.difficulty,difficultyVersion=run.difficultyVersion};
            var column=ForestJourney.MakeLegacyPaths(temp);
            if(run.phase==ForestPhase.Paths&&round==run.completedRounds+1&&run.paths!=null&&run.paths.Length>0)column=run.paths;
            for(int i=0;i<column.Length;i++)
            {
                var p=column[i];p.mapY=.5f+(i-(column.Length-1)/2f)*.27f;
                if(run.activePath!=null&&run.activePath.id==p.id){run.activePath.mapY=p.mapY;p=run.activePath;}
                nodes.Add(p);
            }
        }
        run.totalRounds=7;run.mapNodes=nodes.ToArray();Connect(run,new Random(run.seed),true);
        foreach(var visit in run.visits??new ForestVisit[0])
        {
            var node=nodes.FirstOrDefault(n=>n.round==visit.round&&n.kind==visit.kind&&n.title==visit.title)
                ??nodes.FirstOrDefault(n=>n.round==visit.round&&n.kind==visit.kind);
            if(node!=null)visit.nodeId=node.id;
        }
        ForestEvents.Upgrade(run);
    }
    private static void Connect(ForestRunData run,Random random,bool legacy)
    {
        foreach(var p in run.mapNodes)p.nextNodeIds=new int[0];
        for(int round=1;round<run.totalRounds;round++)
        {
            var from=run.mapNodes.Where(n=>n.round==round).OrderBy(n=>n.mapY).ToArray();
            var to=run.mapNodes.Where(n=>n.round==round+1).OrderBy(n=>n.mapY).ToArray();
            var edges=new List<Tuple<ForestPath,ForestPath>>();
            Action<ForestPath,ForestPath> add=(a,b)=>{if(!edges.Any(e=>e.Item1.id==a.id&&e.Item2.id==b.id))edges.Add(Tuple.Create(a,b));};
            if(legacy){foreach(var a in from)foreach(var b in to)add(a,b);}
            else
            {
                foreach(var a in from)add(a,to.OrderBy(b=>Math.Abs(b.mapY-a.mapY)).First());
                foreach(var shop in to.Where(n=>n.guaranteedMerchant))foreach(var a in from)add(a,shop);
                foreach(var b in to)if(!edges.Any(e=>e.Item2.id==b.id))add(from.OrderBy(a=>Math.Abs(a.mapY-b.mapY)).First(),b);
                foreach(var a in from)foreach(var b in to)
                    if(random.NextDouble()<.32&&!edges.Any(e=>(e.Item1.mapY-a.mapY)*(e.Item2.mapY-b.mapY)<0))add(a,b);
            }
            foreach(var a in from)a.nextNodeIds=edges.Where(e=>e.Item1.id==a.id).Select(e=>e.Item2.id).OrderBy(id=>id).ToArray();
        }
    }
    public static int PreviousId(ForestRunData run)
    {
        if(run.completedRounds<=0)return 0;
        var visit=(run.visits??new ForestVisit[0]).LastOrDefault();
        return visit?.nodeId??0;
    }
    public static ForestPath[] Available(ForestRunData run)
    {
        Ensure(run);if(run==null||run.completedRounds>=ForestJourney.RoundsFor(run))return new ForestPath[0];
        int previous=PreviousId(run),round=run.completedRounds+1;
        var parent=run.mapNodes.FirstOrDefault(n=>n.id==previous);
        return run.mapNodes.Where(n=>n.round==round&&(round==1||parent!=null&&(parent.nextNodeIds??new int[0]).Contains(n.id))).ToArray();
    }
    public static bool CanChoose(ForestRunData run,int id)=>run!=null&&run.phase==ForestPhase.Paths&&Available(run).Any(n=>n.id==id);
    public static bool Visited(ForestRunData run,int id)=>(run?.visits??new ForestVisit[0]).Any(v=>v.nodeId==id);
    public static int CurrentId(ForestRunData run)=>run?.activePath!=null&&(run.phase==ForestPhase.Encounter||run.phase==ForestPhase.Reward)?run.activePath.id:run==null?0:PreviousId(run);
}
