namespace Nightwatch;

// Site state belongs to this building. Home wave scheduling never touches it.
public sealed class Transmitter : Building
{
    internal const int Duration=120*60, Warning=15*60, WaveSize=8;
    internal int deadline, release, remaining, delivered;
    int pulse;
    internal IntVec3 entry=IntVec3.Invalid, cache=IntVec3.Invalid;
    internal bool Active=>Spawned && deadline>NW.Now;
    internal bool Ready=>Spawned && deadline==0 && Map.Parent is Site;
    internal string Direction=>entry.IsValid ? Rules.Approach(entry.x,entry.z,Map.Size.x,Map.Size.z) : "blocked edge";
    internal string Status=>$"Final Transmission · {Math.Max(0,deadline-NW.Now+59)/60}s · {HitPoints}/{MaxHitPoints} HP";
    static readonly (string def,int count)[] Supplies={
        ("Gun_AssaultRifle",1),("ComponentIndustrial",6),("MedicineIndustrial",4)
    };

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref deadline,"nwEnd");
        Scribe_Values.Look(ref release,"nwRelease");
        Scribe_Values.Look(ref remaining,"nwRemaining");
        Scribe_Values.Look(ref pulse,"nwNextSignal");
        Scribe_Values.Look(ref entry,"nwEdge",IntVec3.Invalid);
        Scribe_Values.Look(ref cache,"nwCache",IntVec3.Invalid);
        Scribe_Values.Look(ref delivered,"nwDelivered");
    }

    public override void SpawnSetup(Map map,bool respawningAfterLoad)
    {
        base.SpawnSetup(map,respawningAfterLoad);
        if(Active) map.GetComponent<WatchMap>().radio=this;
    }
    public override void DeSpawn(DestroyMode mode=DestroyMode.Vanish)
    {
        if(Spawned)
        {
            var watch=Map.GetComponent<WatchMap>();
            if(watch.radio==this) watch.radio=null;
            if(Active) Abort();
        }
        base.DeSpawn(mode);
    }
    void Abort()
    {
        remaining=0;
        deadline=-1;
        Map.GetComponent<WatchMap>().radio=null;
        Messages.Message("Final Transmission failed. The cache signal was lost.",new TargetInfo(Position,Map),MessageTypeDefOf.NegativeEvent,false);
    }
    bool EdgeCell(IntVec3 c) => c.InBounds(Map) && c.OnEdge(Map) && c.Standable(Map) &&
        !c.Fogged(Map) && c.GetFirstPawn(Map)==null && c.GetEdifice(Map)==null &&
        !Map.mapPawns.FreeColonistsSpawned.Any(p=>c.InHorDistOf(p.Position,16)) &&
        Map.reachability.CanReach(c,Position,PathEndMode.Touch,TraverseParms.For(TraverseMode.NoPassClosedDoors));
    IntVec3 Approach()
    {
        // Prefer an exposed lane over sending the entire group behind a wall.
        var nearest=IntVec3.Invalid;
        foreach(var c in CellRect.WholeMap(Map).EdgeCells.OrderBy(c=>c.DistanceToSquared(Position)))
        {
            if(nearest.IsValid && c.DistanceTo(Position)>nearest.DistanceTo(Position)+14) break;
            if(!EdgeCell(c)) continue;
            if(!nearest.IsValid) nearest=c;
            if(GenSight.LineOfSight(c,Position,Map)) return c;
        }
        return nearest;
    }
    IntVec3 CacheSpot()
    {
        foreach(var c in GenRadial.RadialCellsAround(Position,10,false))
            if(c.InBounds(Map) && c.Standable(Map) && c.GetEdifice(Map)==null && !c.Fogged(Map) &&
                !c.ContainsStaticFire(Map) && Map.reachability.CanReach(c,Position,PathEndMode.Touch,TraverseParms.For(TraverseMode.PassDoors)))
                return c;
        return IntVec3.Invalid;
    }
    internal bool StartSignal()
    {
        if(!Ready || Map.GetComponent<WatchMap>().radio!=null) return false;
        entry=Approach();
        cache=CacheSpot();
        if(!entry.IsValid || !cache.IsValid)
        {
            Messages.Message("No clear approach or cache site. Clear a route and try again.",this,MessageTypeDefOf.RejectInput,false);
            return false;
        }
        deadline=NW.Now+Duration;
        remaining=WaveSize;
        release=NW.Now+Warning;
        Map.GetComponent<WatchMap>().radio=this;
        Signal();
        NW.Letter("Final Transmission",$"Protect the radio for 120 seconds. Eight zombies will enter from the {Direction} in 15 seconds. The radio works unattended.",new LookTargets(new[]{new TargetInfo(this),new TargetInfo(entry,Map)}),true);
        return true;
    }
    void Signal()
    {
        pulse=NW.Now+180;
        Map.GetComponent<WatchMap>().Broadcast(Position,Rules.Loud,true);
        FleckMaker.Static(Position,Map,FleckDefOf.PsycastAreaEffect,1.8f);
    }
    void Admit()
    {
        int placed=0;
        foreach(var c in GenRadial.RadialCellsAround(entry,6,true))
        {
            if(!EdgeCell(c)) continue;
            var z=NW.Spawn(Map,c,kind:NW.ArrivalKind());
            remaining--;
            var state=NW.State(z);
            state.signalRunner=true;
            state.HearDirection(Position);
            if(remaining==0 || ++placed>=2) break;
        }
        if(placed>0 || remaining==0) return;
        entry=Approach();
        if(!entry.IsValid || NW.Now+Warning>=deadline) { remaining=0; return; }
        release=NW.Now+Warning;
        Messages.Message($"Blocked route. {remaining} redirected to the {Direction} in 15 seconds.",
            new TargetInfo(entry,Map),MessageTypeDefOf.ThreatSmall,false);
    }
    void Reveal()
    {
        remaining=0;
        Map.GetComponent<WatchMap>().radio=null;
        if(!cache.IsValid || !cache.Standable(Map) || cache.GetEdifice(Map)!=null || cache.ContainsStaticFire(Map) ||
           !Map.reachability.CanReach(cache,Position,PathEndMode.Touch,TraverseParms.For(TraverseMode.PassDoors)))
            cache=CacheSpot();
        if(!cache.IsValid) return;
        while(delivered<Supplies.Length)
        {
            var (id,count)=Supplies[delivered];
            var item=ThingMaker.MakeThing(DefDatabase<ThingDef>.GetNamed(id));
            item.stackCount=count;
            if(!GenPlace.TryPlaceThing(item,cache,Map,ThingPlaceMode.Near))
            {
                item.Destroy();
                cache=IntVec3.Invalid;
                return;
            }
            delivered++;
        }
        NW.Letter("Final Transmission complete","The cache is open. Collect the assault rifle, six components and four units of medicine before leaving.",new TargetInfo(cache,Map));
    }

    protected override void Tick()
    {
        base.Tick();
        if(!Spawned || deadline<=0 || delivered==Supplies.Length || (NW.Now%30!=0 && NW.Now!=deadline)) return;
        AdvanceSignal();
    }
    internal void AdvanceSignal()
    {
        if(!Spawned || deadline<=0 || delivered==Supplies.Length) return;
        if(Map.GetComponent<WatchMap>().SurvivorsHere==0 && delivered==0) { Abort(); return; }
        if(NW.Now>=deadline) { Reveal(); return; }
        if(remaining>0 && NW.Now>=release) Admit();
        if(NW.Now>=pulse) Signal();
    }
    public override string GetInspectString()
    {
        string state=Ready ? "Ready · select Start broadcast" : deadline<0 ? "Signal lost" :
            delivered==Supplies.Length ? "Cache revealed" : Active ? Status : "Waiting for a clear cache site";
        if(Active && remaining>0) state+=$"\n{remaining} from the {Direction} · {Math.Max(0,release-NW.Now+59)/60}s";
        return (base.GetInspectString()+"\n"+state).Trim();
    }
    internal bool CanUse(Pawn p)=>Ready && p.Map==Map && p.IsFreeColonist && p.Awake() && !p.Downed &&
        !p.InMentalState && p.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation) &&
        p.CanReserveAndReach(this,PathEndMode.Touch,Danger.Deadly);
    void Confirm(Pawn p)
    {
        if(!CanUse(p)) return;
        var edge=Approach();
        if(!edge.IsValid) { Messages.Message("No clear approach to the radio.",this,MessageTypeDefOf.RejectInput,false);return; }
        string direction=Rules.Approach(edge.x,edge.z,Map.Size.x,Map.Size.z);
        Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
            $"Start Final Transmission? The signal attracts local zombies and eight more from the {direction} after a 15-second warning. Defend this radio for two minutes at normal speed. Leaving or losing it forfeits the military cache.",
            ()=>{if(CanUse(p)) p.jobs.TryTakeOrderedJob(JobMaker.MakeJob(NW.Def<JobDef>("Transmit"),this));}));
    }
    public override IEnumerable<Gizmo> GetGizmos()
    {
        foreach(var g in base.GetGizmos()) yield return g;
        if(!Ready) yield break;
        yield return new Command_Action{
            defaultLabel="Start broadcast",defaultDesc="Choose someone to activate this radio. Everyone can defend it once the broadcast starts.",
            icon=def.uiIcon,action=()=>{
                var options=Map.mapPawns.FreeColonistsSpawned.Where(CanUse).Select(p=>new FloatMenuOption(p.LabelShort,()=>Confirm(p))).ToList();
                if(options.Count>0) Find.WindowStack.Add(new FloatMenu(options));
                else Messages.Message("No available colonist can reach the transmitter.",this,MessageTypeDefOf.RejectInput,false);
            }
        };
    }
}
public sealed class StartTransmission : JobDriver
{
    public override bool TryMakePreToilReservations(bool errorOnFailed)=>pawn.Reserve(job.targetA,job,1,-1,null,errorOnFailed);
    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedOrNull(TargetIndex.A);
        this.FailOn(()=>TargetThingA is not Transmitter {Ready:true} || !pawn.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation));
        yield return Toils_Goto.GotoThing(TargetIndex.A,PathEndMode.Touch);
        yield return Toils_General.Wait(60,TargetIndex.A).WithProgressBarToilDelay(TargetIndex.A).FailOnCannotTouch(TargetIndex.A,PathEndMode.Touch);
        yield return Toils_General.Do(()=>((Transmitter)TargetThingA).StartSignal());
    }
}
public sealed class Alert_Transmission : Alert
{
    Transmitter Current=>Find.CurrentMap?.GetComponent<WatchMap>()?.radio;
    public override AlertReport GetReport()=>Current is {Active:true} radio ? radio : AlertReport.Inactive;
    public override string GetLabel()=>Current is { } r ? $"Radio · {Math.Max(0,r.deadline-NW.Now+59)/60}s · {r.HitPoints} HP" : "Defend radio";
    public override TaggedString GetExplanation()=>Current?.GetInspectString()??"Protect the radio.";
}

public partial class WatchMap
{
    internal Transmitter radio;
}

public partial class Risen
{
    internal bool signalRunner;
    internal bool TargetsRadio(Transmitter radio,bool day)=>radio is {Active:true} && IsSearching && heard==radio.Position &&
        (!day || (!pawn.Map.GetComponent<WatchMap>().Lit(heard) && GenSight.LineOfSight(pawn.Position,heard,pawn.Map,true,
            c=>!pawn.Map.GetComponent<WatchMap>().Lit(c))));
}
