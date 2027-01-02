#if NW_TEST
// Not compiled into the distributed assembly. Only used with a throwaway quicktest world.
namespace Nightwatch;
public partial class WatchGame
{
    int step;
    int initialTime;
    static bool reloading;
    bool Probe => GenCommandLine.CommandLineArgPassed("nw-verify") && GenCommandLine.CommandLineArgPassed("quicktest")
        && GenFilePaths.SaveDataFolderPath.Contains(".work");
    void Note(string s) => Log.Message("NWTEST "+s);
    readonly List<Pawn> sunTests = new();
    Building gate;
    int startHP;
    bool heard;
    Corpse exposed, sheltered, humanBody;
    static IntVec3 savedEntry;
    static IntVec3[] savedApproaches;
    static int savedPending;
    static string savedBodies;
    static void Require(bool ok,string what)
    {
        if(!ok) throw new Exception(what);
    }
    void RaidProbe(Map map,int n)
    {
        var watch = map.GetComponent<WatchMap>();
        Pawn[] Raiders() => map.mapPawns.AllPawnsSpawned.Where(p=>p.def.defName=="NW_Risen").ToArray();
        string Bodies() => string.Join(",",Raiders().OrderBy(p=>p.thingIDNumber)
            .Select(p=>$"{p.thingIDNumber}/{NW.State(p).Severity:F4}/{p.health.hediffSet.GetMissingPartsCommonAncestors().FirstOrDefault()?.Part.Index}"));
        if(n==0 && !reloading)
        {
            Find.Storyteller.def=NW.Def<StorytellerDef>("Mara");
            Find.Storyteller.Notify_DefChanged();
            int time=NW.Now+Rules.Day+21*Rules.Hour-GenLocalDate.DayTick(map);
            Find.TickManager.DebugSetTicksGame(time-time%30);
            watch.ProbeWaves();
            watch.MapComponentTick();
            savedEntry=watch.ProbeEntry;
            savedApproaches=watch.ProbeApproaches;
            savedPending=watch.ProbePending;
            savedBodies=Bodies();
            Note($"First batch {Raiders().Length} at {savedEntry}, pending {savedPending}, bodies {savedBodies}");
            Require(savedApproaches.Length==3 && Raiders().Length is >0 and <=8 && Raiders().All(p=>p.Position.OnEdge(map) &&
                savedApproaches.Any(c=>p.Position.InHorDistOf(c,8)) && NW.State(p).assault),"scattered arrivals");
            var victim=PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist,Faction.OfPlayer);
            victim.health.Reset();
            GenSpawn.Spawn(victim,CellFinder.RandomClosewalkCellNear(map.Center,map,18),map);
            var arms=victim.health.hediffSet.GetNotMissingParts().Where(p=>p.def==BodyPartDefOf.Arm).ToArray();
            victim.health.AddHediff(DefDatabase<HediffDef>.GetNamed("BionicArm"),arms[0]);
            victim.health.AddHediff(DefDatabase<HediffDef>.GetNamed("Crack"),arms[1]).Severity=7;
            victim.health.AddHediff(DefDatabase<HediffDef>.GetNamed("BadBack"),victim.RaceProps.body.AllParts.First(p=>p.def.defName=="Spine"));
            Fever.Infect(victim,victim.RaceProps.body.corePart);
            victim.Kill(null);
            victim.health.AddHediff(HediffDefOf.MissingBodyPart,victim.health.hediffSet.GetNotMissingParts().First(p=>p.def==BodyPartDefOf.Head));
            dead.Single(d=>d.corpse==victim.Corpse).due=NW.Now;
            CheckDead();
            reloading=true;
            GameDataSaveLoader.SaveGame("NightwatchProbe");
            step=-1;
            GameDataSaveLoader.LoadGame("NightwatchProbe");
            return;
        }
        if(n==0)
        {
            initialTime=NW.Now;
            Require(watch.ProbeEntry==savedEntry && watch.ProbePending==savedPending && savedBodies==Bodies()
                && savedApproaches.SequenceEqual(watch.ProbeApproaches),"changed on load");
            var returned=map.mapPawns.AllPawnsSpawned.Single(p=>p.kindDef.defName=="NW_Headless");
            var set=returned.health.hediffSet;
            var verbs=returned.meleeVerbs.GetUpdatedAvailableVerbsList(false);
            Note($"Restored {watch.ProbeEntry}, pending {watch.ProbePending}, head {set.HasHead}, down {returned.Downed}, attacks "+
                string.Join(",",verbs.Select(v=>v.verb.tool?.label))+" health "+string.Join(",",set.hediffs.Where(h=>h is not Hediff_MissingPart).Select(h=>h.def.defName+" "+h.Part?.Label)));
            Require(!set.HasHead && !returned.Downed && !set.hediffs.Any(h=>h is Fever) && set.hediffs.Any(h=>h.def.defName=="BadBack") &&
                set.hediffs.Any(h=>h.def.defName=="BionicArm") && set.hediffs.Any(h=>h.def.defName=="Crack" && h.Severity==7),"body transfer");
            Require(verbs.Count>0 && verbs.All(v=>v.verb.tool?.label!="teeth"),"headless attacks");
        }
        if(NW.Now-initialTime>=360 || n>40000)
        {
            var wave=Raiders();
            var speeds=wave.Select(p=>p.GetStatValue(StatDefOf.MoveSpeed)).ToArray();
            var missing=wave.SelectMany(p=>p.health.hediffSet.GetMissingPartsCommonAncestors()).ToArray();
            Note($"Raid {wave.Length} pending {watch.ProbePending} speed {speeds.Min()} to {speeds.Max()} damage factor {wave[0].GetStatValue(StatDefOf.IncomingDamageFactor)} missing {string.Join(",",missing.Select(h=>h.Part.Label))} attacking {wave.Count(p=>p.CurJobDef==JobDefOf.AttackMelee)}");
            Require(watch.ProbePending==0 && wave.All(p=>!p.Downed && savedApproaches.Any(c=>p.Position.InHorDistOf(c,40))) &&
                speeds.Max()>speeds.Min() && missing.All(h=>!h.IsFresh),"raid movement");
            float Hit(float wealth)
            {
                var target=NW.Spawn(map,CellFinder.RandomClosewalkCellNear(map.Center,map,15),wealth:wealth);
                var torso=target.RaceProps.body.corePart;
                float start=target.health.hediffSet.GetPartHealth(torso);
                target.TakeDamage(new DamageInfo(DamageDefOf.Bullet,6,2,-1,map.mapPawns.FreeColonistsSpawned.First(),torso));
                return start-target.health.hediffSet.GetPartHealth(torso);
            }
            var early=Hit(0);
            var late=Hit(300000);
            Note($"Six damage to torso, starting wealth {early}, high wealth {late}");
            Require(early>late && late>0,"wealth scaling");
            foreach(var c in CellRect.WholeMap(map).EdgeCells)
                if(Rules.NearCorner(c.x,c.z,map.Size.x,map.Size.z)) map.fogGrid.Refog(CellRect.SingleCell(c));
            watch.ProbeWaves();
            var entry=watch.ProbeEntry;
            Require(entry.IsValid && entry.OnEdge(map) && !Rules.NearCorner(entry.x,entry.z,map.Size.x,map.Size.z),"fallback");
            Note("Blocked corners, fallback "+entry);
            Note("DONE");step=-1;Root.Shutdown();
        }
        Find.TickManager.CurTimeSpeed=TimeSpeed.Superfast;
    }
    void CycleProbe(Map map)
    {
        void Switch(string id) {
            Find.Storyteller.def=DefDatabase<StorytellerDef>.GetNamed(id);
            Find.Storyteller.Notify_DefChanged();
        }
        var watch=map.GetComponent<WatchMap>();
        void At(int hour)
        {
            int time=NW.Now+Rules.Day+hour*Rules.Hour-GenLocalDate.DayTick(map)+90;
            Find.TickManager.DebugSetTicksGame(time-time%30);
            watch.MapComponentTick();
        }
        Switch("NW_Mara");
        foreach(var mech in new[]{false,true})
        foreach(var insect in new[]{false,true})
        {
            settings.mechs=mech;
            settings.insects=insect;
            var robots=Faction.OfMechanoids;
            var bugs=Faction.OfInsects;
            if(robots==null || bugs==null) continue;
            var bot=PawnGenerator.GeneratePawn(DefDatabase<PawnKindDef>.GetNamed("Mech_Scyther"),robots);
            var bug=PawnGenerator.GeneratePawn(DefDatabase<PawnKindDef>.GetNamed("Megascarab"),bugs);
            foreach(var p in new[]{bot,bug}) GenSpawn.Spawn(p,CellFinder.RandomClosewalkCellNear(map.Center,map,20),map);
            watch.MapGenerated();
            Note($"Expected mechs {mech} bugs {insect}, on map {bot.Spawned} {bug.Spawned}");
            foreach(var p in new[]{bot,bug}) if(p.Spawned) p.Destroy();
        }
        settings.mechs=settings.insects=false;
        for(int k=0;k<4;k++)
        {
            var parms=StorytellerUtility.DefaultParmsNow(IncidentCategoryDefOf.GiveQuest,Find.World);
            parms.points=500;
            NW.Def<IncidentDef>("Radio").Worker.TryExecute(parms);
            Note("Quest roll "+parms.questScriptDef?.defName+" total "+Find.QuestManager.QuestsListForReading.Count);
        }
        At(22);
        Note("Late activation "+watch.Report);
        for(int i=1;i<=8;i++){
            if(i==7) {
                Switch("Cassandra");At(19);At(20);
                Note("Paused "+watch.Report);
                Switch("NW_Mara");
            }
            At(19);At(20);
            Note("Dusk "+watch.Report+" pending "+watch.ProbePending);
            At(6);
        }
        Pawn Patient() {
            var patient=PawnGenerator.GeneratePawn(PawnKindDefOf.Villager,Faction.OfAncients);
            GenSpawn.Spawn(patient,CellFinder.RandomClosewalkCellNear(map.Center,map,12),map);
            var limb=patient.health.hediffSet.GetNotMissingParts().First(p=>p.def==BodyPartDefOf.Arm);
            Fever.Infect(patient,limb);
            return patient;
        }
        var early=Patient();
        var arm=early.health.hediffSet.hediffs.OfType<Fever>().First().Part;
        early.health.AddHediff(HediffDefOf.MissingBodyPart,arm);
        Note("Early amputation fevers "+early.health.hediffSet.hediffs.OfType<Fever>().Count());
        var late=Patient();
        var fever=late.health.hediffSet.hediffs.OfType<Fever>().First();
        arm=fever.Part;
        void Advance(int dt){fever.TickInterval(dt);fever.PostTickInterval(dt);}
        Advance(Rules.LocalWindow-1);
        Note("Before 6 h local "+(fever.Part!=null));
        Advance(1);
        late.health.AddHediff(HediffDefOf.MissingBodyPart,arm);
        Note("Late amputation fevers "+late.health.hediffSet.hediffs.OfType<Fever>().Count());
        Advance(Rules.Course-Rules.LocalWindow-1);
        Note("Alive before 48 h "+!late.Dead);
        Advance(1);
        Note("Dead at 48 h "+late.Dead+" corpses "+dead.Count);
        foreach(var timer in dead) timer.due=NW.Now;
        settings.limit=watch.Count;
        CheckDead();
        Note("Reanimated count "+watch.Count+" cap "+settings.limit);
        Note("DONE");step=-1;Root.Shutdown();
    }
    void DayProbe(Map map,int n)
    {
        if(n==0)
        {
            Find.Storyteller.def=NW.Def<StorytellerDef>("Mara");
            Find.Storyteller.Notify_DefChanged();
            Find.TickManager.DebugSetTicksGame(NW.Now+Rules.Day+12*Rules.Hour-GenLocalDate.DayTick(map));
            initialTime=NW.Now;
            for(int i=0;i<3;i++)
            {
                var center=map.Center+new IntVec3(55*(i-1),0,54);
                foreach(var c in CellRect.CenteredOn(center,26))
                {
                    if(!c.InBounds(map)) continue;
                    map.roofGrid.SetRoof(c,null);
                    c.GetEdifice(map)?.Destroy();
                    if(!c.Standable(map)) map.terrainGrid.SetTerrain(c,TerrainDefOf.Concrete);
                }
                var room=CellRect.CenteredOn(center,3);
                foreach(var c in room)
                {
                    if(room.IsOnEdge(c))
                    {
                        bool entrance=c==center+IntVec3.South*3;
                        if(entrance && i==0) continue;
                        var e=ThingMaker.MakeThing(i==1 && entrance ? ThingDefOf.Door : ThingDefOf.Wall,ThingDefOf.WoodLog);
                        e.SetFaction(Faction.OfPlayer);
                        GenSpawn.Spawn(e,c,map);
                        if(i==1 && entrance) {gate=(Building)e;startHP=e.HitPoints;}
                    }
                    map.roofGrid.SetRoof(c,RoofDefOf.RoofConstructed);
                }
                sunTests.Add(NW.Spawn(map,center+IntVec3.South*5,"Day"+i,true));
            }
            var spot=map.Center+new IntVec3(-55,0,74);
            Corpse Kill(Pawn p) { p.Kill(null); return p.Corpse; }
            exposed=Kill(NW.Spawn(map,spot));
            sheltered=Kill(NW.Spawn(map,spot+IntVec3.East));
            map.roofGrid.SetRoof(sheltered.Position,RoofDefOf.RoofConstructed);
            var human=PawnGenerator.GeneratePawn(PawnKindDefOf.Villager,Faction.OfAncients);
            GenSpawn.Spawn(human,spot+IntVec3.West,map);
            humanBody=Kill(human);
            var scar=NW.Spawn(map,spot+IntVec3.East*3,kind:"Sunscar");
            foreach(var subject in new[]{sunTests[0],scar})
            {
                float factor=subject==scar ? 0.875f : 0.5f;
                var c=subject.Position;
                Require(c.InSunlight(map),"sunlight test in darkness");
                foreach(var stat in new[]{StatDefOf.MoveSpeed,StatDefOf.MeleeDamageFactor})
                {
                    float light=subject.GetStatValue(stat);
                    map.roofGrid.SetRoof(c,RoofDefOf.RoofConstructed);
                    float shade=subject.GetStatValue(stat);
                    map.roofGrid.SetRoof(c,null);
                    Require(shade>0 && Math.Abs(light/shade-factor)<0.01f,$"{stat} sun {light} shade {shade}");
                }
            }
            var lamp=ThingMaker.MakeThing(NW.Def<ThingDef>("UV"));
            lamp.SetFaction(Faction.OfPlayer);
            GenSpawn.Spawn(lamp,spot+IntVec3.East*5,map);
            lamp.TryGetComp<CompPowerTrader>().PowerOn=true;
            var uvTarget=NW.Spawn(map,spot+IntVec3.East*6);
            map.roofGrid.SetRoof(uvTarget.Position,RoofDefOf.RoofConstructed);
            foreach(var victim in new[]{scar,uvTarget})
            {
                Require(map.GetComponent<WatchMap>().Lit(victim.Position),"UV offline");
                for(int hit=0;hit<300 && !victim.Dead;hit++) NW.State(victim).PostTickInterval(90);
                Require(victim.Dead,"UV did not kill "+victim);
            }
            lamp.Destroy();
            Note("Sun and shade stats passed. UV killed an exposed Sunscar and a roofed zombie.");
        }
        int elapsed=NW.Now-initialTime;
        if(elapsed>=380 && !heard)
        {
            heard=true;
            foreach(var p in sunTests)
            {
                if(!p.Spawned) {Note($"Day subject off map, dead={p.Dead}");continue;}
                Note(p.Name+" shade "+p.Position.Roofed(map)+" job "+p.CurJob+" hp "+p.health.summaryHealth.SummaryHealthPercent+" duty "+p.mindState?.duty?.def);
            }
            Note("Gate HP "+startHP+" to "+gate.HitPoints+" sun "+(sunTests[2].Spawned && sunTests[2].Position.InSunlight(map)));
            if(sunTests[0].Spawned) map.GetComponent<WatchMap>().Noise(sunTests[0].Position,5);
        }
        if(elapsed>=1100 || n>50000)
        {
            Note($"Corpses destroyed exposed {exposed.Destroyed}, roofed {sheltered.Destroyed}, human {humanBody.Destroyed}");
            Require(sunTests.All(z=>z.Spawned && !z.Dead) && gate.HitPoints==startHP,"sun harmed survivors or forced shelter");
            Require(exposed.Destroyed && !sheltered.Destroyed && !humanBody.Destroyed,"corpse sunlight");
            bool Alert(Pawn p)=>p.Spawned && NW.State(p)?.Awake==true;
            Note("Alert near "+Alert(sunTests[0])+" far "+Alert(sunTests[2])+" gate HP "+gate.HitPoints);
            Note("DONE");step=-1;Root.Shutdown();
        }
        Find.TickManager.CurTimeSpeed=TimeSpeed.Superfast;
    }
    public override void GameComponentUpdate()
    {
        if(!Probe || Current.ProgramState != ProgramState.Playing || Find.AnyPlayerHomeMap==null || step<0) return;
        try
        {
            int n=step++;
            var map=Find.AnyPlayerHomeMap;
            if(GenCommandLine.CommandLineArgPassed("nw-update")) {UpdateProbe(map); return;}
            if(GenCommandLine.CommandLineArgPassed("nw-signal")) {SignalProbe(map,n); return;}
            if(GenCommandLine.CommandLineArgPassed("nw-settlements")) {SettlementProbe(map); return;}
            if(GenCommandLine.CommandLineArgPassed("nw-combat")) {CombatProbe(map); return;}
            if(GenCommandLine.CommandLineArgPassed("nw-decoys")) {DecoyProbe(map,n); return;}
            if(GenCommandLine.CommandLineArgPassed("nw-calendar")) {CalendarProbe(map); return;}
            if(GenCommandLine.CommandLineArgPassed("nw-survival")) {SurvivalProbe(map); return;}
            if(GenCommandLine.CommandLineArgPassed("nw-hearing")) {HearingProbe(map,n); return;}
            if(GenCommandLine.CommandLineArgPassed("nw-mass")) {MassProbe(map,n); return;}
            if(GenCommandLine.CommandLineArgPassed("nw-apocalypse")) {ApocalypseProbe(map,n); return;}
            if(GenCommandLine.CommandLineArgPassed("nw-scale")) {ScaleProbe(map,n); return;}
            if(GenCommandLine.CommandLineArgPassed("nw-xenotypes")) {XenotypeProbe(map,n); return;}
            if(GenCommandLine.CommandLineArgPassed("nw-looks")) {LookProbe(map,n); return;}
            if(GenCommandLine.CommandLineArgPassed("nw-crowd")) {DrawLoadProbe(map,n); return;}
            if(GenCommandLine.CommandLineArgPassed("nw-rewards")) {RewardProbe(map,n); return;}
            if(GenCommandLine.CommandLineArgPassed("nw-ops")) {OperationsProbe(map,n); return;}
            if(GenCommandLine.CommandLineArgPassed("nw-load")) {LoadProbe(map,n); return;}
            if(GenCommandLine.CommandLineArgPassed("nw-weeks")) {WeeksProbe(map,n); return;}
            if(GenCommandLine.CommandLineArgPassed("nw-fort")) {FortressProbe(map,n); return;}
            if(GenCommandLine.CommandLineArgPassed("nw-injuries")) {AnimalInjuryProbe(map); return;}
            if(GenCommandLine.CommandLineArgPassed("nw-traits")) {TraitProbe(map); return;}
            if(GenCommandLine.CommandLineArgPassed("nw-animals")) {AnimalProbe(map); return;}
            if(GenCommandLine.CommandLineArgPassed("nw-mutants")) {MutantProbe(map,n); return;}
            if(GenCommandLine.CommandLineArgPassed("nw-herd")) {HerdProbe(map,n); return;}
            if(GenCommandLine.CommandLineArgPassed("nw-raid")) {RaidProbe(map,n); return;}
            if(GenCommandLine.CommandLineArgPassed("nw-cycle")) {CycleProbe(map); return;}
            if(GenCommandLine.CommandLineArgPassed("nw-day")) {DayProbe(map,n); return;}
            if(reloading)
            {
                if(n==0) {
                    Note($"RELOADED night {map.GetComponent<WatchMap>().night} zombies {map.GetComponent<WatchMap>().Count} pending bodies {dead.Count} campaign {NW.Active}");
                    foreach(string name in new[]{"Cassandra","NW_Mara"}) {
                        Find.Storyteller.def=DefDatabase<StorytellerDef>.GetNamed(name);
                        Find.Storyteller.Notify_DefChanged();
                        Note(name+" "+map.GetComponent<WatchMap>().Report);
                    }
                }
                if(n==20 && dead.Count>0 && dead[0].corpse?.ParentHolder is Building_Grave sealedTomb)
                {
                    sealedTomb.EjectContents();
                    CheckDead();
                    Note("Tomb opened. Risen "+map.GetComponent<WatchMap>().Count+" pending "+dead.Count);
                }
                if(n==30) { Note("DONE"); step=-1; Root.Shutdown(); }
                return;
            }
            if(n==0)
            {
                Find.Storyteller.def=NW.Def<StorytellerDef>("Mara");
                Find.Storyteller.Notify_DefChanged();
                Note("Start "+map+" comps "+Find.Storyteller.storytellerComps.Count);
                var watch=map.GetComponent<WatchMap>();
                Find.TickManager.DebugSetTicksGame(NW.Now+Rules.Day+21*Rules.Hour-GenLocalDate.DayTick(map));
                initialTime=NW.Now;
                var tile=CellFinder.RandomClosewalkCellNear(map.Center,map,16);
                var z=NW.Spawn(map,tile,"Radio",true);
                Note("Spawn "+z.LabelCap+" state "+NW.State(z).Label);
                foreach(var def in DefDatabase<ThingDef>.AllDefsListForReading.Where(d=>d.defName.StartsWith("NW_") && d.category==ThingCategory.Building))
                {
                    if(def.MadeFromStuff && GenStuff.DefaultStuffFor(def)==null) {Note("No stuff "+def);continue;}
                    var building=ThingMaker.MakeThing(def,GenStuff.DefaultStuffFor(def));
                    building.SetFaction(Faction.OfPlayer);
                    var spot=CellFinder.RandomClosewalkCellNear(map.Center,map,18,c=>c.GetEdifice(map)==null && c.GetFirstPawn(map)==null);
                    GenSpawn.Spawn(building,spot,map);
                    Note("Placed "+def);
                }
                watch.ProbeWaves();
            }
            if(n==50)
            {
                var pawn=map.mapPawns.FreeColonistsSpawned.FirstOrDefault();
                if(pawn!=null)
                {
                    var arm=pawn.health.hediffSet.GetNotMissingParts().First(p=>p.def==BodyPartDefOf.Arm);
                    var walker=map.mapPawns.AllPawnsSpawned.First(NW.Undead);
                    pawn.TakeDamage(new DamageInfo(DamageDefOf.Bite,4f,1f,-1,walker,arm));
                    Note("Bite fever: "+pawn.health.hediffSet.hediffs.OfType<Fever>().FirstOrDefault()?.Label);
                    Note("Arm surgery offered "+new Recipe_RemoveBodyPart().GetPartsToApplyOn(pawn,null).Contains(arm));
                    var serum=ThingMaker.MakeThing(NW.Def<ThingDef>("Serum"));
                    serum.Ingested(pawn,0.01f);
                    Note("Fever after serum "+pawn.health.hediffSet.hediffs.OfType<Fever>().Count());
                }
            }
            if(n==80 && GenCommandLine.CommandLineArgPassed("nw-sites")) map.GetComponent<WatchMap>().ProbeOffer();
            if(n==400 && GenCommandLine.CommandLineArgPassed("nw-sites"))
            {
                Note("Rescue sites "+Find.WorldObjects.Sites.Count(s=>s.MainSitePartDef.defName=="NW_Rescue"));
                foreach(var kind in Salvage.Kinds.Append("Rescue"))
                {
                    var site=Find.WorldObjects.Sites.FirstOrDefault(s=>s.MainSitePartDef.defName=="NW_"+kind);
                    if(site==null)
                    {
                        if(!TileFinder.TryFindNewSiteTile(out var location,map.Tile,2,20)) continue;
                        site=SiteMaker.MakeSite(NW.Def<SitePartDef>(kind),location,null,false,0f);
                        Find.WorldObjects.Add(site);
                    }
                    var field=GetOrGenerateMapUtility.GetOrGenerateMap(site.Tile,new IntVec3(120,1,120),null);
                    Note("Site "+site.Label+" risen "+field.GetComponent<WatchMap>().Count+" serum "+field.listerThings.ThingsOfDef(NW.Def<ThingDef>("Serum")).Count);
                }
            }
            if(n==95)
            {
                var extra=PawnGenerator.GeneratePawn(PawnKindDefOf.Villager,Faction.OfAncients);
                GenSpawn.Spawn(extra,CellFinder.RandomClosewalkCellNear(map.Center,map,12),map);
                Fever.Infect(extra,extra.RaceProps.body.corePart);
                extra.Kill(null);
                var timer=dead.First(c=>c.corpse==extra.Corpse);
                Note("death registered. delay "+(timer.due-NW.Now));
                timer.due=NW.Now+120;
                if(GenCommandLine.CommandLineArgPassed("nw-travel"))
                {
                    foreach(string id in new[]{"Grave","Sarcophagus","Caravan"})
                    {
                        var test=PawnGenerator.GeneratePawn(PawnKindDefOf.Villager,Faction.OfAncients);
                        var loc=CellFinder.RandomClosewalkCellNear(map.Center,map,22,c=>c.GetEdifice(map)==null);
                        GenSpawn.Spawn(test,loc,map);
                        Fever.Infect(test,test.RaceProps.body.corePart);
                        test.Kill(null);
                        var record=dead.First(c=>c.corpse==test.Corpse);
                        record.due=NW.Now+120;
                        var body=record.corpse;
                        body.DeSpawn();
                        if(id=="Caravan"){
                            var courier=PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist,Faction.OfPlayer);
                            TileFinder.TryFindNewSiteTile(out var location,map.Tile,2,20);
                            var group=CaravanMaker.MakeCaravan(new[]{courier},Faction.OfPlayer,location,true);
                            Note("Courier carrying "+courier.inventory.innerContainer.TryAdd(body)+" caravan "+body.GetCaravan());
                        }else{
                            var grave=(Building_Grave)ThingMaker.MakeThing(DefDatabase<ThingDef>.GetNamed(id),id=="Grave"?null:DefDatabase<ThingDef>.GetNamed("BlocksGranite"));
                            grave.SetFaction(Faction.OfPlayer);
                            GenSpawn.Spawn(grave,loc,map);
                            grave.GetStoreSettings().filter.SetAllowAll(null);
                            grave.CompAssignableToPawn?.TryAssignPawn(test);
                            if(!grave.TryAcceptThing(body)) throw new Exception("Cannot inter test body in "+id);
                            Note(id+" buried "+grave.HasCorpse);
                        }
                    }
                }
            }
            int elapsed=NW.Now-initialTime;
            if(n%9000==0) Note("tick "+elapsed+" zombies "+map.GetComponent<WatchMap>().Count+" job "+map.mapPawns.AllPawnsSpawned.FirstOrDefault(NW.Undead)?.CurJob+" corpses "+dead.Count);
            if((elapsed>=1000 && n>100) || n>=40000)
            {
                Note("Final ticks "+elapsed+" risen "+map.GetComponent<WatchMap>().Count+" pending deaths "+dead.Count);
                foreach(var c in dead) Note("held by "+c.corpse.ParentHolder);
                foreach(var f in Find.Maps.Where(m=>m.Parent.def==WorldObjectDefOf.Ambush)) Note("Ambush risen "+f.GetComponent<WatchMap>().Count);
                foreach(var q in Find.QuestManager.QuestsListForReading.Where(q=>q.root?.defName=="NW_LastCall")) Note("Last call "+q.State);
                if(GenCommandLine.CommandLineArgPassed("nw-reload")){
                    reloading=true;
                    GameDataSaveLoader.SaveGame("NightwatchProbe");
                    step=-1;
                    GameDataSaveLoader.LoadGame("NightwatchProbe");
                } else { Note("DONE"); step=-1; Root.Shutdown(); }
                return;
            }
            Find.TickManager.CurTimeSpeed=TimeSpeed.Superfast;
        } catch(Exception ex) {Log.Error("NWTEST ERROR "+ex);step=-1;Root.Shutdown();}
    }
}
public partial class WatchMap
{
    public int ProbePending=>pending;
    public IntVec3 ProbeEntry=>waveEntry;
    public IntVec3[] ProbeApproaches=>approaches.Select(a=>a.entry).ToArray();
    public int ProbeFirstRemaining=>approaches[0].remaining;
    public void ProbeWaves(){night=6;Dusk();Log.Message($"NWTEST wave {night} pending {pending}");}
    public void ProbeOffer(){ Offer(true,Rules.Course);Offer(false,0);Log.Message("NWTEST sites "+Find.WorldObjects.Sites.Count()+" rescue quests "+Find.QuestManager.QuestsListForReading.Count(q=>q.root?.defName=="NW_LastCall")); }
}
#endif
