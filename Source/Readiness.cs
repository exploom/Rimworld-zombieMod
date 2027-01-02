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
    readonly List<FortDevice> decoys=new();
    readonly Dictionary<int,Pawn> people=new();
    internal int operational, spent, open, offline;

    // Read state only. Scanning a defense group here would trigger its circuits.
    internal void Refresh(Map map)
    {
        issues.Clear();
        decoys.Clear();
        people.Clear();
        var watch=map.GetComponent<WatchMap>();
        if(watch.evacuation.Count>0)
        {
            foreach(var p in map.mapPawns.FreeColonistsSpawned) people[p.thingIDNumber]=p;
            foreach(var p in watch.RescuedPatients()) people[p.thingIDNumber]=p;
        }
        operational=spent=open=offline=0;
        foreach(var b in map.listerBuildings.allBuildingsColonist)
        {
            if(!b.Spawned || !b.def.defName.StartsWith("NW_",StringComparison.Ordinal)) continue;
            var d=b.GetComp<FortDevice>();
            if(d?.Decoy==true && d.Owned) decoys.Add(d);
            if(d==null && b.GetComp<Defense>()==null && b.def.defName!="NW_Blast") continue;
            var group=d?.Group;
            bool needsPower=d==null || d.Linkable || d.Console || d.receiver;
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
        var watch=map.GetComponent<WatchMap>();
        var orders=watch.evacuation;
        int offset=Math.Max(1,issues.Count)*36;
        int extra=(orders.Count>0?orders.Count+1:0)+(decoys.Count>0?decoys.Count+1:0);
        var view=new Rect(0,164,r.width,r.height-211);
        var content=new Rect(0,0,r.width-18,Math.Max(view.height,offset+extra*36));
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
        float top=scroll.y;
        void Row(string name,string state,Thing target)
        {
            float y=offset;
            offset+=36;
            if(y+36<top || y>top+view.height) return;
            Widgets.Label(new Rect(4,y+5,230,26),name.Truncate(226));
            Widgets.Label(new Rect(240,y+5,300,26),state);
            if(target?.Map==map && Widgets.ButtonText(new Rect(content.width-106,y+2,102,30),"Locate"))
                CameraJumper.TryJumpAndSelect(target);
        }
        if(orders.Count>0)
        {
            Row("Last evacuation",$"{(NW.Now-watch.evacuationTick)/60}s ago at normal speed",null);
            foreach(var result in orders)
                Row(result.name,result.reason,people.TryGetValue(result.id,out var p)?watch.PatientLocation(p):null);
        }
        if(decoys.Count>0)
        {
            Row("Noise decoys","Remote controls",null);
            bool online=watch.Online;
            foreach(var d in decoys)
                Row($"Decoy ({d.parent.Position.x}, {d.parent.Position.z})",d.Busy?"In use or cooling down":
                    !d.receiver?"Hand wind only":!online?"Console offline":d.Power.PowerOn?"Remote ready":"Receiver offline",d.parent);
        }
        Widgets.EndScrollView();
    }
}
