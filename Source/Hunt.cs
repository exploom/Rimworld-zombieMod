namespace Nightwatch;

// Persist each survivor's orders independently from the storyteller's wave clock.
public partial class Risen : Hediff
{
    public bool assault;
    internal bool approaching;
    internal bool drifting;
    internal bool Broodmother => pawn.kindDef.defName=="NW_Broodmother";
    public int alertUntil;
    public IntVec3 heard = IntVec3.Invalid;
    public bool Awake => NW.Now < alertUntil;
    public override string LabelInBrackets => Feigning ? "twitching" : Winding ? "winding up" : Awake ? "alert" :
        pawn.Spawned && Rules.Night(GenLocalDate.HourInteger(pawn.Map)) ? "wandering" : "lurking";
    public void RandomizeBody()
    {
        if (!Rand.Chance(0.35f)) return;
        var limb = Rand.Chance(1f/3f) ? BodyPartDefOf.Leg : BodyPartDefOf.Arm;
        var parts = pawn.health.hediffSet.GetNotMissingParts().Where(p=>p.def==limb).ToList();
        if (parts.Count < 2) return;
        var missing = (Hediff_MissingPart)HediffMaker.MakeHediff(HediffDefOf.MissingBodyPart,pawn,parts.RandomElement());
        missing.IsFresh = false;
        if (!pawn.health.WouldBeDownedAfterAddingHediff(missing) && !pawn.health.WouldDieAfterAddingHediff(missing))
            pawn.health.AddHediff(missing);
    }
    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref assault,"assault");
        Scribe_Values.Look(ref approaching,"nwApproaching");
        Scribe_Values.Look(ref drifting,"nwDrifting");
        Scribe_Values.Look(ref signalRunner,"nwSignalRunner");
        Scribe_Values.Look(ref alertUntil,"alertUntil");
        Scribe_Values.Look(ref heard,"heard",IntVec3.Invalid);
        Scribe_Values.Look(ref nextScream,"nextScream");
        SaveInterest();
        SaveMutation();
        SaveAnimalTraits();
        SaveAppearance();
    }
    public override void Notify_PawnPostApplyDamage(DamageInfo info,float amount)
    {
        DropDetached();
        if(amount>0 && pawn.Spawned && !pawn.Dead) ReactToHit(info);
        if(amount>0 && info.Instigator is Pawn actor && actor.Spawned && actor.Map==pawn.Map &&
            actor.Position.InHorDistOf(pawn.Position,16) && GenSight.LineOfSight(pawn.Position,actor.Position,pawn.Map)) See(actor);
        // A trap can destroy the last biting part during the approach.
        if (amount>0 && pawn.Spawned && (pawn.CurJobDef==JobDefOf.AttackMelee || pawn.CurJobDef==JobDefOf.Wait) &&
            pawn.meleeVerbs.GetUpdatedAvailableVerbsList(false).Count==0)
            pawn.jobs.EndCurrentJob(JobCondition.InterruptForced,startNewJob:false);
    }
    public override void Notify_PawnDamagedThing(Thing thing,DamageInfo hit,DamageWorker.DamageResult result)
    {
        if(thing is Building b && b.Destroyed && result.totalDamageDealt>0 && pawn.Spawned)
            pawn.Map.GetComponent<WatchMap>().Breach(b);
        else if(thing is Building barrier && result.totalDamageDealt>0 && pawn.Spawned && IsSearching
            && (barrier.def.building.isWall || barrier is Building_Door) && Rules.Night(GenLocalDate.HourInteger(pawn.Map)))
            pawn.Map.GetComponent<WatchMap>().HitBarrier(barrier,heard);
        // A sapper's follow-up blow has its own damage notification.
        if(result.totalDamageDealt>0 && !result.deflected && pawn.Spawned)
            MutantHit(thing,hit);
        if (thing is not Pawn victim || result.totalDamageDealt<=0 || result.deflected || NW.Undead(victim)) return;
        if (hit.Def != DamageDefOf.Bite && !hit.Def.defName.Contains("Bite",StringComparison.OrdinalIgnoreCase)) return;
        bool animal = HuntsAnimals && Mutations.Prey(victim);
        if (!animal && !victim.RaceProps.Humanlike) return;

        // An established infection already owns its death timer. A clean
        // animal gets the same chance to resist even if this bite kills it.
        float chance=animal ? Rules.AnimalInfectionChance(victim.def.defName,victim.RaceProps.baseHealthScale) : 1f;
        if (!(animal && victim.health.hediffSet.HasHediff(NW.Def<HediffDef>("AnimalFever"))) &&
            !Rand.Chance(Rules.Infection(chance,NW.Game.settings.infection))) return;

        // A lethal bite can create the corpse before this callback. Register
        // also handles victims already queued by Fever.Notify_PawnDied.
        if (victim.Dead)
        {
            if (victim.Corpse is {Destroyed:false} body) NW.Game.Register(body);
        }
        else if (animal) Fever.Infect(victim,null);
        else if (result.LastHitPart is BodyPartRecord part && !victim.health.hediffSet.PartIsMissing(part))
            Fever.Infect(victim,part);

        if (animal && pawn.CurJobDef==JobDefOf.AttackMelee) pawn.CurJob.maxNumMeleeAttacks=1;
    }
    public override void PostTickInterval(int delta)
    {
        if (!pawn.Spawned) return;
        if(pawn.IsHashIntervalTick(30,delta) && !pawn.Downed)
        {
            Reassess();
            if(!wasExposed && !Person(pawn) && !NW.Beast(pawn)) MutationTick();
            if(!pawn.Spawned) return;
        }
        DropDetached();
        if (!pawn.IsHashIntervalTick(90,delta)) return;
        if(Person(pawn)) ReleaseGear();
        var map=pawn.Map;
        var watch=map.GetComponent<WatchMap>();
        if (pawn.needs?.rest != null) pawn.needs.rest.CurLevel=1;
        if (pawn.needs?.food != null) pawn.needs.food.CurLevel=1;
        bool day = !Rules.Night(GenLocalDate.HourInteger(map));
        if (pawn.kindDef.defName=="NW_Screamer" && !pawn.Downed && (!day || Awake)) Scream(watch);
        // Ignore quiet sleepers and distant wanderers in RimWorld's map-wide
        // threat checks. A visible target or any disturbance restores threat.
        bool exposed=watch.Lit(pawn.Position);
        bool passive = !Awake && !exposed && pawn.CurJobDef!=JobDefOf.AttackMelee;
        if(passive && pawn.mindState.duty==null)
            pawn.mindState.duty=new PawnDuty(NW.Def<DutyDef>("Lurking"));
        else if(!passive && pawn.mindState.duty?.def.defName=="NW_Lurking")
            pawn.mindState.duty=null;
        if(day) assault=approaching=drifting=false;
        if (exposed)
        {
            pawn.TakeDamage(new DamageInfo(DamageDefOf.Burn, 4f, 2f));
            if (pawn.Spawned && pawn.Downed && !pawn.Dead) pawn.Kill(null);
        }
    }
}

