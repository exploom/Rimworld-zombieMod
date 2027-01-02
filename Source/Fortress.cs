using UnityEngine;
namespace Nightwatch;

// A console is one client of the settlement's groups. Destroying it does not
// destroy the groups or stop the local sensor circuits.
public partial class WatchMap
{
    internal readonly List<FortDevice> fort = new();
    internal List<DefenseGroup> groups = new();
    int nextGroup = 1;
    internal bool Online => fort.Any(d => d.Console && d.Owned && d.Powered);

    void SaveFortress()
    {
        Scribe_Values.Look(ref nextGroup, "nwNextGroup", 1);
        Scribe_Collections.Look(ref groups, "nwGroups", LookMode.Deep);
        groups ??= new();
    }

    internal DefenseGroup NewGroup()
    {
        var g = new DefenseGroup();
        do { g.id = nextGroup++; g.name = "Gate " + g.id; }
        while (groups.Any(other => other.name.Equals(g.name,StringComparison.OrdinalIgnoreCase)));
        groups.Add(g);
        return g;
    }

    internal void TickFortress()
    {
        // Reconnection and research can refresh the vanilla component's draw.
        foreach (var d in fort) d.SyncDraw();
        foreach (var group in groups) group.Scan(this);
    }
}

public sealed class DefenseGroup : IExposable
{
    public string name;
    public int id;
    public GateMode mode;
    public bool hostiles;
    public bool siren;
    // Confirmations apply to individual open shutters, never to future links.
    public bool alarm, lockdown;
    internal bool signal, awaitingShutter;
    internal int openOrders, unpoweredOrders;
    int nextNotice;
    public string ModeLabel => mode == GateMode.Confirm ? "Confirm closure" : mode.ToString();
    public string Filter => hostiles ? "All hostiles" : "Zombies only";
    public string Status => openOrders > 0 ? (unpoweredOrders > 0 ? "Open • no power" : "Closure blocked") :
        lockdown ? "Lockdown" : !signal ? "No signal" :
        !alarm ? "Clear" : Pending ? "Confirm closure" : "Contact";
    public bool Pending => awaitingShutter && signal && alarm && mode == GateMode.Confirm && !lockdown;

    public void ExposeData()
    {
        Scribe_Values.Look(ref id,"id");
        Scribe_Values.Look(ref name,"name");
        Scribe_Values.Look(ref mode,"mode",GateMode.Confirm);
        Scribe_Values.Look(ref hostiles,"hostiles");
        Scribe_Values.Look(ref siren,"nwSiren");
        Scribe_Values.Look(ref alarm,"alarm");
        Scribe_Values.Look(ref lockdown,"lockdown");
    }

    public IEnumerable<FortDevice> Members(WatchMap watch) =>
        watch.fort.Where(d => d.groupId == id && d.Owned);

    internal int SetHolds(WatchMap watch,bool hold)
    {
        var missed=new List<TargetInfo>();
        int done=0;
        foreach(var device in Members(watch))
        {
            if(!device.Shutter) continue;
            if(!device.Powered) { missed.Add(device.parent); continue; }
            if(hold) device.Open(true);
            else device.held=false;
            done++;
        }
        Scan(watch);
        string result=$"{name} · {(hold?"Hold open":"Cancel hold")} applied to {done} of {done+missed.Count} shutters.";
        if(missed.Count>0)
            Messages.Message(result+$" {missed.Count} without power. Click to locate.",new LookTargets(missed),MessageTypeDefOf.RejectInput,false);
        else Messages.Message(result,MessageTypeDefOf.TaskCompletion,false);
        return done;
    }

    internal void SetLockdown(WatchMap watch, bool value)
    {
        if (lockdown == value) return;
        lockdown = value;
        if (!value)
        {
            // Ending a lockdown is an explicit reset, even during a sensor outage.
            // A live contact can still reactivate the group in the scan below.
            alarm = false;
            foreach (var d in Members(watch))
                if (d.Light || d.Spikes) d.restorePending = true;
        }
        Scan(watch);
    }

    internal void Confirm(WatchMap watch)
    {
        Scan(watch);
        if (!Pending) return;
        foreach (var d in Members(watch))
            if (d.Shutter && d.Door.Open && !d.held) d.closeOrdered = true;
        Scan(watch);
    }

    internal bool NeedsClosure(FortDevice d) => d.Shutter && d.Door.Open && !d.held &&
        (lockdown || d.closeOrdered || (signal && alarm && mode == GateMode.Automatic));

