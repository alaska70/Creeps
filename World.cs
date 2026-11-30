namespace Creeps.Core;

public sealed class Tile(int q, int r)
{
    public int Q { get; } = q;
    public int R { get; } = r;
    public double X => (Q + .5) * World.CellSize;
    public double Y => (R + .5) * World.CellSize;
    public int Kind { get; set; }
}
public sealed class Tower(int tile, int type)
{
    public const int Dart = 1;
    public const int Boost = 2;
    public const int Frost = 3;
    public const int Squirt = 4;
    public const int Bash = 5;
    public const int Missile = 6;
    public const int Snap = 7;
    private static readonly decimal[] SnapPrices=[50,50,100,150,200];
    private static readonly decimal[] MissilePrices=[30,50,75,125,310];
    private static readonly decimal[] FrostPrices=[25,25,25,25,50];
    private static readonly decimal[] BashPrices=[120,145,175,260,450];
    private static readonly decimal[] SquirtPrices=[12,23,35,75,290];
    private static readonly decimal[] DartPrices=[15,35,60,110,150];
    private static readonly decimal[] PelletPrices=[5,10,20,40,120];
    public static decimal BuildCost(int type) => type switch{0=>5,Dart=>20,Squirt=>15,Frost or Missile or Snap=>50,Bash or Boost=>100,_=>150};
    public double BoostBonus => .1 + DamageLevel * .1;
    public const int MaxUpgrades = 5;
    public int UpgradeLimit => Type == Boost ? 4 : MaxUpgrades;
    public bool CanUpgrade => UpgradeLevel < UpgradeLimit && !Upgrading;
    public int Tile { get; } = tile;
    public int Type { get; } = type;
    public double Cooldown { get; set; }
    public double Angle { get; set; }
    public void AimAt(double desired) => Angle = desired;
    public bool CanTarget(MonsterKind kind) => Type switch
    {
        Boost => false,
        Frost => kind != MonsterKind.Immune,
        Missile => kind == MonsterKind.Flier,
        Bash or Dart => kind != MonsterKind.Flier,
        _ => true
    };
    public int Target { get; set; }
    public TargetPreference Preference { get; set; }
    public int LifetimeKills { get; set; }
    public double LifetimeDamage { get; set; }
    public int UpgradeLevel { get; private set; }
    public int RangeLevel => Type is Bash or Boost ? 0 : UpgradeLevel;
    public int RateLevel => Type is Bash or Boost?0:UpgradeLevel;
    public int DamageLevel => UpgradeLevel;
    public void ApplyUpgrade() { if(CanUpgrade)UpgradeLevel++; }
    public double UpgradeStartedAt { get; set; }
    public double UpgradeAt { get; set; }
    public bool Upgrading => UpgradeAt > 0;
    public double UpgradeDuration => 3*(UpgradeLevel+1);
    public decimal Investment { get; set; } = BuildCost(type);
    public double SellAt { get; set; }
    public decimal SaleRefund { get; set; }
    public bool Selling => SellAt > 0;
    // Ranges are radii from the tower center, expressed in fine-grid squares.
    public double Range => Type switch
    {
        Frost => World.CellSize*(UpgradeLevel==MaxUpgrades?5.175:3),
        Missile => World.CellSize*(UpgradeLevel==MaxUpgrades?7:4+UpgradeLevel*.2),
        Bash => World.CellSize*2,
        Boost => World.CellSize*3,
        Snap => World.CellSize*(3.25+UpgradeLevel*.25),
        Squirt => World.CellSize*(3+UpgradeLevel*.4),
        0 => World.CellSize*(UpgradeLevel==MaxUpgrades?8.5:4.5+UpgradeLevel*.4),
        _ => Math.Sqrt(4.8*4.8+RangeLevel*(5.4*5.4-4.8*4.8))
    };
    public double Interval => Type switch
    {
        Missile => UpgradeLevel==MaxUpgrades?.25:.8-UpgradeLevel*.04,
        Bash => 1.5,
        Squirt => (1-UpgradeLevel*.04)/2.5,
        0 => UpgradeLevel==MaxUpgrades?3:1.2,
        _ => (Type==Frost?.8:.4)/(1+RateLevel*.4)
    };
    public const double DropletSpeed = World.CellSize*4;
    public double StunDuration => Type == Bash ? .3 + UpgradeLevel * .2 : Type==Snap?UpgradeLevel*.5:0;
    public double SplashRadius => Type==Frost&&UpgradeLevel==MaxUpgrades?World.CellSize*4:World.CellSize*Math.Sqrt(2);
    public double SlowMultiplier => Type == Frost ? (UpgradeLevel==MaxUpgrades?.5:.9-UpgradeLevel*.05) : 1;
    public double Damage => Type==Snap?10*Math.Pow(2,UpgradeLevel):Type == Bash ? (UpgradeLevel==MaxUpgrades?49.5:(2.5+UpgradeLevel*.75)*3) : Type == Squirt ? (UpgradeLevel==MaxUpgrades?30:2.5+UpgradeLevel*.75) : Type == Missile ? (UpgradeLevel==MaxUpgrades?45:15+UpgradeLevel) : Type == Frost ? .05 : Type == 0 ? (UpgradeLevel == MaxUpgrades ? 3 : .5 + DamageLevel * .25)
        : (2.5 + DamageLevel * .75) * (Type == Missile ? 6 : Type == Bash ? (UpgradeLevel==MaxUpgrades?9:3) : Type == Frost ? .4 : Type == Dart ? .5 : 1);
    public decimal UpgradeCost => Type switch
    {
        0 => PelletPrices[Math.Min(UpgradeLevel,MaxUpgrades-1)],
        Snap => SnapPrices[Math.Min(UpgradeLevel,MaxUpgrades-1)],
        Boost => 100m,
        Squirt => SquirtPrices[Math.Min(UpgradeLevel,MaxUpgrades-1)],
        Frost => FrostPrices[Math.Min(UpgradeLevel,MaxUpgrades-1)],
        Missile => MissilePrices[Math.Min(UpgradeLevel,MaxUpgrades-1)],
        Bash => BashPrices[Math.Min(UpgradeLevel,MaxUpgrades-1)],
        Dart => DartPrices[Math.Min(UpgradeLevel,MaxUpgrades-1)],
        _ => (Type==Boost?0m:25m)+(Type==Boost?25m:50m)*decimal.Floor((UpgradeLevel+2m)*(UpgradeLevel+2m)/4m)
    };
}
public enum MonsterKind { Standard, Immune, Flame, Group, Spawner, Flier, Dark, Morph, Jumper }
public enum TargetPreference { First, Last, Strongest, Weakest, Closest, Boss, Flying }

public sealed class Monster(int id, int direction, double hp)
{
    public int Id { get; } = id;
    public int Direction { get; } = direction;
    public int Cell { get; set; }
    public int Next { get; set; } = -1;
    public double X { get; set; }
    public double Y { get; set; }
    public double Hp { get; set; } = hp;
    public double MaxHp { get; } = hp;
    public int WaveLevel { get; init; }
    public bool Boss { get; init; }
    public MonsterKind Kind { get; init; }
    public MonsterKind MorphForm { get; private set; } = MonsterKind.Standard;
    public MonsterKind Form => Kind==MonsterKind.Morph?MorphForm:Kind;
    private double morphAge;
    public void AdvanceMorph(double dt)
    {
        if(Kind!=MonsterKind.Morph)return;
        morphAge+=dt;
        MorphForm=(int)(Math.Floor((morphAge+1e-8)/3)%4) switch
        {1=>MonsterKind.Flame,2=>MonsterKind.Immune,3=>MonsterKind.Dark,_=>MonsterKind.Standard};
        if(Form==MonsterKind.Immune){SlowUntil=0;SlowMultiplier=1;}
    }
    public double BaseSpeed => Form switch {MonsterKind.Flame=>3.2,MonsterKind.Immune=>2.05,MonsterKind.Dark=>1.2,_=>1.6};
    public double Lane { get; init; }
    public double StunUntil { get; set; }
    public double SlowUntil { get; set; }
    public double SlowMultiplier { get; set; } = 1;
    public int Generation { get; init; }
    public int? RewardGold { get; init; }
    public int KillReward => Generation>0?0:RewardGold ?? World.KindReward(WaveLevel,Kind,Boss);
    public double Heading { get; set; }
    public bool JumpingCorner { get; set; }
    public Queue<int> JumperApproach { get; } = new();
    public double HopDistance { get; set; }
    public double PopVx { get; set; }
    public double PopVy { get; set; }
    public double PopStartedAt { get; set; } = -10;
    public double PopUntil { get; set; }
    public HashSet<int> TriedPopCorners { get; } = [];
    public double Radius => Kind==MonsterKind.Spawner?(Boss?.26:.16)*Math.Pow(.65,Generation):Boss ? (Kind==MonsterKind.Group?.16:.26) : Kind == MonsterKind.Group ? .10 : .12;
}

