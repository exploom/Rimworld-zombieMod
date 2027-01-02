global using System;
global using System.Collections.Generic;
global using System.Linq;
global using Verse;
global using Verse.AI;
global using RimWorld;
global using RimWorld.Planet;
using UnityEngine;
namespace Nightwatch;

public class Options : ModSettings
{
    public bool mechs, insects;
    public int limit = Rules.DefaultLimit;
    internal static bool readingDefaults;
    public int mutantPercent = 3;
    public int damage = 100, speed = 100, infection = 100;
    public bool autoReset = true;
    public TrapTargets trapTargets;
    public string TrapLabel => trapTargets switch {
        TrapTargets.Everyone => "Realistic traps",
        TrapTargets.Hostiles => "All hostiles",
        _ => "Zombies only"
    };
    public override void ExposeData()
    {
        Scribe_Values.Look(ref mechs, "mechs");
        Scribe_Values.Look(ref insects, "insects");
        // Old saves omitted the value when it was 100. Always write it now.
        Scribe_Values.Look(ref limit, "limit", readingDefaults ? Rules.DefaultLimit : 100, true);
        limit=Math.Clamp(limit,10,Rules.MaxLimit);
        Scribe_Values.Look(ref mutantPercent, "mutantPercent", 3);
        Scribe_Values.Look(ref damage, "nwDamage",100);
        Scribe_Values.Look(ref speed, "nwSpeed",100);
        Scribe_Values.Look(ref infection, "nwInfection",100);
        Scribe_Values.Look(ref autoReset, "nwAutoReset",true);
        Scribe_Values.Look(ref trapTargets, "nwTrapTargets", TrapTargets.Zombies);
    }
    public Options Copy() => (Options)MemberwiseClone();
}

public class WatchMod : Mod
{
    public static Options defaults;
    Vector2 scroll;
    float height=820;
    public WatchMod(ModContentPack pack) : base(pack)
    {
        Options.readingDefaults=true;
        try { defaults=GetSettings<Options>(); }
        finally { Options.readingDefaults=false; }
    }
    public override string SettingsCategory() => "Nightwatch";
    public override void DoSettingsWindowContents(Rect rect)
    {
        WatchGame game = Current.Game?.GetComponent<WatchGame>();
        Options opt = game?.settings ?? defaults;
        Listing_Standard ui = new() { maxOneColumn=true };
        var view = new Rect(0,0,rect.width-20,Math.Max(rect.height,height));
        Widgets.BeginScrollView(rect,ref scroll,view);
        ui.Begin(view);
        ui.Label(game == null ? "Mara Nightwatch  /  Defaults for new campaigns" : "Mara Nightwatch  /  This save");
        ui.GapLine();
        ui.Label($"Incoming wave limit per settlement: {opt.limit} zombies");
        opt.limit = (int)Math.Round(ui.Slider(opt.limit, 10, Rules.MaxLimit) / 5f) * 5;
        if(ui.ButtonText("Reset population limit to 500")) opt.limit=Rules.DefaultLimit;
        if(opt.limit>500) ui.Label("Large hordes can slow combat. Lower the limit to reduce future arrivals.");
        ui.Label("Includes survivors under cover. Infected people and animals can rise above this limit.");
        ui.Gap();
        ui.Label($"Mutant chance in waves and ruins: {opt.mutantPercent}%");
        opt.mutantPercent = (int)Math.Round(ui.Slider(opt.mutantPercent,0,10));
        ui.Label("Night 7 sends one boss even at the limit unless a boss is alive here. Later hordes need room and have a 30% chance. Zero disables new mutants and bosses.");
        ui.GapLine();
        int Adjust(string name,int value,int min,int max)
        {
            ui.Label($"{name}   {value}%");
            return (int)Math.Round(ui.Slider(value,min,max)/5f)*5;
        }
        opt.damage=Adjust("Zombie melee damage",opt.damage,25,250);
        opt.speed=Adjust("Zombie movement speed",opt.speed,25,200);
        opt.infection=Adjust("Bite infection chance relative to species risk",opt.infection,0,100);
        ui.Label("Sunlight halves movement and melee damage. Sunscars retain 87.5%. UV lamps still burn the dead.");
        if (ui.ButtonText("Reset these three difficulty settings to 100%"))
            opt.damage=opt.speed=opt.infection=100;
        ui.Gap();
        ui.CheckboxLabeled("Construction workers reset spent snares in the home area",ref opt.autoReset);
        if (ui.ButtonTextLabeled("Trap targeting", opt.TrapLabel))
            Find.WindowStack.Add(new FloatMenu(new List<FloatMenuOption> {
                new("Zombies only", () => opt.trapTargets = TrapTargets.Zombies),
                new("All hostiles", () => opt.trapTargets = TrapTargets.Hostiles),
                new("Realistic traps (friendly fire)", () => opt.trapTargets = TrapTargets.Everyone)
            }));
        ui.Label(opt.trapTargets == TrapTargets.Everyone
            ? "Warning! Snares and raised retractable spikes can harm colonists, visitors and livestock."
            : "Applies to snares and retractable spikes. Set alarm targets separately for each defense group.");
        ui.Gap();
        ui.CheckboxLabeled("Allow hostile mechanoid encounters", ref opt.mechs);
        ui.CheckboxLabeled("Allow hostile insect encounters", ref opt.insects);
        ui.Label("These filters apply while Mara is selected. Existing enemies, accepted quests and scripted expansion objectives remain.");
        if (game != null)
            foreach (Map m in Find.Maps.Where(m => m.IsPlayerHome))
                ui.Label(m.Parent.LabelCap + "  /  " + m.GetComponent<WatchMap>().Report);
        height=ui.CurHeight+18;
        ui.End();
        Widgets.EndScrollView();
    }
}

