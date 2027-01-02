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
    public const int DefaultLimit=500, MaxLimit=1500;
    public const int Pistol=16, Rifle=28, Loud=40, MapWide=int.MaxValue;
    public static int WeaponRange(string name,bool turret)
    {
        bool Has(string part)=>name.Contains(part,StringComparison.OrdinalIgnoreCase);
        if(Has("Grenade") || Has("Foam")) return 0; // blast handled at impact
        if(Has("Minigun") || Has("Mortar") || Has("Rocket") || Has("Cannon") ||
            Has("TurretSniper") || Has("HeavyTurret") || Has("Doomsday") || Has("TripleLauncher"))
            return MapWide;
        if(turret || Has("Shotgun") || Has("ChainShot")) return Loud;
        if(Has("Pistol") || Has("Revolver")) return Pistol;
        if(Has("Bow") || Has("Pilum")) return 8;
        return Rifle;
    }
    public static int DecoyRange(int mode)=>mode switch { 0=>20,1=>40,_=>MapWide };
    public static int DecoyWatts(int mode)=>mode switch { 0=>100,1=>300,_=>1000 };
    public static int DecoyCooldown(int mode)=>60*(mode switch { 0=>30,1=>60,_=>180 });
    public static float Deadline(float survival,float local,bool serumOnly)=>
        serumOnly ? survival : Math.Min(survival,local);
    public static readonly string[] Common = { "Brute","Burster","BeastHunter","Runner","Screamer",
        "Clinger","Shade","Sapper","Thornback","Feeder","Vaulter" };
    public static readonly string[] Rare = { "Spitter","Husk","Smoker","Hooktongue","Static","Sunscar" };
    public static readonly string[] Bosses = { "Ram","Conductor","Broodmother" };
    public static readonly string[] Mutants = [..Common,..Rare];
    // Each percent contains four common shares and one rare share.
    public static readonly int Slots=5*Common.Length*Rare.Length;
    public static string ArrivalKind(int percent, int roll)
    {
        if(roll>=Math.Clamp(percent,0,10)*Slots) return "Risen";
        return roll%5==4 ? Rare[roll/5%Rare.Length] : Common[roll/5%Common.Length];
    }
    public static bool FirstBoss(int night,int percent,bool existing) => night==7 && percent>0 && !existing;
    public static bool BossRoll(int night,int percent,int incoming,bool existing,int roll) =>
        FirstBoss(night,percent,existing) ||
        night>7 && Horde(night) && percent>0 && incoming>0 && !existing && roll<30;
    public static int ArrivalRoom(int limit,int present,bool reserveBoss) =>
        Math.Max(reserveBoss?1:0,limit-present);
    public static float SunFactor(bool sunscar) => sunscar ? 0.875f : 0.5f;
    public static bool Scheduled(int night) => night>=3 && !Rest(night);
    public static bool Survived(int night,int eligible,int awarded,int colonists) =>
        Scheduled(night) && eligible==night && awarded!=night && colonists>0;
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
    // One roll per new ordinary wave pawn, independent of earlier survivors.
    public static string WaveArmor(int night,int roll,int tier)
    {
        int chance = night < 3 ? 0 : night <= 7 ? 2 : night <= 14 ? 5 : 10;
        if (roll >= chance) return null;
        if (night <= 7 || tier < (night <= 14 ? 65 : 20)) return "Apparel_SimpleHelmet";
        return night >= 15 && tier >= 80 ? "Apparel_AdvancedHelmet" : "Apparel_FlakVest";
    }
    // A horde's fourth roll is conditional if its first three and initial fourth
    // are all below Good. Keep the 40:25:10 ratio among the eligible tiers.
    public static int RewardTier(bool horde, int roll) => horde
        ? roll switch { <5 => 0, <25 => 1, <65 => 2, <90 => 3, _ => 4 }
        : roll switch { <30 => 0, <70 => 1, <90 => 2, <98 => 3, _ => 4 };
    public static int[] RewardTiers(bool horde, Func<int,int,int> range)
    {
        int[] tiers=new int[horde ? 4 : 3];
        bool good=false;
        for(int i=0;i<tiers.Length;i++)
        {
            tiers[i]=RewardTier(horde,range(0,100));
            good |= tiers[i]>=2;
        }
        if(horde && !good) tiers[3]=RewardTier(true,range(25,100));
        return tiers;
    }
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
        if (!Scheduled(night)) return 0;
        int week = (night - 1) / 7;
        int population=Math.Max(1,defenders);
        int basis = population + Math.Min(week,12);
        int size = Horde(night) ? 22 + 4 * basis : 1 + basis + 2 * ((night - 1) % 7);
        // The first week retains its original waves. Time amplifies current
        // strength instead of permanently locking in the colony's peak wealth.
        float assets=WealthFactor(wealth);
        float pressure=Math.Min(week,24)/12f * (.15f + .05f*Math.Min(population,30) + .63f*assets);
        float growth=1+pressure*(Horde(night) ? 1f : .5f);
        return Math.Clamp((int)Math.Ceiling(size * (1+assets)*scale*growth),0,Math.Max(0,limit-present));
    }
    public static float Rate(float treatment) => 1f - 0.6f * Math.Clamp(treatment, 0f, 1f);
    public static bool RescueInTime(int available, int travel) => travel > 0 && travel + 6 * Hour < available;
}
