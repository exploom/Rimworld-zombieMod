using UnityEngine;

namespace Nightwatch;

// A separate field keeps previewing silent and independent of simulation memory.
public sealed class SoundPreview : Window
{
    readonly Map map;
    readonly IntVec3 source;
    readonly SoundField field;
    internal readonly List<IntVec3> cells=new();
    static readonly (string label,int range)[] sounds={
        ("Footsteps",5),("Horseshoes / bow",8),("Construction / mining",12),
        ("Tin can alarm",14),("Pistol",Rules.Pistol),("Rifle",Rules.Rifle),
        ("Shotgun / light turret",Rules.Loud),("Heavy weapon / blast",Rules.MapWide),
        ("Throwable decoy",18),("Mechanical decoy",28),("Electronic · low",Rules.DecoyRange(0)),
        ("Electronic · medium",Rules.DecoyRange(1)),("Electronic · maximum",Rules.DecoyRange(2))
    };
    int selection, refresh;
    public override Vector2 InitialSize=>new(342,254);
    internal SoundPreview(Map map,IntVec3 source,int selection)
    {
        this.map=map;
        this.source=source;
        field=new SoundField(map,true);
        layer=WindowLayer.GameUI;
        preventCameraMotion=false;
        doCloseX=draggable=true;
        Refresh(selection);
    }
    protected override void SetInitialSizeAndPosition()=>windowRect=new Rect(16,76,InitialSize.x,InitialSize.y);

    internal static void Choose(Map map,int index=5)
    {
        Messages.Message("Select an explored tile to preview a sound.",MessageTypeDefOf.NeutralEvent,false);
        Find.Targeter.BeginTargeting(TargetingParameters.ForCell(),t=>{
            if(map!=Find.CurrentMap || !t.Cell.InBounds(map) || t.Cell.Fogged(map)) return;
            Find.WindowStack.Add(new SoundPreview(map,t.Cell,index));
        });
    }

    internal void Refresh(int index)
    {
        selection=index;
        int reach=Math.Min(Rules.Loud,sounds[index].range);
        field.Spread(source,reach);
        cells.Clear();
        foreach(var c in GenRadial.RadialCellsAround(source,reach,true))
            if(c.InBounds(map) && !c.Fogged(map) && field.Cost(c)<=reach*10) cells.Add(c);
        refresh=NW.Now+60;
    }
    public override void WindowUpdate()
    {
        base.WindowUpdate();
        if(Find.CurrentMap!=map || !WorldRendererUtility.DrawingMap || source.Fogged(map)) { Close(); return; }
        if(NW.Now>=refresh) Refresh(selection);
        GenDraw.DrawTargetHighlight(source);
        GenDraw.DrawFieldEdges(cells,new Color(.24f,.88f,.96f));
    }
    public override void DoWindowContents(Rect r)
    {
        var sound=sounds[selection];
        Widgets.Label(new Rect(0,0,265,26),"Sound preview   /   "+source.x+", "+source.z);
        if(Widgets.ButtonText(new Rect(0,30,r.width,32),sound.label))
            Find.WindowStack.Add(new FloatMenu(Enumerable.Range(0,sounds.Length).Select(i=>
                new FloatMenuOption(sounds[i].label,()=>Refresh(i))).ToList()));
        string detail=sound.range==Rules.MapWide ? "Distant zombies hear the direction across this map." :
            $"Up to {sound.range} tiles in the open. Walls muffle the sound.";
        Widgets.Label(new Rect(0,71,r.width,104),"Cyan marks where zombies can locate the source. "+detail+
            " Hive Mind can carry a clue farther.");
        if(Widgets.ButtonText(new Rect(0,178,146,33),"Move source")) { Close(); Choose(map,selection); }
        if(Widgets.ButtonText(new Rect(154,178,r.width-154,33),"Watch")) { Close(); Find.MainTabsRoot.SetCurrentTab(NW.Def<MainButtonDef>("Watch")); }
    }
}
