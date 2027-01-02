#if NW_TEST
namespace Nightwatch;
public partial class WatchMap
{
    internal void VerifyOverflow()
    {
        var opt=NW.Game.settings;
        opt.limit=10;
        opt.mutantPercent=3;
        foreach(var z in Zombies.Skip(10).ToArray()) z.Destroy();
        while(Count<10) NW.Spawn(map,CellFinder.RandomClosewalkCellNear(map.Center,map,20));
        foreach(string kind in Rules.Bosses)
        {
            night=6;
            if(Estimate(7)!=1) throw new Exception("full forecast");
            Dusk();
            if(queuedBoss==null || pending!=1) throw new Exception("first boss missing");
            queuedBoss=kind;
            AdmitWave();
            if(Count!=11 || pending!=0 || packRemaining!=0 || Estimate(7)!=0 || Estimate(14)!=0)
                throw new Exception($"boss overflow {kind}, count {Count}, pending {pending}, pack {packRemaining}, routes {approaches.Count}, forecasts {Estimate(7)}/{Estimate(14)}");
            Zombies.Single(z=>NW.State(z).Boss).Destroy();
            AdmitWave();
            if(Count!=10) throw new Exception("duplicate after kill");
        }
        night=6;
        Dusk();
        opt.mutantPercent=0;
        AdmitWave();
        if(Count!=10 || pending!=0) throw new Exception("disabled boss became extra arrival");
    }
}
public partial class WatchGame
{
    static int updateStage,gearID,patientID,heldID,skippedID;
    void UpdateProbe(Map map)
    {
        Find.TickManager.CurTimeSpeed=TimeSpeed.Paused;
        var w=map.GetComponent<WatchMap>();
        void Reload()
        {
            updateStage++;
            GameDataSaveLoader.SaveGame("NightwatchUpdate");
            step=-1;
            GameDataSaveLoader.LoadGame("NightwatchUpdate");
        }
        IntVec3 Spot()=>CellFinder.RandomClosewalkCellNear(map.Center,map,18,c=>c.GetEdifice(map)==null && c.GetFirstPawn(map)==null);
        if(updateStage==0)
        {
            Find.Storyteller.def=NW.Def<StorytellerDef>("Mara");
            Find.Storyteller.Notify_DefChanged();
            AtHour(map,19);
            w.MapComponentTick();
            w.night=5;
            AtHour(map,20);
            w.MapComponentTick();
            w.rejectClinic=true;
            w.forceRescueRoll=true;
            w.RequestRescue();
            Require(w.lastClinic<0,"failed clinic consumed cooldown");
            var former=PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist,Faction.OfPlayer);
            GenSpawn.Spawn(former,Spot(),map);
            former.apparel.DestroyAll();
            var gear=(Apparel)ThingMaker.MakeThing(DefDatabase<ThingDef>.GetNamed("Apparel_SimpleHelmet"),ThingDefOf.Steel);
            gearID=gear.thingIDNumber;
            former.apparel.Wear(gear);
            former.Kill(null);
            Risen.blockGearDrop=true;
            // Exercise failed placement without relying on a randomly generated injury.
            var corpse=former.Corpse;
            Register(corpse);
            dead.Single(d=>d.corpse==corpse).due=NW.Now;
            CheckDead();
            Require(w.Zombies.Any(z=>z.inventory?.innerContainer.Contains(gear)==true),"gear not retained");
            var patient=map.mapPawns.FreeColonistsSpawned.First();
            foreach(var other in map.mapPawns.FreeColonistsSpawned.Skip(1).ToArray())
            {
                other.DeSpawn();
                Find.WorldPawns.PassToWorld(other,PawnDiscardDecideMode.KeepForever);
            }
            patientID=patient.thingIDNumber;
            patient.health.AddHediff(NW.Def<HediffDef>("Fever"));
            HealthUtility.DamageUntilDowned(patient);
            Require(w.SurvivorsHere==1 && patient.Downed,"downed count");
            var carrier=PawnGenerator.GeneratePawn(DefDatabase<PawnKindDef>.GetNamed("Husky"),Faction.OfPlayer);
            GenSpawn.Spawn(carrier,Spot(),map);
            patient.DeSpawn();
            Require(carrier.carryTracker.innerContainer.TryAdd(patient) && w.SurvivorsHere==1,"carry failed");
            AtHour(map,5);
            w.MapComponentTick();
            Reload();
            return;
        }
        if(updateStage==1)
        {
            Risen.blockGearDrop=false;
            var p=w.RescuedPatients().Single();
            Require(p.thingIDNumber==patientID && w.SurvivorsHere==1 && w.PatientLocation(p)==p.CarriedBy,"rescue lost");
            new WatchPanel().Refresh(w);
            Find.TickManager.DebugSetTicksGame(NW.Now+6*Rules.Hour-GenLocalDate.DayTick(map)-1);
            w.MapComponentTick();
            Require(w.rewards.Count==0,"early dawn");
            for(int t=0;t<3 && GenLocalDate.HourInteger(map)!=6;t++) Find.TickManager.DebugSetTicksGame(NW.Now+1);
            w.MapComponentTick();
            Require(w.rewards.Count==1,"no dawn reward");
            Find.WindowStack.WindowOfType<RewardWindow>()?.Close();
            var z=w.Zombies.Single(x=>x.inventory?.innerContainer.Any(a=>a.thingIDNumber==gearID)==true);
            NW.State(z).ReleaseGear();
            Require(map.listerThings.AllThings.Count(a=>a.thingIDNumber==gearID)==1,"helmet drop");
            Require(w.lastClinic<0,"failed cooldown on load");
            w.forceRescueRoll=true;
            w.RequestRescue();
            Require(w.lastClinic==NW.Now,"clinic not offered");
            w.RequestRescue();
            Require(Find.QuestManager.QuestsListForReading.Count(q=>q.root?.defName=="NW_LastCall")==1,"duplicate clinic");
            Note("Rescued survivor, dawn reward, clinic retry and saved gear passed");
            Reload();
            return;
        }
        Require(w.rewards.Count==1 && map.listerThings.AllThings.Count(a=>a.thingIDNumber==gearID)==1,"duplicate after load");
        if(updateStage==3)
        {
            var held=w.fort.Single(d=>d.parent.thingIDNumber==heldID);
            var skipped=w.fort.Single(d=>d.parent.thingIDNumber==skippedID);
            held.Power.PowerOn=skipped.Power.PowerOn=true;
            held.Group.Scan(w);
            Require(held.held && !skipped.held && held.Group.SetHolds(w,false)==2 && !held.held,"replayed hold");
            w.VerifyOverflow();
            Note("Partial holds after reload, all three capped bosses, escort limit and disabled mutants passed");
            Note("DONE"); step=-1; Root.Shutdown();
            return;
        }
        var rescuer=w.RescuedPatients().Single().CarriedBy;
        var bed=ThingMaker.MakeThing(ThingDefOf.Bed,ThingDefOf.WoodLog);
        bed.SetFaction(Faction.OfPlayer);
        GenSpawn.Spawn(bed,Spot(),map);
        Require(rescuer.carryTracker.TryDropCarriedThing(bed.Position,ThingPlaceMode.Direct,out var saved) &&
            w.PatientLocation((Pawn)saved)==saved && w.SurvivorsHere==1,"patient set down");
        var kidnapper=PawnGenerator.GeneratePawn(PawnKindDefOf.Villager,Faction.OfAncientsHostile);
        GenSpawn.Spawn(kidnapper,Spot(),map);
        saved.DeSpawn();
        Require(kidnapper.carryTracker.innerContainer.TryAdd(saved) && w.SurvivorsHere==0,"kidnapped survivor");
        kidnapper.carryTracker.innerContainer.Remove(saved);
        var casket=(Building_CryptosleepCasket)GenSpawn.Spawn(ThingDef.Named("CryptosleepCasket"),Spot(),map);
        Require(casket.TryAcceptThing(saved) && w.SurvivorsHere==0,"cryptosleep survivor");
        var traveler=PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist,Faction.OfPlayer);
        Require(TileFinder.TryFindNewSiteTile(out var tile,map.Tile,2,20),"caravan destination");
        CaravanMaker.MakeCaravan(new[]{traveler},Faction.OfPlayer,tile,true);
        Require(w.SurvivorsHere==0,"away caravan");
        Note("Bed, kidnapping, cryptosleep and caravan counts passed");
        GenSpawn.Spawn(PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist,Faction.OfPlayer),Spot(),map);
        var group=w.NewGroup();
        FortDevice Gate(bool power)
        {
            var b=ThingMaker.MakeThing(NW.Def<ThingDef>("Shutter"));
            b.SetFaction(Faction.OfPlayer);
            GenSpawn.Spawn(b,Spot(),map);
            var d=b.TryGetComp<FortDevice>();
            d.motor=true; d.SyncDraw(); d.Power.PowerOn=power; d.Link(group);
            return d;
        }
        var a=Gate(true); var b=Gate(false);
        a.Power.PowerOn=true; b.Power.PowerOn=false;
        var applied=group.SetHolds(w,true);
        Require(applied==1 && a.held && !b.held,$"partial hold {applied} {a.Status} {b.Status}, {group.Members(w).Count()} linked");
        heldID=a.parent.thingIDNumber;
        skippedID=b.parent.thingIDNumber;
        Reload();
    }
}
#endif