public static class NW
{
    public static WatchGame Game => Current.Game.GetComponent<WatchGame>();
    public static bool Active => Current.Game?.storyteller?.def?.defName == "NW_Mara";
    public static int Now => Find.TickManager.TicksGame;
    public static T Def<T>(string id) where T:Def => DefDatabase<T>.GetNamed("NW_" + id);
    public static bool Undead(Pawn p) => p?.RaceProps?.thinkTreeMain?.defName=="NW_Hunt";
    public static bool Beast(Pawn p) => Undead(p) && p.def.defName is not ("NW_Risen" or "NW_Returned");
    public static string ArrivalKind() => Rules.ArrivalKind(Game.settings.mutantPercent,Rand.Range(0,100*Rules.Slots));
    public static string AnimalKind(string race) =>
        Rules.AnimalKind(race,id=>DefDatabase<PawnKindDef>.GetNamedSilentFail(id)!=null);
    public static Risen State(Pawn p) => p.health.hediffSet.GetFirstHediffOfDef(Def<HediffDef>("Dead")) as Risen;
    public static void Letter(string title, string text, LookTargets where, bool danger=false)
        => Find.LetterStack.ReceiveLetter(title, text, danger ? LetterDefOf.ThreatBig : LetterDefOf.NeutralEvent, where);
    public static Pawn Spawn(Map map, IntVec3 at, string name = null, bool assault = false, Pawn former = null,
        float wealth = 0, string kind = "Risen", int waveNight = 0)
    {
        if (former != null)
            kind = former.RaceProps.Animal ? AnimalKind(former.def.defName) : Remains.Headless(former) ? "Headless" : "Returned";
        var z = PawnGenerator.GeneratePawn(Def<PawnKindDef>(kind), Faction.OfAncientsHostile);
        if (former != null) z.health.Reset();
        if (!string.IsNullOrEmpty(name)) z.Name = new NameSingle(name);
        var state = (Risen)z.health.AddHediff(Def<HediffDef>("Dead"));
        if (Beast(z)) state.InheritAnimal(former);
        state.assault = assault;
        state.Severity = Rand.Range(0.7f,1.3f);
        // Increase incoming damage instead of shrinking inherited wounds or changing live pawns.
        if (!Beast(z))
        {
            float fragility = z.HealthScale/Rules.Toughness(wealth) - 1f;
            if (fragility > 0.001f) z.health.AddHediff(Def<HediffDef>("Frail")).Severity = fragility;
            if (former == null) state.RandomizeBody();
            if (kind is "Brute" or "Runner") z.health.AddHediff(Def<HediffDef>(kind));
            if (state.Boss) z.health.AddHediff(Def<HediffDef>("Alpha"));
        }
        if (former!=null) Remains.Inherit(former,z);
        if (Risen.Person(z)) state.Dress(former,map,at,waveNight);
        return (Pawn)GenSpawn.Spawn(z, at, map, Rot4.Random);
    }
}

