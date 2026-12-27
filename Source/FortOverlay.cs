using UnityEngine;
namespace Nightwatch;

// A map view, never saved. Only collect cells while this window is open.
public sealed class FortressOverlay : Window
{
    readonly WatchMap watch;
    DefenseGroup group;
    internal readonly List<IntVec3> sensors = new(), online = new(), offline = new();
    int nextFault;
    static readonly Color Coverage = new(.22f,.85f,1f);
    static readonly Color Linked = new(.52f,1f,.56f);
    static readonly Color Fault = new(1f,.36f,.22f);
    public override Vector2 InitialSize => new(310,232);

    public FortressOverlay(WatchMap watch, DefenseGroup group)
    {
        this.watch = watch;
        this.group = group;
        layer = WindowLayer.GameUI;
        preventCameraMotion = false;
        doCloseX = draggable = true;
        Collect();
    }

    protected override void SetInitialSizeAndPosition() =>
        windowRect = new Rect(16,76,InitialSize.x,InitialSize.y);

    internal void Collect()
    {
        online.Clear();
        offline.Clear();
        sensors.Clear();
        foreach (var d in watch.fort)
        {
            if (d.groupId != group.id || !d.Owned) continue;
            var at = d.parent.Position;
            if (!d.Powered) offline.Add(at);
            else
            {
                online.Add(at);
                if (d.Sensor) sensors.Add(at);
            }
        }
    }

    public override void WindowUpdate()
    {
        base.WindowUpdate();
        if (Find.CurrentMap != watch.map || !WorldRendererUtility.DrawingMap ||
            !watch.groups.Contains(group) || !watch.Online)
        {
            Close();
            return;
        }
        Collect();
        foreach (var c in sensors) GenDraw.DrawRadiusRing(c,FortDevice.SensorRange,Coverage);
        if (online.Count > 0) GenDraw.DrawFieldEdges(online,Linked);
        if (offline.Count > 0)
        {
            GenDraw.DrawFieldEdges(offline,Fault);
            GenDraw.DrawDiagonalStripes(offline,Fault);
        }
    }

    static void Key(float y, Color tint, string text)
    {
        Widgets.DrawBoxSolid(new Rect(2,y+5,13,13),tint);
        Widgets.Label(new Rect(24,y,250,24),text);
    }

    public override void DoWindowContents(Rect r)
    {
        Widgets.Label(new Rect(0,0,244,24),"Defense overlay  /  " + group.Status);
        if (Widgets.ButtonText(new Rect(0,29,274,30),group.name.Truncate(244)))
            Find.WindowStack.Add(new FloatMenu(watch.groups.Select(g => new FloatMenuOption(g.name,() =>
            {
                group = g;
                nextFault = 0;
                Collect();
            })).ToList()));
        Key(69,Coverage,$"Sensor range ({sensors.Count} active)");
        Key(95,Linked,$"Powered links ({online.Count})");
        Key(121,Fault,$"No power ({offline.Count})");
        if (Widgets.ButtonText(new Rect(0,160,132,32),"Console"))
        {
            var source = watch.fort.FirstOrDefault(d=>d.Console && d.Owned && d.Powered);
            if (source != null) Find.WindowStack.Add(new FortressWindow(source,group));
            Close();
        }
        if (offline.Count > 0 && Widgets.ButtonText(new Rect(140,160,134,32),"Find outage"))
            CameraJumper.TryJump(new TargetInfo(offline[nextFault++ % offline.Count],watch.map));
    }
}
