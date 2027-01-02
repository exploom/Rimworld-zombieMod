using RimWorld.QuestGen;
namespace Nightwatch;

public partial class WatchMap
{
    bool rescuePending;
#if NW_TEST
    internal bool rejectClinic, forceRescueRoll;
    internal int lastClinic=>lastRescue;
#endif
    public void RequestRescue()
    {
        if (rescuePending || !NW.Active || !map.IsPlayerHome || NW.Now-lastRescue<3*Rules.Day) return;
#if NW_TEST
        if(!forceRescueRoll)
#endif
        if(!Rand.Chance(.4f)) return;
        rescuePending=true;
        // Avoid generating quests inside a damage notification.
        LongEventHandler.ExecuteWhenFinished(()=>{
            try { if(Find.Maps.Contains(map) && map.IsPlayerHome && NW.Active) Offer(true,Rules.Course); }
            finally { rescuePending=false; }
        });
    }
    void Offer(bool rescue,int available)
    {
        if(!map.Tile.Valid || map.Tile.LayerDef!=PlanetLayerDefOf.Surface) return;
        int journey=0;
        bool Nearby(PlanetTile dest)
        {
            if(!rescue) return true;
#if NW_TEST
            if(rejectClinic) return false;
#endif
            int there=CaravanArrivalTimeEstimator.EstimatedTicksToArrive(map.Tile,dest,null);
            int back=CaravanArrivalTimeEstimator.EstimatedTicksToArrive(dest,map.Tile,null);
            journey=there+back;
            return there>0 && back>0 && Rules.RescueInTime(available,journey);
        }
        if(!TileFinder.TryFindNewSiteTile(out var tile,map.Tile,1,rescue?4:10,validator:Nearby)) return;
        if(!Nearby(tile)) return;
        int index=rescue?4:Rand.Range(0,7);
        var def=NW.Def<SitePartDef>(rescue?"Rescue":Salvage.Kinds[index]);
        var site=SiteMaker.MakeSite(def,tile,null,false,0f);
        if(rescue)
        {
            Slate slate=new();
            slate.Set("site",site);
            slate.Set("points",100f);
            var q=QuestUtility.GenerateQuestAndMakeAvailable(NW.Def<QuestScriptDef>("LastCall"),slate);
            if(q==null) return;
            lastRescue=NW.Now;
            q.description += $"\n\nTravel estimate: {journey/(float)Rules.Hour:F1} h round trip before searching. Untreated course: 48 h. Travel speed and rest may change this estimate.";
            QuestUtility.SendLetterQuestAvailable(q);
        }
        else
        {
            Find.WorldObjects.Add(site);
            site.GetComponent<TimeoutComp>()?.StartTimeout(6*Rules.Day);
            NW.Letter("Radio lead: "+def.label,def.description+"\n\nThe trail goes cold in six days. Form a caravan to investigate.",site);
        }
    }
}

// A real quest in the quest log. Reaching the clinic resolves the lead.
// The dose is a physical item, so a team must retrieve and transport it.
public class LastCall : QuestNode
{
    protected override bool TestRunInt(Slate slate)=>slate.Get<Site>("site",null)!=null;
    protected override void RunInt()
    {
        var q=QuestGen.quest;
        var site=QuestGen.slate.Get<Site>("site");
        string tag=QuestGen.GenerateNewTargetQuestTag("clinic");
        (site.questTags??=new()).Add(tag);
        q.SpawnWorldObject(site);
        string expired=QuestGen.GenerateNewSignal("ClinicExpired");
        // Completing the quest on arrival must leave the clinic on the map.
        q.WorldObjectTimeout(site,2*Rules.Day,outSignalsCompleted:new(){expired}).destroyOnCleanup=false;
        q.End(QuestEndOutcome.Success,inSignal:tag+".MapGenerated",sendStandardLetter:true);
        q.End(QuestEndOutcome.Fail,inSignal:expired,sendStandardLetter:true);
    }
}