public sealed class World
{
    public const int Columns = 26;
    public const int Rows = 22;
    public const double CellSize = .85;
    public const int GateWidth = 6;
    public const int ApronLength = 3;
    public const int TotalWaves = 50;
    public const double WaveDuration = 30;
    public const double SellDuration = 5;
    public const decimal CombatResaleRate = .75m;
    public const decimal WaveInterestRate = .05m;
    public List<Tile> Tiles { get; } = [];
    public List<Tower> Towers { get; } = [];
    public List<Monster> Monsters { get; } = [];
    public int[] Entrances { get; private set; } = [];
    public int[] Exits { get; private set; } = [];
    public double Time { get; private set; }
    public const int InitialLives = 20;
    public const decimal StartingGold = 100m;
    public const int BonusPerLife = 1000;
    public GameMode Config { get; private set; } = new(){Overlap=false};
    private int CampaignEnd => Config.Waves==0?int.MaxValue:Config.Waves;
    private bool ConstructionLocked => Config.Fixed&&WaveLevel>0;
    public int LivesLost => Math.Min(Config.Lives,Escaped);
    public int LivesRemaining => Config.Lives-LivesLost;
    public double Health => LivesRemaining;
    public decimal Gold { get; private set; }
    public int Kills { get; private set; }
    private readonly int[] killHeatMap = new int[Columns*Rows];
    public int[] KillHeatMap() => (int[])killHeatMap.Clone();
    public int Escaped { get; private set; }
    public int WaveLevel { get; private set; }
    public int Cycle { get; private set; }
    public int Seed { get; private set; }
    public bool AutoPlay { get; private set; }
    public bool Won { get; private set; }
    public bool GameOver => Health <= 0 || Won;
    public string Message { get; private set; } = "";
    private readonly bool automaticWaves;
    private double accumulator;
    private double waveStartsAt;
    private double bonusResetAt;
    private double lastWaveAt;
    private double nextAutoAction;
    private int nextId;
    private Random random = new();
    private int? priorityId;
    private int[][] neighbors = [];
    private readonly Dictionary<int,int[]> routes = [];
    private sealed record Roster(int Level, int Size, int Direction)
    {
        public int Sent { get; set; }
        public double NextSpawnAt { get; set; }
    }
    private readonly List<Roster> pending = [];
    private readonly HashSet<int> awaitingClear = [];
    private sealed record Shot(double X, double Y, double ToX, double ToY, int Type, double Born, int TargetId=0, double Damage=0, double FlightDuration=.2, int SourceTile=-1);
    private readonly List<Shot> shots = [];
    private sealed record Shell(int From, double X, double Y, double Born, double Damage, int Type, double SlowMultiplier, double Radius);
    private readonly List<Shell> shells = [];
    private sealed record Quake(int[] Cells,double Born);
    private readonly List<Quake> quakes = [];
    private sealed record ColdBurst(int From,double X,double Y,double Radius,double Born);
    private readonly List<ColdBurst> coldBursts = [];
    private sealed record SnapBurst(double X,double Y,double Radius,double Born);
    private readonly List<SnapBurst> snapBursts=[];
    private sealed record GoldReward(double X,double Y,int Amount,double Born);
    private readonly List<GoldReward> goldRewards=[];
    public long WaveRemaining => pending.Sum(roster=>(long)roster.Size-roster.Sent)+Monsters.Count;
    public int EarlyWaveBonus => !Config.EarlyBonus || Config.Trickle || WaveLevel == 0 || GameOver || WaveLevel >= CampaignEnd
        ? 0 : (int)Math.Floor(Math.Max(0,waveStartsAt-Time)+1e-8);

    public World(int? seed = null, bool automaticWaves = true)
    {
        this.automaticWaves = automaticWaves;
        Restart(seed);
    }

    public decimal GoldEarned { get; private set; }
    public double HpDestroyed { get; private set; }
    public double LifeBonus => GameOver?BonusPerLife*LivesRemaining:0;
    public double HpScore => Math.Floor(HpDestroyed+1e-9);
    public double TotalScore => (double)GoldEarned+HpScore+LifeBonus;
    private static decimal WholeGold(decimal amount) => decimal.Round(amount,0,MidpointRounding.AwayFromZero);
    private void EarnGold(decimal amount){var whole=WholeGold(amount);Gold+=whole;GoldEarned+=whole;}

    public int DifficultyPercent { get; private set; } = 10;

    public void Restart(int? seed = null, int difficultyPercent = 10)
        => RestartMode(new GameMode { Growth=Math.Clamp(difficultyPercent,5,25),Overlap=false },seed);

    public void RestartMode(GameMode config,int? seed=null)
    {
        Config=config;DifficultyPercent=config.Growth;
        Seed=seed??Random.Shared.Next(1000,999999);Cycle++;random=new(Seed);
        Tiles.Clear();Towers.Clear();Monsters.Clear();pending.Clear();awaitingClear.Clear();
        shots.Clear();shells.Clear();quakes.Clear();coldBursts.Clear();snapBursts.Clear();goldRewards.Clear();routes.Clear();
        Time=0;Gold=config.Gold;GoldEarned=0;HpDestroyed=0;Kills=0;Escaped=0;WaveLevel=0;nextId=0;AutoPlay=config.Ai;
        Array.Clear(killHeatMap);
        accumulator=0;waveStartsAt=0;bonusResetAt=0;lastWaveAt=0;Won=false;
        nextAutoAction=0;priorityId=null;Message="";
        for(var r=0;r<Rows;r++)
            for(var q=0;q<Columns;q++) Tiles.Add(new(q-Columns/2,r-Rows/2));
        Entrances=[At(0,Rows/2),At(Columns/2,0),At(Columns-1,Rows/2),At(Columns/2,Rows-1)];
        Exits=[Entrances[2],Entrances[3],Entrances[0],Entrances[1]];
        neighbors=Tiles.Select((_,index)=>Enumerable.Range(-1,3).SelectMany(dy=>Enumerable.Range(-1,3).Select(dx=>(dx,dy)))
            .Where(d=>(d.dx!=0||d.dy!=0)&&index%Columns+d.dx>=0&&index%Columns+d.dx<Columns&&index/Columns+d.dy>=0&&index/Columns+d.dy<Rows)
            .Select(d=>At(index%Columns+d.dx,index/Columns+d.dy)).ToArray()).ToArray();
        PrepareAIStrategy();
    }

    private static int At(int q,int r) => r*Columns+q;
    private static double Squared(double x,double y) => x*x+y*y;
    private static int StepCost(int from,int to) => from%Columns!=to%Columns&&from/Columns!=to/Columns?1414:1000;
    private bool CanTraverse(int from,int to)
    {
        if(Tiles[to].Kind!=0)return false;
        var x=from%Columns;var y=from/Columns;var nx=to%Columns;var ny=to/Columns;
        return x==nx||y==ny||Tiles[At(nx,y)].Kind==0&&Tiles[At(x,ny)].Kind==0;
    }
    // A corner hop follows the diagonal between two empty cells. Its center
    // never crosses a filled cell; only the body may compress past the corner.
    private bool CanJumpCorner(int from,int to)
    {
        if(Tiles[from].Kind!=0||Tiles[to].Kind!=0)return false;
        var x=from%Columns;var y=from/Columns;var nx=to%Columns;var ny=to/Columns;
        return Math.Abs(x-nx)==1&&Math.Abs(y-ny)==1&&!CanTraverse(from,to);
    }
    public const double JumperDetectionRadius=4*CellSize;
    private const int JumperApproachBudget=5000; // Walking cost in thousandths of a small square.
    private int JumperNext(Monster monster,int[] route,int normal)
    {
        // Finish approaching a previously detected gap instead of changing
        // direction every time the ground route offers a competing step.
        var start=monster.Cell;
        bool Detected(int from,int to)
        {
            var a=Tiles[from];var b=Tiles[to];
            return CanJumpCorner(from,to)&&Squared((a.X+b.X)/2-monster.X,(a.Y+b.Y)/2-monster.Y)<=JumperDetectionRadius*JumperDetectionRadius;
        }
        if(monster.JumperApproach.Count>0)
        {
            var from=start;var valid=true;
            foreach(var to in monster.JumperApproach)
            {
                if(!neighbors[from].Contains(to)||!CanTraverse(from,to)&&!Detected(from,to)){valid=false;break;}
                from=to;
            }
            if(valid)return monster.JumperApproach.Dequeue();
            monster.JumperApproach.Clear();
        }
        // Actively scan reachable nearby corners, including off-route ones.
        // Give useful hops a small preference over equivalent walking routes.
        // Only commit through the first detected gap; rescan after landing.
        int[]? bestPath=null;
        var bestCost=normal<0?int.MaxValue:StepCost(start,normal)+route[normal]+1414;
        var queue=new PriorityQueue<(int Cell,int[] Path),int>();
        var visited=new Dictionary<int,int>{{start,0}};
        queue.Enqueue((start,[]),0);
        while(queue.TryDequeue(out var entry,out var cost))
        {
            if(visited[entry.Cell]!=cost)continue;
            foreach(var next in neighbors[entry.Cell])
            {
                var step=StepCost(entry.Cell,next);
                if(Detected(entry.Cell,next))
                {
                    if(route[next]>=0&&(route[start]<0||route[next]<route[start])&&route[next]<route[entry.Cell])
                    {
                        var total=cost+step+route[next];
                        if(total<bestCost||total==bestCost&&(bestPath==null||entry.Path.Length+1<bestPath.Length))
                        {bestCost=total;bestPath=[..entry.Path,next];}
                    }
                    continue;
                }
                if(CanTraverse(entry.Cell,next)&&cost+step<=JumperApproachBudget&&
                    (!visited.TryGetValue(next,out var prior)||cost+step<prior))
                {
                    visited[next]=cost+step;
                    queue.Enqueue((next,[..entry.Path,next]),cost+step);
                }
            }
        }
        if(bestPath==null)return normal;
        foreach(var next in bestPath.Skip(1))monster.JumperApproach.Enqueue(next);
        return bestPath[0];
    }
    private int[] Route(int direction) => Route(direction,routes);
    private int[] Route(int direction,Dictionary<int,int[]> cache)
    {
        if(cache.TryGetValue(direction,out var cached))return cached;
        var distance=Enumerable.Repeat(-1,Tiles.Count).ToArray();var queue=new PriorityQueue<int,int>();
        foreach(var exit in OpenGateCells(Exits[direction])){distance[exit]=0;queue.Enqueue(exit,0);}
        while(queue.TryDequeue(out var cell,out var score))
        {
            if(score!=distance[cell])continue;
            foreach(var next in neighbors[cell])
            {
                if(!CanTraverse(cell,next))continue;
                var cost=score+StepCost(cell,next);
                if(distance[next]>=0&&distance[next]<=cost)continue;
                distance[next]=cost;queue.Enqueue(next,cost);
            }
        }
        cache[direction]=distance;return distance;
    }

