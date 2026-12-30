#if NW_TEST
namespace Nightwatch;

public partial class WatchGame
{
    void AnimalInjuryProbe(Map map)
    {
        BodyPartRecord Part(Pawn animal,string name,int index=0) =>
            animal.RaceProps.body.AllParts.Where(p=>p.def.defName==name).ElementAt(index);
        Pawn Beast(string id) => map.mapPawns.AllPawnsSpawned.Single(p=>p.kindDef.defName=="NW_Animal_"+id);
        Pawn Animal(string id)
        {
            var a=PawnGenerator.GeneratePawn(DefDatabase<PawnKindDef>.GetNamed(id));
            a.health.Reset();
            return (Pawn)GenSpawn.Spawn(a,CellFinder.RandomClosewalkCellNear(map.Center,map,24),map);
        }
        void CheckBodies()
        {
            var t=Beast("Thrumbo");
            var set=t.health.hediffSet;
            Require(!t.Dead && !t.Downed && set.PartIsMissing(Part(t,"Leg",2)) &&
                !set.PartIsMissing(Part(t,"Leg",0)) && set.PartIsMissing(Part(t,"Horn")),"wrong leg or horn");
            Require(set.hediffs.Any(h=>h.def.defName=="BionicLeg" && h.Part==Part(t,"Leg",1)),"replacement leg");
            var crack=set.hediffs.OfType<Hediff_Injury>().Single(h=>h.def.defName=="Crack");
            Require(crack.Part==Part(t,"Leg",3) && crack.Severity>2.9f && crack.pawn==t &&
                crack.TryGetComp<HediffComp_TendDuration>().IsTended,"treated fracture");
            Require(!set.hediffs.OfType<Fever>().Any(),"fever carried over");
            var dog=Beast("Husky");
            Require(!dog.Dead && dog.health.hediffSet.PartIsMissing(Part(dog,"Head")) &&
                dog.meleeVerbs.GetUpdatedAvailableVerbsList(false).Count==0,"headless husky can bite");
            var bird=Beast("Chicken");
            Require(bird.health.hediffSet.PartIsMissing(Part(bird,"Leg",1)) &&
                !bird.health.hediffSet.PartIsMissing(Part(bird,"Leg",0)),"bird leg");
            var cow=Beast("Cow");
            Require(cow.Downed && !cow.Dead && cow.health.hediffSet.PartIsMissing(Part(cow,"Heart")) &&
                !cow.health.hediffSet.GetNotMissingParts().Any(p=>p.def==BodyPartDefOf.Leg),"immobile cow");
            Require(cow.health.overrideDeathOnDownedChance<0,"death roll override leaked");
            Note("Verified missing rear left leg and horn, bionic front right leg, treated rear right fracture, headless husky and one-legged chicken.");
        }
        if(reloading)
        {
            CheckBodies();
            Note("DONE");step=-1;Root.Shutdown();
            return;
        }
        Find.TickManager.DebugSetTicksGame(NW.Now+Rules.Day+21*Rules.Hour-GenLocalDate.DayTick(map));
        var hunter=NW.Spawn(map,map.Center,kind:"BeastHunter");
        // Choose one roll on each side of the threshold and replay it through
        // the post-damage callback, independently of armor and hit location.
        void Bite(Pawn target,bool pass)
        {
            int seed=0;
            while(true)
            {
                Rand.PushState(++seed);
                bool success=Rand.Chance(.15f);
                Rand.PopState();
                if(success==pass) break;
            }
            var info=new DamageInfo(DamageDefOf.Bite,4,2,-1,hunter,target.RaceProps.body.corePart);
            Rand.PushState(seed);
            try { NW.State(hunter).Notify_PawnDamagedThing(target,info,new DamageWorker.DamageResult{totalDamageDealt=4}); }
            finally { Rand.PopState(); }
        }
        var fatal=Animal("Thrumbo");
        fatal.Kill(null);
        Bite(fatal,false);
        Require(dead.Count==0,"resisted fatal bite queued a rise");
        Bite(fatal,true);
        Require(dead.Count==1,"successful fatal bite failed");
        dead.Clear();
        fatal.Corpse.Destroy();
        var thrumbo=Animal("Thrumbo");
        Bite(thrumbo,false);
        Require(!thrumbo.health.hediffSet.hediffs.OfType<Fever>().Any(),"resisted bite infected");
        Bite(thrumbo,true);
        Require(thrumbo.health.hediffSet.hediffs.OfType<Fever>().Count()==1,"repeat bite did not infect");
        Note("Thrumbo resisted and accepted both nonlethal and lethal bite rolls.");
        thrumbo.health.AddHediff(HediffDefOf.MissingBodyPart,Part(thrumbo,"Leg",2));
        thrumbo.health.AddHediff(DefDatabase<HediffDef>.GetNamed("BionicLeg"),Part(thrumbo,"Leg",1));
        var wound=thrumbo.health.AddHediff(DefDatabase<HediffDef>.GetNamed("Crack"),Part(thrumbo,"Leg",3));
        wound.Severity=3;
        wound.Tended(.8f,1f,0);
        thrumbo.Kill(null);
        thrumbo.health.AddHediff(HediffDefOf.MissingBodyPart,Part(thrumbo,"Horn"));
        Bite(thrumbo,false);
        Require(dead.Count==1,"established infection timer changed");
        hunter.Destroy();
        var dog=Animal("Husky");
        Fever.Infect(dog,null);
        dog.Kill(null);
        dog.health.AddHediff(HediffDefOf.MissingBodyPart,Part(dog,"Head"));
        var bird=Animal("Chicken");
        Fever.Infect(bird,null);
        bird.Kill(null);
        bird.health.AddHediff(HediffDefOf.MissingBodyPart,Part(bird,"Leg",1));
        var cow=Animal("Cow");
        Fever.Infect(cow,null);
        cow.Kill(null);
        for(int i=0;i<4;i++) cow.health.AddHediff(HediffDefOf.MissingBodyPart,Part(cow,"Leg",i));
        cow.health.AddHediff(HediffDefOf.MissingBodyPart,Part(cow,"Heart"));
        foreach(var timer in dead) timer.due=NW.Now;
        CheckDead();
        CheckBodies();
        reloading=true;
        GameDataSaveLoader.SaveGame("NightwatchInjuries");
        step=-1;
        GameDataSaveLoader.LoadGame("NightwatchInjuries");
    }

