namespace Nightwatch;

public sealed class ZombieFactor : StatPart
{
    int Percent(StatRequest req)
    {
        if (!req.HasThing || req.Thing is not Pawn p || !NW.Undead(p) ||
            Current.Game?.GetComponent<WatchGame>()?.settings is not Options opt) return 100;
        return parentStat==StatDefOf.MoveSpeed ? opt.speed : opt.damage;
    }
    public override void TransformValue(StatRequest req,ref float val)
    {
        val*=Percent(req)/100f;
        if(!req.HasThing || req.Thing is not Pawn p || !p.Spawned || !NW.Undead(p)) return;
        if(parentStat==StatDefOf.MoveSpeed) val*=NW.State(p)?.PaceFactor ?? 1f;
        val*=Sunlight(p);
    }
    static float Sunlight(Pawn p) =>
        !Rules.Night(GenLocalDate.HourInteger(p.Map)) && p.Position.InSunlight(p.Map)
            ? Rules.SunFactor(p.kindDef.defName=="NW_Sunscar") : 1f;
    public override string ExplanationPart(StatRequest req)
    {
        int percent=Percent(req);
        string detail=percent==100 ? null : $"Nightwatch difficulty × {percent}%";
        if(req.HasThing && req.Thing is Pawn p && p.Spawned && NW.Undead(p) && Sunlight(p)<1f)
            return (detail==null ? "" : detail+"\n")+$"Direct sunlight × {Sunlight(p)*100:0.#}%";
        return detail;
    }
}

public partial class WatchMap
{
    // Share stable membership between hunters, noise checks and sensors. Position,
    // health, faction and visibility are always read from the live pawn.
    readonly List<Pawn> zombies=new(), humans=new(), living=new();
    readonly List<Pawn> casters=new();
    int indexed=-1;
    internal List<Pawn> Zombies { get { IndexPawns(); return zombies; } }
    internal Pawn PatientLocation(Pawn patient)
    {
        if(patient.Dead) return null;
        if(patient.Spawned) return patient.Map==map ? patient : null;
        var carrier=patient.CarriedBy;
        return patient.IsFreeColonist && carrier?.Map==map && carrier.Spawned &&
            !carrier.HostileTo(Faction.OfPlayer) && carrier.carryTracker.CarriedThing==patient ? carrier : null;
    }
    internal IEnumerable<Pawn> RescuedPatients()
    {
        foreach(var carrier in map.mapPawns.AllPawnsSpawned)
            if(carrier.carryTracker?.CarriedThing is Pawn patient && PatientLocation(patient)==carrier)
                yield return patient;
    }
    internal int SurvivorsHere=>map.mapPawns.FreeColonistsSpawnedCount+RescuedPatients().Count();
    internal List<Pawn> Targets(bool includeAnimals)
    {
        IndexPawns();
        return includeAnimals ? living : humans;
    }
    void IndexPawns()
    {
        var pawns=map.mapPawns.AllPawnsSpawned;
        if(indexed==pawns.Count) return;
        zombies.Clear(); humans.Clear(); living.Clear(); casters.Clear();
        for(int i=0;i<pawns.Count;i++)
        {
            var p=pawns[i];
            if(NW.Undead(p))
            {
                zombies.Add(p);
                if(p.kindDef.defName is "NW_Spitter" or "NW_Hooktongue" or "NW_Ram" or "NW_Static" or "NW_Feeder")
                    casters.Add(p);
            }
            else if(p.RaceProps.Humanlike) { humans.Add(p); living.Add(p); }
            else if(Mutations.Prey(p)) living.Add(p);
        }
        indexed=pawns.Count;
    }

    public override void FinalizeInit()
    {
        base.FinalizeInit();
        indexed=-1;
        map.events.ThingSpawned-=Spawned;
        map.events.ThingDespawned-=Despawned;
        map.events.BuildingHitPointsChanged-=DefenseChanged;
        map.events.ThingSpawned+=Spawned;
        map.events.ThingDespawned+=Despawned;
        map.events.BuildingHitPointsChanged+=DefenseChanged;
    }
    void Spawned(Thing t)
    {
        if((t is Explosion or Projectile || t.def.projectile!=null && ceShot?.IsInstanceOfType(t)==true)
           && Current.ProgramState==ProgramState.Playing)
            battleSounds.Add((t,t.Position));
        if(t is Pawn) indexed=-1;
        if(t is Pawn p && NW.Undead(p)) ObserveZombie();
    }
    void Despawned(Thing t)
    {
        if(t is not Pawn p) return;
        indexed=-1;
        positions.Remove(p.thingIDNumber);
        if(NW.Undead(p)) ObserveZombie();
        if(!trackingHorde || !p.Dead) return;
        if(NW.Undead(p)) slain++;
        else if(p.IsFreeColonist) casualties++;
    }