    private int[] GateCells(int center) => Enumerable.Range(-GateWidth/2,GateWidth)
        .Select(offset=>center+(center%Columns is 0 or Columns-1?offset*Columns:offset)).ToArray();
    private IEnumerable<int> OpenGateCells(int center) => GateCells(center).Where(i=>Tiles[i].Kind==0);
    private bool GatesConnected(int direction) => OpenGateCells(Entrances[direction]).Any(cell=>Route(direction)[cell]>=0);
    public int[] GateTiles => Entrances.Take(Config.Entrances).Concat(Exits.Take(Config.Entrances)).SelectMany(GateCells).ToArray();
    private bool IsGate(int index) => GateTiles.Contains(index);
    public int[] Footprint(int index) => index>=0&&index<Tiles.Count&&index%Columns<Columns-1&&index/Columns<Rows-1
        ? [index,index+1,index+Columns,index+Columns+1] : [];
    private (double X,double Y) TowerCenter(int index) => (Tiles[index].X+CellSize/2,Tiles[index].Y+CellSize/2);
    private Tower? TowerAt(int index) => Towers.Find(t=>Footprint(t.Tile).Contains(index));
    private void ClearTower(Tower tower)
    {foreach(var cell in Footprint(tower.Tile))Tiles[cell].Kind=0;Towers.Remove(tower);shots.RemoveAll(s=>s.SourceTile==tower.Tile);shells.RemoveAll(s=>s.From==tower.Tile);routes.Clear();}
    private readonly Dictionary<int,int[]> previewRoutes = [];
    private readonly int[] previewBoard = new int[Columns*Rows];
    private int previewAnchor=-1, previewCycle=-1;
    public bool CanBuild(int index,int type) => PlacementError(index,type) is null;

    private string? PlacementError(int index,int type)
    {
        if(GameOver||ConstructionLocked||!Config.Towers.Contains(type)||Towers.Count>=Config.TowerLimit)return "";
        var footprint=Footprint(index);
        if(footprint.Length!=4||footprint.Any(i=>Tiles[i].Kind!=0))return "";
        var center=TowerCenter(index);var half=CellSize;
        if(Monsters.Any(m=>m.Kind!=MonsterKind.Flier&&(footprint.Contains(m.Cell)||footprint.Contains(m.Next)||
            Squared(Math.Max(0,Math.Abs(m.X-center.X)-half),Math.Max(0,Math.Abs(m.Y-center.Y)-half))<m.Radius*m.Radius)))
            return "A monster is using this tile.";
        var cost=Tower.BuildCost(type);
        if(!Config.Unlimited&&Gold<cost)return "Not enough gold.";
        bool changed=index!=previewAnchor||Cycle!=previewCycle;
        for(int i=0;i<Tiles.Count;i++){
            changed|=previewBoard[i]!=Tiles[i].Kind;
            previewBoard[i]=Tiles[i].Kind;
        }
        if(changed)previewRoutes.Clear();
        previewAnchor=index;previewCycle=Cycle;
        foreach(var cell in footprint)Tiles[cell].Kind=1;
        try {
        var valid=Enumerable.Range(0,Config.Entrances).All(d=>OpenGateCells(Entrances[d]).Any(c=>Route(d,previewRoutes)[c]>=0))
            &&Monsters.Where(m=>m.Kind!=MonsterKind.Flier).All(m=>
                Route(m.Direction,previewRoutes)[m.Cell]>=0&&(m.Next<0||Route(m.Direction,previewRoutes)[m.Next]>=0&&
                    (CanTraverse(m.Cell,m.Next)||m.Kind==MonsterKind.Jumper&&m.JumpingCorner&&CanJumpCorner(m.Cell,m.Next))));
        return valid?null:"Blocked route. Keep one small-square-wide route through every entrance and exit, and a path for each creep.";
        } finally {
            foreach(var cell in footprint)Tiles[cell].Kind=0;
        }
    }
    public bool Build(int index,int type=0)
    {
        var error=PlacementError(index,type);
        Message=error??"";
        if(error!=null)return false;
        foreach(var cell in Footprint(index))Tiles[cell].Kind=1;
        routes.Clear();
        var cost=Tower.BuildCost(type);
        if(!Config.Unlimited)Gold-=cost;Towers.Add(new(index,type));
        return true;
    }

    public bool Sell(int index)
    {
        Message="";
        var tower=TowerAt(index);
        if(GameOver||tower is null||tower.Selling||tower.Upgrading||Config.NoSell&&WaveLevel>0)return false;
        if(WaveLevel==0)
        {
            if(!Config.Unlimited)Gold+=tower.Investment;ClearTower(tower);
            return true;
        }
        tower.SaleRefund=Config.Unlimited?0:WholeGold(tower.Investment*Config.Resale/100m);
        tower.SellAt=Time+SellDuration;
        return true;
    }

    public bool Upgrade(int index)
    {
        var tower=TowerAt(index);
        if(GameOver||ConstructionLocked||tower is null||tower.Selling||!tower.CanUpgrade||!Config.Unlimited&&Gold<tower.UpgradeCost)return false;
        UpgradeTower(tower);
        return true;
    }

    public bool SetTargetPreference(int index,int preference)
    {
        var tower=TowerAt(index);
        if(GameOver||tower is null||!Enum.IsDefined(typeof(TargetPreference),preference))return false;
        tower.Preference=(TargetPreference)preference;
        return true;
    }

    public bool ActivateSnap(int index)
    {
        var tower=TowerAt(index);
        if(GameOver||WaveLevel==0||tower is null||tower.Type!=Tower.Snap||tower.Upgrading||tower.Selling)return false;
        var origin=TowerCenter(tower.Tile);
        foreach(var monster in Monsters.Where(m=>tower.CanTarget(m.Form)&&Squared(m.X-origin.X,m.Y-origin.Y)<=tower.Range*tower.Range).ToArray())
        {
            CreditHit(tower,monster,Damage(tower));
            if(Monsters.Contains(monster)&&tower.StunDuration>0)monster.StunUntil=Math.Max(monster.StunUntil,Time+tower.StunDuration);
        }
        snapBursts.Add(new(origin.X,origin.Y,tower.Range,Time));
        ClearTower(tower);
        return true;
    }

    private void UpgradeTower(Tower tower)
    {
        var cost=tower.UpgradeCost;if(!Config.Unlimited)Gold-=cost;tower.Investment+=cost;
        if(WaveLevel==0){tower.ApplyUpgrade();return;}
        tower.UpgradeStartedAt=Time;tower.UpgradeAt=Time+tower.UpgradeDuration;tower.Target=0;
        shells.RemoveAll(s=>s.From==tower.Tile);shots.RemoveAll(s=>s.SourceTile==tower.Tile);coldBursts.RemoveAll(c=>c.From==tower.Tile);
    }

    public bool SetAutoPlay(int enabled)
    {
        if(enabled is not(0 or 1)||GameOver)return false;
        AutoPlay=enabled==1;nextAutoAction=Time;
        return true;
    }

    public bool TogglePriorityMonster(int id,int cycle)
    {
        if(GameOver||cycle!=Cycle||!Monsters.Any(m=>m.Id==id))return false;
        priorityId=priorityId==id?null:id;return true;
    }

    public bool SendWave()
    {
        if(Config.Trickle&&WaveLevel>0)return false;
        var bonus=EarlyWaveBonus;
        if(!LaunchWave())return false;
        EarnGold(bonus);bonusResetAt=Time;return true;
    }

    public bool SendThrough(int level)
    {
        if(GameOver||level<=WaveLevel||level>CampaignEnd||Config.Trickle)return false;
        while(WaveLevel<level)SendWave();
        return true;
    }

    private bool LaunchWave()
    {
        if(GameOver||WaveLevel>=CampaignEnd)return false;
        WaveLevel++;lastWaveAt=Time;
        waveStartsAt=Time+(Config.Trickle?Config.Interval*ModeSize(WaveLevel)/20d:Config.Interval);bonusResetAt=Time;
        var groupSize=ModeSize(WaveLevel)/Config.Entrances;
        for(var direction=0;direction<Config.Entrances;direction++)pending.Add(new(WaveLevel,groupSize,direction){NextSpawnAt=Time+(Config.Trickle?direction*Config.Interval/20d:0)});
        return true;
    }