public partial class WatchMap
{
    // Many attackers on the same approach want to breach the same wall.
    // Recheck reachability for each pawn and discard hints as the base changes.
    readonly Dictionary<(int x,int z,int tx,int tz),Building> breachesByApproach=new();
    readonly Dictionary<Building,(IntVec3 goal,int tick,int hits)> pressure=new();
    int decisionTick=-1, decisions;
    // One mass alert can otherwise put hundreds of path requests on one tick.
    // Melee, direct sightings, UV escape and smaller groups bypass this budget.
    internal bool StaggerSearch()
    {
        if(Count<200) return false;
        if(NW.Now!=decisionTick) { decisionTick=NW.Now; decisions=0; }
        return ++decisions>48;
    }
    internal void HitBarrier(Building b,IntVec3 goal)
    {
        bool repeat=pressure.TryGetValue(b,out var last) && NW.Now-last.tick<360 && goal.InHorDistOf(last.goal,5);
        pressure[b]=(goal,NW.Now,repeat?last.hits+1:1);
    }
    internal Building SharedBarrier(Pawn p,IntVec3 goal)
    {
        foreach(var (b,hit) in pressure)
            if(hit.hits>=2 && NW.Now-hit.tick<360 && b.Spawned && b is not Building_Door { Open:true }
                && p.Position.InHorDistOf(b.Position,12) && goal.InHorDistOf(hit.goal,5)) return b;
        return null;
    }
    void ExpireBarriers()
    {
        if(pressure.Count==0) return;
        if(!Rules.Night(GenLocalDate.HourInteger(map))) { pressure.Clear(); return; }
        foreach(var (b,hit) in pressure)
            if(!b.Spawned || b is Building_Door { Open:true } || NW.Now-hit.tick>=360) pressure.Remove(b);
    }
    int refreshBreachHints;
    internal Building BreachTarget(Pawn p,IntVec3 goal)
    {
        if(NW.Now>=refreshBreachHints)
        {
            breachesByApproach.Clear();
            refreshBreachHints=NW.Now+90;
        }
        breachesByApproach.TryGetValue(ApproachKey(p,goal),out var b);
        return b is { Spawned:true } && b is not Building_Door { Open:true } ? b : null;
    }
    static (int,int,int,int) ApproachKey(Pawn p,IntVec3 goal) =>
        (p.Position.x/6,p.Position.z/6,goal.x/4,goal.z/4);
    internal void RememberBreach(Pawn p,IntVec3 goal,Building b) =>
        breachesByApproach[ApproachKey(p,goal)]=b;