public partial class WatchGame : GameComponent
{
    public Options settings;
    public WatchGame(Game game) => settings = WatchMod.defaults?.Copy() ?? new();
    public override void ExposeData()
    {
        Scribe_Deep.Look(ref settings, "settings");
        settings ??= WatchMod.defaults?.Copy() ?? new();
        SaveDead();
    }
    public override void GameComponentTick()
    {
        if (NW.Now % 60 != 0) return;
        CheckDead();
        if (!NW.Active) return;
        var comps = Find.Storyteller.storytellerComps;
        for (int i=0; i<comps.Count; i++)
            if (comps[i] is StorytellerComp_DeepDrillInfestation and not Drilling)
            {
                comps[i] = new Drilling { props = comps[i].props };
                comps[i].Initialize();
            }
    }
}

public class RadioProperties : StorytellerCompProperties_RandomQuest
{
    public RadioProperties() => compClass=typeof(Radio);
}
public class Radio : StorytellerComp_RandomQuest
{
    public override IEnumerable<FiringIncident> MakeIntervalIncidents(IIncidentTarget target)
    {
        foreach(var incident in base.MakeIntervalIncidents(target))
        {
            if(incident.def==IncidentDefOf.GiveQuest_Random) incident.def=NW.Def<IncidentDef>("Radio");
            yield return incident;
        }
    }
}

// Screen Mara's random leads before adding them to the quest log, including
// automatically accepted leads. Never touch existing quests or scripted summons.
public class RadioOffer : IncidentWorker_GiveQuest
{
    protected override void GiveQuest(IncidentParms parms, QuestScriptDef questDef)
    {
        var opt=NW.Game.settings;
        if(!NW.Active || (opt.insects && opt.mechs)) { base.GiveQuest(parms,questDef); return; }
        bool Blocked(string id) => id!=null &&
            ((!opt.mechs && (id.Contains("Mech",StringComparison.OrdinalIgnoreCase) || id.Contains("ShipPartCrash"))) ||
             (!opt.insects && (id.Contains("Insect") || id.Contains("Infestation") || id.Contains("Hive"))));
        if(Blocked(questDef.defName)) return;
        RimWorld.QuestGen.Slate slate=new();
        slate.Set("points",parms.points);
        var q=RimWorld.QuestGen.QuestGen.Generate(questDef,slate);
        if(q.InvolvedFactions.Any(f=>f!=null && ((!opt.mechs && f==Faction.OfMechanoids) || (!opt.insects && f==Faction.OfInsects))) ||
           q.PartsListForReading.Any(p=>Blocked(p.GetType().Name) ||
               p is QuestPart_Incident fire && Blocked(fire.incident?.defName) ||
               p is QuestPart_SpawnWorldObject {worldObject: Site site} && site.parts.Any(s=>Blocked(s.def.defName))))
        {
            q.CleanupQuestParts();
            return;
        }
        Find.QuestManager.Add(q);
        if(!q.hidden && questDef.sendAvailableLetter) QuestUtility.SendLetterQuestAvailable(q);
    }
}
public class Drilling : StorytellerComp_DeepDrillInfestation
{
    public override IEnumerable<FiringIncident> MakeIntervalIncidents(IIncidentTarget target) =>
        NW.Game.settings.insects ? base.MakeIntervalIncidents(target) : Enumerable.Empty<FiringIncident>();
}