    public const int CreepTypes = 9;
    public const int CycleLength = CreepTypes;
    private static readonly MonsterKind[] CreepOrder=[MonsterKind.Standard,MonsterKind.Immune,MonsterKind.Group,MonsterKind.Flame,MonsterKind.Morph,MonsterKind.Dark,MonsterKind.Spawner,MonsterKind.Jumper,MonsterKind.Flier];
    public static int WaveCycle(int level) => (Math.Max(1,level)-1)/CycleLength;
    public static bool IsBossWave(int level,int campaignLength=TotalWaves)
    {
        if(level<=0)return false;
        if(campaignLength>0&&level>campaignLength/CycleLength*CycleLength&&level<=campaignLength)
            return level>=campaignLength-1;
        var cycle=WaveCycle(level);
        return cycle>0&&(level-1)%CycleLength==(cycle-1)%CycleLength;
    }
    public static MonsterKind KindAt(int level) => CreepOrder[(Math.Max(1,level)-1)%CycleLength];
    public static int CreepReward(int level,bool boss=false) => (3+2*WaveCycle(level))*(boss?10:1);
    public static int KindReward(int level,MonsterKind kind,bool boss=false) =>
        kind==MonsterKind.Spawner?(int)WholeGold(CreepReward(level,boss)*2.5m):CreepReward(level,boss);

    public static int WaveSize(int level,int campaignLength=TotalWaves) => IsBossWave(level,campaignLength)?(KindAt(level)==MonsterKind.Group?6:2):KindAt(level)==MonsterKind.Spawner?8:20;
    private bool ModeBoss(int level)=>Config.Bosses&&IsBossWave(level,Config.Waves);
    private MonsterKind ModeKind(int level)
    {
        var kind=KindAt(level);
        if(Config.Random)return (MonsterKind)Config.Creeps[new Random(unchecked(Seed*397+level)).Next(Config.Creeps.Length)];
        return Config.Creeps.Contains((int)kind)?kind:(MonsterKind)Config.Creeps[(level-1)%Config.Creeps.Length];
    }
    private int ModeSize(int level)=>ModeBoss(level)?Config.Entrances*(ModeKind(level)==MonsterKind.Group?3:1):ModeKind(level)==MonsterKind.Spawner?4*Config.Entrances:20;
    private double ModeHealth(int level)=>5*Math.Pow(1+DifficultyPercent/100d,Math.Max(0,level-1))*(ModeBoss(level)?level==CampaignEnd?18:12:1)/(ModeBoss(level)&&ModeKind(level)==MonsterKind.Group?3:1);
    private int ModeReward(int level,int position=0)
    {
        var reward=KindReward(level,ModeKind(level),ModeBoss(level));
        return ModeBoss(level)&&ModeKind(level)==MonsterKind.Group?reward/3+(position<reward%3?1:0):reward;
    }
    public static double BossHealthMultiplier(int level) => IsBossWave(level)?level==TotalWaves?18:12:1;
    public static double MonsterHealth(int level, int difficultyPercent = 10) =>
        5*Math.Pow(1+Math.Clamp(difficultyPercent,5,25)/100d,Math.Max(0,level-1))*BossHealthMultiplier(level);
    public static double DarkArmor(int level,int difficultyPercent=10) =>
        .1*Math.Sqrt(MonsterHealth(level,difficultyPercent)/BossHealthMultiplier(level)/5);
    private double EffectiveDamage(Monster monster,double damage) =>
        Math.Max(0,damage-(monster.Form==MonsterKind.Dark?DarkArmor(monster.WaveLevel,DifficultyPercent):0));

    public static int SpawnReward(int level,int position=0)
    {
        var reward=KindReward(level,KindAt(level),IsBossWave(level));
        return IsBossWave(level)&&KindAt(level)==MonsterKind.Group?reward/3+(position<reward%3?1:0):reward;
    }

    public static double SpawnHealth(int level,int difficultyPercent=10) => MonsterHealth(level,difficultyPercent)/(IsBossWave(level)&&KindAt(level)==MonsterKind.Group?3:1);

    private void Spawn()
    {
        foreach(var wave in pending.ToArray())
        {
            if(Time<wave.NextSpawnAt)continue;
            var sentBefore=wave.Sent;
            var direction=wave.Direction;
            var center=Tiles[Entrances[direction]];
            var originX=direction is 1 or 3?0:center.X;
            var originY=direction is 0 or 2?0:center.Y;
            var boss=ModeBoss(wave.Level);var kind=ModeKind(wave.Level);
            var grouped=kind==MonsterKind.Group;
            // Blue groups assemble abreast across the gate rather than arriving in a long queue.
            var budget=grouped&&!Config.Trickle?wave.Size-wave.Sent:1;
            for(var n=0;n<budget;n++)
            {
                // Groups assemble side by side, including the three miniature bosses.
                var gates=OpenGateCells(Entrances[direction]).Where(i=>Route(direction)[i]>=0).ToArray();
                if(gates.Length==0)break;
                var lane=grouped?(wave.Sent-(wave.Size-1)/2d)*(boss?.38:.235):boss?0:
                    direction is 0 or 2?Tiles[gates[wave.Sent%gates.Length]].Y:Tiles[gates[wave.Sent%gates.Length]].X;
                var entry=gates.OrderBy(i=>Math.Abs((direction is 0 or 2?Tiles[i].Y:Tiles[i].X)-lane)).First();
                var localLane=grouped?Math.Clamp(lane-(direction is 0 or 2?Tiles[entry].Y:Tiles[entry].X),-.25,.25):direction is 0 or 3?.16:-.16;
                if(kind==MonsterKind.Jumper)localLane=0;
                var radius=boss?(kind==MonsterKind.Group?.16:.26):kind==MonsterKind.Spawner?.16:kind==MonsterKind.Group?.10:.12;
                localLane=Math.Clamp(localLane,-CellSize/2+radius+.02,CellSize/2-radius-.02);
                lane=(direction is 0 or 2?Tiles[entry].Y:Tiles[entry].X)+localLane;
                var depth=CellSize*ApronLength;
                var x=originX+(direction==0?-depth:direction==2?depth:lane);
                var y=originY+(direction==1?-depth:direction==3?depth:lane);
                Monsters.Add(new(++nextId,direction,ModeHealth(wave.Level)){
                    X=x,Y=y,Cell=entry,Next=entry,Lane=localLane,
                    Boss=boss,Kind=kind,RewardGold=ModeReward(wave.Level,wave.Sent),WaveLevel=wave.Level,Heading=direction==0?0:Math.PI/2});
                if(++wave.Sent>=wave.Size){pending.Remove(wave);if(!pending.Any(w=>w.Level==wave.Level))awaitingClear.Add(wave.Level);break;}
            }
            wave.NextSpawnAt=Time+(Config.Trickle?Config.Interval*Config.Entrances/20d:grouped||wave.Sent==sentBefore?.05:.65);
        }
    }

    private void MoveMonsters(double dt)
    {
        // Snapshot the list because escaping creeps are removed during movement.
        foreach(var monster in Monsters.ToArray())
        {
            monster.AdvanceMorph(dt);
            if(monster.PopUntil>Time){MovePopped(monster,dt);continue;}
            if(monster.StunUntil>Time)continue;
            var exit=Tiles[OpenGateCells(Exits[monster.Direction]).OrderBy(i=>Squared(Tiles[i].X-monster.X,Tiles[i].Y-monster.Y)).First()];
            var airborne=monster.Kind==MonsterKind.Flier;
            double x,y;
            if(airborne){x=exit.X+(monster.Direction==0?CellSize*ApronLength:monster.Direction==2?-CellSize*ApronLength:0);y=exit.Y+(monster.Direction==1?CellSize*ApronLength:monster.Direction==3?-CellSize*ApronLength:0);}
            else
            {
                if(monster.Next<0)
                {
                    if(GateCells(Exits[monster.Direction]).Contains(monster.Cell))
                    {
                        x=exit.X+(monster.Direction==0?CellSize*ApronLength:monster.Direction==2?-CellSize*ApronLength:0);
                        y=exit.Y+(monster.Direction==1?CellSize*ApronLength:monster.Direction==3?-CellSize*ApronLength:0);
                        MoveToward(monster,x,y,dt);
                        if(Squared(monster.X-x,monster.Y-y)<.01)Escape(monster);
                        continue;
                    }
                    var route=Route(monster.Direction);
                    monster.Next=neighbors[monster.Cell].Where(i=>CanTraverse(monster.Cell,i)&&route[i]>=0&&route[i]<route[monster.Cell])
                        .OrderBy(i=>route[i]+StepCost(monster.Cell,i)).ThenByDescending(i=>StepCost(monster.Cell,i)).ThenBy(i=>Squared(Tiles[i].X-monster.X,Tiles[i].Y-monster.Y)).ThenBy(i=>i).FirstOrDefault(-1);
                    if(monster.Kind==MonsterKind.Jumper)
                    {
                        monster.Next=JumperNext(monster,route,monster.Next);
                        monster.JumpingCorner=monster.Next>=0&&CanJumpCorner(monster.Cell,monster.Next);
                    }
                    if(monster.Next<0)continue;
                }
                var destination=Tiles[monster.Next];x=destination.X;y=destination.Y;
                var lane=monster.Kind==MonsterKind.Group?monster.Lane:monster.Direction is 0 or 3?.16:-.16;
                if(monster.Kind==MonsterKind.Jumper)lane=0;
                lane=Math.Clamp(lane,-CellSize/2+monster.Radius+.02,CellSize/2-monster.Radius-.02);
                var current=Tiles[monster.Cell];
                // Follow the current path leg so a formation rotates through corners.
                if(destination.Q==current.Q||destination.R==current.R)
                {
                    if(destination.Q!=current.Q||monster.Next==monster.Cell&&monster.Direction is 0 or 2)y+=lane;
                    else x+=lane;
                }

            }
            MoveToward(monster,x,y,dt);
            if(airborne)
            {
                if(Squared(monster.X-x,monster.Y-y)<.01)Escape(monster);
            }
            else if(Squared(monster.X-x,monster.Y-y)<1e-8)
            {monster.Cell=monster.Next;monster.Next=-1;monster.JumpingCorner=false;}
        }
    }

