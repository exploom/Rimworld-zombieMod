using Verse.Sound;
namespace Nightwatch;

public class ResetSnare : WorkGiver_Scanner
{
    public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForDef(NW.Def<ThingDef>("Snare"));
    public override Danger MaxPathDanger(Pawn pawn) => Danger.None;
    public override bool ShouldSkip(Pawn pawn,bool forced=false) =>
        !NW.Game.settings.autoReset || !pawn.IsFreeColonist ||
        !pawn.Map.GetComponent<WatchMap>().fort.Any(d=>d.Snare && d.active && d.Owned);
    internal static bool Allowed(Pawn p,Thing t) =>
        NW.Game.settings.autoReset && t.Spawned && t.Map==p.Map && p.IsFreeColonist &&
        t.TryGetComp<FortDevice>() is { Snare:true, active:true, Owned:true } &&
        t.Map.areaManager.Home[t.Position] && !t.IsForbidden(p) && !t.IsBurning() &&
        t.Map.designationManager.DesignationOn(t,DesignationDefOf.Deconstruct)==null &&
        !t.Map.GetComponent<WatchMap>().Zombies.Any(z=>!z.Downed && z.Position.InHorDistOf(t.Position,12));
    public override bool HasJobOnThing(Pawn p,Thing t,bool forced=false) =>
        Allowed(p,t) && p.CanReserveAndReach(t,PathEndMode.Touch,Danger.None);
    public override Job JobOnThing(Pawn p,Thing t,bool forced=false)
    {
        if(!HasJobOnThing(p,t,forced)) return null;
        var job=JobMaker.MakeJob(NW.Def<JobDef>("Operate"),t);
        job.interactableIndex=(int)FortOrder.Reset;
        return job;
    }
}

public sealed class Evacuate : JobDriver
{
    public override bool TryMakePreToilReservations(bool errorOnFailed) =>
        pawn.Reserve(job.targetA,job,1,-1,null,errorOnFailed);
    protected override IEnumerable<Toil> MakeNewToils()
    {
        yield return Toils_Goto.GotoCell(TargetIndex.A,PathEndMode.OnCell);
        yield return Toils_General.Wait(600);
    }
}

public partial class WatchMap
{
    internal bool SoundSiren(bool automatic=false)
    {
        if(!Online || (automatic && NW.Now<nextSiren)) return false;
        nextSiren=NW.Now+300;
        NW.Def<SoundDef>("Siren").PlayOneShotOnCamera();
        return true;
    }

    internal bool RallyValid(IntVec3 c) => c.IsValid && c.InBounds(map) && c.Standable(map) &&
        !c.Fogged(map) && c.GetEdifice(map) is not Building_Door && !c.ContainsStaticFire(map);

    internal sealed class EvacuationResult : IExposable
    {
        internal int id;
        internal string name,reason;
        public EvacuationResult() {}
        internal EvacuationResult(Pawn p,string result)
        {
            id=p.thingIDNumber;
            name=p.LabelShort;
            reason=result;
        }
        public void ExposeData()
        {
            Scribe_Values.Look(ref id,"id");
            Scribe_Values.Look(ref name,"name");
            Scribe_Values.Look(ref reason,"reason");
        }
    }
    internal List<EvacuationResult> evacuation=new();
    internal int evacuationTick;
    internal int SendToRally()
    {
        if(!Online || !RallyValid(rally)) return 0;
        SoundSiren();
        int sent=0;
        evacuation.Clear();
        evacuationTick=NW.Now;
        var spots=new HashSet<IntVec3>();
        foreach(var p in map.mapPawns.FreeColonistsSpawned.ToArray())
        {
            string status=p.Downed?"Downed":p.Drafted?"Drafted":p.InMentalState?"Mental state":
                !p.Awake()?"Asleep":p.carryTracker.CarriedThing is Pawn?"Carrying patient":
                p.CurJobDef==NW.Def<JobDef>("Evacuate")?"Already evacuating":
                !p.jobs.IsCurrentJobPlayerInterruptible()?"Busy":null;
            if(status!=null){evacuation.Add(new(p,status));continue;}
            status="No safe spot";
            foreach(var c in GenRadial.RadialCellsAround(rally,4,true))
            {
                if(!RallyValid(c) || spots.Contains(c) || c.IsForbidden(p) ||
                    c.GetFirstPawn(map) is Pawn occupant && occupant!=p ||
                    Zombies.Any(z=>!z.Downed && z.Position.InHorDistOf(c,3)) ||
                    !p.CanReserveAndReach(c,PathEndMode.OnCell,Danger.Some)) continue;
                if(p.jobs.TryTakeOrderedJob(JobMaker.MakeJob(NW.Def<JobDef>("Evacuate"),c)))
                {
                    sent++;
                    spots.Add(c);
                    status="Order issued";
                }
                else status="Order declined";
                break;
            }
            evacuation.Add(new(p,status));
        }
        foreach(var patient in RescuedPatients()) evacuation.Add(new(patient,"Being rescued"));
        Messages.Message($"Evacuation orders issued to {sent} of {map.mapPawns.FreeColonistsSpawnedCount} colonists. Check stragglers.",
            new TargetInfo(rally,map),MessageTypeDefOf.NeutralEvent,false);
        return sent;
    }
}

public partial class FortDevice
{
    IEnumerable<Gizmo> EmergencyCommands()
    {
        var watch=Watch;
        var siren=Button("Sound siren","Play the settlement warning without moving anyone.",()=>
        {
            if(Owned && Powered) watch.SoundSiren();
        },"Alarm");
        var set=Button("Set rally point","Pick a clear cell for this settlement's evacuation orders.",()=>
        {
            Find.Targeter.BeginTargeting(TargetingParameters.ForCell(),t=>
            {
                if(!Owned || !Powered || Find.CurrentMap!=watch.map || !watch.RallyValid(t.Cell))
                {
                    Messages.Message("Choose a clear, visible cell on this map.",MessageTypeDefOf.RejectInput,false);
                    return;
                }
                watch.rally=t.Cell;
                Messages.Message("Rally point set.",new TargetInfo(t.Cell,watch.map),MessageTypeDefOf.PositiveEvent,false);
            });
        },"Tower");
        var evacuate=Button("Evacuate","Sound the siren and send available undrafted colonists to the rally point for 600 ticks. Check the route first.",()=>
        {
            var target=watch.rally;
            CameraJumper.TryJump(new TargetInfo(target,watch.map));
            Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
                $"Sound the siren and replace current orders for awake, undrafted colonists near or able to reach ({target.x}, {target.z})? Check the route for threats first.",
                ()=>{ if(Owned && Powered && watch.rally==target) watch.SendToRally(); }));
        },"Shutter");
        if(!Powered)
        {
            foreach(var cmd in new[]{siren,set,evacuate}) cmd.Disable("Requires console power.");
        }
        else if(!watch.RallyValid(watch.rally)) evacuate.Disable("Set a clear rally point first.");
        yield return siren;
        yield return set;
        yield return evacuate;
    }
}