    public void Scan(WatchMap watch)
    {
        var links = Members(watch);
        Pawn target = null;
        bool sensor = false, missing = false;
        foreach (var d in links)
        {
            if (!d.Sensor) continue;
            sensor = true;
            if (!d.Powered) { missing = true; continue; }
            target = d.Contact(hostiles);
            if (target != null) break;
        }

        signal = target != null || (sensor && !missing);
        awaitingShutter = target != null && links.Any(d => d.Shutter && d.Door.Open && !d.held && !d.closeOrdered);
        if (target!=null && !alarm && siren) watch.SoundSiren(true);
        if (signal || !sensor) alarm = target != null;
        if (target != null && NW.Now >= nextNotice)
        {
            nextNotice = NW.Now + Rules.Hour;
            string action = Pending
                ? " Confirm closure at the console or close locally." : "";
            Messages.Message(name + " detected " + target.LabelShort + "." + action, target,
                MessageTypeDefOf.ThreatSmall, false);
        }
        openOrders = unpoweredOrders = 0;
        foreach (var d in links)
        {
            if (d.Sensor) continue;
            if (d.Shutter)
            {
                if (mode != GateMode.Confirm || d.held || !d.Door.Open) d.closeOrdered = false;
                if (!NeedsClosure(d)) continue;
                if (d.Powered)
                {
                    var response = lockdown ? GateMode.Automatic : mode;
                    if (Rules.AutoClose(response,d.closeOrdered,d.held,d.Door.BlockedOpenMomentary)) d.Close();
                    else d.NotifyBlocked();
                }
                if (!d.Door.Open) continue;
                openOrders++;
                if (!d.Powered) unpoweredOrders++;
            }
            else if (d.Powered && (lockdown || signal || !sensor || mode == GateMode.Manual || d.restorePending))
            {
                d.SetActive(d.manualOn || lockdown || (mode != GateMode.Manual && signal && alarm));
                d.restorePending = false;
            }
        }
    }
}

public class FortDoor : Building_Door
{
    FortDevice device;
    bool Shutter => def.defName == "NW_Shutter";
    bool Secured => Shutter || device?.braced == true;
    public override void SpawnSetup(Map map, bool respawningAfterLoad)
    {
        device = GetComp<FortDevice>();
        base.SpawnSetup(map, respawningAfterLoad);
        if (Shutter && (!respawningAfterLoad || Open)) OpenGate();
    }

    // Do not let ordinary pathing reopen a deliberate seal.
    public override bool PawnCanOpen(Pawn p) => Secured ? Open : base.PawnCanOpen(p);
    protected override void DoorOpen(int ticksToClose = 110)
    {
        if (!Secured || Open || BlockedOpenMomentary) base.DoorOpen(ticksToClose);
    }

    internal void OpenGate()
    {
        holdOpenInt = true;
        if (!Open) base.DoorOpen();
        Map.reachability.ClearCache();
    }

    internal bool Seal()
    {
        if (BlockedOpenMomentary) return false;
        holdOpenInt = false;
        if (Open && !DoorTryClose()) { holdOpenInt = Shutter; return false; }
        Map.reachability.ClearCache();
        return true;
    }

    public override IEnumerable<Gizmo> GetGizmos()
    {
        foreach (var g in base.GetGizmos())
            if (!Secured || g is not Command_Toggle toggle || toggle.icon != TexCommand.HoldOpen)
                yield return g;
    }
}

public class FortTrap : Building
{
    public override ushort PathWalkCostFor(Pawn p) =>
        (ushort)(GetComp<FortDevice>().Raised ? 85 : 0);

    public override Graphic Graphic
    {
        get
        {
            var d = GetComp<FortDevice>();
            if (d == null || !d.active) return base.Graphic;
            return GraphicDatabase.Get<Graphic_Single>("Nightwatch/" + (d.Snare ? "Spent" : "Raised"),
                ShaderDatabase.Cutout, Vector2.one, Color.white);
        }
    }
}

public partial class FortDevice : ThingComp, IThingGlower
{
    internal const int SensorRange = 15;
    internal bool motor, braced, braceFitted, held, active, manualOn, restorePending, closeOrdered;
    internal int groupId;
    int cooldown;
    bool blocked;
    internal string Id => parent.def.defName;
    internal bool Sensor => Id == "NW_Motion";
    internal bool Light => Id == "NW_UV";
    internal bool Console => Id == "NW_Console";
    internal bool Snare => Id == "NW_Snare";
    internal bool Spikes => Id == "NW_Retractable";
    internal bool Raised => Spikes && active;
    internal bool Shutter => Id == "NW_Shutter";
    internal bool Security => Id == "NW_Security";
    internal FortDoor Door => parent as FortDoor;
    internal bool Owned => parent.Spawned && parent.Faction == Faction.OfPlayer;
    internal CompPowerTrader Power => parent.GetComp<CompPowerTrader>();
    internal bool Powered => (motor || Sensor || Light || Console) && Power?.PowerOn == true;
    internal WatchMap Watch => parent.Map.GetComponent<WatchMap>();
    internal DefenseGroup Group => groupId == 0 || !Owned ? null : Watch.groups?.FirstOrDefault(g => g.id == groupId);
    public bool ShouldBeLitNow() => !Light || groupId == 0 || active;
    internal bool Linkable => Sensor || Light || motor;

