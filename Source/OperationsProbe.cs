#if NW_TEST
namespace Nightwatch;

public partial class WatchGame
{
    void OperationsProbe(Map map,int n)
    {
        Find.TickManager.CurTimeSpeed=TimeSpeed.Paused;
        var watch=map.GetComponent<WatchMap>();
        if(n==0 && !reloading)
        {
            Find.Storyteller.def=NW.Def<StorytellerDef>("Mara");
            Find.Storyteller.Notify_DefChanged();
            AtHour(map,19);
            watch.MapComponentTick();
            watch.night=6;
            var center=CellFinder.RandomClosewalkCellNear(map.Center,map,42,c=>
                CellRect.CenteredOn(c,3).All(t=>t.InBounds(map) && !t.Fogged(map) && t.Standable(map) &&
                    t.GetEdifice(map)==null && t.GetFirstPawn(map)==null));
            var worker=PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist,Faction.OfPlayer);
            GenSpawn.Spawn(worker,center,map);
            Building Place(ThingDef def,IntVec3 c)
            {
                var b=(Building)ThingMaker.MakeThing(def,def.MadeFromStuff ? ThingDefOf.Steel : null);
                b.SetFaction(Faction.OfPlayer);
                GenSpawn.Spawn(b,c,map);
                return b;
            }
            var snare=Place(NW.Def<ThingDef>("Snare"),center+IntVec3.North);
            snare.GetComp<FortDevice>().active=true;
            var readiness=new Readiness();
            readiness.Refresh(map);
            Require(readiness.spent==1,"missing unassigned spent snare");
            var giver=(ResetSnare)NW.Def<WorkGiverDef>("ResetSnare").Worker;
            map.areaManager.Home[snare.Position]=true;
            settings.autoReset=false;
            Require(!giver.HasJobOnThing(worker,snare),"snare toggle");
            settings.autoReset=true;
            var guard=NW.Spawn(map,center+IntVec3.East*3);
            Require(!giver.HasJobOnThing(worker,snare),"unsafe reset");
            guard.Destroy();
            var job=giver.JobOnThing(worker,snare);
            Require(job!=null && !job.playerForced,"construction work");
            worker.jobs.StartJob(job,JobCondition.InterruptForced);
            for(int i=0;i<150;i++) Find.TickManager.DoSingleTick();
            Require(!snare.GetComp<FortDevice>().active,"reset not finished");
            var console=Place(NW.Def<ThingDef>("Console"),center+IntVec3.West*2);
            readiness.Refresh(map);
            Require(readiness.spent==0 && readiness.offline==1,"readiness after reset");
            watch.rally=center+IntVec3.South*2;
            Require(watch.SendToRally()==0,"unpowered console");
            console.GetComp<FortDevice>().Power.PowerOn=true;
            int sent=watch.SendToRally();
            Require(watch.evacuation.Count(x=>x.reason=="Order issued")==sent,"evacuation outcomes");
            Require(sent>0 && !watch.SoundSiren(true),"failed rally or siren cooldown");
            Note($"Snare reset, guard checks and {sent} evacuation orders passed");

            AtHour(map,20);
            watch.MapComponentTick();
            var entry=watch.ProbeEntry;
            int queued=watch.ProbePending;
            int first=watch.ProbeFirstRemaining;
            Require(watch.trackingHorde && queued>0,"no horde");
            foreach(var c in CellRect.WholeMap(map).EdgeCells)
                if(c.InHorDistOf(entry,8)) map.fogGrid.Refog(CellRect.SingleCell(c));
            for(int i=0;i<Rules.RerouteTicks;i+=30)
            {
                Require(watch.ProbeEntry==entry,"redirected too soon");
                Find.TickManager.DebugSetTicksGame(NW.Now+30);
                watch.MapComponentTick();
            }
            Require(watch.ProbeEntry!=entry && watch.ProbeFirstRemaining==first && watch.ProbePending<queued,"redirect");
            Find.TickManager.DebugSetTicksGame(NW.Now+30);
            watch.MapComponentTick();
            Require(watch.ProbeFirstRemaining<first,"stalled after redirect");
            var z=watch.Zombies.First();
            float speed=z.GetStatValue(StatDefOf.MoveSpeed), melee=z.GetStatValue(StatDefOf.MeleeDamageFactor);
            settings.speed=125;
            settings.damage=150;
            settings.infection=0;
            Require(z.GetStatValue(StatDefOf.MoveSpeed)>speed && z.GetStatValue(StatDefOf.MeleeDamageFactor)>melee,"stat scaling");
            Note($"Redirect {entry} to {watch.ProbeEntry}, movement and melee settings passed");
            var wall=Place(ThingDefOf.Wall,center+IntVec3.East*2);
            wall.TakeDamage(new DamageInfo(DamageDefOf.Blunt,5000,2,-1,z));
            Require(wall.Destroyed && watch.Breaches==1 && watch.currentBreaches.Single()==wall.Position,"breach");
            z.Kill(null);
            worker.Kill(null);
            Require(watch.Count==map.mapPawns.AllPawnsSpawned.Count(NW.Undead),"stale index");
            var patient=map.mapPawns.FreeColonistsSpawned.First();
            var attacker=watch.Zombies.First();
            NW.State(attacker).Notify_PawnDamagedThing(patient,new DamageInfo(DamageDefOf.Bite,3,2,-1,attacker,patient.RaceProps.body.corePart),
                new DamageWorker.DamageResult{totalDamageDealt=3});
            Require(!patient.health.hediffSet.hediffs.Any(h=>h is Fever),"zero infection setting");
            Fever.Infect(patient,patient.health.hediffSet.GetNotMissingParts().First(p=>p.def==BodyPartDefOf.Arm));
            var local=patient.health.hediffSet.hediffs.OfType<Fever>().Single();
            Require(!local.RequiresSerum,"amputation should still work");
            Fever.Infect(patient,patient.RaceProps.body.corePart);
            Require(local.RequiresSerum,"mixed infection needs serum");
            var cow=PawnGenerator.GeneratePawn(DefDatabase<PawnKindDef>.GetNamed("Cow"),Faction.OfPlayer);
            GenSpawn.Spawn(cow,center+IntVec3.South,map);
            Fever.Infect(cow,null);
            reloading=true;
            GameDataSaveLoader.SaveGame("Operations");
            step=-1;
            GameDataSaveLoader.LoadGame("Operations");
            return;
        }
        if(n==0)
        {
            Require(watch.evacuation.Any(x=>x.reason=="Order issued" && !string.IsNullOrEmpty(x.name)),"evacuation history lost");
            Require(watch.trackingHorde && watch.rally.IsValid &&
                settings.infection==0 && settings.speed==125 && settings.damage==150,"settings or tracking lost");
            AtHour(map,6);
            watch.MapComponentTick();
            Note(watch.lastReport);
            Require(watch.lastBreaches.Count==1 && watch.currentBreaches.Count==0,"breach history after reload");
            Require(watch.lastReport.Contains("1 undead killed") && watch.lastReport.Contains("Colonist deaths 1") &&
                watch.lastReport.Contains("Breaches 1") && watch.lastReport.Contains("Destroyed 1"),"report totals");
            if(!GenCommandLine.CommandLineArgPassed("nw-display")) {Note("DONE");step=-1;Root.Shutdown();return;}
            Find.WindowStack.WindowOfType<RewardWindow>()?.Close();
            CameraJumper.TryJump(new TargetInfo(watch.rally,map));
            Find.MainTabsRoot.SetCurrentTab(NW.Def<MainButtonDef>("Watch"));
        }
        if(n==35) Messages.Clear();
        if(n==60)
        {
            Require(Find.WindowStack.IsOpen<WatchPanel>(),"watch panel closed");
            ScreenshotTaker.TakeNonSteamShot("Watch");
        }
        if(n==66)
        {
            Messages.Clear();
            watch.fort.First(d=>d.Snare).active=true;
            watch.fort.First(d=>d.Console).Power.PowerOn=false;
            Find.WindowStack.WindowOfType<WatchPanel>().ShowReadiness();
        }
        if(n==78) ScreenshotTaker.TakeNonSteamShot("Readiness");
        if(n==85)
        {
            Find.WindowStack.WindowOfType<WatchPanel>().Close();
            Find.WindowStack.Add(new Dialog_ModSettings(LoadedModManager.GetMod<WatchMod>()));
        }
        if(n==120)
        {
            Require(Find.WindowStack.IsOpen<Dialog_ModSettings>(),"settings closed");
            ScreenshotTaker.TakeNonSteamShot("Difficulty");
        }
        if(n==155) {Note("DONE");step=-1;Root.Shutdown();}
    }
}
#endif
