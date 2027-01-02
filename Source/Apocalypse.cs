using UnityEngine;
namespace Nightwatch;

public partial class Risen
{
    internal bool Boss => pawn.kindDef.defName is "NW_Ram" or "NW_Conductor" or "NW_Broodmother";
    internal static string MutantTip(string id) => id switch
    {
        "NW_Clinger" => "Damaging bites slow movement for four seconds. Cover anyone retreating.",
        "NW_Shade" => "Sprints under a roof but struggles in the open. Keep the approach unroofed.",
        "NW_Sapper" => "Its jaws tear through walls and closed gates. Shoot before it reaches the perimeter.",
        "NW_Thornback" => "Spines wound nearby melee attackers. Use ranged weapons.",
        "NW_Feeder" => "Pauses to feed on fresh bodies and heal. Clear corpses or shoot while it feeds.",
        "NW_Vaulter" => "Leaps across a single barricade or sandbag. Leave space behind the first line.",
        "NW_Spitter" => "Spits acid at a marked area. Move away from the warning ring.",
        "NW_Husk" => "It plays dead once after being wounded. Finish it while it twitches.",
        "NW_Smoker" => "Death releases a smoke cloud. Kill it away from your firing line.",
        "NW_Hooktongue" => "Pulls a target closer after winding up. Get behind cover to break its line of sight.",
        "NW_Static" => "Disables a powered turret with an electric pulse. Keep another gun covering it.",
        "NW_Sunscar" => "Retains 87.5% speed and melee damage in sunlight. UV lamps still burn it at full strength.",
        "NW_Ram" => "Charges down a marked line. Step aside and fire while it recovers.",
        "NW_Conductor" => "Rhythmic calls accelerate the surrounding dead. Separate it from the pack.",
        "NW_Broodmother" => "Hive Mind alerts every zombie here to what she hears and sees, even by day. Watch for her hounds.",
        _ => null
    };

    int readyAt, strikeAt, restUntil, hasteUntil;
    bool feigned;
    IntVec3 aim=IntVec3.Invalid;
    Thing victim;
    internal bool Feigning => feigned && restUntil>NW.Now;
    internal bool Winding => strikeAt!=0 || restUntil>NW.Now;
    internal float PaceFactor => (hasteUntil>NW.Now ? 1.55f : 1f) *
        (pawn.kindDef.defName=="NW_Shade" ? pawn.Position.Roofed(pawn.Map) ? 1.95f : .72f : 1f);

    void SaveMutation()
    {
        Scribe_Values.Look(ref hasteUntil,"nwHaste");
        // LoadingVars runs before Scribe reconnects the hediff to its pawn.
        Scribe_Values.Look(ref readyAt,"nwReady");
        Scribe_Values.Look(ref strikeAt,"nwStrike");
        Scribe_Values.Look(ref restUntil,"nwPause");
        Scribe_Values.Look(ref feigned,"nwFeigned");
        Scribe_Values.Look(ref aim,"nwAim",IntVec3.Invalid);
        if(strikeAt!=0)
        {
            if(Scribe.mode==LoadSaveMode.Saving && victim?.Destroyed==true) victim=null;
            Scribe_References.Look(ref victim,"nwTarget");
        }
    }

    void ReactToHit(DamageInfo info)
    {
        if(pawn.kindDef.defName=="NW_Husk" && !feigned && !pawn.Downed)
        {
            feigned=true;
            restUntil=NW.Now+300;
            pawn.jobs.StopAll();
        }
        if(pawn.kindDef.defName=="NW_Thornback" && info.Instigator is Pawn p &&
           p.Spawned && p.Map==pawn.Map && !NW.Undead(p) && p.Position.AdjacentTo8WayOrInside(pawn.Position)
           && info.Def.isRanged==false)
            p.TakeDamage(new DamageInfo(DamageDefOf.Stab,5,.2f,-1,pawn));
    }

    void MutantHit(Thing target,DamageInfo hit)
    {
        if(hit.Def!=DamageDefOf.Bite || !target.Spawned) return;
        if(pawn.kindDef.defName=="NW_Sapper" && target is Building b &&
            (b is Building_Door || b.def.building.isWall))
            b.TakeDamage(new DamageInfo(DamageDefOf.Blunt,32,1f,-1,pawn));
        if(pawn.kindDef.defName=="NW_Clinger" && target is Pawn p && !NW.Undead(p))
        {
            var def=NW.Def<HediffDef>("Clung");
            if(!p.health.hediffSet.HasHediff(def)) p.health.AddHediff(def);
        }
    }

