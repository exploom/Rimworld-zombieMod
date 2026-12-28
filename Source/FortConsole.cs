using UnityEngine;
namespace Nightwatch;

public partial class FortDevice
{
    internal string Status
    {
        get
        {
            if (Security) return braced ? "Braced • passage sealed" : braceFitted ? "Brace ready" : "Unbraced";
            if (Snare) return active ? "Spent • reset required" : "Armed";
            if (Console) return Powered ? "Online" : "Offline • local automation continues";
            if (Sensor) return Powered ? "Scanning" : "No power";
            if (Light) return !Powered ? "No power" : ShouldBeLitNow() ? "Lit" : "Standby";
            string state = Spikes ? (active ? "Raised" : "Lowered") :
                held ? "Held open" : !Door.Open ? "Sealed" : Door.BlockedOpenMomentary ? "Blocked" : "Open";
            return state + (!motor ? " • manual" : !Powered ? " • no power" : "");
        }
    }

    public override string CompInspectStringExtra()
    {
        if (!Owned) return null;
        string line = Status;
        if (Group is DefenseGroup g) line += "  /  " + g.name + "  /  " + g.Status;
        else if (Linkable) line += "  /  Unlinked";
        if (Spikes || Snare) line += "\nTrap targeting: " + NW.Game.settings.TrapLabel;
        if ((Shutter || Spikes) && !motor && !BothProjects)
            line += "\nMotor requires Mechanical defenses and Automated security";
        return line;
    }

    Command_Action Button(string title,string tip,Action action,string icon = null) =>
        new Command_Action {
            defaultLabel = title, defaultDesc = tip,
            icon = icon == null ? parent.def.uiIcon : ContentFinder<Texture2D>.Get("Nightwatch/"+icon),
            action = action
        };

    void ChooseWorker(FortOrder order)
    {
        var choices = parent.Map.mapPawns.FreeColonistsSpawned.Where(CanWork)
            .OrderBy(p => p.Position.DistanceToSquared(parent.Position))
            .Select(p => new FloatMenuOption(p.LabelShort, () => Order(p,order))).ToList();
        if (choices.Count > 0) Find.WindowStack.Add(new FloatMenu(choices));
        else Messages.Message("No available colonist can reach this device.",parent,MessageTypeDefOf.RejectInput,false);
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        if (!Owned) yield break;
        foreach (var op in Orders())
        {
            string icon = op switch {
                FortOrder.Motor => "Motor",
                FortOrder.Fit or FortOrder.Brace or FortOrder.Unbrace => "Brace",
                FortOrder.Raise => "Raised",
                _ => null
            };
            yield return Button(Title(op),"Send a colonist to operate this defense by hand.",()=>ChooseWorker(op),icon);
        }
        if (!Console && !Linkable) yield break;
        var button = Button("Defense groups","Manage this settlement's sensors, shutters, spikes and UV lights.",
            () => Find.WindowStack.Add(new FortressWindow(this)),"Console");
        if (!(Console ? Powered : Watch.Online)) button.Disable("Requires a powered security console.");
        yield return button;
        if(Console)
            foreach(var cmd in EmergencyCommands()) yield return cmd;
        if (Linkable && Watch.Online)
        {
            yield return Button("Assign group","Link this device to a named group or restore independent operation.",() =>
            {
                var choices = Watch.groups.Select(g=>new FloatMenuOption(g.name,()=>Link(g))).ToList();
                choices.Add(new FloatMenuOption("Create new group",()=>{
                    Link(Watch.NewGroup());
                    Find.WindowStack.Add(new FortressWindow(this));
                }));
                if (Group != null) choices.Add(new FloatMenuOption("Unlink",()=>Link(null)));
                Find.WindowStack.Add(new FloatMenu(choices));
            },"Motor");
        }
    }
}

// The command window deliberately uses the saved map groups, not a copy.
// Its commands are also available on linked devices if another console has power.
public sealed class FortressWindow : Window
{
    readonly WatchMap watch;
    readonly FortDevice source;
    DefenseGroup group;
    Vector2 scroll;
    string editName;
    bool showAll;
    public override Vector2 InitialSize => new(830,555);

    public FortressWindow(FortDevice source, DefenseGroup selected = null)
    {
        this.source = source;
        watch = source.Watch;
        doCloseX = forcePause = absorbInputAroundWindow = draggable = true;
        Select(selected ?? source.Group ?? watch.groups.FirstOrDefault());
    }

