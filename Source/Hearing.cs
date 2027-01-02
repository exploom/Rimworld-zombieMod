namespace Nightwatch;

// Use gameplay events even when the player is looking at another map.
// Respect replacement joy drivers supplied by other mods.
[StaticConstructorOnStartup]
static class NoiseSources
{
    static NoiseSources()
    {
        var shoes=DefDatabase<JobDef>.GetNamedSilentFail("Play_Horseshoes");
        if(shoes?.driverClass==typeof(JobDriver_PlayHorseshoes))
            shoes.driverClass=typeof(HorseshoeGame);
        foreach(var race in DefDatabase<ThingDef>.AllDefsListForReading)
            if(race.race?.Humanlike==true && race.comps?.Any(c=>c.compClass==typeof(ShotNoise))!=true)
                race.comps=[..race.comps??[],new CompProperties(typeof(ShotNoise))];
    }
}

public sealed class HorseshoeGame : JobDriver_PlayHorseshoes
{
    protected override void WatchTickAction(int delta)
    {
        if(pawn.IsHashIntervalTick(400,delta) && pawn.Spawned)
            pawn.Map.GetComponent<WatchMap>().Noise(TargetA.Cell,8);
        base.WatchTickAction(delta);
    }
}

public sealed partial class ShotNoise : ThingComp
{
    public override void Notify_UsedVerb(Pawn pawn,Verb verb)
    {
        if(pawn.Spawned && verb?.EquipmentSource?.def.IsRangedWeapon==true && !verb.verbProps.IsMeleeAttack)
            pawn.Map.GetComponent<WatchMap>().Gunfire(pawn.Position,verb.EquipmentSource.def,false);
    }
}

// Traverse the acoustic field once per distinct event. Costs are tenths of
// a tile. A closed barrier transmits weaker sound even if it blocks movement.
internal sealed class SoundField
{
    readonly Map map;
    readonly int width;
    readonly int[] distance, loss, stamp;
    // Integer costs only increase. Pop one distance bucket at a time instead of
    // maintaining a heap for every reachable tile in a burst of gunfire.
    List<int>[] buckets=new List<int>[Rules.Loud*10+1];
#if NW_TEST
    readonly PriorityQueue<int,int> reference=new();
    internal bool useHeap;
#endif
    int cursor;
    void Push(int cell,int cost)
    {
#if NW_TEST
        if(useHeap){reference.Enqueue(cell,cost);return;}
#endif
        if(cost>=buckets.Length) Array.Resize(ref buckets,cost+1);
        (buckets[cost]??=new()).Add(cell);
    }
    bool Pop(int budget,out int cell,out int cost)
    {
#if NW_TEST
        if(useHeap) return reference.TryDequeue(out cell,out cost);
#endif
        while(cursor<=budget && cursor<buckets.Length)
        {
            if(buckets[cursor] is {Count:>0} entries)
            {
                cell=entries[^1];
                entries.RemoveAt(entries.Count-1);
                cost=cursor;
                return true;
            }
            cursor++;
        }
        cell=cost=0;
        return false;
    }
    int generation;
    readonly bool exploredOnly;
    internal SoundField(Map map,bool exploredOnly=false)
    {
        this.exploredOnly=exploredOnly;
        this.map=map;
        width=map.Size.x;
        int n=width*map.Size.z;
        distance=new int[n]; loss=new int[n]; stamp=new int[n];
    }

    internal static int Barrier(Building b)
    {
        if(b==null || b is Building_Door { Open:true }) return 0;
        if(b is not Building_Door && !b.def.building.isWall && b.def.Fillage!=FillCategory.Full) return 0;
        if(b.def.defName=="NW_Palisade") return 35;
        if(b.def.defName=="NW_Wall") return 100;
        if(b.def.defName is "NW_Shutter" or "NW_Blast") return 80;
        if(b.def.building.isNaturalRock) return 120;
        var stuff=b.Stuff?.stuffProps?.categories;
        int value=stuff?.Contains(StuffCategoryDefOf.Stony)==true?95:
            stuff?.Contains(StuffCategoryDefOf.Metallic)==true?75:
            stuff?.Contains(StuffCategoryDefOf.Woody)==true?45:60;
        return b is Building_Door ? value-15 : value;
    }

    int Prepare(int i)
    {
        if(stamp[i]!=generation)
        {
            stamp[i]=generation;
            distance[i]=int.MaxValue;
            loss[i]=exploredOnly && map.cellIndices.IndexToCell(i).Fogged(map) ? 100000 : Barrier(map.edificeGrid[i]);
        }
        return loss[i];
    }