    void BurnRemains()
    {
        // Only exposed risen corpses. Destruction removes the item from this list.
        var bodies = map.listerThings.ThingsInGroup(ThingRequestGroup.Corpse);
        for (int i=bodies.Count-1; i>=0; i--)
        {
            if (bodies[i] is not Corpse body || !NW.Undead(body.InnerPawn) || !body.Position.InSunlight(map)) continue;
            FleckMaker.ThrowSmoke(body.DrawPos,map,0.6f);
            FleckMaker.ThrowFireGlow(body.DrawPos,map,0.4f);
            body.TakeDamage(new DamageInfo(DamageDefOf.Burn,MathF.Ceiling(body.MaxHitPoints/10f)));
        }
    }

    public bool Lit(IntVec3 c)
    {
        for(int i=0;i<devices.Count;i++)
            if(devices[i].Covers(c)) return true;
        return false;
    }
}

// Vanilla Wait attempts adjacent melee attacks even without a usable verb.
public sealed class QuietWait : JobDriver
{
    public override void SetInitialPosture()
    {
        base.SetInitialPosture();
        if(NW.State(pawn)?.Feigning==true) pawn.jobs.posture=PawnPosture.LayingOnGroundNormal;
    }
    public override bool TryMakePreToilReservations(bool errorOnFailed) => true;
    protected override IEnumerable<Toil> MakeNewToils()
    {
        yield return Toils_General.Wait(90);
        // Success or expiry inserts Wait_MaintainPosture, which also auto-attacks.
        // Return control directly to the think tree so it can reassess shelter.
        yield return Toils_General.Do(()=>EndJobWith(JobCondition.InterruptForced));
    }
}

public class Hunt : ThinkNode_JobGiver
{
    static Job TaskFor(JobDef def, LocalTargetInfo target, int duration)
    {
        var task=JobMaker.MakeJob(def,target);
#if NW_TEST
        WatchGame.pathJobs++;
#endif
        task.expiryInterval=duration;
        task.maxNumMeleeAttacks=3;
        return task;
    }
    static Job Idle(bool canAttack) => canAttack ? JobMaker.MakeJob(JobDefOf.Wait,Rand.Range(75,135)) :
        JobMaker.MakeJob(NW.Def<JobDef>("QuietWait"));
    static bool Reach(Pawn p,LocalTargetInfo t,PathEndMode end=PathEndMode.Touch)
        => p.CanReach(t,end,Danger.Deadly,false,false,TraverseMode.ByPawn);

