namespace Nightwatch;

// Stored in the job's interactableIndex. Keep the order stable across saves.
internal enum FortOrder { Reset, Fit, Brace, Unbrace, Motor, Raise, Lower, Open, Close, Hold, Release, Wind, Receiver }

public partial class FortDevice
{
    internal static bool BothProjects => NW.Def<ResearchProjectDef>("Mechanical").IsFinished &&
        NW.Def<ResearchProjectDef>("Automation").IsFinished;

    internal IEnumerable<FortOrder> Orders()
    {
        if(Decoy && !Busy)
        {
            yield return FortOrder.Wind;
            if(!receiver && NW.Def<ResearchProjectDef>("Automation").IsFinished) yield return FortOrder.Receiver;
        }
        if (Snare && active) yield return FortOrder.Reset;
        if (Security && DefDatabase<ResearchProjectDef>.GetNamed("Smithing").IsFinished)
            yield return braced ? FortOrder.Unbrace : braceFitted ? FortOrder.Brace : FortOrder.Fit;
        if (Spikes) yield return active ? FortOrder.Lower : FortOrder.Raise;
        if (Shutter)
        {
            if (held) yield return FortOrder.Release;
            else
            {
                yield return Door.Open ? FortOrder.Close : FortOrder.Open;
                yield return FortOrder.Hold;
            }
        }
        if ((Spikes || Shutter) && !motor && BothProjects) yield return FortOrder.Motor;
    }

    internal static string Title(FortOrder order) => order switch {
        FortOrder.Wind => "Wind decoy",
        FortOrder.Receiver => "Fit receiver (1 component)",
        FortOrder.Reset => "Reset snare",
        FortOrder.Fit => "Fit brace (15 steel)",
        FortOrder.Brace => "Brace door",
        FortOrder.Unbrace => "Remove brace",
        FortOrder.Motor => "Install motor (1 component)",
        FortOrder.Raise => "Raise spikes",
        FortOrder.Lower => "Lower spikes",
        FortOrder.Open => "Open shutter",
        FortOrder.Close => "Close shutter",
        FortOrder.Hold => "Hold open",
        _ => "Cancel hold"
    };

    internal static (ThingDef material,int count) Cost(FortOrder order) => order switch {
        FortOrder.Motor or FortOrder.Receiver => (ThingDefOf.ComponentIndustrial,1),
        FortOrder.Fit => (ThingDefOf.Steel,15),
        _ => (null,0)
    };