    internal void Spread(IntVec3 origin,int radius)
    {
        if(++generation==int.MaxValue) { Array.Clear(stamp); generation=1; }
        cursor=0;
        int start=origin.z*width+origin.x;
        Prepare(start);
        distance[start]=0;
        Push(start,0);
        int budget=radius*10;
        while(Pop(budget,out int i,out int cost))
        {
            if(distance[i]!=cost || cost+10>budget) continue;
            int x=i%width;
            for(int dz=-width;dz<=width;dz+=width)
            {
                int row=i+dz;
                if((uint)row>=(uint)distance.Length) continue;
                for(int dx=-1;dx<=1;dx++)
                {
                    if((dx==0 && dz==0) || (uint)(x+dx)>=(uint)width) continue;
                    bool diagonal=dx!=0 && dz!=0;
                    int j=row+dx;
                    int next=cost+(diagonal?14:10)+Prepare(j);
                    if(next>budget || next>=distance[j]) continue;
                    // A diagonal cannot bypass a corner or cross two layers for one cost.
                    if(diagonal && (Prepare(i+dx)>0 || Prepare(row)>0)) continue;
                    distance[j]=next;
                    Push(j,next);
                }
            }
        }
    }

    internal int Cost(IntVec3 c)
    {
        int i=c.z*width+c.x;
        return stamp[i]==generation ? distance[i] : int.MaxValue;
    }
}

public partial class WatchMap
{
    SoundField sound;
    readonly Dictionary<IntVec3,int> recentSounds=new();
    int soundTick=-1;

    public void Noise(IntVec3 origin,int radius)
        => Broadcast(origin,radius,false);

    internal void Broadcast(IntVec3 origin,int radius,bool global)
    {
        if(radius<=0 || !origin.InBounds(map) || Count==0) return;
        if(soundTick!=NW.Now) { soundTick=NW.Now; recentSounds.Clear(); }
        int level=global ? int.MaxValue : radius;
        if(recentSounds.TryGetValue(origin,out int previous) && previous>=level) return;
        recentSounds[origin]=level;
        bool spread=false;
        Risen mother=null,distantMother=null;
        int signal=0;
        foreach(var z in Zombies)
        {
            if(!z.Spawned || z.Downed) continue;
            if(!z.Position.InHorDistOf(origin,radius))
            {
                if(global && NW.State(z) is Risen distant)
                {
                    distant.HearDirection(origin);
                    if(distant.Broodmother && !distant.IsSearching) distantMother=distant;
                }
                continue;
            }
            if(!spread)
            {
                (sound??=new SoundField(map)).Spread(origin,radius);
                spread=true;
            }
            int cost=sound.Cost(z.Position);
            if(NW.State(z) is not Risen listener) continue;
            if(cost>radius*10)
            {
                if(global)
                {
                    listener.HearDirection(origin);
                    if(listener.Broodmother && !listener.IsSearching) distantMother=listener;
                }
                continue;
            }
            int strength=Math.Clamp(radius-cost/15,1,34);
            listener.Hear(origin,strength);
            if(listener.Broodmother && listener.heard==origin) { mother=listener; signal=strength; }
        }
        // Finish local hearing first. A relay is a memory, never another sound.
        if(mother!=null) mother.Relay(origin,signal);
        else if(distantMother!=null) distantMother.Relay(distantMother.bearing,0);
    }

    readonly Dictionary<int,IntVec3> positions=new();
    void ObserveNoise()
    {
        if(Count==0) { positions.Clear(); return; }
        foreach(var actor in Targets(false))
        {
            if(actor.Downed || !actor.Spawned) continue;
            int id=actor.thingIDNumber;
            bool moved=positions.TryGetValue(id,out var old) && old!=actor.Position;
            positions[id]=actor.Position;
            if(moved) Noise(actor.Position,5);
            else if(actor.CurJobDef?.defName is "Mine" or "FinishFrame" or "Repair" or "Deconstruct"
                && actor.CurJob.targetA.IsValid && actor.Position.InHorDistOf(actor.CurJob.targetA.Cell,1.5f)
                && actor.IsHashIntervalTick(90,30))
                Noise(actor.CurJob.targetA.Cell,12);
        }
    }
}

