using UnityEngine;
namespace Nightwatch;

public partial class WatchMap
{
    internal bool Trackable(Pawn z) => z.Map==map && !z.Dead && !z.Position.Fogged(map);

    internal Pawn NextRisen(ref int cursor)
    {
        if(Rules.Night(GenLocalDate.HourInteger(map))) return null;
        Pawn first=null,next=null;
        foreach(var z in Zombies)
        {
            if(!Trackable(z)) continue;
            if(first==null || z.thingIDNumber<first.thingIDNumber) first=z;
            if(z.thingIDNumber>cursor && (next==null || z.thingIDNumber<next.thingIDNumber)) next=z;
        }
        next??=first;
        cursor=next?.thingIDNumber??0;
        return next;
    }
}

internal sealed class Readiness
{
    internal readonly List<(Building building,string reason,string group)> issues=new();
    internal int operational, spent, open, offline;

    // Read state only. Scanning a defense group here would trigger its circuits.
    internal void Refresh(Map map)
    {
        issues.Clear();
        operational=spent=open=offline=0;
        foreach(var b in map.listerBuildings.allBuildingsColonist)
        {
            if(!b.Spawned || !b.def.defName.StartsWith("NW_",StringComparison.Ordinal)) continue;
            var d=b.GetComp<FortDevice>();
            if(d==null && b.GetComp<Defense>()==null && b.def.defName!="NW_Blast") continue;
            var group=d?.Group;
            bool needsPower=d==null || d.Linkable || d.Console;
            bool noPower=needsPower && b.GetComp<CompPowerTrader>() is {PowerOn:false};
            bool failed=d!=null && group?.NeedsClosure(d)==true;
            string reason;
            if(d is { Snare:true, active:true }) { spent++; reason="Spent snare"; }
            else if(failed) { open++; reason=noPower?"Still open · no power":"Closure blocked"; }
            else if(noPower) { offline++; reason="No power"; }
            else { operational++; continue; }
            issues.Add((b,reason,group?.name??"—"));
        }
        issues.Sort((a,b)=>a.building.thingIDNumber.CompareTo(b.building.thingIDNumber));
    }

    internal void Draw(Rect r,ref Vector2 scroll,Map map)
    {
        Widgets.Label(new Rect(0,105,r.width-210,26),$"Defense readiness   /   {operational} operational");
        Widgets.Label(new Rect(0,134,r.width,26),$"Spent snares  {spent}     ·     Failed closures  {open}     ·     Other outages  {offline}");
        var view=new Rect(0,164,r.width,r.height-211);
        var content=new Rect(0,0,r.width-18,Math.Max(view.height,issues.Count*36));
        Widgets.BeginScrollView(view,ref scroll,content);
        if(issues.Count==0) Widgets.Label(new Rect(0,6,content.width,26),"No spent snares, unfinished closures or power failures.");
        for(int i=0;i<issues.Count;i++)
        {
            float y=i*36;
            if(y+36<scroll.y || y>scroll.y+view.height) continue;
            var (building,reason,group)=issues[i];
            if(building.Map!=map) continue;
            if((i&1)==0) Widgets.DrawLightHighlight(new Rect(0,y,content.width,34));
            Widgets.Label(new Rect(4,y+5,200,26),building.LabelCap.ToString().Truncate(196));
            Widgets.Label(new Rect(210,y+5,185,26),reason);
            Widgets.Label(new Rect(400,y+5,165,26),group.Truncate(160));
            if(Widgets.ButtonText(new Rect(content.width-106,y+2,102,30),"Locate"))
                CameraJumper.TryJump(new TargetInfo(building.Position,map));
        }
        Widgets.EndScrollView();
    }
}