    void Select(DefenseGroup g)
    {
        group = g;
        editName = group?.name ?? "";
        showAll = g != null && !g.Members(watch).Any();
        scroll = Vector2.zero;
    }

    static void Label(float x,float y,float w,string text) => Widgets.Label(new Rect(x,y,w,28),text);
    static bool Button(float x,float y,float w,string text) => Widgets.ButtonText(new Rect(x,y,w,30),text);

    void Command(Action<FortDevice> run)
    {
        foreach (var d in group.Members(watch))
            if (d.Powered) run(d);
    }

    public override void DoWindowContents(Rect r)
    {
        if (!source.Owned || (source.Console ? !source.Powered : !watch.Online))
        {
            Close();
            return;
        }
        Text.Font = GameFont.Medium;
        Label(0,0,450,"Nightwatch  /  Security console");
        Text.Font = GameFont.Small;
        Label(376,6,228,"Traps: " + NW.Game.settings.TrapLabel);
        if (group != null && Button(610,0,140,"Map overlay"))
        {
            Find.WindowStack.Add(new FortressOverlay(watch,group));
            Close();
            return;
        }
        if (Button(0,46,185,group?.name ?? "Select group") && watch.groups.Count > 0)
            Find.WindowStack.Add(new FloatMenu(watch.groups.Select(g => new FloatMenuOption(g.name,()=>Select(g))).ToList()));
        if (Button(193,46,100,"+ Group")) Select(watch.NewGroup());
        if (group == null)
        {
            Label(0,97,750,"Create a group, name it and link a motion sensor to the defenses at one entrance.");
            return;
        }

        editName = Widgets.TextField(new Rect(315,46,200,30),editName,22);
        if (Button(520,46,100,"Rename") && !string.IsNullOrWhiteSpace(editName))
        {
            if (watch.groups.Any(g=>g!=group && g.name.Equals(editName.Trim(),StringComparison.OrdinalIgnoreCase)))
                Messages.Message("Choose a different group name.",MessageTypeDefOf.RejectInput,false);
            else group.name = editName.Trim();
        }
        if (Button(654,46,135,"Delete group"))
        {
            var old = group;
            Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("Unlink all devices and remove " + old.name + "?",()=>{
                foreach (var d in old.Members(watch).ToArray()) d.Link(null,disbanding:true);
                watch.groups.Remove(old);
                Select(watch.groups.FirstOrDefault());
            }));
        }