public partial class Risen
{
    int interest, lastStimulus=-1;
    bool pursuing;
    internal void SetPursuit(bool active) => pursuing=active;
    bool wasExposed;
    int nextRelay;
    internal void Relay(IntVec3 origin,int strength)
    {
        if(!Broodmother || !pawn.Spawned || pawn.Dead || pawn.Downed || NW.Now<nextRelay) return;
        nextRelay=NW.Now+180;
#if NW_TEST
        long before=System.Diagnostics.Stopwatch.GetTimestamp();
#endif
        foreach(var other in pawn.Map.GetComponent<WatchMap>().Zombies)
            if(other!=pawn && other.Spawned && !other.Dead && !other.Downed)
            {
                if(strength==0) NW.State(other)?.HearDirection(origin,shared:true);
                else NW.State(other)?.Hear(origin,strength);
            }
#if NW_TEST
        WatchGame.relayTicks+=System.Diagnostics.Stopwatch.GetTimestamp()-before;
#endif
    }
    void Reassess()
    {
        var map=pawn.Map;
        bool day=!Rules.Night(GenLocalDate.HourInteger(map));
        var job=pawn.CurJob;
        var watch=map.GetComponent<WatchMap>();
        if(approaching && (!watch.trackingHorde || watch.AtOutskirts(pawn.Position)))
            drifting=approaching=false;
        bool exposed=watch.Lit(pawn.Position);
        if(exposed)
        {
            if(!wasExposed || pursuing || strikeAt!=0)
            {
                wasExposed=true;
                pursuing=false;
                strikeAt=0;
                victim=null;
                aim=IntVec3.Invalid;
                if(!Feigning) restUntil=0;
                pawn.jobs.StopAll();
            }
            return;
        }
        wasExposed=false;
        if(job==null || Winding) return;
        if(job.def==JobDefOf.AttackMelee && job.targetA.Thing is Pawn target)
        {
            if(target.Map!=map || target.Dead || target.Downed || !pawn.Position.InHorDistOf(target.Position,16)
               || day && watch.Lit(target.Position)
               || !GenSight.LineOfSight(pawn.Position,target.Position,map))
                pawn.jobs.StopAll();
            else See(target);
            return;
        }
        if(!IsSearching && (pursuing || !day && job.def==JobDefOf.AttackMelee))
        {
            pursuing=false;
            pawn.jobs.StopAll();
            return;
        }
        if(job.def==JobDefOf.AttackMelee && job.targetA.Thing is Transmitter targetRadio)
        {
            if(!TargetsRadio(targetRadio,day) || watch.Targets(false).Any(t=>t.Spawned && !t.Downed &&
                pawn.Position.DistanceToSquared(t.Position)<256 && (!day || !watch.Lit(t.Position)) &&
                GenSight.LineOfSight(pawn.Position,t.Position,map))) pawn.jobs.StopAll();
            return;
        }
        if(day && job.def==JobDefOf.AttackMelee && job.targetA.Thing is Building)
        {
            pawn.jobs.StopAll();
            return;
        }
        if(day && signalRunner && job.def==JobDefOf.Goto && IsSearching &&
            (!pursuing || !job.targetA.Cell.InHorDistOf(heard,1.5f))) pawn.jobs.StopAll();
        if(day || job.def!=JobDefOf.Goto && job.def!=JobDefOf.AttackMelee && job.def!=JobDefOf.Wait) return;
        if(job.targetA.Thing is Building barrier && IsSearching &&
            (barrier is Building_Door { Open:true } || pawn.CanReach(heard,PathEndMode.OnCell,Danger.Deadly)
             || watch.SharedBarrier(pawn,heard) is Building held && held!=barrier
                && pawn.CanReach(held,PathEndMode.Touch,Danger.Deadly)))
        {
            pawn.jobs.StopAll();
            return;
        }
        if(IsSearching && ((!pursuing && !pawn.Position.InHorDistOf(heard,1.5f)) ||
            job.def==JobDefOf.Goto && !job.targetA.Cell.InHorDistOf(heard,1.5f)))
        {
            pawn.jobs.StopAll();
            return;
        }
        // A passerby can interrupt wandering or a breach without alerting the rest of the wave.
        foreach(var person in watch.Targets(false))
            if(pawn.Position.DistanceToSquared(person.Position)<256 &&
                person.Spawned && !person.Downed && !person.Dead &&
                !(pursuing && person.Position==heard && job.def==JobDefOf.AttackMelee) &&
                GenSight.LineOfSight(pawn.Position,person.Position,map))
            {
                pawn.jobs.StopAll();
                break;
            }
    }
    internal bool IsSearching => Awake && heard.IsValid;
    void SaveInterest()
    {
        Scribe_Values.Look(ref bearing,"nwBearing",IntVec3.Invalid);
        Scribe_Values.Look(ref bearingUntil,"nwBearingUntil");
        Scribe_Values.Look(ref nextRelay,"nwNextRelay");
        Scribe_Values.Look(ref interest,"nwInterest");
        Scribe_Values.Look(ref lastStimulus,"nwStimulus",-1);
        Scribe_Values.Look(ref pursuing,"nwPursuing");
    }
    public void Hear(IntVec3 source,int strength=10)
    {
        int now=NW.Now;
        int remaining=Math.Max(0,alertUntil-now);
        bool same=remaining>0 && heard.IsValid && heard.InHorDistOf(source,3);
        int faded=Math.Max(0,interest-(now-lastStimulus)/60);
        if(remaining>0 && strength<faded && (!same || strength*2<faded)) return;
        if(same && lastStimulus==now && strength<=interest) return;
        int boost=same && lastStimulus!=now ? Math.Min(450,strength*24) : 0;
        int lifetime=Math.Min(Rules.Hour*2,Math.Max(same?remaining:0,300+strength*82)+boost);
        interest=Math.Max(strength,same?faded:0);
        lastStimulus=now;
        alertUntil=now+lifetime;
        bearingUntil=0;
        heard=source;
    }

    internal void See(Pawn target)
    {
        // Never use a live victim reference as a substitute for line of sight.
        bearingUntil=0;
        heard=target.Position;
        interest=35;
        lastStimulus=NW.Now;
        alertUntil=NW.Now+Rules.Hour;
        if(Broodmother && target.RaceProps.Humanlike && !NW.Undead(target)) Relay(heard,25);
    }
}
