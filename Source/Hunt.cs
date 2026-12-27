namespace Nightwatch;

// Persist each survivor's orders independently from the storyteller's wave clock.
public partial class Risen : Hediff
{
    public bool assault;
    public int alertUntil;
    public IntVec3 heard = IntVec3.Invalid;
    public bool Awake => NW.Now < alertUntil;
    public override string LabelInBrackets => Awake ? "alert" : assault ? "hunting" :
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
        Scribe_Values.Look(ref alertUntil,"alertUntil");
        Scribe_Values.Look(ref heard,"heard",IntVec3.Invalid);
        Scribe_Values.Look(ref nextScream,"nextScream");
        SaveAnimalTraits();
    }
    public void Hear(IntVec3 c)
    {
        alertUntil = NW.Now + 900;
        heard = c;
    }
    public override void Notify_PawnPostApplyDamage(DamageInfo info,float amount)
    {
        if (amount>0 && info.Instigator is Pawn actor && actor.Spawned) Hear(actor.Position);
    }
    public override void Notify_PawnDamagedThing(Thing thing,DamageInfo hit,DamageWorker.DamageResult result)
    {
        if (thing is not Pawn victim || result.totalDamageDealt<=0 || result.deflected || NW.Undead(victim)) return;
        if (hit.Def != DamageDefOf.Bite && !hit.Def.defName.Contains("Bite",StringComparison.OrdinalIgnoreCase)) return;
        bool animal = HuntsAnimals && Mutations.Prey(victim);
        if (!animal && !victim.RaceProps.Humanlike) return;

        // An established infection already owns its death timer. A clean
        // animal gets the same chance to resist even if this bite kills it.
        if (animal && !victim.health.hediffSet.HasHediff(NW.Def<HediffDef>("AnimalFever")) &&
            !Rand.Chance(Rules.AnimalInfectionChance(victim.def.defName,victim.RaceProps.baseHealthScale))) return;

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
        if (!pawn.Spawned || !pawn.IsHashIntervalTick(90,delta)) return;
        var map=pawn.Map;
        var watch=map.GetComponent<WatchMap>();
        if (pawn.needs?.rest != null) pawn.needs.rest.CurLevel=1;
        if (pawn.needs?.food != null) pawn.needs.food.CurLevel=1;
        bool day = !Rules.Night(GenLocalDate.HourInteger(map));
        if (pawn.kindDef.defName=="NW_Screamer" && !pawn.Downed && (!day || Awake)) Scream(watch);
        // Ignore quiet sleepers and distant wanderers in RimWorld's map-wide
        // threat checks. A visible target or any disturbance restores threat.
        bool passive = !Awake && (day ? !pawn.Position.InSunlight(map) && !watch.Lit(pawn.Position)
            : !assault && pawn.CurJobDef!=JobDefOf.AttackMelee &&
                !map.mapPawns.FreeColonistsSpawned.Any(p=>p.Position.InHorDistOf(pawn.Position,18)));
        if(passive && pawn.mindState.duty==null)
            pawn.mindState.duty=new PawnDuty(NW.Def<DutyDef>("Lurking"));
        else if(!passive && pawn.mindState.duty?.def.defName=="NW_Lurking")
            pawn.mindState.duty=null;
        if (day && assault)
        {
            assault=false;
            if (!pawn.Downed) pawn.jobs.StopAll();
        }
        if ((day && pawn.Position.InSunlight(map)) || watch.Lit(pawn.Position))
        {
            pawn.TakeDamage(new DamageInfo(DamageDefOf.Burn, 4f, 2f));
            if (pawn.Spawned && pawn.Downed && !pawn.Dead) pawn.Kill(null);
        }
    }
}

public partial class WatchMap
{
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

    readonly Dictionary<int,IntVec3> positions = new();
    public bool Lit(IntVec3 c)
    {
        for(int i=0;i<devices.Count;i++)
            if(devices[i].Covers(c)) return true;
        return false;
    }
    public void Noise(IntVec3 origin,int radius)
    {
        foreach (var target in map.mapPawns.AllPawnsSpawned)
            if (NW.Undead(target) && target.Position.InHorDistOf(origin,radius)) NW.State(target)?.Hear(origin);
    }
    void ObserveNoise()
    {
        if (Count==0) return;
        foreach (Pawn actor in map.mapPawns.AllPawnsSpawned)
        {
            if(!actor.RaceProps.Humanlike || actor.Downed) continue;
            int radius = 0;
            if(positions.TryGetValue(actor.thingIDNumber,out var old) && old != actor.Position) radius=5;
            positions[actor.thingIDNumber]=actor.Position;
            string job=actor.CurJobDef?.defName;
            if(job is "Mine" or "FinishFrame" or "Repair" or "Deconstruct") radius=12;
            if(actor.equipment?.Primary?.def.IsRangedWeapon==true && NW.Now-actor.LastAttackTargetTick<60) radius=28;
            if(radius>0) Noise(actor.Position,radius);
        }
    }
}

public class Hunt : ThinkNode_JobGiver
{
    static Job TaskFor(JobDef def, LocalTargetInfo target, int duration)
    {
        var task=JobMaker.MakeJob(def,target);
        task.expiryInterval=duration;
        task.maxNumMeleeAttacks=3;
        return task;
    }
    static Job Idle() => JobMaker.MakeJob(JobDefOf.Wait, Rand.Range(75,135));
    static bool Reach(Pawn p,LocalTargetInfo t,PathEndMode end=PathEndMode.Touch)
        => p.CanReach(t,end,Danger.Deadly,false,false,TraverseMode.ByPawn);

