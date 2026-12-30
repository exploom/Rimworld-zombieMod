#if NW_TEST
namespace Nightwatch;
public partial class WatchMap
{
    internal void StressWave(int limit)
    {
        // Use a mature colony's threat budget with the real arrival queue.
        night=174;
        Dusk();
        waveWealth=300000;
        pending=Rules.Wave(night,35,limit,Count,1,waveWealth);
        queuedBoss="Conductor";
        PlanApproaches();
    }
    internal void CheckBossQueue(bool loaded)
    {
        if(!loaded)
        {
            night=14;
            pending=5;
            PlanBoss(30);
            if(queuedBoss!=null) throw new Exception("failed boss roll");
            PlanBoss(29);
            if(queuedBoss==null) throw new Exception("missing boss");
            queuedBoss="Broodmother";
            waveEntry=map.Center+IntVec3.West*16;
        }
        else
        {
            if(queuedBoss!="Broodmother" || pending!=5) throw new Exception("lost pending boss");
            while(pending>0) { SpawnArrival(waveEntry+IntVec3.North*pending);pending--; }
            if(queuedBoss!=null || packRemaining!=0 || Zombies.Count(p=>NW.State(p).Boss)!=1 ||
               Zombies.Count(p=>p.kindDef.defName=="NW_Animal_Husky")!=4) throw new Exception("pack overflow");
            pending=3;
            PlanBoss(0);
            if(queuedBoss!=null) throw new Exception("duplicate boss");
            pending=0;
        }
    }
}
public partial class WatchGame
{
    double arrivalMs, worstArrivalMs;
    void MassProbe(Map map,int n)
    {
        Find.TickManager.CurTimeSpeed=TimeSpeed.Paused;
        var w=map.GetComponent<WatchMap>();
        int limit=GenCommandLine.CommandLineArgPassed("nw-full")?1500:500;
        if(n==0 && !reloading)
        {
            Find.Storyteller.def=NW.Def<StorytellerDef>("Mara");
            Find.Storyteller.Notify_DefChanged();
            settings.limit=limit;
            AtHour(map,20);
            w.MapComponentTick();
            w.StressWave(limit);
            Require(w.ProbePending==limit && w.ProbeEntry.IsValid,"mass setup");
            Note($"Night 175, {limit} incoming, {w.ProbeEntry}");
        }
        if(n==0 && reloading)
        {
            Require(w.Count==savedPending && settings.limit==limit && w.ProbePending==0,"mass reload");
            Note($"Restored {w.Count} zombies. Testing a lower limit.");
            settings.limit=10;
            w.MapComponentTick();
            Require(w.Count==savedPending,"lowered cap removed zombies");
            AtHour(map,7);
            for(int i=0;i<240;i++) Find.TickManager.DoSingleTick();
            Note($"After dawn {w.Count} remain");
            Note("DONE");step=-1;Root.Shutdown();return;
        }
        Require(n<1250,"stalled horde");
        for(int i=0;i<20;i++)
        {
            long start=System.Diagnostics.Stopwatch.GetTimestamp();
            Find.TickManager.DoSingleTick();
            double ms=System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            arrivalMs+=ms;
            worstArrivalMs=Math.Max(worstArrivalMs,ms);
        }
        if(n%100==0) Note($"At {(n+1)*20} ticks {w.Count} present, {w.ProbePending} queued");
        if(w.ProbePending>0) return;
        Note($"Batched arrival {limit}: {arrivalMs/((n+1)*20):F2} ms/tick, worst {worstArrivalMs:F1} ms");
        Require(w.Count<=limit && w.Count>limit*.9f && w.Zombies.Count(p=>NW.State(p).Boss)<=1,"mass delivery");
        savedPending=w.Count;
        reloading=true;
        GameDataSaveLoader.SaveGame("Mass");
        step=-1;
        GameDataSaveLoader.LoadGame("Mass");
    }

