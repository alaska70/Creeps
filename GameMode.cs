namespace Creeps.Core;

public sealed record GameMode
{
    public string Mode { get; init; } = "Classic";
    public string Difficulty { get; init; } = "Normal";
    public int Gold { get; init; } = 100;
    public int Lives { get; init; } = 20;
    public int Growth { get; init; } = 10;
    public int Waves { get; init; } = 50;
    public int Interval { get; init; } = 30;
    public int Interest { get; init; } = 5;
    public int Resale { get; init; } = 75;
    public int Entrances { get; init; } = 2;
    public int[] Towers { get; init; } = [0,1,2,3,4,5,6,7];
    public int[] Creeps { get; init; } = [0,1,2,3,4,5,6,7,8];
    public bool Bosses { get; init; } = true;
    public bool EarlyBonus { get; init; } = true;
    public bool Unlimited { get; init; }
    public bool Random { get; init; }
    public bool Trickle { get; init; }
    public bool Ai { get; init; }
    public bool Fixed { get; init; }
    public bool NoSell { get; init; }
    public bool Overlap { get; init; } = true;
    public int TowerLimit { get; init; } = int.MaxValue;

    public static GameMode[] Presets() =>
        (from difficulty in new[]{"Easy","Normal","Hard","Expert"}
         from mode in new[]{"Classic","The 100","Endless","Speed","15 Towers","No Sell","No Splash","Splash Only","Squirts","Fixed Maze","Survivor","10K Gold","Unlimited Gold","Random","Trickle","AI Watch"}
         select Create(mode,difficulty)).ToArray();

    public static GameMode Create(string mode, string difficulty, GameMode? custom = null)
    {
        var preset = difficulty switch {
            "Easy" => new GameMode { Difficulty="Easy", Lives=50, Gold=150, Entrances=1, Growth=8 },
            "Hard" => new GameMode { Difficulty="Hard", Gold=80, Growth=12 },
            "Expert" => new GameMode { Difficulty="Expert", Lives=10, Gold=80, Growth=14 },
            _ => new GameMode()
        };
        preset=preset with { Overlap=false };
        return (preset with { Mode=mode }) switch {
            {Mode:"The 100"} m => m with { Waves=100 },
            {Mode:"Endless"} m => m with { Waves=0 },
            {Mode:"Speed"} m => m with { Interval=15, Overlap=true },
            {Mode:"15 Towers"} m => m with { TowerLimit=15 },
            {Mode:"No Sell"} m => m with { NoSell=true },
            {Mode:"No Splash"} m => m with { Towers=[0,2,4,6] },
            {Mode:"Splash Only"} m => m with { Towers=[1,2,3,5,7] },
            {Mode:"Squirts"} m => m with { Towers=[3,4] },
            {Mode:"Fixed Maze"} m => m with { Gold=3000, Fixed=true, NoSell=true },
            {Mode:"Survivor"} m => m with { Creeps=[4] },
            {Mode:"10K Gold"} m => m with { Gold=10000 },
            {Mode:"Unlimited Gold"} m => m with { Unlimited=true },
            {Mode:"Random"} m => m with { Random=true },
            {Mode:"Trickle"} m => m with { Trickle=true, EarlyBonus=false },
            {Mode:"AI Watch"} m => m with { Ai=true, Lives=100 },
            {Mode:"Custom Game"} => Sanitize(custom ?? new() { Overlap=true }),
            _ => preset
        };
    }
    private static GameMode Sanitize(GameMode c) => new() {
        Mode="Custom Game", Difficulty="Custom",
        Gold=Math.Clamp(c.Gold,50,10000), Lives=Math.Clamp(c.Lives,10,100),
        Growth=Math.Clamp(c.Growth,5,25), Waves=Math.Clamp(c.Waves,0,500),
        Interval=Math.Clamp(c.Interval,5,60), Interest=Math.Clamp(c.Interest,0,10),
        Resale=Math.Clamp(c.Resale,0,100), Entrances=Math.Clamp(c.Entrances,1,2),
        Towers=(c.Towers??[]).Where(i=>i>=0&&i<8).Distinct().ToArray(),
        Creeps=(c.Creeps??[]).Where(i=>i>=0&&i<World.CreepTypes).Distinct().DefaultIfEmpty(0).ToArray(),
        Bosses=c.Bosses, EarlyBonus=c.EarlyBonus,
        Unlimited=c.Unlimited, Random=c.Random, Trickle=c.Trickle, Ai=c.Ai,
        Fixed=c.Fixed, NoSell=c.NoSell, Overlap=c.Overlap,
        TowerLimit=Math.Max(0,c.TowerLimit)
    };
}