    void TraitProbe(Map map)
    {
        Pawn Get(string id) => map.mapPawns.AllPawnsSpawned.Single(p=>p.kindDef.defName=="NW_Animal_"+id);
        if(!reloading)
        {
            Find.TickManager.DebugSetTicksGame(NW.Now+Rules.Day+21*Rules.Hour-GenLocalDate.DayTick(map));
            int offset=-36;
            void Turn(string id,int age=3)
            {
                var spot=CellFinder.RandomClosewalkCellNear(map.Center+IntVec3.East*offset,map,2);
                offset+=10;
                var source=PawnGenerator.GeneratePawn(DefDatabase<PawnKindDef>.GetNamed(id));
                source.ageTracker.AgeBiologicalTicks=age*Rules.Day*60L;
                if(id=="Thrumbo" || (id=="Boomalope" && age==0))
                {
                    GenSpawn.Spawn(source,spot,map);
                    Fever.Infect(source,null);
                    source.Kill(null);
                    dead.Single(d=>d.corpse==source.Corpse).due=NW.Now;
                    CheckDead();
                }
                else
                {
                    NW.Spawn(map,spot,former:source);
                    source.Destroy();
                }
            }
            foreach(var id in new[]{"Cow","Thrumbo","Tortoise","Cobra","Megaspider","Boomrat","Boomalope"}) Turn(id);
            if(ModsConfig.BiotechActive) Turn("Toxalope");
            Turn("Boomalope",0);
            reloading=true;
            GameDataSaveLoader.SaveGame("NightwatchTraits");
            step=-1;
            GameDataSaveLoader.LoadGame("NightwatchTraits");
            return;
        }
        float Hit(string id)
        {
            var target=Get(id);
            var torso=target.RaceProps.body.corePart;
            var health=target.health.hediffSet;
            float before=health.GetPartHealth(torso);
            target.TakeDamage(new DamageInfo(DamageDefOf.Bullet,10,9,-1,null,torso));
            float loss=before-health.GetPartHealth(torso);
            Note($"{id} sharp armor {target.GetStatValue(StatDefOf.ArmorRating_Sharp)}, damage factor {target.GetStatValue(StatDefOf.IncomingDamageFactor)}, torso loss {loss}");
            return loss;
        }
        float cow=Hit("Cow"), thrumbo=Hit("Thrumbo");
        Require(thrumbo>0 && thrumbo<=cow/3,"thrumbo resilience after reload");
        Require(Get("Thrumbo").GetStatValue(StatDefOf.ArmorRating_Sharp)>.4f &&
            Get("Tortoise").GetStatValue(StatDefOf.ArmorRating_Blunt)>.2f &&
            Get("Cow").GetStatValue(StatDefOf.ArmorRating_Sharp)==0,"natural armor isolation");
        var cobra=Get("Cobra");
        var venom=DefDatabase<DamageDef>.GetNamed("ToxicBite");
        bool Venomous(Pawn p)=>p.meleeVerbs.GetUpdatedAvailableVerbsList(false).Any(v=>v.verb.verbProps.meleeDamageDef==venom);
        Require(Venomous(cobra) && !Venomous(Get("Megaspider")),"venom isolation");
        var victim=PawnGenerator.GeneratePawn(DefDatabase<PawnKindDef>.GetNamed("Cow"));
        GenSpawn.Spawn(victim,cobra.Position+IntVec3.North,map);
        victim.TakeDamage(new DamageInfo(venom,3,1,-1,cobra,victim.RaceProps.body.corePart));
        Require(victim.health.hediffSet.HasHediff(HediffDefOf.ToxicBuildup) &&
            victim.health.hediffSet.hediffs.OfType<Fever>().Any(),"venom and animal fever");
        void Blast(string id,float radius)
        {
            var animal=id=="Boomalope"
                ? map.mapPawns.AllPawnsSpawned.Single(p=>p.kindDef.defName=="NW_Animal_Boomalope" &&
                    NW.State(p).Description.Contains($"{radius:0.0} cells"))
                : Get(id);
            animal.Kill(null);
            var explosions=map.listerThings.AllThings.OfType<Explosion>().Where(e=>e.instigator==animal).ToArray();
            Require(explosions.Length==(radius>0?1:0),"blast count "+id+" "+explosions.Length);
            if(radius==0) return;
            var blast=explosions.Single();
            Note($"{id} {blast.damType.defName} blast radius {blast.radius}");
            Require(blast.radius==radius && (id=="Toxalope" ? blast.postExplosionGasType==GasType.ToxGas :
                blast.damType==DamageDefOf.Flame),"death effect "+id);
        }
        Blast("Cow",0);
        Blast("Boomrat",1.9f);
        Blast("Boomalope",4.9f);
        Blast("Boomalope",1.9f);
        if(ModsConfig.BiotechActive) Blast("Toxalope",1.9f);
        Note("DONE");step=-1;Root.Shutdown();
    }