public partial class WatchMap : MapComponent
{
    public int night;
    int lastHour = -1, pending, nextSite, lastRescue = -999999;
    IntVec3 waveEntry = IntVec3.Invalid;
    string queuedBoss;
    int packRemaining;
    internal bool HasBoss=>Zombies.Any(p=>NW.State(p)?.Boss==true);
    internal bool FirstBossDue(int upcoming)=>upcoming==7 && Rules.FirstBoss(upcoming,NW.Game.settings.mutantPercent,HasBoss);
    // The queued name is consumed once. A reload never rolls for a second boss.
    void PlanBoss(int roll)
    {
        queuedBoss=null;
        packRemaining=0;
        if(!Rules.Horde(night) || !Rules.BossRoll(night,NW.Game.settings.mutantPercent,pending,
            HasBoss,roll)) return;
        queuedBoss=Rules.Bosses.RandomElement();
    }
    void SpawnArrival(IntVec3 cell,bool bossRoute=true)
    {
        if(NW.Game.settings.mutantPercent==0) { queuedBoss=null; packRemaining=0; }
        string kind=bossRoute && queuedBoss!=null ? queuedBoss :
            bossRoute && packRemaining>0 ? NW.AnimalKind("Husky") : NW.ArrivalKind();
        var arrival=NW.Spawn(map,cell,assault:true,wealth:waveWealth,kind:kind,waveNight:night);
        NW.State(arrival).approaching=Rules.Horde(night) && settlement.IsValid;
        if(!bossRoute) return;
        if(queuedBoss!=null)
        {
            if(kind=="Broodmother") packRemaining=Math.Min(4,pending-1);
            queuedBoss=null;
        }
        else if(packRemaining>0) packRemaining--;
    }
    float waveWealth;
    bool monitoring;
    public readonly List<Defense> devices = new();
    public WatchMap(Map map):base(map) {}
    public string Report => (NW.Active ? "Night " : "Paused at night ") + night + "  /  " + Count + " risen here";
    public int Count => Zombies.Count;
    public override void ExposeData()
    {
        Scribe_Values.Look(ref night,"night");
        Scribe_Values.Look(ref lastHour,"lastHour",-1);
        Scribe_Values.Look(ref monitoring,"monitoring");
        Scribe_Values.Look(ref pending,"pending");
        Scribe_Values.Look(ref waveEntry,"waveEntry",IntVec3.Invalid);
        Scribe_Values.Look(ref waveWealth,"waveWealth");
        Scribe_Values.Look(ref queuedBoss,"nwBoss");
        Scribe_Values.Look(ref packRemaining,"nwPack");
        SaveApproaches();
        SaveBursters();
        SaveFortress();
        SaveOperations();
        SaveRewards();
        Scribe_Values.Look(ref nextSite,"nextSite");
        Scribe_Values.Look(ref lastRescue,"lastRescue",-999999);
    }
    public override void MapGenerated()
    {
        // The filters act at creation only. Never remove pawns on load or
        // on a quest map with pre-existing objectives.
        if (!NW.Active || map.Parent==null || map.Parent.questTags?.Count>0) return;
        if (!map.IsPlayerHome && map.Parent is Site site && !site.MainSitePartDef.defName.StartsWith("NW_")) return;
        if (!map.IsPlayerHome && map.Parent is not Site && map.Parent.def!=WorldObjectDefOf.Ambush) return;
        var opt = NW.Game.settings;
        foreach (var pawn in map.mapPawns.AllPawnsSpawned.ToArray())
            if (pawn.Faction != Faction.OfPlayer &&
                ((!opt.insects && pawn.Faction!=null && pawn.Faction == Faction.OfInsects) ||
                 (!opt.mechs && pawn.RaceProps.IsMechanoid && pawn.HostileTo(Faction.OfPlayer))))
                pawn.Destroy();
        if (!opt.insects)
            foreach (var hive in map.listerThings.ThingsOfDef(ThingDefOf.Hive).ToArray()) hive.Destroy();
    }
    public override void MapComponentTick()
#if NW_TEST
    {
        long before=System.Diagnostics.Stopwatch.GetTimestamp();
        try { RunWatch(); }
        finally { WatchGame.mapTicks+=System.Diagnostics.Stopwatch.GetTimestamp()-before; }
    }
    void RunWatch()
#endif
    {
        int now = NW.Now;
        FlushBattleSounds();
        if (now%30 != 0)
        {
            // Sample the rescue and report at local dawn, even between scheduled scans.
            if(lastHour==5 && monitoring && map.IsPlayerHome && NW.Active && GenLocalDate.HourInteger(map)==6)
            {
                lastHour=6;
                if(trackingHorde) FinishHorde();
                Dawn();
            }
            return;
        }
        TickFortress();
        ExpireBarriers();
        TickBursters();
        if (trackingHorde && (!Rules.Night(GenLocalDate.HourInteger(map)) || !map.IsPlayerHome || !NW.Active))
            FinishHorde();
        if (now%90 == 0 && !Rules.Night(GenLocalDate.HourInteger(map))) BurnRemains();
        ObserveNoise();
        if (!map.IsPlayerHome || !NW.Active)
        {
            monitoring = false;
            waitingForDusk=true;
            pending = 0;
            ResetRewardProgress();
            return;
        }
        int hour = GenLocalDate.HourInteger(map);
        if (!monitoring)
        {
            monitoring = true;
            waitingForDusk=true;
            lastHour = hour;
            NW.Letter("Nightwatch online", night == 0 ?
                "Mara is on the air. The next two complete nights are yours. The first wave comes at 20:00 on night 3. Check Nightwatch settings for the local count." :
                $"Mara is back. The next dusk starts night {night+1}.", new TargetInfo(map.Center,map));
        }
        if (lastHour != hour)
        {
            lastHour = hour;
            if (hour == 20) Dusk();
            if (hour == 6) Dawn();
            if (hour == 10 && night >= nextSite)
            {
                nextSite = night + Rand.RangeInclusive(2,4);
                Offer(false, 0);
            }
            if (hour == 12 && night > 2 && !Rules.Horde(night+1) && !Rules.Horde(night)) Encounter();
        }
        CheckRewards(hour);
        if(pending>0) AdmitWave();
    }
    bool CanEnter(IntVec3 c) => c.Standable(map) && !c.Fogged(map) &&
        c.GetFirstPawn(map)==null && map.reachability.CanReachColony(c);