    protected override Job TryGiveJob(Pawn pawn)
#if NW_TEST
    {
        long before=System.Diagnostics.Stopwatch.GetTimestamp();
        try { return ChooseJob(pawn); }
        finally { WatchGame.huntTicks+=System.Diagnostics.Stopwatch.GetTimestamp()-before; }
    }
    Job ChooseJob(Pawn pawn)
#endif
    {
        var map=pawn.Map;
        var state=NW.State(pawn);
        if (map==null || state==null || pawn.Downed) return Idle(false);
        state.SetPursuit(false);
        if(state.Feigning || state.Winding) return Idle(false);
        var watch=map.GetComponent<WatchMap>();
        var here=pawn.Position;
        bool day=!Rules.Night(GenLocalDate.HourInteger(map));
        bool safe(IntVec3 c) => !watch.Lit(c);
        if (!safe(here)) return Shelter(pawn,watch);
        if (pawn.meleeVerbs.GetUpdatedAvailableVerbsList(false).Count==0) return Idle(false);
        if (day && !state.Awake && !state.Broodmother && !state.HasBearing) return Idle(true);

        Pawn closest=null, prey=null;
        bool huntsAnimals=state.HuntsAnimals;
        float nearest = 16*16;
        float nearestAnimal = nearest;
        foreach(var target in watch.Targets(huntsAnimals))
        {
            if (target.Downed || target.Dead) continue;
            bool animal=!target.RaceProps.Humanlike;
            float d=here.DistanceToSquared(target.Position);
            if(d >= (animal ? nearestAnimal : nearest)) continue;
            if (animal && target.health.hediffSet.HasHediff(NW.Def<HediffDef>("AnimalFever"))) continue;
            if(!GenSight.LineOfSight(here,target.Position,map)) continue;
            if(day && (!safe(target.Position) || !GenSight.LineOfSight(here,target.Position,map,true,safe))) continue;
            if (animal) { prey=target; nearestAnimal=d; }
            else { closest=target; nearest=d; }
        }
        if (prey!=null && (pawn.kindDef.defName=="NW_BeastHunter" || nearestAnimal<nearest)) closest=prey;
        if(closest!=null)
        {
            if(pawn.mindState.duty?.def.defName=="NW_Lurking") pawn.mindState.duty=null;
            state.See(closest);
            state.SetPursuit(true);
            if (Reach(pawn,closest)) return TaskFor(JobDefOf.AttackMelee,closest,day ? 90 : 150);
        }
        if(closest==null && watch.StaggerSearch())
            return JobMaker.MakeJob(JobDefOf.Wait,5+pawn.thingIDNumber%40);
        if(state.TargetsRadio(watch.radio,day) && Reach(pawn,watch.radio))
        {
            state.SetPursuit(true);
            return TaskFor(JobDefOf.AttackMelee,watch.radio,150);
        }
        // A pinpointed pulse lets the reinforcements round a corner. The attack
        // itself still needs sight in daylight. They cannot breach on this order.
        if(day && state.signalRunner && state.IsSearching && watch.radio is {Active:true} radio &&
            state.heard==radio.Position && safe(state.heard) && !here.InHorDistOf(state.heard,1.5f))
        {
            foreach(var c in GenAdj.CellsAdjacent8Way(state.heard,Rot4.North,IntVec2.One))
                if(c.InBounds(map) && c.Standable(map) && safe(c) && Reach(pawn,c,PathEndMode.OnCell))
                {
                    state.SetPursuit(true);
                    return TaskFor(JobDefOf.Goto,c,150);
                }
        }
        if(state.IsSearching && state.heard.InBounds(map) && !here.InHorDistOf(state.heard,1.5f)
           && (!day || (safe(state.heard) && GenSight.LineOfSight(here,state.heard,map,true,safe))))
        {
            state.SetPursuit(true);
            if(Reach(pawn,state.heard,PathEndMode.OnCell)) return TaskFor(JobDefOf.Goto,state.heard,150);
            if(!state.heard.Standable(map) && Reach(pawn,state.heard))
                foreach(var c in GenAdj.CellsAdjacent8Way(state.heard,Rot4.North,IntVec2.One))
                    if(c.InBounds(map) && c.Standable(map) && Reach(pawn,c,PathEndMode.OnCell))
                        return TaskFor(JobDefOf.Goto,c,150);
            if(!day && Breach(pawn,state.heard,false) is Job breach) return breach;
        }
        if(state.IsSearching || (day && !state.HasBearing)) return Idle(true);
        // Direction is only a bias on wandering. It cannot create a search or a breach.
        if(state.approaching && (!watch.trackingHorde || watch.AtOutskirts(here)))
            state.approaching=state.drifting=false;
        bool distant=state.HasBearing;
        // New arrivals travel toward a rough bearing. Sight, UV and clear sounds
        // are evaluated first, and the bearing grants no breach or attack order.
        if(distant && state.signalRunner && watch.radio is {Active:true} && !here.InHorDistOf(state.bearing,3))
        {
            foreach(var c in GenRadial.RadialCellsAround(state.bearing,3,true))
                if(c.InBounds(map) && safe(c) && c.Standable(map) && Reach(pawn,c,PathEndMode.OnCell))
                    return TaskFor(JobDefOf.Goto,c,360);
        }
        bool guided=distant || state.approaching;
        var goal=distant ? state.bearing : watch.settlement;
        IntVec3 best=IntVec3.Invalid;
        int distance=int.MaxValue;
        // Avoid a region search for every idle pawn. A trapped wanderer rests
        // briefly instead of retrying a path to its own cell.
        for(int i=0;i<5;i++)
        {
            var stroll=here+GenRadial.RadialPattern[Rand.Range(1,GenRadial.NumCellsInRadius(8))];
            int score=guided ? stroll.DistanceToSquared(goal) : 0;
            if(score>=distance || !stroll.InBounds(map) || !safe(stroll) || !stroll.Standable(map)
                || !GenSight.LineOfSight(here,stroll,map) || !Reach(pawn,stroll,PathEndMode.OnCell)) continue;
            best=stroll;
            distance=score;
            if(!guided) break;
        }
        if(!best.IsValid) return Idle(true);
        bool slow=distant || state.drifting;
        var walk=TaskFor(JobDefOf.Goto,best,slow ? Rand.Range(270,421) : Rand.Range(120,181));
        if(slow) walk.locomotionUrgency=LocomotionUrgency.Walk;
        return walk;
    }
    static Job Shelter(Pawn pawn, WatchMap watch)
    {
        var map=pawn.Map;
        IntVec3 behindDoor=IntVec3.Invalid;
        int candidates=0;
        foreach (var c in GenRadial.RadialCellsAround(pawn.Position,24,false))
        {
            if(!c.InBounds(map) || watch.Lit(c) || !c.Standable(map)
                || c.GetFirstPawn(map)!=null || c.GetEdifice(map) is Building_Door) continue;
            if(Reach(pawn,c,PathEndMode.OnCell)) return TaskFor(JobDefOf.Goto,c,420);
            // PassDoors is only a reachability test. The actual order targets one door.
            if(!behindDoor.IsValid && pawn.CanReach(c,PathEndMode.OnCell,Danger.Deadly,false,false,TraverseMode.PassDoors))
                behindDoor=c;
            if (++candidates>220) break;
        }
        bool canAttack=pawn.meleeVerbs.GetUpdatedAvailableVerbsList(false).Count>0;
        if (behindDoor.IsValid && canAttack &&
            Breach(pawn,behindDoor,true) is Job attack) return attack;
        return Idle(canAttack);
    }
    static Job Breach(Pawn pawn, IntVec3 destination,bool onlyDoors)
    {
        var map=pawn.Map;
        var watch=map.GetComponent<WatchMap>();
        bool share=!onlyDoors;
        if(share && watch.SharedBarrier(pawn,destination) is Building held && Reach(pawn,held))
            return TaskFor(JobDefOf.AttackMelee,held,150);
        if(share && watch.BreachTarget(pawn,destination) is Building known && Reach(pawn,known))
            return TaskFor(JobDefOf.AttackMelee,known,450);
        var mode=onlyDoors ? TraverseMode.PassDoors : TraverseMode.PassAllDestroyableThings;
        using var path=map.pathFinder.FindPathNow(pawn.Position,destination,TraverseParms.For(pawn,Danger.Deadly,mode));
        if(!path.Found) return null;
        for(int i=path.NodesReversed.Count-1; i>=0; --i)
        {
            var block=path.NodesReversed[i].GetEdifice(map);
            if(block==null || block is Building_Door { Open:true }) continue;
            if(block is not Building_Door && block.def.passability!=Traversability.Impassable) continue;
            if (onlyDoors && block is not Building_Door) return null;
            if(!Reach(pawn,block)) return null;
            if(share) watch.RememberBreach(pawn,destination,block);
            return TaskFor(JobDefOf.AttackMelee,block,450);
        }
        return null;
    }
}