    private void MoveToward(Monster monster,double x,double y,double dt)
    {
        var dx=x-monster.X;var dy=y-monster.Y;var distance=Math.Sqrt(Squared(dx,dy));
        if(distance<1e-8)return;
        monster.Heading=Math.Atan2(dy,dx);
        var speed=monster.BaseSpeed;
        if(monster.Form is not(MonsterKind.Group or MonsterKind.Immune)&&monster.SlowUntil>Time)speed*=monster.SlowMultiplier;
        var amount=Math.Min(distance,speed*dt);
        var mx=dx/distance*amount;var my=dy/distance*amount;
        if(monster.Kind==MonsterKind.Jumper&&monster.JumpingCorner)
        {
            // Every hop has a reserved empty destination and a center-line
            // through a grid vertex, not through any tower's interior.
            monster.X+=mx;monster.Y+=my;monster.HopDistance+=amount;return;
        }
        // Creeps pass through each other; only the board and structures block movement.
        if(ClearFloor(monster,monster.X+mx,monster.Y+my))
        {monster.X+=mx;monster.Y+=my;if(monster.Kind==MonsterKind.Jumper)monster.HopDistance+=amount;return;}
        // Slide along a wall while turning instead of stopping at its corner.
        if(Math.Abs(mx)>.00001&&ClearFloor(monster,monster.X+mx,monster.Y)){monster.X+=mx;return;}
        if(Math.Abs(my)>.00001&&ClearFloor(monster,monster.X,monster.Y+my)){monster.Y+=my;return;}
        var fraction=1d;
        while(fraction>.001&&!ClearFloor(monster,monster.X+mx*fraction,monster.Y+my*fraction))fraction*=.5;
        if(ClearFloor(monster,monster.X+mx*fraction,monster.Y+my*fraction))
        {monster.X+=mx*fraction;monster.Y+=my*fraction;}
    }

    private bool ClearFloor(Monster monster,double x,double y)
    {
        var half=CellSize/2;var minX=Tiles[0].X-half;var minY=Tiles[0].Y-half;
        var maxX=Tiles[^1].X+half;var maxY=Tiles[^1].Y+half;
        if(x<minX-CellSize*ApronLength+monster.Radius||x>maxX+CellSize*ApronLength-monster.Radius||y<minY-CellSize*ApronLength+monster.Radius||y>maxY+CellSize*ApronLength-monster.Radius)return false;
        if(x<minX+monster.Radius||x>maxX-monster.Radius)
            if(Math.Abs(y)>CellSize*GateWidth/2-monster.Radius)return false;
        if(y<minY+monster.Radius||y>maxY-monster.Radius)
            if(Math.Abs(x)>CellSize*GateWidth/2-monster.Radius)return false;
        if(monster.Kind==MonsterKind.Flier)return true;
        foreach(var tower in Towers)
        {
            var tile=TowerCenter(tower.Tile);var extent=CellSize;
            var dx=Math.Max(0,Math.Abs(x-tile.X)-extent);
            var dy=Math.Max(0,Math.Abs(y-tile.Y)-extent);
            if(Squared(dx,dy)<monster.Radius*monster.Radius-1e-10)return false;
        }
        return true;
    }


    private void Escape(Monster monster)
    {
        Monsters.Remove(monster);Escaped++;
        if(priorityId==monster.Id)priorityId=null;
    }

    private double BoostMultiplier(Tower tower)
    {
        var origin=Tiles[tower.Tile];
        return 1+Towers.Where(t=>t!=tower&&t.Type==Tower.Boost&&!t.Upgrading&&Math.Abs(Tiles[t.Tile].Q-origin.Q)<=2&&Math.Abs(Tiles[t.Tile].R-origin.R)<=2)
            .Sum(t=>t.BoostBonus);
    }
    private double EffectiveRange(Tower tower) => tower.Range;
    private double EffectiveInterval(Tower tower) => tower.Interval;
    private double Damage(Tower tower) => tower.Damage*BoostMultiplier(tower);

    private void CreditHit(Tower? tower,Monster monster,double damage)
    {
        var before=HpDestroyed;var kills=Kills;
        DamageMonster(monster,damage);
        if(tower is not null){tower.LifetimeDamage+=HpDestroyed-before;tower.LifetimeKills+=Kills-kills;}
    }

    private void DamageMonster(Monster monster,double damage)
    {
        if(!Monsters.Contains(monster)||damage<=0||Time<monster.PopStartedAt+.12)return;
        var splitting=monster.Kind==MonsterKind.Spawner&&monster.Generation<2;
        var applied=Math.Min(EffectiveDamage(monster,damage),Math.Max(0,monster.Hp-(splitting?monster.MaxHp*.5:0)));
        HpDestroyed+=applied;monster.Hp-=applied;
        if(splitting&&monster.Hp<=monster.MaxHp*.5+1e-9){SplitSpawner(monster);return;}
        if(monster.Hp>0)return;
        if(!Monsters.Remove(monster))return;
        Kills++;
        var killCell=PositionCell(monster);
        if(killCell>=0)killHeatMap[killCell]++;
        AwardCreepGold(monster);
        if(priorityId==monster.Id)priorityId=null;
    }
    private void SplitSpawner(Monster parent)
    {
        Monsters.Remove(parent);
        AwardCreepGold(parent);
        var angle=random.NextDouble()*Math.PI*2;
        for(var n=0;n<2;n++)
        {
            var heading=angle+n*Math.PI;
            var child=new Monster(++nextId,parent.Direction,parent.Hp/2){
                Kind=MonsterKind.Spawner,Generation=parent.Generation+1,Boss=parent.Boss,WaveLevel=parent.WaveLevel,
                Cell=parent.Cell,Next=-1,X=parent.X,Y=parent.Y,Heading=heading,RewardGold=0,
                SlowUntil=parent.SlowUntil,SlowMultiplier=parent.SlowMultiplier,StunUntil=parent.StunUntil,
                PopVx=Math.Cos(heading)*10,PopVy=Math.Sin(heading)*10,PopStartedAt=Time,PopUntil=Time+.7};
            Monsters.Add(child);
            if(n==0&&priorityId==parent.Id)priorityId=child.Id;
        }
    }
    private void AwardCreepGold(Monster monster)
    {
        if(monster.KillReward<=0)return;
        EarnGold(monster.KillReward);
        goldRewards.Add(new(monster.X,monster.Y,monster.KillReward,Time));
    }
    private bool TryPopCorner(Monster m)
    {
        var from=PositionCell(m);if(from<0)return false;
        var q=from%Columns;var r=from/Columns;
        foreach(var dx in new[]{-1,1})foreach(var dy in new[]{-1,1})
        {
            if(m.PopVx*dx<=0||m.PopVy*dy<=0||q+dx<0||q+dx>=Columns||r+dy<0||r+dy>=Rows)continue;
            var target=At(q+dx,r+dy);var a=TowerAt(At(q+dx,r));var b=TowerAt(At(q,r+dy));
            if(Tiles[target].Kind!=0||a is null||b is null||a==b)continue;
            // Only two different towers touching at exactly one corner can be crossed.
            if(Math.Abs(a.Tile%Columns-b.Tile%Columns)!=2||Math.Abs(a.Tile/Columns-b.Tile/Columns)!=2)continue;
            var cx=Tiles[from].X+dx*CellSize/2;var cy=Tiles[from].Y+dy*CellSize/2;
            if(Squared(m.X-cx,m.Y-cy)>Math.Pow(m.Radius+.22,2))continue;
            var key=(q+(dx>0?1:0))+(r+(dy>0?1:0))*(Columns+1);
            if(!m.TriedPopCorners.Add(key)||random.NextDouble()>=.35)continue;
            var x=cx+dx*(m.Radius+.035);var y=cy+dy*(m.Radius+.035);
            if(!ClearFloor(m,x,y)||Route(m.Direction)[target]<0)continue;
            m.X=x;m.Y=y;m.Cell=target;m.Next=-1;return true;
        }
        return false;
    }
    private void MovePopped(Monster m,double dt)
    {
        var steps=Math.Max(1,(int)Math.Ceiling(Math.Sqrt(Squared(m.PopVx,m.PopVy))*dt/.035));
        for(var n=0;n<steps;n++)
        {
            var dx=m.PopVx*dt/steps;var dy=m.PopVy*dt/steps;
            if(ClearFloor(m,m.X+dx,m.Y+dy)){m.X+=dx;m.Y+=dy;}
            else if(!TryPopCorner(m))
            {
                var blockedX=!ClearFloor(m,m.X+dx,m.Y);var blockedY=!ClearFloor(m,m.X,m.Y+dy);
                if(blockedX||!blockedX&&!blockedY)m.PopVx=-m.PopVx*.78;
                if(blockedY||!blockedX&&!blockedY)m.PopVy=-m.PopVy*.78;
            }
            var cell=PositionCell(m);if(cell>=0&&Tiles[cell].Kind==0){m.Cell=cell;m.Next=-1;}
        }
        var drag=Math.Exp(-2.8*dt);m.PopVx*=drag;m.PopVy*=drag;
        m.Heading=Math.Atan2(m.PopVy,m.PopVx);
        if(Time+dt>=m.PopUntil){m.PopVx=m.PopVy=0;m.Next=m.Cell;}
    }

