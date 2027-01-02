using Verse.Sound;

namespace Nightwatch;

internal static class Lures
{
    internal static readonly string[] Modes={"Low","Medium","Maximum"};
    internal static string Describe(int mode)
    {
        string reach=mode==2 ? "whole map" : Rules.DecoyRange(mode)+" tiles";
        return $"{Modes[mode]} · {reach} · {Rules.DecoyWatts(mode)} W · {Rules.DecoyCooldown(mode)/60}s cooldown";
    }

    internal static void Pulse(Map map,IntVec3 cell,int range)
    {
        map.GetComponent<WatchMap>().Broadcast(cell,Math.Min(range,Rules.Loud),range==Rules.MapWide);
        NW.Def<SoundDef>("Rattle").PlayOneShot(new TargetInfo(cell,map));
        FleckMaker.ThrowMicroSparks(cell.ToVector3Shifted(),map);
    }
}

public partial class FortDevice
{
    internal bool Decoy=>Id=="NW_Decoy";
    internal bool receiver;
    int delay=10, mode=1, lockedMode=-1, start, finish, nextPulse;
    internal bool Busy=>finish>0 || NW.Now<cooldown;
    bool ReadyRemote=>Owned && receiver && Watch.Online && Power.PowerOn;
    internal bool CanTrigger=>!Busy && ReadyRemote;
    internal string DecoyStatus
    {
        get
        {
            string timer=NW.Now<start ? $"Starts in {Seconds(start)}s" :
                finish>0 ? $"Ringing · {Seconds(finish)}s left" :
                cooldown>NW.Now ? $"Cooling down · {Seconds(cooldown)}s" : $"Ready · {delay}s delay";
            if(!receiver || finish>0 && lockedMode<0)
                return timer+"\n"+(finish>0?"Hand-wound":"Wind by hand")+" · 28 tiles";
            var detail=finish>0 ? Lures.Describe(lockedMode) : "Wind by hand · 28 tiles";
            if(finish==0 && !Busy && ReadyRemote) detail+=" · Remote ready";
            if(!Power.PowerOn) detail+=" · Receiver offline";
            else if(finish==0 && !Watch.Online) detail+=" · Console offline";
            return timer+"\n"+detail;
        }
    }
    static int Seconds(int until)=>Math.Max(0,(until-NW.Now+59)/60);
    void SaveDecoy()
    {
        Scribe_Values.Look(ref receiver,"nwReceiver");
        Scribe_Values.Look(ref mode,"nwMode",1);
        Scribe_Values.Look(ref lockedMode,"nwRunningMode",-1);
        Scribe_Values.Look(ref delay,"nwDelay",10);
        Scribe_Values.Look(ref start,"nwStart");
        Scribe_Values.Look(ref finish,"nwFinish");
        Scribe_Values.Look(ref nextPulse,"nwPulse");
    }
    void SyncDecoyPower()
    {
        Power.PowerOutput=!receiver ? 0 : lockedMode>=0 && NW.Now>=start && NW.Now<finish
            ? -Rules.DecoyWatts(lockedMode) : -10;
    }

    internal bool ArmDecoy(int setting)
    {
        if(!Owned || Busy || (setting>=0 && !ReadyRemote)) return false;
        lockedMode=setting;
        if(setting>=0) mode=setting;
        start=nextPulse=NW.Now+delay*60;
        finish=start+(setting<0 ? 900 : 1200);
        cooldown=finish+(setting<0 ? 0 : Rules.DecoyCooldown(setting));
        SyncDraw();
        Messages.Message($"Decoy armed · starts in {delay}s",parent,MessageTypeDefOf.TaskCompletion,false);
        return true;
    }

    void CancelDecoy()
    {
        if(finish==0) return;
        if(NW.Now<start) cooldown=0;
        finish=start=nextPulse=0;
        lockedMode=-1;
        SyncDraw();
    }