    int blockedTicks;

    internal bool trackingHorde;
    int arrivals, slain, casualties, breaches, startCount;
    List<int> hit=new(), lost=new();
    internal string lastReport;
    internal List<IntVec3> currentBreaches=new(), lastBreaches=new();
    internal IntVec3 rally=IntVec3.Invalid;
    internal int nextSiren;
    internal int Breaches => breaches;
    void SaveOperations()
    {
        Scribe_Values.Look(ref blockedTicks,"nwBlockedTicks");
        Scribe_Values.Look(ref trackingHorde,"nwTracking");
        Scribe_Values.Look(ref startCount,"nwAtDusk");
        Scribe_Values.Look(ref arrivals,"nwArrivals");
        Scribe_Values.Look(ref slain,"nwSlain");
        Scribe_Values.Look(ref casualties,"nwCasualties");
        Scribe_Values.Look(ref breaches,"nwBreaches");
        Scribe_Values.Look(ref lastReport,"nwLastReport");
        Scribe_Collections.Look(ref currentBreaches,"nwBreachCells",LookMode.Value);
        Scribe_Collections.Look(ref lastBreaches,"nwLastBreachCells",LookMode.Value);
        currentBreaches??=new(); lastBreaches??=new();
        Scribe_Values.Look(ref rally,"nwRally",IntVec3.Invalid);
        Scribe_Values.Look(ref evacuationTick,"nwEvacuationTick");
        Scribe_Collections.Look(ref evacuation,"nwEvacuation",LookMode.Deep);
        evacuation??=new();
        Scribe_Values.Look(ref nextSiren,"nwNextSiren");
        Scribe_Collections.Look(ref hit,"nwHit",LookMode.Value);
        Scribe_Collections.Look(ref lost,"nwLost",LookMode.Value);
        hit??=new(); lost??=new();
    }
    void BeginHorde()
    {
        trackingHorde=true;
        startCount=Count;
        arrivals=slain=casualties=breaches=0;
        hit.Clear(); lost.Clear();
        currentBreaches.Clear();
    }
    void FinishHorde()
    {
        trackingHorde=false;
        (currentBreaches,lastBreaches)=(lastBreaches,currentBreaches);
        currentBreaches.Clear();
        lastReport=$"Night {night}   /   {startCount} at dusk   ·   {arrivals} entered   ·   {slain} undead killed   ·   {Count} remaining\n"+
            $"Colonist deaths {casualties}   ·   Alive here {SurvivorsHere}   ·   Breaches {breaches}   ·   Defenses damaged {hit.Count-lost.Count}   ·   Destroyed {lost.Count}";
        NW.Letter($"Horde report  /  Night {night}",lastReport,new TargetInfo(map.Center,map));
    }
    void DefenseChanged(Building b)
    {
        if(!trackingHorde || b.Faction!=Faction.OfPlayer || b.HitPoints>=b.MaxHitPoints ||
            !(b is Building_Door || b.def.building.isWall || b.def.designationCategory?.defName=="Security")) return;
        int id=b.thingIDNumber;
        if(!hit.Contains(id)) hit.Add(id);
        if(b.HitPoints<=0 && !lost.Contains(id)) lost.Add(id);
    }
    internal void Breach(Building b)
    {
        if(!map.IsPlayerHome || b.Faction!=Faction.OfPlayer || !(b is Building_Door || b.def.building.isWall)) return;
        if(trackingHorde) { breaches++; currentBreaches.Add(b.Position); }
        var loc=new TargetInfo(b.Position,map);
        Messages.Message($"Perimeter breached! Zombies destroyed {b.LabelShort} at {b.Position.x}, {b.Position.z}.",
            loc,MessageTypeDefOf.ThreatBig,false);
        Find.TickManager.slower.SignalForceNormalSpeedShort();
    }
}