    void AnimalProbe(Map map)
    {
        var sources=DefDatabase<ThingDef>.AllDefsListForReading.Where(d=>d.category==ThingCategory.Pawn && d.race?.Animal==true &&
            d.modContentPack?.IsOfficialMod==true).ToArray();
        int tested=0, risen=0;
        foreach(var race in sources)
        {
            var id=race.defName;
            var kind=NW.AnimalKind(id);
            if(kind=="Stray") {Note("Unmapped official animal "+id); continue;}
            Require(kind=="Animal_"+id,"wrong animal kind "+id);
            var spot=CellFinder.RandomClosewalkCellNear(map.Center,map,35);
            var original=DefDatabase<PawnKindDef>.AllDefsListForReading.FirstOrDefault(k=>k.race==race);
            Require(original!=null,"no source pawn kind "+id);
            var sample=PawnGenerator.GeneratePawn(original);
            sample.health.Reset();
            Pawn beast;
            if(id is "Megascarab" or "Spelopede" or "Megaspider" or "Tortoise" or "Monkey" or "Raccoon")
            {
                GenSpawn.Spawn(sample,spot,map);
                Require(Mutations.Prey(sample),"cannot infect "+id);
                Fever.Infect(sample,null);
                sample.Kill(null);
                dead.Single(d=>d.corpse==sample.Corpse).due=NW.Now;
                CheckDead();
                beast=map.mapPawns.AllPawnsSpawned.Single(p=>p.kindDef.defName=="NW_"+kind);
                risen++;
            }
            else
            {
                beast=NW.Spawn(map,spot,former:sample);
                sample.Destroy();
            }
            Require(beast.kindDef.defName=="NW_"+kind && NW.Beast(beast) && NW.State(beast).HuntsAnimals &&
                !beast.Downed && beast.meleeVerbs.GetUpdatedAvailableVerbsList(false).Count>0,"invalid beast "+id);
            Require(beast.RaceProps.body.AllParts.Where(p=>p.def.defName!="NW_Reanimation").Select(p=>p.def)
                .SequenceEqual(race.race.body.AllParts.Select(p=>p.def)),"anatomy mismatch "+id);
            beast.Destroy();
            tested++;
        }
        Note($"Tested {tested} of {sources.Length} official animal races, including {risen} infected corpses.");
        Require(tested==sources.Length && tested>=61,"official animal coverage");
        // The zombie kinds also work on Core alone, even when the source expansion is inactive.
        foreach(var kind in DefDatabase<PawnKindDef>.AllDefsListForReading.Where(k=>k.defName.StartsWith("NW_Animal_")))
        {
            var id=kind.defName.Substring("NW_Animal_".Length);
            if(sources.Any(d=>d.defName==id)) continue;
            var beast=NW.Spawn(map,CellFinder.RandomClosewalkCellNear(map.Center,map,35),kind:NW.AnimalKind(id));
            Require(beast.kindDef==kind && NW.Beast(beast) && NW.State(beast).HuntsAnimals && !beast.Downed &&
                beast.meleeVerbs.GetUpdatedAvailableVerbsList(false).Count>0,"invalid expansion beast "+id);
            beast.Destroy();
            tested++;
        }
        Require(tested==115,"incomplete zombie catalog");
        Note($"Spawned {tested} distinct animal zombie kinds.");
        var fallback=NW.Spawn(map,map.Center,kind:NW.AnimalKind("ExampleMod_HuskyHybrid"));
        Require(fallback.kindDef.defName=="NW_Stray" && NW.Beast(fallback) &&
            fallback.meleeVerbs.GetUpdatedAvailableVerbsList(false).Count>0,"generic beast");
        Note("DONE");step=-1;Root.Shutdown();
    }