public class Salvage : GenStep
{
    public override int SeedPart=> 7160234;
    public static readonly string[] Kinds={"Home","Market","Factory","Station","Hospital","Base","City"};
    static readonly string[][] Stock={
        new[]{"Apparel_Jacket","MealSimple","WoodLog","MedicineHerbal","MeleeWeapon_Knife"},
        new[]{"MealSurvivalPack","Chocolate","Pemmican","Cloth"},
        new[]{"Steel","ComponentIndustrial","Plasteel","Chemfuel"},
        new[]{"Gun_Revolver","Gun_PumpShotgun","Apparel_FlakVest","MedicineIndustrial"},
        new[]{"MedicineIndustrial","MedicineHerbal","MedicineUltratech","ComponentIndustrial"},
        new[]{"Gun_AssaultRifle","Gun_ChargeRifle","Apparel_FlakVest","Apparel_AdvancedHelmet"},
        new[]{"MealSurvivalPack","ComponentIndustrial","MedicineIndustrial","Silver","Gun_HeavySMG","Apparel_Parka"}};
    static readonly string[] Furnishings={"Bed","Shelf","MachiningTable","Table1x2c","HospitalBed","Bed","Armchair"};
    public override void Generate(Map map,GenStepParams parms)
    {
        string id=parms.sitePart?.def.defName ?? (map.Parent as Site)?.MainSitePartDef?.defName;
        bool rescue=id=="NW_Rescue";
        int type=rescue?4:Math.Max(0,Array.IndexOf(Kinds,id?.Substring(3)));
        int rooms=new[]{1,2,3,3,4,5,9}[type];
        int cols=rooms>=5?3:rooms==1?1:2;
        int rows=(rooms+cols-1)/cols;
        var center=map.Center;
        // Favor open land, and never create inaccessible islands.
        int best=int.MaxValue;
        for(int i=0;i<80;i++)
        {
            var cand=map.Center+new IntVec3(Rand.RangeInclusive(-28,28),0,Rand.RangeInclusive(-28,28));
            var test=CellRect.CenteredOn(cand,cols*14-1,rows*14-1);
            if(!test.FullyContainedWithin(new CellRect(0,0,map.Size.x,map.Size.z)) ||
               !cand.Standable(map) || !map.reachability.CanReachMapEdge(cand,TraverseParms.For(TraverseMode.NoPassClosedDoors))) continue;
            int score=0;
            foreach(var c in test) if(!c.Standable(map)) score++;
            if(score<best){best=score;center=cand;}
            if(score==0) break;
        }
        int doseRoom=Rand.Range(0,rooms);
        bool serum=rescue || (type==4 && Rand.Chance(.22f));
        for(int r=0;r<rooms;r++)
        {
            int theme=type==6?Rand.Range(0,6):type;
            var mid=center+new IntVec3((r%cols)*14-(cols-1)*7,0,(r/cols)*14-(rows-1)*7);
            var rect=CellRect.CenteredOn(mid,2*Rand.RangeInclusive(4,5)+1,2*Rand.RangeInclusive(4,5)+1);
            var door=mid+IntVec3.South*(mid.z-rect.minZ);
            ThingDef stuff=theme<2?ThingDefOf.WoodLog:ThingDefOf.Steel;
            foreach(var c in rect.ExpandedBy(1))
            {
                if(!c.InBounds(map)) continue;
                if(c.GetEdifice(map) is Building e) e.Destroy();
                c.GetPlant(map)?.Destroy();
                if(!c.Standable(map) || rect.Contains(c)) map.terrainGrid.SetTerrain(c,TerrainDefOf.Concrete);
                if(!rect.Contains(c)) continue;
                // The military radio sits in an open courtyard. A closed room
                // would keep the whole daylight wave outside its line of sight.
                if(type==5 && r==0)
                {
                    map.roofGrid.SetRoof(c,null);
                    continue;
                }
                if(rect.IsOnEdge(c))
                {
                    if(c==door) GenSpawn.Spawn(ThingMaker.MakeThing(ThingDefOf.Door,stuff),c,map);
                    else if(c.x==rect.minX || c.x==rect.maxX || !Rand.Chance(.10f))
                        GenSpawn.Spawn(ThingMaker.MakeThing(ThingDefOf.Wall,stuff),c,map);
                }
                map.roofGrid.SetRoof(c,RoofDefOf.RoofConstructed);
            }
            // Leave a clear aisle between the entrance and the back wall.
            var furniture=DefDatabase<ThingDef>.GetNamedSilentFail(Furnishings[theme]);
            if(furniture!=null)
            {
                var item=ThingMaker.MakeThing(furniture,GenStuff.DefaultStuffFor(furniture));
                GenSpawn.Spawn(item,mid+new IntVec3(-2,0,1),map);
            }
            if(serum && r==doseRoom) Drop(NW.Def<ThingDef>("Serum"),mid,map);
            if(type==5 && r==0)
                GenSpawn.Spawn(NW.Def<ThingDef>("Transmitter"),mid+IntVec3.North*2,map);
            int piles=Rand.RangeInclusive(2,4);
            for(int k=0;k<piles;k++)
            {
                var def=DefDatabase<ThingDef>.GetNamedSilentFail(Stock[theme].RandomElement()) ?? ThingDefOf.Steel;
                Drop(def,mid+new IntVec3(2,0,k-1),map);
            }
            int sleepers=Rand.RangeInclusive(1,type<3?2:type<5?3:5);
            for(int s=0;s<sleepers;s++)
                NW.Spawn(map,mid+new IntVec3(s-2,0,-2),assault:Rules.Night(GenLocalDate.HourInteger(map)),kind:NW.ArrivalKind());
            if(type==6 && r==rooms-1 && Rand.Chance(.35f))
            {
                var survivor=PawnGenerator.GeneratePawn(PawnKindDefOf.Villager,Faction.OfAncients);
                GenSpawn.Spawn(survivor,mid+IntVec3.North,map);
                HealthUtility.DamageUntilDowned(survivor);
            }
        }
    }
    static void Drop(ThingDef def,IntVec3 cell,Map map)
    {
        var item=ThingMaker.MakeThing(def,GenStuff.DefaultStuffFor(def));
        item.stackCount=Math.Min(def.stackLimit,def.BaseMarketValue>250?1:Rand.RangeInclusive(2,7));
        if(item.TryGetComp<CompQuality>() is CompQuality q) q.SetQuality(Rand.Element(QualityCategory.Poor,QualityCategory.Normal,QualityCategory.Good),ArtGenerationContext.Outsider);
        GenPlace.TryPlaceThing(item,cell,map,ThingPlaceMode.Near);
    }
}
