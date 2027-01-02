#if NW_TEST
namespace Nightwatch;

public partial class WatchGame
{
    void SettlementProbe(Map home)
    {
        Find.TickManager.CurTimeSpeed=TimeSpeed.Paused;
        Find.Storyteller.def=NW.Def<StorytellerDef>("Mara");
        Find.Storyteller.Notify_DefChanged();
        AtHour(home,15);
        Require(TileFinder.TryFindNewSiteTile(out var tile,home.Tile,25,90,
            validator:t=>GenLocalDate.HourInteger(t) is >=12 and <=18 and not 15),"distinct time zone");
        var settlement=(Settlement)WorldObjectMaker.MakeWorldObject(WorldObjectDefOf.Settlement);
        settlement.Tile=tile;
        settlement.SetFaction(Faction.OfPlayer);
        settlement.Name="Westwatch";
        Find.WorldObjects.Add(settlement);
        var second=GetOrGenerateMapUtility.GetOrGenerateMap(tile,new IntVec3(120,1,120),null);
        Require(second.IsPlayerHome,"second settlement");
        var p=home.mapPawns.FreeColonistsSpawned.First(x=>!x.Downed);
        p.DeSpawn();
        GenSpawn.Spawn(p,CellFinder.RandomClosewalkCellNear(second.Center,second,10),second);
        var watches=new[]{home.GetComponent<WatchMap>(),second.GetComponent<WatchMap>()};
        foreach(var w in watches) { w.night=2; w.MapComponentTick(); }
        var listener=NW.State(NW.Spawn(second,CellFinder.RandomClosewalkCellNear(second.Center,second,15)));
        NW.Spawn(home,CellFinder.RandomClosewalkCellNear(home.Center,home,25));
        watches[0].Broadcast(home.Center,Rules.Loud,true);
        Require(!listener.IsSearching && !listener.HasBearing,"noise crossed maps");
        for(int h=0;h<24;h++)
        {
            AtHour(home,(16+h)%24);
            foreach(var w in watches)
            {
                int before=w.rewards.Count;
                w.MapComponentTick();
                if(w.rewards.Count!=before)
                {
                    Require(GenLocalDate.HourInteger(w.map)==6,"wrong dawn");
                    Note($"Reward at local 06:00 for {w.map.Tile}, home clock {GenLocalDate.HourInteger(home)}");
                }
            }
        }
        Require(watches.All(w=>w.rewards.Count==1 && w.rewards[0].night==3),"settlement rewards");
        Note("DONE");step=-1;Root.Shutdown();
    }