    void TickDecoy()
    {
        if(finish==0 || !parent.Spawned) return;
        if(NW.Now>=finish || !Owned) { CancelDecoy(); return; }
        if(NW.Now<nextPulse) return;
        SyncDraw();
        // Allow the power net to react to the new load before the first pulse.
        if(lockedMode>=0 && nextPulse==start)
        {
            nextPulse=NW.Now+1;
            return;
        }
        nextPulse=NW.Now+120;
        if(lockedMode>=0 && !Power.PowerOn) return;
        Lures.Pulse(parent.Map,parent.Position,lockedMode<0 ? 28 : Rules.DecoyRange(lockedMode));
    }

    void RemoteMenu()
    {
        if(!ReadyRemote || Busy) return;
        var choices=new List<FloatMenuOption>();
        foreach(int level in Enumerable.Range(0,3))
            choices.Add(new FloatMenuOption($"Arm in {delay}s · "+Lures.Describe(level),()=>{
                ArmDecoy(level);
            }));
        Find.WindowStack.Add(new FloatMenu(choices));
    }

    IEnumerable<Gizmo> DecoyCommands()
    {
        if(Console)
        {
            var remote=Button("Noise decoys","Select a receiver, then choose its power level.",()=>{
                var options=Watch.fort.Where(d=>d.Decoy && d.receiver && d.Owned).Select(d=>
                    new FloatMenuOption($"Decoy ({d.parent.Position.x}, {d.parent.Position.z}) · "+
                        (d.Busy || !d.ReadyRemote ? d.DecoyStatus.Replace("\n"," · ") : $"arm in {d.delay}s"),
                        !d.Busy && d.ReadyRemote ? ()=>d.RemoteMenu() : null)).ToList();
                if(options.Count!=0) Find.WindowStack.Add(new FloatMenu(options));
                else Messages.Message("Fit a receiver to a noise decoy first.",parent,MessageTypeDefOf.RejectInput,false);
            },"Decoy");
            if(!Powered) remote.Disable("Requires console power.");
            yield return remote;
            yield break;
        }
        if(finish>0)
        {
            yield return Button("Stop decoy","Cancel the countdown or silence an active decoy.",CancelDecoy);
            yield break;
        }
        if(Busy) yield break;
        yield return Button($"Delay · {delay}s","Choose a delay in seconds at normal speed.",()=>
            Find.WindowStack.Add(new FloatMenu(new[]{0,5,10,20,30,60}.Select(s=>new FloatMenuOption(
                s==0?"Immediate":s+" seconds",()=>delay=s)).ToList())));
        if(!receiver) yield break;
        var trigger=Button("Remote start","Choose reach, electricity use and cooldown.",RemoteMenu,"Console");
        if(!ReadyRemote) trigger.Disable("Requires power at the console and the decoy.");
        yield return trigger;
    }
}