    static int reloadPhase;
    void ApocalypseProbe(Map map,int n)
    {
        Find.TickManager.CurTimeSpeed=TimeSpeed.Paused;
        if(reloadPhase==0 && GenCommandLine.CommandLineArgPassed("nw-old"))
        {
            reloadPhase=1;
            step=-1;
            GameDataSaveLoader.LoadGame("Apocalypse");
            return;
        }
        var w=map.GetComponent<WatchMap>();
        var origin=map.Center+IntVec3.East*26;
        IntVec3 At(int x,int z)=>origin+new IntVec3(x,0,z);
        Pawn Spawn(string id,int x=0,int z=0)=>NW.Spawn(map,At(x,z),assault:true,kind:id);
        Pawn Kind(string name)=>w.Zombies.Single(z=>z.kindDef.defName=="NW_"+name);
        Pawn Human(int x,int z)
        {
            var p=PawnGenerator.GeneratePawn(PawnKindDefOf.Villager,Faction.OfAncients);
            GenSpawn.Spawn(p,At(x,z),map);
            return p;
        }
        Building Structure(string name,int x,int z)
        {
            var def=DefDatabase<ThingDef>.GetNamed(name);
            var b=(Building)ThingMaker.MakeThing(def,def.MadeFromStuff?ThingDefOf.Steel:null);
            b.SetFaction(Faction.OfPlayer);
            GenSpawn.Spawn(b,At(x,z),map);
            return b;
        }
        void Save()
        {
            reloadPhase++;
            GameDataSaveLoader.SaveGame("Apocalypse");
            step=-1;
            GameDataSaveLoader.LoadGame("Apocalypse");
        }
        if(reloadPhase==2)
        {
            Require(w.Zombies.Count(z=>NW.State(z).Boss)==1 && w.ProbePending==0,"duplicate after reload");
            Note("DONE");step=-1;Root.Shutdown();return;
        }
        if(reloadPhase==1)
        {
            Require(settings.limit==1500 && NW.State(Kind("Husk")).Feigning,"lost cap or feign");
            var hook=NW.State(Kind("Hooktongue"));
            Require(hook.Winding,"lost attack");
            var human=At(8,4).GetFirstPawn(map);
            // A random map can restore impassable terrain under the test lane.
            // The target must stop at the first obstruction, even after reload.
            int expected=8;
            if(GenSight.LineOfSight(hook.pawn.Position,human.Position,map))
                while(expected>4 && At(expected-1,4).Standable(map) &&
                    At(expected-1,4).GetFirstPawn(map)==null && At(expected-1,4).GetEdifice(map) is not Building_Door) expected--;
            Find.TickManager.DebugSetTicksGame(NW.Now+120);
            hook.MutationTick();
            Require(human.Position==At(expected,4) && !hook.Winding,"hook after reload");
            Note($"Hook pulled {8-expected} cells before reaching its range or an obstacle.");
            // Exercise the cover counter separately, with a wall in the line of sight.
            Structure("Wall",2,4);
            hook.WindUp(human,90,480);
            Find.TickManager.DebugSetTicksGame(NW.Now+120);
            hook.MutationTick();
            Require(human.Position==At(expected,4),"hook pulled through a wall");
            w.CheckBossQueue(true);
            Note("Reloaded windup, cap, feign and boss slot. One leader plus four hounds.");
            Save();return;
        }
        Require(settings.limit==500,"fresh default");
        settings.limit=1500;
        AtHour(map,21);
        foreach(var c in CellRect.CenteredOn(origin,13))
        {
            map.roofGrid.SetRoof(c,null);
            c.GetEdifice(map)?.Destroy();
            foreach(var obstacle in c.GetThingList(map).ToArray())
                if(obstacle is not Pawn && obstacle.def.destroyable && obstacle.def.passability!=Traversability.Standable)
                    obstacle.Destroy();
            map.terrainGrid.SetTerrain(c,TerrainDefOf.Concrete);
        }
        var visitor=Human(1,0);
        var clinger=Spawn("Clinger");
        var bite=new DamageInfo(DamageDefOf.Bite,6,1,-1,clinger);
        var dealt=new DamageWorker.DamageResult{ totalDamageDealt=6 };
        NW.State(clinger).Notify_PawnDamagedThing(visitor,bite,dealt);
        Require(visitor.health.hediffSet.HasHediff(NW.Def<HediffDef>("Clung")),"slime");
        var thorn=Spawn("Thornback",2,0);
        int Wounds(Pawn p)=>p.health.hediffSet.hediffs.Count(h=>h is Hediff_Injury);
        int injuries=Wounds(visitor);
        NW.State(thorn).Notify_PawnPostApplyDamage(new DamageInfo(DamageDefOf.Blunt,4,0,-1,visitor),4);
        Require(Wounds(visitor)>injuries,"spines");
        var shade=Spawn("Shade",3,0);
        float slow=shade.GetStatValue(StatDefOf.MoveSpeed);
        map.roofGrid.SetRoof(shade.Position,RoofDefOf.RoofConstructed);
        Require(shade.GetStatValue(StatDefOf.MoveSpeed)>slow,"shade roof");
        var sapper=Spawn("Sapper",5,0);
        var wall=Structure("Wall",6,0);
        NW.State(sapper).Notify_PawnDamagedThing(wall,new DamageInfo(DamageDefOf.Bite,6,1,-1,sapper),dealt);
        Require(wall.HitPoints<wall.MaxHitPoints,"sapper");
        int lane=Enumerable.Range(0,10).Select(i=>-i).First(z=>Enumerable.Range(8,3).All(x=>
            At(x,z).Standable(map) && At(x,z).GetFirstPawn(map)==null && At(x,z).GetEdifice(map)==null));
        var vault=Spawn("Vaulter",8,lane);
        var barrier=Structure("Barricade",9,lane);
        var blocker=Human(10,lane);
        NW.State(vault).Vault(barrier.Position);
        Require(vault.Position==At(8,lane),"vault onto occupied tile");
        blocker.Destroy();
        NW.State(vault).Vault(barrier.Position);
        Require(vault.Position==At(10,lane),"vault");
        var feeder=Spawn("Feeder",-5,0);
        var meal=Human(-4,0);
        meal.Kill(null);
        var cut=(Hediff_Injury)feeder.health.AddHediff(HediffDefOf.Cut,feeder.RaceProps.body.corePart);
        cut.Severity=8;
        NW.State(feeder).WindUp(meal.Corpse,1,600);
        Find.TickManager.DebugSetTicksGame(NW.Now+30);
        NW.State(feeder).MutationTick();
        Require(cut.Severity<8,"feeding");
        Note("Clinger, spines, shade, wall damage, vault and feeding passed.");
        var spit=NW.State(Spawn("Spitter",-6,-4));
        var acid=Human(1,-4);
        var gun=(Building_TurretGun)Structure("Turret_MiniTurret",8,-4);
        var pulse=NW.State(Spawn("Static",5,-4));
        gun.GetComp<CompPowerTrader>().PowerOn=true;
        pulse.MutationTick();
        Require(pulse.Winding,"turret targeting");
        spit.WindUp(acid,90,480);
        int old=Wounds(acid);
        Find.TickManager.DebugSetTicksGame(NW.Now+120);
        spit.MutationTick();
        pulse.MutationTick();
        Require(Wounds(acid)>old,"acid");
        Require(gun.GetComp<CompStunnable>().StunHandler.Stunned,"EMP");
        var ram=Spawn("Ram",-9,7);
        var gate=Structure("Wall",-5,7);
        NW.State(ram).WindUp(gate,120,660);
        Find.TickManager.DebugSetTicksGame(NW.Now+150);
        NW.State(ram).MutationTick();
        Require(ram.Position==At(-6,7) && gate.HitPoints<gate.MaxHitPoints,"charge");
        ram.Destroy();
        var conductor=Spawn("Conductor",0,1);
        NW.State(conductor).MutationTick();
        Require(NW.State(clinger).PaceFactor>1,"haste");
        conductor.Destroy();
        var smoker=Spawn("Smoker",-8,-8);
        smoker.Kill(null);
        var husk=Spawn("Husk",0,7);
        int before=w.Count;
        husk.TakeDamage(new DamageInfo(DamageDefOf.Cut,3,1,-1,null,husk.RaceProps.body.corePart));
        Require(NW.State(husk).Feigning && w.Count==before,"Husk count");
        Note("Spit, EMP, charge, haste, smoke death and false death passed.");
        NW.State(Spawn("Hooktongue",0,4)).WindUp(Human(8,4),90,480);
        w.CheckBossQueue(false);
        Save();
    }
}
#endif