        Widgets.DrawLineHorizontal(0,88,r.width);
        Label(0,102,88,"Detect");
        if (Button(90,98,155,group.Filter))
        {
            group.hostiles = !group.hostiles;
            group.Scan(watch);
        }
        Label(264,102,86,"Response");
        if (Button(350,98,169,group.ModeLabel))
            Find.WindowStack.Add(new FloatMenu(Enum.GetValues<GateMode>().Select(mode =>
                new FloatMenuOption(mode == GateMode.Confirm ? "Confirm closure" : mode.ToString(),() =>
                {
                    group.mode = mode;
                    group.Scan(watch);
                })).ToList()));
        Label(540,102,245,"State: " + group.Status);
        if (group.Pending && Button(0,140,180,"Confirm closure")) group.Confirm(watch);
        if (Button(188,140,176,group.lockdown ? "End lockdown" : "Lock down group"))
        {
            group.SetLockdown(watch,!group.lockdown);
        }
        if (Button(372,140,182,"Hold shutters open"))
        {
            Command(d=>{ if (d.Shutter) d.Open(true); });
            group.Scan(watch);
        }
        if (Button(562,140,227,"Cancel shutter holds"))
        {
            Command(d=>{ if (d.Shutter) d.held = false; });
            group.Scan(watch);
        }
        Label(0,180,795,group.openOrders > 0 ?
            $"Still open: {group.openOrders}   /   No power: {group.unpoweredOrders}. Restore power, clear the doorway or close locally." :
            group.lockdown ? "Lockdown stays active until ended. Held shutters remain open." :
            group.mode == GateMode.Manual ? "Alarms only. Use the controls below to operate powered defenses." :
            "An alarm raises spikes and lights. Closed shutters stay sealed after the alert clears.");
        if (Button(0,211,184,showAll ? "Show linked only" : "Link more devices")) { showAll = !showAll; scroll = Vector2.zero; }
        Label(196,215,360,"Select a device to locate it.");
        if(Button(563,211,226,group.siren ? "Siren on contact: on" : "Siren on contact: off"))
            group.siren=!group.siren;
        var rows = watch.fort.Where(d => d.Owned && d.Linkable && (showAll || d.groupId == group.id))
            .OrderBy(d=>d.Id).ThenBy(d=>d.parent.thingIDNumber).ToList();
        var view = new Rect(0,253,r.width,r.height-253);
        Widgets.BeginScrollView(view,ref scroll,new Rect(0,0,r.width-18,Math.Max(view.height,rows.Count*44)));
        if (rows.Count == 0) Label(4,6,740,showAll ? "Build a sensor or UV light, or install a motor on a shutter or spikes." : "Use Link more devices to add defenses.");
        for (int i = 0; i < rows.Count; i++)
        {
            var d = rows[i];
            float y = i*44;
            if ((i&1)==0) Widgets.DrawLightHighlight(new Rect(0,y,765,42));
            var cell = d.parent.Position;
            if (Button(3,y+6,225,($"{d.parent.LabelCap}  {cell.x}, {cell.z}").Truncate(210)))
            {
                CameraJumper.TryJumpAndSelect(d.parent);
                Close();
                break;
            }
            bool linked = d.groupId == group.id;
            Label(237,y+10,191,linked ? d.Status : d.Group?.name ?? "Unlinked");
            if (linked && d.Powered)
            {
                if (d.Shutter)
                {
                    if (d.held)
                    {
                        if (Button(430,y+6,194,"Cancel hold")) { d.held=false; group.Scan(watch); }
                    }
                    else
                    {
                        if (Button(430,y+6,92,d.Door.Open ? "Close" : "Open"))
                        {
                            if (d.Door.Open) d.Close(); else d.Open(false);
                            group.Scan(watch);
                        }
                        if (Button(528,y+6,96,"Hold open")) { d.Open(true); group.Scan(watch); }
                    }
                }
                else if (d.Light || d.Spikes)
                {
                    if (Button(430,y+6,194,d.manualOn ? "Clear manual order" : d.Light ? "Keep lit" : "Keep raised"))
                    {
                        d.manualOn = !d.manualOn;
                        d.SetActive(d.manualOn);
                        group.Scan(watch);
                    }
                }
            }
            if (Button(634,y+6,126,linked ? "Unlink" : d.Group == null ? "Link" : "Move here"))
            {
                d.Link(linked ? null : group);
            }
        }
        Widgets.EndScrollView();
    }
}

public sealed class Alert_FortressHold : Alert
{
    public Alert_FortressHold()
    {
        defaultLabel = "Shutter held open";
        defaultExplanation = "An override prevents this shutter from closing. Cancel the hold locally or from a powered security console.";
    }
    public override AlertReport GetReport()
    {
        foreach (var map in Find.Maps)
            foreach (var d in map.GetComponent<WatchMap>().fort)
                if (d.held && d.Owned) return d.parent;
        return false;
    }
}

public sealed class Alert_FortressConfirm : Alert
{
    public Alert_FortressConfirm()
    {
        defaultLabel = "Shutter confirmation";
        defaultExplanation = "Check the approach before closing the entrance. Confirm closure from Defense groups or send a colonist to close the shutter.";
    }
    public override AlertReport GetReport()
    {
        foreach (var map in Find.Maps)
            foreach (var d in map.GetComponent<WatchMap>().fort)
                if (d.Shutter && d.Owned && !d.held && !d.closeOrdered && d.Door.Open && d.Group?.Pending == true) return d.parent;
        return false;
    }
}

public sealed class Alert_FortressOpen : Alert
{
    public Alert_FortressOpen()
    {
        defaultLabel = "Shutter still open";
        defaultExplanation = "A closure order has not finished. Restore motor power, clear the doorway or send a colonist to close the shutter. Powered shutters retry automatically while the order is active.";
    }

    public override AlertReport GetReport()
    {
        foreach (var map in Find.Maps)
            foreach (var d in map.GetComponent<WatchMap>().fort)
                if (d.Shutter && d.Owned && d.Group is { openOrders: > 0 } g && g.NeedsClosure(d))
                    return d.parent;
        return false;
    }
}