    void Dusk()
    {
        waitingForDusk=false;
        night++;
        blockedTicks = 0;
        if (Rules.Horde(night)) BeginHorde();
        int count = Count;
        if (count>0) eligibleNight=night;
        waveWealth = map.PlayerWealthForStoryteller;
        pending = Estimate(night);
        PlanBoss(Rules.Horde(night) ? Rand.Range(0,100) : 100);
        LocateSettlement();
        PlanApproaches();
        foreach (Pawn p in Zombies)
            if (NW.State(p) is Risen z)
            {
                z.assault = Rules.Scheduled(night);
                z.drifting=z.approaching=trackingHorde && !AtOutskirts(p.Position);
            }
        string header = $"Night {night}  /  ";
        string label = header + (night<3 ? "Preparation" : Rules.Rest(night) ? "Recovery" :
            Rules.Horde(night) ? "The seventh night" : "Nightfall");
        string msg = night<3 ? "No wave tonight. Fortify your doors." :
            Rules.Rest(night) ? "No new wave. Survivors roam and can still detect you." :
            $"{Incoming} {count} already on the map. Stay clear of the wounded and hold until sunrise.";
        var target=approaches.Count==0 ? new LookTargets(map.Center,map) :
            new LookTargets(approaches.Select(a=>new TargetInfo(a.entry,map)));
        if(night==7)
        {
            label="Night 7  /  Mara’s first horde warning";
            msg="Mara here. They’re coming toward the settlement. Stay out of sight and keep quiet. "
                +"If they hear you, move away from the sound. Hold until 06:00.\n\n"
                +$"{Incoming} {count} already on the map.";
        }
        if(Rules.Horde(night) && count>0) msg+="\nIdle zombies already here will slowly approach the outskirts.";
        if(night==7 && queuedBoss!=null && count>=NW.Game.settings.limit)
            msg+="\nThe Night 7 boss can enter above the population limit. No escorts.";
        if(queuedBoss!=null) msg+="\n\nBoss sighted: "+NW.Def<PawnKindDef>(queuedBoss).LabelCap+". "+Risen.MutantTip("NW_"+queuedBoss);
        if (Rules.Horde(night)) NW.Letter(label,msg,target,true);
        else if (pending > 0) Messages.Message(label+" — "+msg,target,MessageTypeDefOf.ThreatSmall,false);
        else Messages.Message(label+" — "+msg,MessageTypeDefOf.NeutralEvent,false);
    }
    void Encounter()
    {
        var opt = NW.Game.settings;
        if (!Rand.Chance(0.17f)) return;
        string type = Rand.Element("RaidEnemy","ManhunterPack","RaidEnemy");
        if (opt.insects && Rand.Chance(.25f)) type="Infestation";
        if (opt.mechs && Rand.Chance(.25f)) type=Rand.Element("DefoliatorShipPartCrash","PsychicEmanatorShipPartCrash","RaidEnemy");
        var def=DefDatabase<IncidentDef>.GetNamedSilentFail(type);
        if (def==null) return;
        var parms=StorytellerUtility.DefaultParmsNow(def.category,map);
        if(type=="RaidEnemy")
        {
            parms.faction = opt.mechs && Rand.Chance(.25f) ? Faction.OfMechanoids :
                Find.FactionManager.AllFactions.Where(f => !f.Hidden && f.def.humanlikeFaction && !f.defeated && f.HostileTo(Faction.OfPlayer)).RandomElementWithFallback();
            if (parms.faction==null) return;
        }
        if (def.Worker.CanFireNow(parms)) def.Worker.TryExecute(parms);
    }
}