    private double ExitDistance(Monster monster)
    {
        var exit=Tiles[OpenGateCells(Exits[monster.Direction]).OrderBy(i=>Squared(Tiles[i].X-monster.X,Tiles[i].Y-monster.Y)).First()];
        if(monster.Kind==MonsterKind.Flier)return Math.Sqrt(Squared(exit.X-monster.X,exit.Y-monster.Y));
        if(GateCells(Exits[monster.Direction]).Contains(monster.Cell)&&monster.Next<0)
        {
            var x=exit.X+(monster.Direction==0?CellSize*ApronLength:monster.Direction==2?-CellSize*ApronLength:0);
            var y=exit.Y+(monster.Direction==1?CellSize*ApronLength:monster.Direction==3?-CellSize*ApronLength:0);
            return Math.Sqrt(Squared(x-monster.X,y-monster.Y));
        }
        var cell=monster.Next>=0?monster.Next:monster.Cell;
        var destination=Tiles[cell];
        return Math.Max(0,Route(monster.Direction)[cell])*CellSize/1000d+CellSize*ApronLength+
            Math.Sqrt(Squared(destination.X-monster.X,destination.Y-monster.Y));
    }

    private int[] AdjacentCells(int index)
    {
        var own=Footprint(index);var anchor=Tiles[index];
        return Tiles.Select((tile,i)=>(tile,i))
            .Where(cell=>!own.Contains(cell.i)&&cell.tile.Q>=anchor.Q-2&&cell.tile.Q<=anchor.Q+3&&
                cell.tile.R>=anchor.R-2&&cell.tile.R<=anchor.R+3)
            .Select(cell=>cell.i).ToArray();
    }

    private int[] BashCells(int index)
    {
        var anchor=Tiles[index];
        return Tiles.Select((t,i)=>(t,i)).Where(p=>p.t.Q>=anchor.Q-1&&p.t.Q<=anchor.Q+2&&p.t.R>=anchor.R-1&&p.t.R<=anchor.R+2).Select(p=>p.i).ToArray();
    }

    private int PositionCell(Monster monster)
    {
        var q=(int)Math.Floor(monster.X/CellSize+Columns/2d);
        var r=(int)Math.Floor(monster.Y/CellSize+Rows/2d);
        return q>=0&&q<Columns&&r>=0&&r<Rows?At(q,r):-1;
    }

    private void FireTowers(double dt)
    {
        // Resolve arriving projectiles before selecting new targets.
        foreach(var shot in shots.Where(s=>s.Type is Tower.Missile or Tower.Squirt or 0).ToArray())
        {
            var target=Monsters.Find(m=>m.Id==shot.TargetId);
            if(target is null){shots.Remove(shot);continue;}
            if(Time-shot.Born>=shot.FlightDuration-1e-8)
            {
                CreditHit(Towers.Find(t=>t.Tile==shot.SourceTile),target,shot.Damage);
                shots.Remove(shot);
            }
        }
        foreach(var tower in Towers)
        {
            if(tower.Type is Tower.Boost or Tower.Snap||tower.Upgrading){tower.Target=0;continue;}
            tower.Cooldown-=dt;
            var origin=TowerCenter(tower.Tile);var range=EffectiveRange(tower);
            var cells=tower.Type==Tower.Bash?BashCells(tower.Tile):[];
            IEnumerable<Monster> Candidates() => Monsters.Where(m=>m.Hp>0&&tower.CanTarget(m.Form)&&
                (tower.Type==Tower.Bash?Math.Abs(m.X-origin.X)<=range&&Math.Abs(m.Y-origin.Y)<=range:Squared(m.X-origin.X,m.Y-origin.Y)<=range*range));
            double Rank(Monster m)=>tower.Preference switch
            {
                TargetPreference.Last=>-ExitDistance(m),
                TargetPreference.Strongest=>-m.Hp,
                TargetPreference.Weakest=>m.Hp,
                TargetPreference.Closest=>Squared(m.X-origin.X,m.Y-origin.Y),
                _=>ExitDistance(m)
            };
            bool Available(Monster m)=>shots.Where(s=>s.TargetId==m.Id).Sum(s=>EffectiveDamage(m,s.Damage))<m.Hp-(m.Kind==MonsterKind.Spawner&&m.Generation<2?m.MaxHp*.5:0);
            IEnumerable<Monster> Ordered()=>Candidates()
                .Where(m=>tower.Type is not (Tower.Missile or Tower.Squirt or 0)||Available(m))
                .OrderBy(m=>m.Id==priorityId?0:1)
                .ThenBy(m=>tower.Preference==TargetPreference.Boss&&!m.Boss||tower.Preference==TargetPreference.Flying&&m.Kind!=MonsterKind.Flier?1:0)
                .ThenBy(Rank).ThenBy(ExitDistance).ThenBy(m=>m.Id);
            // Preserve shot cadence across fixed simulation steps.
            while(true)
            {
                var target=Ordered().FirstOrDefault();
                tower.Target=target is null?0:1;
                if(target is null){tower.Cooldown=Math.Max(0,tower.Cooldown);break;}
                tower.AimAt(Math.Atan2(target.Y-origin.Y,target.X-origin.X));
                if(tower.Cooldown>1e-8)break;
                tower.Cooldown+=EffectiveInterval(tower);
                var damage=Damage(tower);
                if(tower.Type is Tower.Dart or Tower.Frost)
                    shells.Add(new(tower.Tile,target.X,target.Y,Time,damage,tower.Type,tower.SlowMultiplier,tower.SplashRadius));
                else if(tower.Type==Tower.Bash)
                {
                    quakes.Add(new(cells,Time));
                    foreach(var monster in Candidates().ToArray())
                    {
                        CreditHit(tower,monster,damage);
                        if(Monsters.Contains(monster)&&random.NextDouble()<.25)monster.StunUntil=Math.Max(monster.StunUntil,Time+tower.StunDuration);
                    }
                }
                else if(tower.Type==0)
                    shots.Add(new(origin.X,origin.Y,target.X,target.Y,tower.Type,Time,target.Id,damage,.2,tower.Tile));
                else if(tower.Type==Tower.Squirt)
                    shots.Add(new(origin.X,origin.Y,target.X,target.Y,tower.Type,Time,target.Id,damage,
                        Math.Max(.15,Math.Sqrt(Squared(target.X-origin.X,target.Y-origin.Y))/Tower.DropletSpeed),tower.Tile));
                else if(tower.Type==Tower.Missile)
                {
                    var volley=Ordered().ToArray();var assigned=new Dictionary<int,int>();
                    foreach(var offset in new[]{-.45,-.15,.15,.45})
                    {
                        var next=volley.Where(Available).OrderBy(m=>assigned.GetValueOrDefault(m.Id)).FirstOrDefault();
                        if(next is null)break;
                        assigned[next.Id]=assigned.GetValueOrDefault(next.Id)+1;
                        shots.Add(new(origin.X-Math.Sin(tower.Angle)*offset,origin.Y+Math.Cos(tower.Angle)*offset,
                            next.X,next.Y,tower.Type,Time,next.Id,damage,.6,tower.Tile));
                    }
                }
                else
                {
                    shots.Add(new(origin.X,origin.Y,target.X,target.Y,tower.Type,Time,SourceTile:tower.Tile));
                    CreditHit(tower,target,damage);
                }
            }
        }
        foreach(var shell in shells.Where(s=>Time-s.Born>=.45).ToArray())
        {
            foreach(var monster in Monsters.Where(m=>(shell.Type!=Tower.Dart||m.Form!=MonsterKind.Flier)&&(shell.Type!=Tower.Frost||m.Form!=MonsterKind.Immune)&&
                Squared(m.X-shell.X,m.Y-shell.Y)<=shell.Radius*shell.Radius).ToArray())
            {
                var origin=TowerCenter(shell.From);
                if(shell.Type==Tower.Frost)
                {
                    monster.SlowMultiplier=monster.SlowUntil>Time?Math.Min(monster.SlowMultiplier,shell.SlowMultiplier):shell.SlowMultiplier;
                    monster.SlowUntil=Time+3;
                }
                CreditHit(Towers.Find(t=>t.Tile==shell.From),monster,shell.Damage);
            }
            if(shell.Type==Tower.Frost)coldBursts.Add(new(shell.From,shell.X,shell.Y,shell.Radius,Time));
            shells.Remove(shell);
        }
    }

