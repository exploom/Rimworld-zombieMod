namespace Nightwatch;

// Mechanical defenses continue to work during outages. Electrical effects
// read the live power connection instead of caching its previous state.
public class Defense : ThingComp
{
    int ready;
    string Id => parent.def.defName;
    bool On => parent.GetComp<CompPowerTrader>()?.PowerOn ?? true;
    public override void PostExposeData() => Scribe_Values.Look(ref ready,"ready");
    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        if(Id=="NW_UV") parent.Map.GetComponent<WatchMap>().devices.Add(this);
    }
    public override void PostDeSpawn(Map map, DestroyMode mode=DestroyMode.Vanish)
    {
        if(Id=="NW_UV") map?.GetComponent<WatchMap>()?.devices.Remove(this);
    }
    public bool Covers(IntVec3 cell) => parent.Spawned && cell.InHorDistOf(parent.Position,9)
        && On && parent.GetComp<FortDevice>().ShouldBeLitNow()
        && GenSight.LineOfSight(parent.Position,cell,parent.Map,true);
    public override void CompTick()
    {
        if(!parent.Spawned || Id=="NW_UV" || NW.Now < ready || !parent.IsHashIntervalTick(12) || !On) return;
        var map=parent.Map;
        var pos=parent.Position;
        bool tower=Id=="NW_Tower";
        if(tower || Id=="NW_Motion")
        {
            if (!tower && parent.GetComp<FortDevice>().Group != null) return;
            if (tower && !map.mapPawns.FreeColonistsSpawned.Any(p=>p.Position.InHorDistOf(pos,4) && p.Awake() && !p.Downed)) return;
            var seen=map.mapPawns.AllPawnsSpawned.FirstOrDefault(p=>NW.Undead(p) && !p.Downed &&
                pos.InHorDistOf(p.Position,tower?28:FortDevice.SensorRange) && (!tower || GenSight.LineOfSight(pos,p.Position,map,true)));
            if(seen!=null) Alarm(seen);
            else ready=NW.Now+90;
            return;
        }
        if(Id=="NW_Fence")
        {
            foreach(var cell in GenAdj.CellsAdjacentCardinal(parent))
            {
                if(!cell.InBounds(map)) continue;
                var p=cell.GetFirstPawn(map);
                if(NW.Undead(p)) { Hit(p,DamageDefOf.Burn,9,80); break; }
            }
            return;
        }
        Pawn victim=pos.GetFirstPawn(map);
        if(!NW.Undead(victim)) return;
        switch(Id)
        {
            case "NW_Wire": Hit(victim,DamageDefOf.Cut,4,45); break;
            case "NW_Spikes": Hit(victim,DamageDefOf.Stab,12,100); parent.TakeDamage(new DamageInfo(DamageDefOf.Deterioration,12)); break;
            case "NW_Piston": Hit(victim,DamageDefOf.Blunt,32,135); break;
            case "NW_Alarm": Alarm(victim);map.GetComponent<WatchMap>().Noise(pos,14);break;
            case "NW_Flare":
                FireUtility.TryStartFireIn(pos,map,1.5f,parent);
                Hit(victim,DamageDefOf.Burn,24,300);
                parent.Destroy();
                break;
        }
    }
    void Alarm(Pawn target)
    {
        ready=NW.Now+2500;
        Messages.Message(parent.LabelCap+" detected movement.",target,MessageTypeDefOf.ThreatSmall,false);
    }
    void Hit(Pawn target,DamageDef type,float damage,int delay)
    {
        ready=NW.Now+delay;
        target.TakeDamage(new DamageInfo(type,damage,.45f,-1,parent));
    }
}