    // Walk only the cells in range. Finish selecting targets before dealing damage.
    IEnumerable<Thing> Nearby(float radius)
    {
        var map=pawn.Map;
        foreach(var c in GenRadial.RadialCellsAround(pawn.Position,radius,true))
        {
            if(!c.InBounds(map)) continue;
            var things=c.GetThingList(map);
            for(int i=0;i<things.Count;i++) yield return things[i];
        }
    }

    internal void MutationTick()
    {
        var map=pawn.Map;
        string kind=pawn.kindDef.defName;
        if(restUntil>NW.Now)
        {
            if(Feigning) FleckMaker.ThrowDustPuff(pawn.DrawPos,map,.5f);
            return;
        }
        if(strikeAt!=0)
        {
            if(NW.Now<strikeAt) return;
            strikeAt=0;
            if(!pawn.stances.stunner.Stunned && aim.InBounds(map)) ResolveStrike(kind);
            victim=null;
            aim=IntVec3.Invalid;
            return;
        }
        if(NW.Now<readyAt || (!Awake && !Rules.Night(GenLocalDate.HourInteger(map)))) return;
        readyAt=NW.Now+90;
        var here=pawn.Position;
        bool Visible(Thing t)=>GenSight.LineOfSight(here,t.Position,map);
        switch(kind)
        {
            case "NW_Feeder":
                if(!pawn.health.hediffSet.hediffs.Any(h=>h is Hediff_Injury)) return;
                var body=Nearby(1.5f).OfType<Corpse>().FirstOrDefault(c=>c.GetRotStage()==RotStage.Fresh && Visible(c));
                if(body!=null) WindUp(body,120,600);
                break;
            case "NW_Vaulter":
                readyAt=NW.Now;
                if(pawn.pather.Moving) Vault(pawn.pather.nextCell);
                break;
            case "NW_Spitter":
            case "NW_Hooktongue":
                int range=kind=="NW_Spitter" ? 14 : 9;
                var target=map.GetComponent<WatchMap>().Targets(false).FirstOrDefault(t=>
                    t.Spawned && !t.Downed && !here.InHorDistOf(t.Position,2) && here.InHorDistOf(t.Position,range) && Visible(t));
                if(target!=null) WindUp(target,90,480);
                break;
            case "NW_Static":
                var gun=Nearby(10).OfType<Building_TurretGun>().FirstOrDefault(t=>
                    t.TryGetComp<CompPowerTrader>()?.PowerOn==true && Visible(t));
                if(gun!=null) WindUp(gun,90,720);
                break;
            case "NW_Ram":
                if(Awake && pawn.CurJobDef==JobDefOf.AttackMelee && pawn.CurJob?.targetA.Thing is Thing obstacle &&
                    obstacle.Spawned && obstacle.Map==map && (obstacle is not Pawn || Visible(obstacle)) &&
                    here.InHorDistOf(obstacle.Position,10)) WindUp(obstacle,120,660);
                break;
            case "NW_Conductor":
                if(Awake || Nearby(12).OfType<Pawn>().Any(p=>p.RaceProps.Humanlike && !p.Downed && Visible(p)))
                {
                    foreach(var other in Nearby(12).OfType<Pawn>())
                        if(other!=pawn && NW.Undead(other) && Visible(other) && NW.State(other) is Risen z)
                            z.hasteUntil=NW.Now+240;
                    FleckMaker.Static(here,map,FleckDefOf.PsycastAreaEffect,12f);
                    readyAt=NW.Now+600;
                }
                break;
        }
    }

    internal void Vault(IntVec3 next)
    {
        var map=pawn.Map;
        if(!next.InBounds(map) || !next.AdjacentToCardinal(pawn.Position) ||
            next.GetEdifice(map)?.def.defName is not ("Barricade" or "Sandbags")) return;
        var land=next+(next-pawn.Position);
        if(!land.InBounds(map) || !land.Standable(map) || land.GetFirstPawn(map)!=null || land.GetEdifice(map)!=null) return;
        FleckMaker.ThrowDustPuff(pawn.DrawPos,map,1);
        pawn.Position=land;
        pawn.Notify_Teleported();
        readyAt=NW.Now+240;
    }