    private readonly List<int> aiMazePlan=[];
    private readonly List<(int Cell,int Type)> aiDefensePlan=[];
    private readonly List<(int A,int B)> aiGates=[];
    private int aiPlanIndex,aiGateIndex,aiPendingClose=-1,aiReroutes,aiDecisions;
    private double aiSwitchReady,aiSwitchExpires,aiNextSwitch;
    public int AutoReroutes => aiReroutes;
    public int AutoMazePieces => Towers.Count(t=>t.Type==0&&aiMazePlan.Contains(t.Tile));
    public double GroundRouteLength(int direction)
    {
        var route=Route(direction);var distance=route[Entrances[direction]];
        if(distance<0)distance=OpenGateCells(Entrances[direction]).Select(i=>route[i]).Where(n=>n>=0).DefaultIfEmpty(0).Min();
        return distance*CellSize/1000d;
    }

    private void PrepareAIStrategy()
    {
        aiMazePlan.Clear();aiDefensePlan.Clear();aiGates.Clear();
        aiPlanIndex=aiGateIndex=aiReroutes=aiDecisions=0;aiPendingClose=-1;aiNextSwitch=0;
        foreach(var x in new[]{4,20})
        {
            for(var y=0;y<Rows-1;y+=2)if(y is not(6 or 14))aiMazePlan.Add(At(x,y));
            aiGates.Add((At(x,6),At(x,14)));
        }
        foreach(var y in new[]{4,16})
        {
            for(var x=4;x<=20;x+=2)if(x is not(8 or 16)&&!aiMazePlan.Contains(At(x,y)))aiMazePlan.Add(At(x,y));
            aiGates.Add((At(8,y),At(16,y)));
        }
        // Four central attackers share a complete ring of twelve adjacent Boosts.
        aiDefensePlan.AddRange([(At(11,9),Tower.Squirt),(At(13,9),Tower.Missile),
            (At(13,11),Tower.Squirt),(At(11,11),Tower.Missile),(At(11,7),Tower.Boost)]);
        for(var y=7;y<=13;y+=2)for(var x=9;x<=15;x+=2)
            if((x is 9 or 15||y is 7 or 13)&&!aiDefensePlan.Any(p=>p.Cell==At(x,y)))
                aiDefensePlan.Add((At(x,y),Tower.Boost));
        // Shorter attack ranges need more firing positions along the maze's single-cell corridors.
        var reserved=aiDefensePlan.SelectMany(p=>Footprint(p.Cell)).ToHashSet();
        var occupied=aiMazePlan.SelectMany(Footprint).ToHashSet();
        for(var y=0;y<Rows-1;y+=3)for(var x=0;x<Columns-1;x+=3)
        {
            var cell=At(x,y);var footprint=Footprint(cell);
            if(aiMazePlan.Count>=64||footprint.Any(i=>reserved.Contains(i)||occupied.Contains(i)||IsGate(i)))continue;
            aiMazePlan.Add(cell);foreach(var i in footprint)occupied.Add(i);
        }
    }
    private bool AIEmpty(int index) => Footprint(index) is {Length:4} cells&&cells.All(i=>Tiles[i].Kind==0&&!IsGate(i));
    private bool AIBuildDefense(int type)
    {
        if(Gold<Tower.BuildCost(type))return false;
        foreach(var site in aiDefensePlan.Where(p=>p.Type==type))
            if(AIEmpty(site.Cell)&&Build(site.Cell,type))return true;
        return false;
    }
    private bool AIUpgradeDefense(int preferredType=-1)
    {
        // Keep one Squirt and one Missile available while their partners upgrade.
        if(preferredType>=0)
        {
            if(Towers.Any(t=>t.Type==preferredType&&t.Upgrading))return false;
            var focus=Towers.Where(t=>t.Type==preferredType&&t.CanUpgrade&&!t.Selling).OrderByDescending(t=>t.UpgradeLevel).FirstOrDefault();
            return focus is not null&&Gold>=focus.UpgradeCost+20&&Upgrade(focus.Tile);
        }
        var air=Monsters.Any(m=>m.Kind==MonsterKind.Flier)||ModeKind(Math.Min(CampaignEnd,WaveLevel+1))==MonsterKind.Flier;
        foreach(var tower in Towers.Where(t=>t.Type is Tower.Squirt or Tower.Missile or Tower.Boost)
            .Where(t=>(preferredType<0||t.Type==preferredType)&&t.CanUpgrade&&!t.Selling&&Gold>=t.UpgradeCost+20)
            .Where(t=>!Towers.Any(other=>other.Type==t.Type&&other.Upgrading))
            .Where(t=>t.Type==Tower.Boost||Towers.Count(other=>other.Type==t.Type&&!other.Upgrading&&!other.Selling)>=2)
            .OrderByDescending(t=>t.Type==Tower.Squirt?50+t.UpgradeLevel*12:t.Type==Tower.Missile?(air?65:40)+t.UpgradeLevel*10:25-t.UpgradeLevel)
            .ThenBy(t=>t.UpgradeLevel))
            if(Upgrade(tower.Tile))return true;
        return false;
    }
    private bool AIPlanReroute()
    {
        if(Time<aiNextSwitch||aiPendingClose>=0||Gold<20)return false;
        aiNextSwitch=Time+3;
        var creeps=Monsters.Where(m=>m.Kind!=MonsterKind.Flier).OrderBy(ExitDistance).Take(16).ToArray();
        if(creeps.Length==0)return false;
        var before=creeps.Sum(m=>(double)Route(m.Direction)[m.Cell]);var bestScore=2000d;Tower? selected=null;var target=-1;
        foreach(var gate in aiGates)
        {
            foreach(var (closed,open) in new[]{(gate.A,gate.B),(gate.B,gate.A)})
            {
                var plug=TowerAt(closed);
                if(plug is null||plug.Tile!=closed||plug.Type!=0||plug.Selling||plug.Upgrading||plug.UpgradeLevel!=0||!AIEmpty(open))continue;
                var closeCells=Footprint(open);if(creeps.Any(m=>closeCells.Contains(m.Cell)||closeCells.Contains(m.Next)))continue;
                var all=Footprint(closed).Concat(closeCells).Distinct().ToArray();var prior=all.Select(i=>Tiles[i].Kind).ToArray();
                foreach(var i in Footprint(closed))Tiles[i].Kind=0;foreach(var i in closeCells)Tiles[i].Kind=1;routes.Clear();
                var valid=Enumerable.Range(0,4).All(GatesConnected)&&creeps.All(m=>Route(m.Direction)[m.Cell]>=0);
                var score=valid?creeps.Sum(m=>(double)Route(m.Direction)[m.Cell])-before:0;
                for(var i=0;i<all.Length;i++)Tiles[all[i]].Kind=prior[i];routes.Clear();
                if(score>bestScore){bestScore=score;selected=plug;target=open;}
            }
        }
        if(selected is null||!Sell(selected.Tile))return false;
        aiPendingClose=target;aiSwitchReady=Time+SellDuration+.05;aiSwitchExpires=aiSwitchReady+10;return true;
    }
    private void PlayAutomatically()
    {
        aiDecisions++;
        if(aiPendingClose>=0&&Time>=aiSwitchReady)
        {
            if(Build(aiPendingClose)){aiReroutes++;aiPendingClose=-1;aiNextSwitch=Time+6;return;}
            if(Time>aiSwitchExpires)aiPendingClose=-1;
        }
        if(WaveLevel==0)
        {
            if(aiPlanIndex<aiMazePlan.Count){var cell=aiMazePlan[aiPlanIndex++];if(AIEmpty(cell)&&Gold>=5)Build(cell);return;}
            if(!Towers.Any(t=>t.Type==Tower.Squirt)&&AIBuildDefense(Tower.Squirt))return;
            var starter=Towers.FirstOrDefault(t=>t.Type==Tower.Squirt);
            if(starter is not null&&starter.UpgradeLevel<2&&Gold>=starter.UpgradeCost){Upgrade(starter.Tile);return;}
            SendWave();return;
        }
        if(WaveRemaining==0&&waveStartsAt-Time>5&&WaveLevel<CampaignEnd){SendWave();return;}
        if(AIPlanReroute())return;
        if(aiPlanIndex<aiMazePlan.Count&&Gold>=5&&aiDecisions%3==0)
        {var cell=aiMazePlan[aiPlanIndex++];if(AIEmpty(cell))Build(cell);return;}
        if(aiPlanIndex>=aiMazePlan.Count&&aiGateIndex<aiGates.Count&&Gold>=5)
        {var gate=aiGates[aiGateIndex++];if(AIEmpty(gate.A)&&Build(gate.A))return;if(AIEmpty(gate.B))Build(gate.B);return;}
        var boosts=Towers.Count(t=>t.Type==Tower.Boost);
        var squirts=Towers.Where(t=>t.Type==Tower.Squirt).ToArray();
        if(squirts.Length<2&&AIBuildDefense(Tower.Squirt))return;
        if((WaveLevel>=4||Monsters.Any(m=>m.Kind==MonsterKind.Flier))&&!Towers.Any(t=>t.Type==Tower.Missile)&&AIBuildDefense(Tower.Missile))return;
        if(squirts.Length>=2&&squirts.Any(t=>t.UpgradeLevel<Tower.MaxUpgrades))
        {AIUpgradeDefense(Tower.Squirt);return;}
        if(boosts<2&&AIBuildDefense(Tower.Boost))return;
        if(Towers.Count(t=>t.Type==Tower.Missile)<2&&AIBuildDefense(Tower.Missile))return;
        if(boosts<Math.Min(12,4+WaveLevel/2)&&AIBuildDefense(Tower.Boost))return;
        if(AIUpgradeDefense())return;
        if(boosts<12&&AIBuildDefense(Tower.Boost))return;
        if(aiDecisions%12==0)
            foreach(var cell in aiMazePlan.Where(AIEmpty))if(Gold>=5&&Build(cell))return;
    }