    protected override Job TryGiveJob(Pawn pawn)
    {
        var map=pawn.Map;
        var state=NW.State(pawn);
        if (map==null || state==null || pawn.Downed) return Idle();
        var watch=map.GetComponent<WatchMap>();
        var here=pawn.Position;
        bool day=!Rules.Night(GenLocalDate.HourInteger(map));
        bool safe(IntVec3 c) => (!day || !c.InSunlight(map)) && !watch.Lit(c);
        if (!safe(here)) return Shelter(pawn,watch,day);
        if (day && !state.Awake) return Idle();
        // A turned animal missing its jaws may have no usable attack.
        if (NW.Beast(pawn) && pawn.meleeVerbs.GetUpdatedAvailableVerbsList(false).Count==0) return Idle();

        Pawn closest=null, prey=null;
        bool huntsAnimals=state.HuntsAnimals;
        float nearest = !day && state.assault ? float.MaxValue : 16*16;
        float nearestAnimal = nearest;
        foreach(var target in map.mapPawns.AllPawnsSpawned)
        {
            if (target.Downed || target.Dead) continue;
            bool animal=!target.RaceProps.Humanlike;
            if (animal && (!huntsAnimals || !Mutations.Prey(target))) continue;
            float d=here.DistanceToSquared(target.Position);
            if(d >= (animal ? nearestAnimal : nearest)) continue;
            if (animal && target.health.hediffSet.HasHediff(NW.Def<HediffDef>("AnimalFever"))) continue;
            if ((day || !state.assault) && !GenSight.LineOfSight(here,target.Position,map)) continue;
            if(day && (!safe(target.Position) || !GenSight.LineOfSight(here,target.Position,map,true,safe))) continue;
            if (animal) { prey=target; nearestAnimal=d; }
            else { closest=target; nearest=d; }
        }
        if (prey!=null && (pawn.kindDef.defName=="NW_BeastHunter" || nearestAnimal<nearest)) closest=prey;
        if(closest!=null)
        {
            if(pawn.mindState.duty?.def.defName=="NW_Lurking") pawn.mindState.duty=null;
            if (Reach(pawn,closest)) return TaskFor(JobDefOf.AttackMelee,closest,day ? 90 : 330);
            if (!day && state.assault)
            {
                var breach=Breach(pawn,closest.Position,false);
                if (breach!=null) return breach;
            }
        }
        if(state.Awake && state.heard.IsValid && !here.InHorDistOf(state.heard,1.5f) && safe(state.heard)
           && (!day || GenSight.LineOfSight(here,state.heard,map,true,safe)) && Reach(pawn,state.heard))
            return TaskFor(JobDefOf.Goto,state.heard,150);
        if(day) return Idle();
        // A trapped animal can otherwise repeatedly finish a walk to its own cell.
        if (CellFinder.TryRandomClosewalkCellNear(here,map,8,out var stroll,c=>c!=here && safe(c) && c.Standable(map)) &&
            stroll!=here && Reach(pawn,stroll,PathEndMode.OnCell))
            return TaskFor(JobDefOf.Goto,stroll,150);
        return Idle();
    }
    static Job Shelter(Pawn pawn, WatchMap watch,bool day)
    {
        var map=pawn.Map;
        IntVec3 behindDoor=IntVec3.Invalid;
        int candidates=0;
        foreach (var c in GenRadial.RadialCellsAround(pawn.Position,24,false))
        {
            if(!c.InBounds(map) || (day && !c.Roofed(map)) || watch.Lit(c) || !c.Standable(map)
                || c.GetFirstPawn(map)!=null || c.GetEdifice(map) is Building_Door) continue;
            if(Reach(pawn,c,PathEndMode.OnCell)) return TaskFor(JobDefOf.Goto,c,420);
            // PassDoors is only a reachability test. The actual order targets one door.
            if(!behindDoor.IsValid && pawn.CanReach(c,PathEndMode.OnCell,Danger.Deadly,false,false,TraverseMode.PassDoors))
                behindDoor=c;
            if (++candidates>220) break;
        }
        if (behindDoor.IsValid && Breach(pawn,behindDoor,true) is Job attack) return attack;
        return Idle();
    }
    static Job Breach(Pawn pawn, IntVec3 destination,bool onlyDoors)
    {
        var map=pawn.Map;
        var mode=onlyDoors ? TraverseMode.PassDoors : TraverseMode.PassAllDestroyableThings;
        using var path=map.pathFinder.FindPathNow(pawn.Position,destination,TraverseParms.For(pawn,Danger.Deadly,mode));
        if(!path.Found) return null;
        for(int i=path.NodesReversed.Count-1; i>=0; --i)
        {
            var block=path.NodesReversed[i].GetEdifice(map);
            if(block==null || block is Building_Door { Open:true }) continue;
            if(block is not Building_Door && block.def.passability!=Traversability.Impassable) continue;
            if (onlyDoors && block is not Building_Door) return null;
            return Reach(pawn,block) ? TaskFor(JobDefOf.AttackMelee,block,450) : null;
        }
        return null;
    }
}