    public override void PostExposeData()
    {
        if(Decoy) SaveDecoy();
        Scribe_Values.Look(ref groupId,"nwGroup");
        Scribe_Values.Look(ref active,"nwActive");
        Scribe_Values.Look(ref manualOn,"nwManual");
        Scribe_Values.Look(ref restorePending,"nwRestorePending");
        Scribe_Values.Look(ref closeOrdered,"nwCloseOrdered");
        Scribe_Values.Look(ref motor,"nwMotor");
        Scribe_Values.Look(ref braced,"nwBraced");
        Scribe_Values.Look(ref braceFitted,"nwBraceFitted");
        Scribe_Values.Look(ref held,"nwHeld");
        Scribe_Values.Look(ref cooldown,"nwCooldown");
    }

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        Watch.fort.Add(this);
        if (Light) RefreshLight();
        SyncDraw();
    }

    public override void PostMapInit() => SyncDraw();

    // RimWorld 1.7 checks the exact CompPowerTrader type when connecting
    // consumers. Keep that component and change its draw on the instance.
    internal void SyncDraw()
    {
        if (Decoy) SyncDecoyPower();
        else if (motor) Power.PowerOutput = -30;
        else if (Light && groupId != 0) Power.PowerOutput = active ? -360 : -10;
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        map.GetComponent<WatchMap>().fort.Remove(this);
        groupId = 0;
        closeOrdered = false;
    }

    public override void PostPreApplyDamage(ref DamageInfo dinfo, out bool absorbed)
    {
        absorbed = false;
        if (braced && dinfo.Amount > 0) dinfo.SetAmount(dinfo.Amount * .6f);
    }

    internal void Link(DefenseGroup group, bool disbanding = false)
    {
        if (groupId == (group?.id ?? 0)) return;
        var previous = Group;
        groupId = group?.id ?? 0;
        closeOrdered = false;
        // A temporary alarm is never a new manual order.
        if (Light) { active = manualOn; RefreshLight(); }
        if (Spikes)
        {
            restorePending = !Powered;
            if (Powered) SetActive(manualOn);
        }
        if (!disbanding) previous?.Scan(Watch);
        group?.Scan(Watch);
    }

    void RefreshLight()
    {
        Power.PowerOutput = ShouldBeLitNow() ? -360 : -10;
        parent.GetComp<CompGlower>().UpdateLit(parent.Map);
    }

    internal void SetActive(bool value)
    {
        if (active == value) return;
        active = value;
        if (Light) RefreshLight();
    }

    internal Pawn Contact(bool allHostiles)
    {
        foreach (var p in allHostiles ? parent.Map.mapPawns.AllPawnsSpawned : Watch.Zombies)
            if (!p.Downed && !p.Dead && parent.Position.InHorDistOf(p.Position,SensorRange) &&
                Rules.Detects(allHostiles,NW.Undead(p),allHostiles && p.HostileTo(Faction.OfPlayer)))
                return p;
        return null;
    }

    internal void Open(bool hold)
    {
        closeOrdered = false;
        held = hold;
        blocked = false;
        Door.OpenGate();
    }

    internal bool Close()
    {
        if (held) return false;
        if (Door.Seal()) { blocked = closeOrdered = false; return true; }
        NotifyBlocked();
        return false;
    }

    internal void NotifyBlocked()
    {
        if (!blocked) Messages.Message("Shutter blocked. Clear the doorway.",parent,MessageTypeDefOf.RejectInput,false);
        blocked = true;
    }

    public override void CompTick()
    {
        if(Decoy) { TickDecoy(); return; }
        if (restorePending && groupId == 0 && Powered)
        {
            SetActive(manualOn);
            restorePending = false;
        }
        if ((!Snare && !Spikes) || Snare && active || Spikes && !active ||
            NW.Now < cooldown || !parent.Spawned) return;
        var targets = NW.Game.settings.trapTargets;
        var things = parent.Position.GetThingList(parent.Map);
        for (int i=0;i<things.Count;i++)
        {
            if (things[i] is not Pawn p || p.Downed || p.Dead ||
                !Rules.TrapHits(targets,NW.Undead(p),p.HostileTo(Faction.OfPlayer))) continue;
            if (Snare)
            {
                active = true;
                p.stances.stunner.StunFor(300,parent,false);
                Messages.Message("Snare caught " + p.LabelShort + ".",parent,MessageTypeDefOf.NeutralEvent,false);
            }
            else
            {
                cooldown = NW.Now + 75;
                p.TakeDamage(new DamageInfo(DamageDefOf.Stab,16,.45f,-1,parent));
            }
            break;
        }
    }
}