    readonly List<Pawn> herd = new();
    Pawn hunterProbe;
    void HerdProbe(Map map,int n)
    {
        var center=map.Center+new IntVec3(38,0,38);
        void AddCows()
        {
            for(int i=-1;i<=1;i++)
            {
                var cow=PawnGenerator.GeneratePawn(DefDatabase<PawnKindDef>.GetNamed("Cow"),Faction.OfPlayer);
                GenSpawn.Spawn(cow,center+IntVec3.East*(2*i)+IntVec3.North,map);
                herd.Add(cow);
            }
        }
        if(n==0)
        {
            Find.TickManager.DebugSetTicksGame(NW.Now+Rules.Day+21*Rules.Hour-GenLocalDate.DayTick(map));
            initialTime=NW.Now;
            var pen=CellRect.CenteredOn(center,5);
            foreach(var cell in pen)
            {
                map.roofGrid.SetRoof(cell,null);
                cell.GetEdifice(map)?.Destroy();
                if(!cell.Standable(map)) map.terrainGrid.SetTerrain(cell,TerrainDefOf.Concrete);
                if(pen.IsOnEdge(cell))
                    GenSpawn.Spawn(ThingMaker.MakeThing(ThingDefOf.Wall,ThingDefOf.WoodLog),cell,map);
            }
            settings.limit=1;
            AddCows();
            hunterProbe=NW.Spawn(map,center,kind:"BeastHunter",assault:true);
        }
        if (n%200==0)
        {
            int infected=herd.Count(p=>p.health.hediffSet.hediffs.OfType<Fever>().Any() || dead.Any(d=>d.corpse==p.Corpse));
            if (infected==3 && herd.Count==3)
            {
                Note("One hunter infected all three cows in "+(NW.Now-initialTime)+" ticks.");
                hunterProbe.Destroy();
                foreach(var cow in herd.Where(p=>!p.Dead))
                    cow.health.hediffSet.hediffs.OfType<Fever>().Single().PostTickInterval(Rules.AnimalCourse);
                foreach(var timer in dead) timer.due=NW.Now;
                CheckDead();
                Require(map.mapPawns.AllPawnsSpawned.Count(NW.Beast)==3,"outbreak limited by wave cap");
                AddCows();
            }
            if (herd.Count==6 && herd.Skip(3).All(p=>p.health.hediffSet.hediffs.OfType<Fever>().Any() ||
                dead.Any(d=>d.corpse==p.Corpse)))
            {
                Note("Turned cows infected all three new cows without the hunter in "+(NW.Now-initialTime)+" total ticks.");
                Note("DONE");step=-1;Root.Shutdown();
            }
            Require(NW.Now-initialTime<5000 && n<200000,"outbreak stalled "+infected+"/"+herd.Count+" job "+hunterProbe.CurJob);
        }
        Find.TickManager.CurTimeSpeed=TimeSpeed.Superfast;
    }
    static int wallId;
    void MutantProbe(Map map,int n)
    {
        Pawn Animal(string id,IntVec3 pos)
        {
            var p=PawnGenerator.GeneratePawn(DefDatabase<PawnKindDef>.GetNamed(id));
            return (Pawn)GenSpawn.Spawn(p,pos,map);
        }
        void Bite(Pawn source,Pawn prey)
        {
            prey.TakeDamage(new DamageInfo(DamageDefOf.Bite,3,1,-1,source,prey.RaceProps.body.corePart));
            Require(prey.health.hediffSet.hediffs.OfType<Fever>().Count()==1,"bite failed on "+prey);
        }
        Pawn Kind(string id) => map.mapPawns.AllPawnsSpawned.First(p=>p.kindDef.defName=="NW_"+id);
        var center=map.Center;
        if(n==0 && !reloading)
        {
            Find.Storyteller.def=NW.Def<StorytellerDef>("Mara");
            Find.Storyteller.Notify_DefChanged();
            Find.TickManager.DebugSetTicksGame(NW.Now+Rules.Day+21*Rules.Hour-GenLocalDate.DayTick(map));
            var origin=center+new IntVec3(35,0,35);
            foreach(var cell in CellRect.CenteredOn(origin,13))
            {
                map.roofGrid.SetRoof(cell,null);
                cell.GetEdifice(map)?.Destroy();
                if(!cell.Standable(map)) map.terrainGrid.SetTerrain(cell,TerrainDefOf.Concrete);
            }
            int i=0;
            foreach(var kind in Rules.Mutants)
            {
                var p=NW.Spawn(map,origin+new IntVec3(i%6*2,0,i/6*3),kind:kind,assault:true);
                i++;
                Note($"{kind} speed {p.GetStatValue(StatDefOf.MoveSpeed)} damage taken {p.GetStatValue(StatDefOf.IncomingDamageFactor)} melee {p.GetStatValue(StatDefOf.MeleeDamageFactor)}");
            }
            var hunter=Kind("BeastHunter");
            var dog=Animal("Husky",hunter.Position+IntVec3.North);
            var cow=Animal("Cow",hunter.Position+IntVec3.South*2);
            var visitor=PawnGenerator.GeneratePawn(PawnKindDefOf.Villager,Faction.OfAncients);
            GenSpawn.Spawn(visitor,hunter.Position+IntVec3.West,map);
            Thing Target() => new Hunt().TryIssueJobPackage(hunter,default).Job.targetA.Thing;
            Require(Target()==dog,"animal priority");
            Bite(hunter,dog);
            Require(Target()==cow,"did not seek second animal");
            Bite(hunter,cow);
            var infection=dog.health.hediffSet.hediffs.OfType<Fever>().Single();
            infection.PostTickInterval(Rules.AnimalCourse-1);
            Require(!dog.Dead,"early animal death");
            infection.PostTickInterval(1);
            Require(dog.Dead && dead.Count==1,"animal fever deadline");
            dead.Single().due=NW.Now;
            CheckDead();
            Require(NW.Beast(Kind("Animal_Husky")) && !Mutations.Prey(Kind("Animal_Husky")),"turned dog");
            var serum=ThingMaker.MakeThing(NW.Def<ThingDef>("Serum"));
            serum.Ingested(cow,0.01f);
            Require(!cow.health.hediffSet.hediffs.OfType<Fever>().Any(),"animal serum");
            Note("Dog and cow bitten, dog turned at deadline, cow cured.");

            var walker=NW.Spawn(map,CellFinder.RandomClosewalkCellNear(center,map,12));
            void FatalHit(DamageDef damage,bool infected)
            {
                var victim=PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist,Faction.OfPlayer);
                victim.health.Reset();
                GenSpawn.Spawn(victim,CellFinder.RandomClosewalkCellNear(center,map,12),map);
                if(infected) Bite(walker,victim);
                victim.TakeDamage(new DamageInfo(damage,100,9,-1,walker,victim.RaceProps.body.corePart));
                Require(victim.Dead && victim.Corpse!=null,"expected lethal hit with a corpse");
                int expected=damage==DamageDefOf.Bite ? 1 : 0;
                Require(dead.Count(d=>d.corpse==victim.Corpse)==expected,
                    $"incorrect timer count for {damage.defName}, infected={infected}");
            }
            FatalHit(DamageDefOf.Bite,false);
            FatalHit(DamageDefOf.Bite,true);
            FatalHit(DamageDefOf.Blunt,false);
            Require(dead.Count==2 && dead.All(d=>d.due>=NW.Now+Rules.Hour && d.due<=NW.Now+3*Rules.Hour),
                "fatal bite reanimation delay");
            Note("Fatal bites queued one timer each for healthy and infected colonists. Blunt damage queued none.");
            var burster=Kind("Burster");
            var wall=ThingMaker.MakeThing(ThingDefOf.Wall,ThingDefOf.WoodLog);
            GenSpawn.Spawn(wall,burster.Position+IntVec3.South,map);
            wallId=wall.thingIDNumber;
            burster.Kill(null);
            Require(burster.Corpse!=null && wall.HitPoints==wall.MaxHitPoints,"instant detonation");
            reloading=true;
            GameDataSaveLoader.SaveGame("NightwatchProbe");
            step=-1;
            GameDataSaveLoader.LoadGame("NightwatchProbe");
            return;
        }
        if (n==0)
        {
            initialTime=NW.Now;
            Require(dead.Count==2 && dead.All(d=>d.corpse?.InnerPawn.RaceProps.Humanlike==true),
                "fatal bite timers lost on reload");
            foreach(var timer in dead) timer.due=NW.Now;
            CheckDead();
            Require(dead.Count==0 && map.mapPawns.AllPawnsSpawned.Count(p=>p.kindDef.defName=="NW_Returned")==2,
                "fatal bite victims did not rise exactly once");
            Note("Both fatal bite victims rose once after reload.");
            var carrier=Kind("Animal_Husky");
            var bird=Animal("Chicken",carrier.Position+IntVec3.East);
            Bite(carrier,bird);
            bird.Kill(null);
            dead.Single().due=NW.Now;
            CheckDead();
            Require(Kind("Animal_Chicken").meleeVerbs.GetUpdatedAvailableVerbsList(false).Count>0,"bird cannot attack");
            Note("Reloaded hound transmitted to chicken. Bird has melee attack.");
            string[] animals={"Hare","Cat","WildBoar","Horse","Deer","Muffalo","Bear_Grizzly","Elephant","Thrumbo","Iguana","Cobra","Husky","Chicken","Rat","Cow","Raccoon"};
            foreach(var id in animals)
            {
                var spot=CellFinder.RandomClosewalkCellNear(center,map,20);
                var sample=Animal(id,spot);
                var kind=NW.AnimalKind(sample.def.defName);
                sample.Destroy();
                var beast=NW.Spawn(map,spot,kind:kind,assault:true);
                Require(NW.Beast(beast) && NW.Undead(beast) && !beast.Downed &&
                    beast.meleeVerbs.GetUpdatedAvailableVerbsList(false).Count>0,"invalid beast "+id);
                Note(id+" -> "+kind+" body "+beast.RaceProps.body.defName);
            }
        }
        if (NW.Now-initialTime>180 || n>40000)
        {
            var wall=map.listerThings.ThingsOfDef(ThingDefOf.Wall).FirstOrDefault(t=>t.thingIDNumber==wallId);
            Note($"Blast wall {wall?.HitPoints}/{wall?.MaxHitPoints} alert {NW.State(Kind("Brute")).Awake}");
            Require(wall==null || wall.HitPoints<wall.MaxHitPoints,"no explosion after reload");
            Require(NW.State(Kind("Screamer"))!=null && NW.State(Kind("Brute")).Awake,"screamer failed to alert others");
            Note("DONE");step=-1;Root.Shutdown();
        }
        Find.TickManager.CurTimeSpeed=TimeSpeed.Superfast;
    }
}
#endif
