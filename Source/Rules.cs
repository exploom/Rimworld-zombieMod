using System;
namespace Nightwatch;

public enum TrapTargets { Zombies, Hostiles, Everyone }
public enum GateMode { Confirm, Automatic, Manual }

public static class Rules
{
    public static bool TrapHits(TrapTargets setting, bool undead, bool hostile) =>
        undead || setting == TrapTargets.Everyone || (setting == TrapTargets.Hostiles && hostile);
    public static bool Detects(bool allHostiles, bool undead, bool hostile) =>
        undead || (allHostiles && hostile);
    public static bool AutoClose(GateMode mode, bool confirmed, bool held, bool occupied) =>
        !held && !occupied && (mode == GateMode.Automatic || mode == GateMode.Confirm && confirmed);

    public const int Hour = 2500;
    public const int Day = 24 * Hour;
    public const int LocalWindow = 6 * Hour;
    public const int Course = 48 * Hour;
    public const int AnimalCourse = 6 * Hour;
    public static readonly string[] Mutants = { "Brute","Burster","BeastHunter","Runner","Screamer" };
    // One roll out of 100 slots per kind, shared evenly among the mutants.
    public static string ArrivalKind(int percent, int roll) =>
        roll < Math.Clamp(percent,0,10)*Mutants.Length ? Mutants[roll%Mutants.Length] : "Risen";
    // Only definitions packaged with the mod get a species-specific graphic.
    public static string AnimalKind(string race, Func<string,bool> available)
    {
        string kind = "Animal_" + race;
        return available("NW_" + kind) ? kind : "Stray";
    }
    // Blend the combat body's durability with the living species, keeping a cap
    // on extreme modded values. A lower incoming damage multiplier is tougher.
    public static float BeastDamage(float bodyHealth,float speciesHealth) =>
        Math.Clamp(bodyHealth/(.25f*bodyHealth+.5f*speciesHealth),.2f,1.65f);
    public static float BeastSpeedOffset(float bodySpeed,float speciesSpeed) =>
        Math.Clamp((.85f*speciesSpeed-bodySpeed)*.5f,-.4f*bodySpeed,.3f*bodySpeed);
    public static float BeastArmor(float naturalArmor) => Math.Clamp(.75f*naturalArmor,0,.65f);
    // One roll per damaging bite, after natural armor has already been resolved.
    public static float AnimalInfectionChance(string species,float baseHealth) => species switch
    {
        "AlphaThrumbo" => .10f,
        "Thrumbo" => .15f,
        _ when baseHealth>=3f => .50f,
        _ when baseHealth>=2.5f => .75f,
        _ => 1f
    };
    public static float BoomRadius(int lifeStage) => lifeStage switch {0=>1.9f,1=>2.9f,_=>4.9f};
    public static bool Night(int hour) => hour >= 20 || hour < 6;
    public static bool Horde(int night) => night > 0 && night % 7 == 0;
    public static bool Rest(int night) => night > 7 && night % 7 == 1;
    public static int NextHorde(int night) => 7*(night/7+1);
    public static int UntilHorde(int night, int dayTick) =>
        (NextHorde(night)-night-1)*Day + 20*Hour-dayTick + (dayTick>=20*Hour ? Day : 0);
    public static float Infection(float chance, int percent) =>
        Math.Clamp(chance*percent/100f,0f,1f);
    public const int RerouteTicks = 300;
    // Coordinates are on the map perimeter. North is increasing z.
    public static bool NearCorner(int x, int z, int width, int height) =>
        Math.Min(x,width-1-x) <= 12 && Math.Min(z,height-1-z) <= 12;
    public static string Approach(int x, int z, int width, int height)
    {
        string vertical = z < height/2 ? "south" : "north";
        string horizontal = x < width/2 ? "west" : "east";
        if (NearCorner(x,z,width,height)) return vertical + horizontal + " corner";
        return (x == 0 || x == width-1 ? horizontal : vertical) + " edge";
    }
    // Ignore starting supplies, then taper off at 300k storyteller wealth.
    public static float WealthFactor(float wealth) => Math.Clamp((wealth-20000f)/280000f,0f,1f);
    public static float Toughness(float wealth) => 0.5f + 0.25f*WealthFactor(wealth);
    public static int Wave(int night, int defenders, int limit, int present, float scale, float wealth)
    {
        if (night < 3 || Rest(night)) return 0;
        int week = (night - 1) / 7;
        int basis = Math.Max(1, defenders) + Math.Min(week,12);
        int size = Horde(night) ? 22 + 4 * basis : 1 + basis + 2 * ((night - 1) % 7);
        return Math.Clamp((int)Math.Ceiling(size * (1 + WealthFactor(wealth)) * scale), 0, Math.Max(0, limit - present));
    }
    public static float Rate(float treatment) => 1f - 0.6f * Math.Clamp(treatment, 0f, 1f);
    public static bool RescueInTime(int available, int travel) => travel > 0 && travel + 6 * Hour < available;
}