    internal void WindUp(Thing t,int delay,int cooldown)
    {
        aim=t.Position;
        // Area strikes stay on their marked cell even if the original target vanishes.
        victim=pawn.kindDef.defName is "NW_Ram" or "NW_Spitter" ? null : t;
        strikeAt=NW.Now+delay;
        readyAt=NW.Now+cooldown;
        pawn.jobs.StopAll();
        FleckMaker.Static(aim,pawn.Map,FleckDefOf.PsycastAreaEffect,2f);
    }

    internal void DrawIntent()
    {
        if(strikeAt==0 || pawn.Downed || !aim.IsValid) return;
        var end=pawn.kindDef.defName=="NW_Hooktongue" && victim?.Spawned==true ? victim.Position : aim;
        GenDraw.DrawLineBetween(pawn.DrawPos,end.ToVector3Shifted(),SimpleColor.Red,.12f);
        if(pawn.kindDef.defName=="NW_Spitter") GenDraw.DrawRadiusRing(end,1.9f,Color.green);
        else GenDraw.DrawTargetHighlight(end);
    }

    void ResolveStrike(string kind)
    {
        var map=pawn.Map;
        var here=pawn.Position;
        if(kind=="NW_Ram")
        {
            var stop=here;
            foreach(var c in GenSight.PointsOnLineOfSight(here,aim))
            {
                if(!pawn.Spawned || !c.InBounds(map) || !here.InHorDistOf(c,10)) break;
                if(c==here) continue;
                if(c.GetEdifice(map) is Building b && (b.def.passability==Traversability.Impassable || b is Building_Door))
                {
                    b.TakeDamage(new DamageInfo(DamageDefOf.Blunt,180,1f,-1,pawn));
                    if(!b.Destroyed) break;
                }
                if(!c.Standable(map)) break;
                if(c.GetFirstPawn(map) is Pawn hit)
                {
                    if(!NW.Undead(hit)) hit.TakeDamage(new DamageInfo(DamageDefOf.Blunt,26,.4f,-1,pawn));
                    break;
                }
                stop=c;
            }
            if(!pawn.Spawned) return;
            restUntil=NW.Now+150;
            pawn.Position=stop;
            pawn.Notify_Teleported();
            FleckMaker.ThrowDustPuff(pawn.DrawPos,map,2);
            return;
        }
        if(kind=="NW_Spitter")
        {
            if(!GenSight.LineOfSight(here,aim,map)) return;
            FleckMaker.Static(aim,map,FleckDefOf.PsycastAreaEffect,3f);
            foreach(var c in GenRadial.RadialCellsAround(aim,1.9f,true))
                if(c.InBounds(map) && GenSight.LineOfSight(aim,c,map) && c.GetFirstPawn(map) is Pawn hit && !NW.Undead(hit))
                    hit.TakeDamage(new DamageInfo(DamageDefOf.Burn,11,.3f,-1,pawn));
            return;
        }
        if(victim?.Spawned!=true || victim.Map!=map || !GenSight.LineOfSight(here,victim.Position,map)) return;
        if(kind=="NW_Static" && victim is Building_TurretGun gun && here.InHorDistOf(gun.Position,10))
            gun.TakeDamage(new DamageInfo(DamageDefOf.EMP,10,1f,-1,pawn));
        if(kind=="NW_Hooktongue" && victim is Pawn target && here.InHorDistOf(target.Position,9))
        {
            var start=target.Position;
            foreach(var c in GenSight.PointsOnLineOfSight(start,here).Skip(1).Take(4))
            {
                if(!c.Standable(map) || c.GetFirstPawn(map)!=null || c.GetEdifice(map) is Building_Door) break;
                target.Position=c;
            }
            if(target.Position!=start) target.Notify_Teleported();
        }
        if(kind=="NW_Feeder" && victim is Corpse body && here.InHorDistOf(body.Position,1.5f) && body.GetRotStage()==RotStage.Fresh)
        {
            var injury=pawn.health.hediffSet.hediffs.OfType<Hediff_Injury>().OrderByDescending(h=>h.Severity).FirstOrDefault();
            if(injury!=null)
            {
                injury.Heal(10f);
                body.TakeDamage(new DamageInfo(DamageDefOf.Bite,30));
            }
        }
    }
}

public partial class WatchMap
{
    public override void MapComponentDraw()
    {
        if(map!=Find.CurrentMap) return;
        IndexPawns();
        foreach(var z in casters)
            if(!z.Position.Fogged(map)) NW.State(z)?.DrawIntent();
    }
}