    private void Step(double dt)
    {
        Time+=dt;
        foreach(var tower in Towers.Where(t=>t.Upgrading&&t.UpgradeAt<=Time+1e-8))
        {tower.UpgradeAt=0;tower.ApplyUpgrade();}
        shots.RemoveAll(s=>Time-s.Born>(s.Type is Tower.Missile or Tower.Squirt or 0?s.FlightDuration+.1:.22));
        quakes.RemoveAll(q=>Time-q.Born>.4);
        coldBursts.RemoveAll(c=>Time-c.Born>.3);
        snapBursts.RemoveAll(s=>Time-s.Born>.5);
        goldRewards.RemoveAll(r=>Time-r.Born>=1.2);
        foreach(var tower in Towers.Where(t=>t.Selling&&t.SellAt<=Time+1e-8).ToArray())
        {Gold+=tower.SaleRefund;ClearTower(tower);}
        // Only explicit early sends may overlap unfinished spawn rosters.
        if(automaticWaves&&WaveLevel>0&&(pending.Count==0||Config.Overlap)&&WaveLevel<CampaignEnd&&Time+1e-8>=waveStartsAt)
            LaunchWave();
        if(AutoPlay&&Time>=nextAutoAction){nextAutoAction=Time+.15;PlayAutomatically();}
        Spawn();MoveMonsters(dt);
        if(GameOver)return;
        FireTowers(dt);
        foreach(var level in awaitingClear.Where(level=>!Monsters.Any(m=>m.WaveLevel==level)).ToArray())
        {EarnGold(Gold*Config.Interest/100m);awaitingClear.Remove(level);}
        if(WaveLevel==CampaignEnd&&pending.Count==0&&Monsters.Count==0)Won=true;
    }

    public object Tick(double seconds,int speed,bool paused)
    {
        if(!GameOver&&!paused&&double.IsFinite(seconds))
        {
            accumulator+=Math.Clamp(seconds,0,.2)*Math.Clamp(speed,1,4);
            while(accumulator>=.05&&!GameOver){Step(.05);accumulator-=.05;}
        }
        return Snapshot();
    }

    public object Layout() => Wire.Map("difficultyPercent",DifficultyPercent,"seed",Seed,"cycle",Cycle,"columns",Columns,"rows",Rows,"cellSize",CellSize,"gateWidth",GateWidth,"apronLength",ApronLength,"aprons",Array.Empty<double[]>(),"entrances",Entrances.Take(Config.Entrances).Concat(Exits.Take(Config.Entrances)).ToArray(),"exits",Exits.Take(Config.Entrances).ToArray(),"gates",GateTiles,"tiles",Tiles.Select(t=>new double[]{t.Q,t.R,t.X,t.Y}).ToArray());

    private object[] WaveTiles()
    {
        return Enumerable.Range(1,Config.Waves==0?Math.Max(50,WaveLevel+15):Config.Waves)
            .Select(level=>(object)Wire.Map("level",level,"kind",(int)ModeKind(level),"boss",ModeBoss(level),"final",level==CampaignEnd,"hp",ModeHealth(level),"reward",ModeReward(level),"cycle",WaveCycle(level)+1,"active",level<=WaveLevel,"remaining",pending.Where(w=>w.Level==level).Sum(w=>w.Size-w.Sent)+Monsters.Count(m=>m.WaveLevel==level),"size",ModeSize(level))).ToArray();
    }

    public object Snapshot() => Wire.Map("time",Time,"health",Health,"livesRemaining",LivesRemaining,"livesLost",LivesLost,"gold",Gold,"kills",Kills,"escaped",Escaped,"cycle",Cycle,"seed",Seed,"autoPlay",AutoPlay,"config",Config,"constructionLocked",ConstructionLocked,"sellLocked",Config.NoSell&&WaveLevel>0,"score",Wire.Map("total",TotalScore,"goldEarned",GoldEarned,"hpDestroyed",HpScore,"lifeBonus",LifeBonus,"remainingLives",LivesRemaining,"bonusPerLife",BonusPerLife),"difficultyPercent",DifficultyPercent,"message",Message,"gameOver",GameOver,"won",Won,"ai",Wire.Map("preparing",aiPlanIndex<aiMazePlan.Count||aiGateIndex<aiGates.Count,"mazePieces",AutoMazePieces,"reroutes",AutoReroutes,"routeLeft",GroundRouteLength(0),"routeTop",GroundRouteLength(1)),"wave",Wire.Map("level",Math.Max(1,WaveLevel),"remaining",WaveRemaining,"active",WaveLevel>0,"nextLevel",Math.Min(CampaignEnd,WaveLevel+1),"total",Config.Waves,"finished",WaveLevel>=CampaignEnd,"scroll",WaveLevel==0?0:Math.Min(CampaignEnd,WaveLevel-1+(WaveLevel==CampaignEnd?
                Math.Clamp((Time-lastWaveAt)/Config.Interval,0,1):Math.Clamp((Time-bonusResetAt)/Math.Max(.05,waveStartsAt-bonusResetAt),0,1))),"preparing",WaveLevel==0,"startsIn",WaveLevel==0||WaveLevel>=CampaignEnd?0:Math.Max(0,waveStartsAt-Time),"waitingForSpawns",pending.Count>0&&Time+1e-8>=waveStartsAt,"earlyBonus",EarlyWaveBonus,"kind",(int)ModeKind(Math.Max(1,WaveLevel)),"boss",WaveLevel>0&&ModeBoss(WaveLevel)),"waveTiles",WaveTiles(),"cells",Tiles.Select(t=>t.Kind).ToArray(),"priorityMonsterId",priorityId,"monsters",Monsters.Select(m=>new double[]{m.Id,m.X,m.Y,m.Direction,m.Hp/m.MaxHp,m.Boss?3:1,(int)m.Kind,m.MaxHp,m.WaveLevel,0,0,m.Radius,Math.Max(0,m.StunUntil-Time),m.Generation,m.Heading,Math.Max(0,m.PopUntil-Time),(int)m.Form,m.HopDistance/CellSize}).ToArray(),"towers",Towers.Select(t=>Wire.Map("tile",t.Tile,"type",t.Type,"cells",Footprint(t.Tile),"size",2,"range",EffectiveRange(t),"affectedCells",t.Type==Tower.Bash?BashCells(t.Tile):t.Type==Tower.Boost?AdjacentCells(t.Tile):[],"angle",t.Angle,"target",t.Target,"ground",t.CanTarget(MonsterKind.Standard),"air",t.CanTarget(MonsterKind.Flier),"rangeLevel",t.RangeLevel,"rateLevel",t.RateLevel,"damageLevel",t.DamageLevel,"upgradeCost",t.UpgradeCost,"upgradeLevel",t.UpgradeLevel,"maxUpgrades",t.UpgradeLimit,"canUpgrade",t.CanUpgrade,"upgrading",t.Upgrading,"upgradeDuration",t.UpgradeDuration,"upgradeRemaining",t.Upgrading?Math.Max(0,t.UpgradeAt-Time):0,"upgradeProgress",t.Upgrading?Math.Clamp((Time-t.UpgradeStartedAt)/t.UpgradeDuration,0,1):0,"investment",t.Investment,"sell",t.Selling?t.SaleRefund:Config.Unlimited?0:WholeGold(t.Investment*(WaveLevel==0?1m:Config.Resale/100m)),"selling",t.Selling,"sellRemaining",Math.Max(0,t.SellAt-Time),"sellProgress",t.Selling?Math.Clamp((t.SellAt-Time)/SellDuration,0,1):0,"interval",EffectiveInterval(t),"damage",t.Type is Tower.Boost?0:Damage(t),"baseDamage",t.Type==Tower.Boost?0:t.Damage,"preference",(int)t.Preference,"lifetimeKills",t.LifetimeKills,"lifetimeDamage",t.LifetimeDamage,"boostBonus",t.Upgrading?0:t.BoostBonus,"splashRadius",t.SplashRadius,"slowPercent",(1-t.SlowMultiplier)*100,"stunDuration",t.StunDuration)).ToArray(),"shots",shots.Select(s=>new double[]{s.X,s.Y,s.ToX,s.ToY,s.Type,s.Born,s.FlightDuration,s.TargetId}).ToArray(),"quakes",quakes.Select(q=>Wire.Map("cells",q.Cells,"born",q.Born)).ToArray(),"coldBursts",coldBursts.Select(c=>Wire.Map("x",c.X,"y",c.Y,"radius",c.Radius,"born",c.Born)).ToArray(),"snapBursts",snapBursts.Select(s=>Wire.Map("x",s.X,"y",s.Y,"radius",s.Radius,"born",s.Born)).ToArray(),"goldRewards",goldRewards.Select(r=>Wire.Map("x",r.X,"y",r.Y,"amount",r.Amount,"born",r.Born)).ToArray(),"shells",shells.Select(s=>new double[]{s.From,s.X,s.Y,s.Born,s.Type==Tower.Frost?1:0,s.Radius}).ToArray());
}