    internal bool CanWork(Pawn worker) => Owned && worker.IsFreeColonist && !worker.Downed &&
        worker.Awake() && !worker.InMentalState && worker.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation) &&
        worker.CanReserveAndReach(parent,PathEndMode.Touch,Danger.Deadly);

    internal void Order(Pawn worker, FortOrder order)
    {
        if (!CanWork(worker) || !Orders().Contains(order))
        {
            Messages.Message("Order unavailable. Check access, reservations and the device state.",parent,MessageTypeDefOf.RejectInput,false);
            return;
        }
        var (material,count) = Cost(order);
        Thing supply = null;
        if (material != null)
        {
            supply = parent.Map.listerThings.ThingsOfDef(material)
                .Where(t => t.stackCount >= count && !t.IsForbidden(worker) &&
                    worker.CanReserveAndReach(t,PathEndMode.ClosestTouch,Danger.Some,1,count))
                .OrderBy(t => t.Position.DistanceToSquared(worker.Position)).FirstOrDefault();
            if (supply == null)
            {
                Messages.Message($"Need a reachable stack of {count} {material.label}.",parent,MessageTypeDefOf.RejectInput,false);
                return;
            }
        }
        var job = JobMaker.MakeJob(NW.Def<JobDef>("Operate"),parent);
        job.interactableIndex = (int)order;
        if (supply != null) { job.targetB = supply; job.count = count; }
        worker.jobs.TryTakeOrderedJob(job);
    }

    public override IEnumerable<FloatMenuOption> CompFloatMenuOptions(Pawn selPawn)
    {
        if (!selPawn.IsFreeColonist || !Owned) yield break;
        foreach (var order in Orders())
            yield return new FloatMenuOption(Title(order), CanWork(selPawn) ? () => Order(selPawn,order) : null);
    }

    // Existing saves serialize the original Building_Door class. Refit that
    // door only on the player's first paid brace order, never during loading.
    bool RefitLegacyDoor()
    {
        if (parent is not Building_Door old || old.BlockedOpenMomentary) return false;
        var map = old.Map;
        var cell = old.Position;
        var rotation = old.Rotation;
        var replacement = (FortDoor)ThingMaker.MakeThing(old.def,old.Stuff);
        replacement.SetFactionDirect(old.Faction);
        replacement.HitPoints = old.HitPoints;
        replacement.StyleDef = old.StyleDef;
        var paint = old.GetComp<CompColorable>();
        if (paint?.Active == true) replacement.SetColor(paint.Color);
        bool forbidden = old.IsForbidden(Faction.OfPlayer);
        old.DeSpawn(DestroyMode.WillReplace);
        GenSpawn.Spawn(replacement,cell,map,rotation);
        replacement.SetForbidden(forbidden,false);
        return replacement.GetComp<FortDevice>().Perform(FortOrder.Fit);
    }

    internal bool Perform(FortOrder order)
    {
        if (!Owned || !Orders().Contains(order)) return false;
        switch (order)
        {
            case FortOrder.Wind: return ArmDecoy(-1);
            case FortOrder.Receiver: receiver=true; SyncDraw(); break;
            case FortOrder.Fit:
            case FortOrder.Brace:
                if (Door == null) return RefitLegacyDoor();
                if (!Door.Seal()) return false;
                braced = braceFitted = true;
                break;
            case FortOrder.Unbrace:
                braced = false;
                parent.Map.reachability.ClearCache();
                break;
            case FortOrder.Motor:
                motor = true;
                SyncDraw();
                break;
            case FortOrder.Raise:
            case FortOrder.Lower:
                SetActive(manualOn = order == FortOrder.Raise);
                break;
            case FortOrder.Open:
            case FortOrder.Hold:
                Open(order == FortOrder.Hold);
                break;
            case FortOrder.Release:
                held = false;
                Group?.Scan(Watch);
                break;
            case FortOrder.Close: return Close();
            case FortOrder.Reset: active = false; break;
        }
        return true;
    }
}

public sealed class OperateFortification : JobDriver
{
    FortOrder Order => (FortOrder)job.interactableIndex;
    public override bool TryMakePreToilReservations(bool errorOnFailed) =>
        pawn.Reserve(job.targetA,job,1,-1,null,errorOnFailed) &&
        (!job.targetB.IsValid || pawn.Reserve(job.targetB,job,1,job.count,null,errorOnFailed));

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedOrNull(TargetIndex.A);
        if(Order==FortOrder.Reset && !job.playerForced)
            this.FailOn(()=>!ResetSnare.Allowed(pawn,TargetThingA));
        this.FailOn(() => !pawn.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation));
        var (material,count) = FortDevice.Cost(Order);
        if (material != null)
        {
            yield return Toils_Goto.GotoThing(TargetIndex.B,PathEndMode.ClosestTouch).FailOnForbidden(TargetIndex.B);
            yield return Toils_Haul.StartCarryThing(TargetIndex.B,failIfStackCountLessThanJobCount:true);
        }
        yield return Toils_Goto.GotoThing(TargetIndex.A,PathEndMode.Touch);
        yield return Toils_General.Wait(material == null ? 90 : 240,TargetIndex.A)
            .WithProgressBarToilDelay(TargetIndex.A).FailOnCannotTouch(TargetIndex.A,PathEndMode.Touch);
        yield return Toils_General.Do(() =>
        {
            var carried = pawn.carryTracker.CarriedThing;
            if ((material != null && (carried?.def != material || carried.stackCount < count)) ||
                !TargetThingA.TryGetComp<FortDevice>().Perform(Order))
            {
                Messages.Message("Could not finish the order. Check the device and clear the tile.",TargetThingA,MessageTypeDefOf.RejectInput,false);
                EndJobWith(JobCondition.Incompletable);
                return;
            }
            if (material != null) carried.SplitOff(count).Destroy();
        });
    }
}
