#if NW_TEST
namespace Nightwatch;

public partial class WatchGame
{
    int fortStep;
    Pawn operatorPawn;
    FortDevice testSpikes, testShutter, testSecurity;
    static bool legacy;
    void FortressProbe(Map map,int n)
    {
        var watch=map.GetComponent<WatchMap>();
        if (reloading)
        {
            var g=watch.groups.Single(x=>x.name=="West gate");
            Require(g.siren,"siren preference lost");
            var shutter=g.Members(watch).Single(d=>d.Shutter);
            if (GenCommandLine.CommandLineArgPassed("nw-queued"))
            {
                var spikesAfterLoad=g.Members(watch).Single(d=>d.Spikes);
                Require(shutter.closeOrdered && shutter.Door.Open && shutter.Door.BlockedOpenMomentary,"lost blocked order");
                g.Scan(watch);
                Require(g.openOrders==1 && !g.Pending,"lost closure warning after reload");
                var obstruction=shutter.parent.Position.GetThingList(map).First(t=>t.def==ThingDefOf.Steel);
                obstruction.Destroy();
                shutter.Power.PowerOn=spikesAfterLoad.Power.PowerOn=true;
                g.Scan(watch);
                Require(!shutter.Door.Open && !shutter.closeOrdered && g.openOrders==0 &&
                    !spikesAfterLoad.Raised && !spikesAfterLoad.restorePending,"orders did not complete after reload");
                Note("Confirmed closure and deferred reset completed after reload");
                Note("DONE");step=-1;Root.Shutdown();return;
            }
            if (GenCommandLine.CommandLineArgPassed("nw-display"))
            {
                Find.TickManager.CurTimeSpeed=TimeSpeed.Paused;
                if(n==0)
                {
                    AtHour(map,12);
                    watch.fort.Single(d=>d.Console).Power.PowerOn=true;
                    foreach(var d in g.Members(watch)) d.Power.PowerOn=true;
                    g.Members(watch).Single(d=>d.Spikes).Power.PowerOn=false;
                    g.Scan(watch);
                    CameraJumper.TryJump(shutter.parent);
                    Find.WindowStack.Add(new FortressWindow(watch.fort.Single(d=>d.Console),g));
                }
                if(n==45)
                {
                    Require(Find.WindowStack.IsOpen<FortressWindow>(),"console closed");
                    ScreenshotTaker.TakeNonSteamShot("Console");
                }
                if(n==75)
                {
                    Messages.Clear();
                    Find.WindowStack.WindowOfType<FortressWindow>().Close();
                    Find.WindowStack.Add(new FortressOverlay(watch,g));
                }
                if(n==120)
                {
                    Require(Find.WindowStack.IsOpen<FortressOverlay>(),"overlay closed");
                    ScreenshotTaker.TakeNonSteamShot("Overlay");
                }
                if(n==165) {Note("DONE"); step=-1;Root.Shutdown();}
                return;
            }
            if (n!=0)
            {
                Find.TickManager.CurTimeSpeed=TimeSpeed.Superfast;
                if (NW.Now-initialTime<600 && n<60000) return;
                Require(NW.Now-initialTime>=600 && g.alarm && shutter.held && shutter.Door.Open,"siege");
                Note("Siege ran "+(NW.Now-initialTime)+" ticks, "+watch.Count+" undead, "+g.Status);
                Note("DONE");step=-1;Root.Shutdown();return;
            }
            Require(shutter.held && shutter.Door.Open && shutter.motor && g.hostiles &&
                g.mode==GateMode.Automatic && settings.trapTargets==TrapTargets.Hostiles,"lost settings");
            Require(watch.fort.Single(d=>d.Security).braced,"lost brace");
            Require(g.Members(watch).Count()==4 && watch.groups.Count==2,"link count");
            Note("Fort save restored, groups, controls, motors, brace and hold");
            if (GenCommandLine.CommandLineArgPassed("nw-siege"))
            {
                initialTime=NW.Now;
                var pos=shutter.parent.Position;
                var cells=GenRadial.RadialCellsAround(pos,18,false)
                    .Where(c=>c.InBounds(map) && c.Standable(map) && c.GetFirstPawn(map)==null &&
                        c.GetEdifice(map)==null && !c.InHorDistOf(pos,7)).Take(100).ToArray();
                Require(cells.Length==100,"siege space");
                foreach(var c in cells) NW.Spawn(map,c,assault:true);
                Find.TickManager.CurTimeSpeed=TimeSpeed.Superfast;
                return;
            }
            Note("DONE"); step=-1; Root.Shutdown(); return;
        }
        if (GenCommandLine.CommandLineArgPassed("nw-old"))
        {
            if (!legacy)
            {
                legacy=true; step=-1;
                GameDataSaveLoader.LoadGame("OldGate");
                return;
            }
            var old=watch.fort.First(d=>d.Security);
            var tile=old.parent.Position;
            var hp=old.parent.HitPoints;
            var steel=old.parent.Stuff;
            Require(settings.trapTargets==TrapTargets.Zombies && watch.groups.Count==0,"old defaults");
            Find.ResearchManager.FinishProject(DefDatabase<ResearchProjectDef>.GetNamed("Smithing"),doCompletionLetter:false);
            Require(old.Perform(FortOrder.Fit),"legacy refit");
            var door=tile.GetEdifice(map) as FortDoor;
            Require(door!=null && door.HitPoints==hp && door.Stuff==steel && door.GetComp<FortDevice>().braced,"legacy door");
            Note("Old colony loaded and security door refitted, "+hp+" HP");
            Note("DONE");step=-1;Root.Shutdown();return;
        }
        Find.TickManager.CurTimeSpeed=TimeSpeed.Superfast;
        if (n==0)
        {
            bool IsClear(IntVec3 c) => c.InBounds(map) && c.Standable(map) && c.GetEdifice(map)==null
                && c.GetFirstPawn(map)==null && !c.GetThingList(map).Any(t=>t.def.category==ThingCategory.Item);
            var center=CellFinder.RandomClosewalkCellNear(map.Center,map,40,c=>CellRect.CenteredOn(c,4).All(IsClear));
            Require(IsClear(center),"test area");
            FortDevice Place(string id,int x,int z)
            {
                var def=NW.Def<ThingDef>(id);
                var thing=ThingMaker.MakeThing(def,def.MadeFromStuff ? ThingDefOf.Steel : null);
                thing.SetFaction(Faction.OfPlayer);
                GenSpawn.Spawn(thing,center+new IntVec3(x,0,z),map);
                return thing.TryGetComp<FortDevice>();
            }
            operatorPawn=PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist,Faction.OfPlayer);
            GenSpawn.Spawn(operatorPawn,center,map);
            void Supply(ThingDef def,int count,int x)
            {
                var t=ThingMaker.MakeThing(def);
                t.stackCount=count;
                GenSpawn.Spawn(t,center+new IntVec3(x,0,1),map);
            }
            Supply(ThingDefOf.ComponentIndustrial,2,-1);
            Supply(ThingDefOf.Steel,15,1);
            var mech=NW.Def<ResearchProjectDef>("Mechanical");
            var auto=NW.Def<ResearchProjectDef>("Automation");
            bool reverse=GenCommandLine.CommandLineArgPassed("nw-reverse");
            Find.ResearchManager.FinishProject(reverse ? auto : mech,doCompletionLetter:false);
            Require(!FortDevice.BothProjects,"premature unlock");
            testShutter=Place("Shutter",0,2);
            testSpikes=Place("Retractable",0,3);
            testSecurity=Place("Security",2,0);
            Require(testShutter.Door.Open && testShutter.Power.PowerOutput==0 && testSpikes.Power.PowerOutput==0,"manual defaults");
            Require(!testShutter.Orders().Contains(FortOrder.Motor),"motor offered early");
            Find.ResearchManager.FinishProject(reverse ? mech : auto,doCompletionLetter:false);
            Require(FortDevice.BothProjects,"combined research");
            Place("Motion",-2,2);
            Place("UV",2,3);
            Place("Console",-2,0);
            Place("Snare",-3,1);
            var battery=ThingMaker.MakeThing(DefDatabase<ThingDef>.GetNamed("Battery"));
            battery.SetFaction(Faction.OfPlayer);
            GenSpawn.Spawn(battery,center+new IntVec3(3,0,-2),map);
            battery.TryGetComp<CompPowerBattery>().SetStoredEnergyPct(.8f);
            var cable=ThingMaker.MakeThing(ThingDefOf.PowerConduit);
            cable.SetFaction(Faction.OfPlayer);
            GenSpawn.Spawn(cable,center+new IntVec3(2,0,-2),map);
            initialTime=NW.Now;
            Note("Research passed, reverse="+reverse+" operator "+operatorPawn);
            testSecurity.Order(operatorPawn,FortOrder.Fit);
            return;
        }
        if (NW.Now-initialTime>4500 || n>60000)
            throw new Exception("operator timeout at "+fortStep+" "+operatorPawn.CurJob+" tick "+(NW.Now-initialTime));
        if (operatorPawn.CurJobDef==NW.Def<JobDef>("Operate")) return;
        if (fortStep==0)
        {
            Require(testSecurity.braced && !testSecurity.Door.PawnCanOpen(operatorPawn),"paid door brace "+operatorPawn.CurJob);
            Require(testSecurity.Perform(FortOrder.Unbrace) && testSecurity.Door.PawnCanOpen(operatorPawn) &&
                testSecurity.Perform(FortOrder.Brace),"refit brace");
            fortStep++;
            testShutter.Order(operatorPawn,FortOrder.Motor);
            return;
        }
        if (fortStep==1)
        {
            Require(testShutter.motor,"motor job");
            fortStep++;
            testSpikes.Order(operatorPawn,FortOrder.Motor);
            return;
        }
        Require(testSpikes.motor,"spike motor job");
        Note("Operator fitted brace and two motors");
        var group=watch.NewGroup();
        group.name="West gate";
        watch.NewGroup().name="Hospital";
        var gate=testShutter;
        var spikes=testSpikes;
        var lamp=watch.fort.Single(d=>d.Light);
        var sensor=watch.fort.Single(d=>d.Sensor);
        var console=watch.fort.Single(d=>d.Console);
        Require(spikes.parent.Position.GetEdifice(map)==spikes.parent,"spike path cost registration");
        foreach (var d in watch.fort)
        {
            if (d.Linkable) d.Link(group);
            if (d.Power!=null)
                Require(d.Power.PowerNet != null && d.Powered,"grid connection "+d.Id+" "+d.Status);
            _=d.parent.GetGizmos().ToList();
            _=d.parent.GetInspectString();
        }
        float Usage()=>-watch.fort.Sum(d=>d.Power?.PowerOutput??0);
        group.Scan(watch);
        Require(Usage()==275 && !lamp.ShouldBeLitNow() && watch.Online,"standby "+Usage());
        var net=console.Power.PowerNet;
        float GridDraw()=>-net.CurrentEnergyGainRate()/CompPower.WattsToWattDaysPerTick;
        Require(Math.Abs(GridDraw()-275)<1,"battery standby "+GridDraw());
        group.siren=true;
        var enemy=NW.Spawn(map,gate.parent.Position);
        group.Scan(watch);
        Require(watch.nextSiren>NW.Now,"contact did not trigger siren");
        Require(group.Pending && gate.Door.Open && spikes.Raised && lamp.ShouldBeLitNow() && Usage()==625,"pending "+Usage());
        Require(Math.Abs(GridDraw()-625)<1,"battery active "+GridDraw());
        Note("Live grid 275 W standby and 625 W active");
        var overlay = new FortressOverlay(watch,group);
        Require(overlay.online.Count==4 && overlay.sensors.Count==1 && overlay.offline.Count==0,"overlay links");
        var quiet = watch.groups.Single(g=>g!=group);
        spikes.Link(quiet);
        Require(!spikes.Raised && !spikes.manualOn,"alarm converted to manual order");
        Require(spikes.Perform(FortOrder.Raise),"manual raise");
        spikes.Link(group);
        spikes.Link(quiet);
        Require(spikes.Raised && spikes.manualOn,"manual order lost on move");
        Require(spikes.Perform(FortOrder.Lower),"manual lower");
        spikes.Link(group);
        Require(spikes.Raised && !spikes.manualOn,"automatic raise after move");
        Require(((FortTrap)spikes.parent).PathWalkCostFor(operatorPawn)==85,"slow");
        group.Confirm(watch);
        Require(gate.Door.Open && group.openOrders==1 && !group.Pending,"closed on pawn or warning missing");
        enemy.DeSpawn();
        // The installer may have worked on the neighboring spikes from the doorway.
        foreach (var p in gate.parent.Position.GetThingList(map).OfType<Pawn>().ToArray())
        {
            p.Position=CellFinder.RandomClosewalkCellNear(gate.parent.Position,map,5,
                c=>c.GetEdifice(map)==null && c.GetFirstPawn(map)==null);
            p.Notify_Teleported();
        }
        GenSpawn.Spawn(enemy,spikes.parent.Position,map);
        gate.Power.PowerOn=false;
        gate.Open(false);
        group.Scan(watch);
        Require(group.Pending,"no confirmation for offline door");
        group.Confirm(watch);
        overlay.Collect();
        Require(gate.Door.Open && group.openOrders==1 && group.unpoweredOrders==1 &&
            !group.Pending && group.NeedsClosure(gate) && overlay.offline.Single()==gate.parent.Position,
            "lost offline closure warning");
        var readiness=new Readiness();
        readiness.Refresh(map);
        Require(readiness.open==1 && readiness.issues.Count(x=>x.building==gate.parent)==1,
            "blocked, unpowered shutter counted twice");
        sensor.Power.PowerOn=false;
        group.Scan(watch);
        Require(!group.signal && group.openOrders==1 && gate.closeOrdered,"lost explicit closure on sensor failure");
        gate.Power.PowerOn=true;
        group.Scan(watch);
        sensor.Power.PowerOn=true;
        Require(group.openOrders==0 && !gate.Door.Open && !gate.Door.PawnCanOpen(operatorPawn),"failed to seal "+gate.Status+
            " "+group.Status+" "+string.Join(",",gate.parent.Position.GetThingList(map)));
        readiness.Refresh(map);
        Require(!readiness.issues.Any(x=>x.building==gate.parent),"repaired shutter still flagged");
        enemy.DeSpawn();
        group.Scan(watch);
        Require(!group.alarm && !spikes.Raised && !gate.Door.Open && !lamp.ShouldBeLitNow(),"failed reset");
        group.SetLockdown(watch,true);
        Require(spikes.Raised && lamp.active,"lockdown response");
        sensor.Power.PowerOn=false;
        overlay.Collect();
        Require(overlay.sensors.Count==0 && overlay.offline.Single()==sensor.parent.Position,"offline sensor coverage");
        group.SetLockdown(watch,false);
        Require(!spikes.Raised && !lamp.active && Usage()==275,"end lockdown with offline sensor");
        group.SetLockdown(watch,true);
        spikes.Power.PowerOn=false;
        group.SetLockdown(watch,false);
        Require(spikes.Raised && spikes.restorePending && !lamp.active,"blackout moved spikes");
        spikes.Power.PowerOn=true;
        group.Scan(watch);
        Require(!spikes.Raised && !spikes.restorePending,"missed deferred reset");
        sensor.Power.PowerOn=true;
        Note("Offline and obstructed closure warnings, spike moves, lockdown recovery and overlay passed");
        gate.Open(false);
        group.mode=GateMode.Manual;
        GenSpawn.Spawn(enemy,spikes.parent.Position,map);
        group.Scan(watch);
        Require(group.alarm && gate.Door.Open && !spikes.Raised && !lamp.ShouldBeLitNow(),"manual mode");
        console.Power.PowerOn=false;
        group.mode=GateMode.Automatic;
        group.Scan(watch);
        Require(!watch.Online && !gate.Door.Open && spikes.Raised,"independent group");
        foreach (var d in group.Members(watch)) d.Power.PowerOn=false;
        Require(gate.Perform(FortOrder.Hold),"hold during outage");
        group.Scan(watch);
        Require(gate.Door.Open && spikes.Raised && !watch.Lit(enemy.Position),"outage");
        foreach (var d in group.Members(watch)) d.Power.PowerOn=true;
        group.Scan(watch);
        Require(gate.Door.Open && gate.held && spikes.Raised,"override");
        Note("Three modes, obstruction, alarm reset, outage and override passed. Draw "+Usage()+" W");
        var snare=watch.fort.Single(d=>d.Snare);
        enemy.DeSpawn();
        GenSpawn.Spawn(enemy,snare.parent.Position,map);
        snare.CompTick();
        Require(snare.active && enemy.stances.stunner.Stunned,"snare");
        enemy.Destroy();
        Require(snare.Perform(FortOrder.Reset),"reset");
        var turned=NW.Spawn(map,snare.parent.Position,kind:NW.AnimalKind("Husky"));
        snare.CompTick();
        Require(snare.active && turned.stances.stunner.Stunned,"turned animal snare");
        turned.Destroy();
        snare.Perform(FortOrder.Reset);
        group.Scan(watch);
        Require(!group.alarm && !lamp.active && !spikes.active,"reset with override");
        var raider=PawnGenerator.GeneratePawn(PawnKindDefOf.Villager,Faction.OfAncientsHostile);
        GenSpawn.Spawn(raider,snare.parent.Position,map);
        settings.trapTargets=TrapTargets.Zombies;
        snare.CompTick();
        group.Scan(watch);
        Require(!snare.active && !group.alarm,"raider zombie-only");
        group.hostiles=true;
        group.Scan(watch);
        snare.CompTick();
        Require(group.alarm && !snare.active && spikes.Raised,"sensor independent of trap setting");
        settings.trapTargets=TrapTargets.Hostiles;
        snare.CompTick();
        Require(snare.active && raider.stances.stunner.Stunned,"hostile snare");
        raider.Destroy();
        snare.Perform(FortOrder.Reset);
        foreach (var faction in new[]{Faction.OfAncients,Faction.OfPlayer})
        {
            var traveler=PawnGenerator.GeneratePawn(PawnKindDefOf.Villager,faction);
            GenSpawn.Spawn(traveler,snare.parent.Position,map);
            settings.trapTargets=TrapTargets.Hostiles;
            group.Scan(watch);
            snare.CompTick();
            Require(!snare.active && !group.alarm,"friendly sensor and snare filter");
            settings.trapTargets=TrapTargets.Everyone;
            snare.CompTick();
            Require(snare.active && traveler.stances.stunner.Stunned,"realistic traps");
            traveler.Destroy();
            snare.Perform(FortOrder.Reset);
        }
        settings.trapTargets=TrapTargets.Hostiles;
        Note("Raider, neutral and player targeting passed");
        if(GenCommandLine.CommandLineArgPassed("nw-queued"))
        {
            group.mode=GateMode.Confirm;
            gate.Open(false);
            GenSpawn.Spawn(ThingMaker.MakeThing(ThingDefOf.Steel),gate.parent.Position,map);
            var intruder=NW.Spawn(map,spikes.parent.Position);
            gate.Power.PowerOn=false;
            group.Confirm(watch);
            Require(gate.closeOrdered && group.openOrders==1,"no order before save");
            intruder.Destroy();
            group.SetLockdown(watch,true);
            sensor.Power.PowerOn=spikes.Power.PowerOn=false;
            group.SetLockdown(watch,false);
            Require(spikes.restorePending && spikes.active && gate.closeOrdered,"no deferred reset before save");
        }
        reloading=true;
        GameDataSaveLoader.SaveGame("FortressTest");
        step=-1;
        GameDataSaveLoader.LoadGame("FortressTest");
    }
}
#endif