    void CombatProbe(Map map)
    {
        Find.TickManager.CurTimeSpeed=TimeSpeed.Paused;
        AtHour(map,21);
        var w=map.GetComponent<WatchMap>();
        var c=map.Center+IntVec3.East*42;
        foreach(var tile in CellRect.CenteredOn(c,33))
        {
            map.roofGrid.SetRoof(tile,null);
            tile.GetEdifice(map)?.Destroy();
            map.fogGrid.Unfog(tile);
            map.terrainGrid.SetTerrain(tile,TerrainDefOf.Concrete);
        }
        map.regionAndRoomUpdater.TryRebuildDirtyRegionsAndRooms();
        var p=map.mapPawns.FreeColonistsSpawned.FirstOrDefault(x=>!x.Downed && !x.WorkTagIsDisabled(WorkTags.Violent));
        // Quicktest can roll an entirely nonviolent crew.
        if(p==null)
        {
            p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,mustBeCapableOfViolence:true));
            GenSpawn.Spawn(p,c,map);
        }
        p.drafter.Drafted=true;
        p.Position=c;
        p.Notify_Teleported();
        p.jobs.StopAll();
        var near=NW.State(NW.Spawn(map,c+IntVec3.North*19));
        var outside=NW.State(NW.Spawn(map,c+IntVec3.South*31));
        p.equipment.DestroyAllEquipment();
        var gun=(ThingWithComps)ThingMaker.MakeThing(DefDatabase<ThingDef>.GetNamed("Gun_AssaultRifle"));
        p.equipment.AddEquipment(gun);
        static void LoadMagazine(ThingWithComps weapon)
        {
            var ammo=weapon?.AllComps.FirstOrDefault(comp=>comp.GetType().Name=="CompAmmoUser");
            ammo?.GetType().GetMethod("ResetAmmoCount")?.Invoke(ammo,new object[]{null});
        }
        LoadMagazine(gun);
        var fire=gun.GetComp<CompEquippable>().PrimaryVerb;
        Require(fire.TryStartCastOn(c+IntVec3.East*12),"rifle cast");
        // Combat Extended can start a second aiming stance after the warmup.
        var stance=p.stances.curStance;
        if(fire.WarmingUp) fire.WarmupComplete();
        if(fire.WarmingUp && stance!=p.stances.curStance && !fire.Bursting) fire.WarmupComplete();
        w.FlushBattleSounds();
        Require(near.heard==c && !outside.IsSearching,$"rifle range {fire} {near.heard} {outside.heard}");
        Note("Rifle heard at 19, silent at 31");
        var at=c+IntVec3.West*5;
        var gunDef=DefDatabase<ThingDef>.GetNamed("Turret_MiniTurret");
        var turret=(Building_Turret)ThingMaker.MakeThing(gunDef,GenStuff.DefaultStuffFor(gunDef));
        turret.SetFaction(Faction.OfPlayer);
        GenSpawn.Spawn(turret,at,map);
        turret.GetComp<CompPowerTrader>().PowerOn=true;
        LoadMagazine(turret.AttackVerb.EquipmentSource);
        Require(turret.AttackVerb.TryStartCastOn(at+IntVec3.West*12),"turret cast");
        if(turret.GetType().GetField("burstWarmupTicksLeft")?.GetValue(turret) is int ticks && ticks>0)
            turret.AttackVerb.WarmupComplete();
        w.FlushBattleSounds();
        Require(outside.heard==at,$"turret missed listener {turret.AttackVerb} {outside.heard}");
        Note("Live mini-turret audible beyond rifle range");
        var mother=NW.State(NW.Spawn(map,c+IntVec3.West*30,kind:"Broodmother"));
        var follower=NW.State(NW.Spawn(map,c+IntVec3.West*28));
        var blast=c+IntVec3.East*30;
        w.Broadcast(blast,Rules.Loud,true);
        Require(mother.HasBearing && follower.HasBearing && mother.bearing==follower.bearing &&
            mother.bearing!=blast && !mother.IsSearching && !follower.IsSearching,"distant Hive Mind precision");
        Find.TickManager.DebugSetTicksGame(NW.Now+181);
        var local=c+IntVec3.West*31;
        w.Noise(local,2);
        Require(mother.heard==local && follower.heard==local && !follower.HasBearing,"precise Hive Mind relay");
        Note("Distant blast stayed approximate, local sound relayed precisely");
        var arm=p.health.hediffSet.GetNotMissingParts().First(t=>t.def==BodyPartDefOf.Arm);
        Fever.Infect(p,arm);
        var fever=p.health.hediffSet.hediffs.OfType<Fever>().Single();
        fever.ageTicks=Rules.Hour*5+1;
        int letters=Find.LetterStack.LettersListForReading.Count;
        fever.PostTickInterval(1);
        fever.PostTickInterval(1);
        Require(fever.Deadline<1 && Find.LetterStack.LettersListForReading.Count==letters+1,"surgery alert");
        Fever.Infect(p,null);
        Require(fever.Deadline==fever.Hours,"systemic deadline");
        Note("Urgent surgery warning fired once, serum-only deadline correct");
        Note("DONE");
        step=-1;
        Root.Shutdown();
    }
}
#endif