// A thrown device has no combat verb. Only its landing can attract the dead.
public sealed partial class ShotNoise
{
    internal static ThingDef Supply=>NW.Def<ThingDef>("Rattle");
    internal static InventoryStockGroupDef Stock=>NW.Def<InventoryStockGroupDef>("Rattles");
    internal static void SetTarget(Pawn p,int count)
    {
        p.inventoryStock.SetCountForGroup(Stock,count);
        p.mindState.nextInventoryStockTick=0;
        if(p.CurJob is Job job && job.def==JobDefOf.TakeCountToInventory &&
           !job.playerForced && job.targetA.Thing?.def==Supply && job.count>count-p.inventory.Count(Supply))
            p.jobs.EndCurrentJob(JobCondition.InterruptForced,startNewJob:false);
    }
    public override void CompTick()
    {
        // Vanilla captures the pickup count in a toil when the job starts.
        // Cancel obsolete automatic orders so the stock tracker can recalculate.
        if(parent is not Pawn p || p.CurJob is not Job job || job.def!=JobDefOf.TakeCountToInventory ||
           job.playerForced || job.targetA.Thing is not Thing stack || stack.def!=Supply ||
           !p.Spawned || p.inventoryStock==null || !p.IsFreeColonist) return;
        job.checkEncumbrance=true;
        int need=p.inventoryStock.GetDesiredCountForGroup(Stock)-p.inventory.Count(Supply);
        bool unavailable=stack.Map!=p.Map || stack.IsForbidden(p) || stack.Position.GetDangerFor(p,p.Map)==Danger.Deadly ||
            MassUtility.CountToPickUpUntilOverEncumbered(p,stack)<=0;
        if(!unavailable && !p.Drafted && job.count<=need) return;
        p.mindState.nextInventoryStockTick=unavailable ? NW.Now+600 : 0;
        p.jobs.EndCurrentJob(JobCondition.InterruptForced,startNewJob:false);
    }
    internal static bool CanThrow(Pawn p,IntVec3 cell)=>p.Spawned && p.Drafted && !p.Downed && !p.InMentalState &&
        p.inventory.Count(Supply)>0 && cell.InBounds(p.Map) && !cell.Fogged(p.Map) &&
        cell.Standable(p.Map) && cell!=p.Position && p.Position.InHorDistOf(cell,16) &&
        GenSight.LineOfSight(p.Position,cell,p.Map) && p.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation);

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        if(parent is not Pawn p || !p.Spawned || !p.IsFreeColonist || p.inventoryStock==null || p.inventory==null) yield break;
        int have=p.inventory.Count(Supply);
        if(!p.Drafted)
        {
            int goal=p.inventoryStock.GetDesiredCountForGroup(Stock);
            yield return new Command_Action {
                defaultLabel=$"Decoys · {have}/{goal}",icon=Supply.uiIcon,
                defaultDesc="Choose how many throwable decoys to keep in inventory. Undrafted colonists restock from available supplies.",
                action=()=>Find.WindowStack.Add(new FloatMenu(Enumerable.Range(0,Stock.max+1).Select(n=>
                    new FloatMenuOption(n==0?"Do not restock":$"Carry {n}",()=>SetTarget(p,n))).ToList()))
            };
            yield break;
        }
        if(have==0) yield break;
        yield return new Command_Action {
            defaultLabel=$"Throw decoy ({have})", icon=Supply.uiIcon,
            defaultDesc="Throw up to 16 tiles. Rattles for 5 seconds. The sound reaches 18 tiles in the open.",
            action=()=>Find.Targeter.BeginTargeting(TargetingParameters.ForCell(),t=>{
                if(p.Map!=Find.CurrentMap || !CanThrow(p,t.Cell)) return;
                p.jobs.TryTakeOrderedJob(JobMaker.MakeJob(NW.Def<JobDef>("Toss"),t.Cell));
            },t=>GenDraw.DrawRadiusRing(p.Position,16),t=>p.Map==Find.CurrentMap && CanThrow(p,t.Cell),p)
        };
    }
}

public sealed class Toss : JobDriver
{
    public override bool TryMakePreToilReservations(bool errorOnFailed)=>true;
    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOn(()=>!ShotNoise.CanThrow(pawn,job.targetA.Cell));
        yield return Toils_General.Wait(30,TargetIndex.A).WithProgressBarToilDelay(TargetIndex.A);
        yield return Toils_General.Do(()=>{
            var item=pawn.inventory.innerContainer.FirstOrDefault(i=>i.def==ShotNoise.Supply);
            if(item==null || !ShotNoise.CanThrow(pawn,job.targetA.Cell)) return;
            var flight=(ThrownLure)GenSpawn.Spawn(NW.Def<ThingDef>("LureFlight"),pawn.Position,pawn.Map);
            flight.Launch(pawn,job.targetA,job.targetA,ProjectileHitFlags.IntendedTarget);
            item.SplitOff(1).Destroy();
        });
    }
}

public sealed class ThrownLure : Projectile
{
    protected override void Impact(Thing hitThing,bool blockedByShield=false)
    {
        if(!blockedByShield) GenSpawn.Spawn(NW.Def<ThingDef>("Ringing"),Position,Map);
        Destroy();
    }
}

public sealed class Ringing : ThingWithComps
{
    int until,next;
    public override void SpawnSetup(Map map,bool respawningAfterLoad)
    {
        base.SpawnSetup(map,respawningAfterLoad);
        if(!respawningAfterLoad) { until=NW.Now+300; next=NW.Now; }
    }
    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref until,"nwUntil");
        Scribe_Values.Look(ref next,"nwNext");
    }
    protected override void Tick()
    {
        if(NW.Now>=until) { Destroy(); return; }
        if(NW.Now<next) return;
        next=NW.Now+120;
        Lures.Pulse(Map,Position,18);
    }
}
