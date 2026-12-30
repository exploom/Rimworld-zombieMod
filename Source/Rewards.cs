namespace Nightwatch;

// Persist the identifiers, not a roll or a list index. The catalog can grow
// without changing a player's unclaimed choices.
internal sealed class NightReward : IExposable
{
    internal int night, selected=-1;
    internal List<string> offers=new();
    internal bool announce;
    internal bool Locked => selected>=0 && selected<offers.Count && RewardPack.Get(offers[selected])?.Available==true;
    public void ExposeData()
    {
        Scribe_Values.Look(ref night,"night");
        Scribe_Values.Look(ref selected,"selected",-1);
        Scribe_Values.Look(ref announce,"announce");
        Scribe_Collections.Look(ref offers,"offers",LookMode.Value);
    }

    internal static NightReward Roll(int night)
    {
        var reward=new NightReward {night=night,announce=true};
        foreach(int tier in Rules.RewardTiers(Rules.Horde(night),Rand.Range))
        {
            var pool=RewardPack.All.Where(p=>p.tier==tier && !reward.offers.Contains(p.id) && p.Available);
            reward.offers.Add(pool.RandomElement().id);
        }
        return reward;
    }
}

internal sealed class RewardPack
{
    internal readonly string id, title;
    internal readonly int tier;
    internal readonly (string def,int count)[] items;
    internal readonly string pawn;
    internal static readonly string[] Tiers={"Poor","Normal","Good","Excellent","Legendary"};

    RewardPack(string id,int tier,string title,string pawn,params (string,int)[] items)
    {
        this.id=id; this.tier=tier; this.title=title; this.pawn=pawn; this.items=items;
    }
    internal static readonly RewardPack[] All={
        new("timber",0,"Timber",null,("WoodLog",75)),
        new("herbs",0,"Field dressing",null,("MedicineHerbal",4)),
        new("rations",0,"Trail food",null,("Pemmican",50)),
        new("scrap",0,"Scrap metal",null,("Steel",35)),
        new("cloth",0,"Spare fabric",null,("Cloth",40)),
        new("cash",0,"Loose change",null,("Silver",60)),

        new("repairs",1,"Repair kit",null,("Steel",65),("ComponentIndustrial",2)),
        new("meals",1,"Emergency rations",null,("MealSurvivalPack",8)),
        new("clinic",1,"First aid",null,("MedicineIndustrial",8)),
        new("revolver",1,"Sidearm",null,("Gun_Revolver",1)),
        new("dog",1,"Tame retriever","LabradorRetriever"),
        new("trade",1,"Trade fund",null,("Silver",180)),

        new("shotgun",2,"Close defense",null,("Gun_PumpShotgun",1)),
        new("vest",2,"Body armor",null,("Apparel_FlakVest",1)),
        new("fortify",2,"Fortifications",null,("Steel",150),("ComponentIndustrial",5)),
        new("muffalo",2,"Tame muffalo","Muffalo"),
        new("medic",2,"Triage supplies",null,("MedicineIndustrial",15),("MealSurvivalPack",6)),
        new("workshop",2,"Workshop stock",null,("Plasteel",35),("ComponentIndustrial",4)),

        new("rifle",3,"Fire support",null,("Gun_AssaultRifle",1)),
        new("shield",3,"Front line",null,("Apparel_ShieldBelt",1),("Apparel_FlakVest",1)),
        new("survivor",3,"New colonist","Colonist"),
        new("bionic",3,"Bionic upgrade",null,("BionicArm",1)),
        new("surgery",3,"Surgical supplies",null,("MedicineUltratech",8)),
        new("electronics",3,"Advanced parts",null,("ComponentSpacer",4),("Plasteel",45)),

        new("charge",4,"Charge rifle",null,("Gun_ChargeRifle",1)),
        new("archotech",4,"Archotech upgrade",null,("ArchotechArm",1)),
        new("core",4,"Research cache",null,("TechprofSubpersonaCore",1)),
        new("orbital",4,"Orbital strike",null,("OrbitalTargeterBombardment",1)),
        new("thrumbo",4,"Tame thrumbo","Thrumbo"),
        new("rescue",4,"Rescue team","Colonist",("Apparel_FlakVest",1),("Gun_HeavySMG",1))
    };

    internal static RewardPack Get(string id) => All.FirstOrDefault(p=>p.id==id);
    internal PawnKindDef Kind => pawn==null ? null : DefDatabase<PawnKindDef>.GetNamedSilentFail(pawn);
    internal bool Available => (pawn==null || Kind!=null) &&
        items.All(i=>DefDatabase<ThingDef>.GetNamedSilentFail(i.def)!=null);
    internal ThingDef Icon => Kind?.race ?? DefDatabase<ThingDef>.GetNamed(items[0].def);
    internal IEnumerable<string> Contents()
    {
        if(pawn!=null) yield return pawn=="Colonist" ? "1 new colonist" : "1 tame "+Kind.LabelCap;
        foreach(var (def,count) in items)
            yield return count+" × "+DefDatabase<ThingDef>.GetNamed(def).LabelCap;
    }

    internal ActiveTransporterInfo Cargo()
    {
        var pod=new ActiveTransporterInfo {openDelay=60,leaveSlag=false};
        foreach(var (name,count) in items)
        {
            var def=DefDatabase<ThingDef>.GetNamed(name);
            for(int left=count;left>0;left-=def.stackLimit)
            {
                var item=ThingMaker.MakeThing(def);
                item.stackCount=Math.Min(left,def.stackLimit);
                var quality=tier==4 ? QualityCategory.Legendary : (QualityCategory)(tier+1);
                item.TryGetComp<CompQuality>()?.SetQuality(quality,ArtGenerationContext.Outsider);
                pod.innerContainer.TryAdd(item,false);
            }
        }
        if(pawn!=null)
        {
            var joiner=PawnGenerator.GeneratePawn(Kind,Faction.OfPlayer);
            pod.innerContainer.TryAdd(joiner,false);
        }
        return pod;
    }
}

public partial class WatchMap
{
    internal List<NightReward> rewards=new();
    internal IntVec3 dropSpot=IntVec3.Invalid;
    int eligibleNight=-1, clearNight=-1, awardedNight=-1;
    internal bool ClearByDusk => Watching && night>0 && eligibleNight==night && awardedNight!=night && Count>0;

    void SaveRewards()
    {
        Scribe_Values.Look(ref eligibleNight,"nwEligibleNight",-1);
        Scribe_Values.Look(ref clearNight,"nwClearNight",-1);
        Scribe_Values.Look(ref awardedNight,"nwAwardedNight",-1);
        Scribe_Values.Look(ref dropSpot,"nwRewardSpot",IntVec3.Invalid);
        Scribe_Collections.Look(ref rewards,"nwRewards",LookMode.Deep);
        rewards??=new();
    }

    void ResetRewardProgress() => eligibleNight=clearNight=-1;

    // Despawn fires before the dead pawn leaves mapPawns. Check the other
    // pawns, and use the actual death hour, not the next 30-tick wave update.
    void ObserveZombie(Pawn p,bool death)
    {
        if(!monitoring || !Watching || Current.ProgramState!=ProgramState.Playing) return;
        int hour=GenLocalDate.HourInteger(map);
        int cycle=hour==20 && lastHour!=20 ? night+1 : night;
        if(cycle<=0 || awardedNight==cycle) return;
        if(Rules.Night(hour)) eligibleNight=cycle;
        clearNight=-1;
        if(!death || eligibleNight!=cycle) return;
        foreach(var other in map.mapPawns.AllPawnsSpawned)
            if(other!=p && !other.Dead && NW.Undead(other)) return;
        clearNight=cycle;
        // A 20:00 death may precede the new night's wave scheduling.
        if(cycle==night && pending==0) EarnReward();
    }

    void EarnReward()
    {
        if(awardedNight==night) return;
        rewards.Add(NightReward.Roll(night));
        awardedNight=night;
    }

    void CheckRewards(int hour)
    {
        if(night>0 && awardedNight!=night)
        {
            if(Rules.Night(hour) && Count>0) eligibleNight=night;
            if(clearNight==night && pending==0 && Count==0) EarnReward();
        }
        // Open outside the death callback, including after a save between
        // earning the reward and displaying the window.
        if(rewards.Count==0 || Find.WindowStack.IsOpen<RewardWindow>()) return;
        var next=rewards.FirstOrDefault(r=>r.announce);
        if(next!=null) Find.WindowStack.Add(new RewardWindow(this,next));
    }

    internal bool CanDrop(IntVec3 c) =>
        c.InBounds(map) && !c.Roofed(map) && c.GetFirstPawn(map)==null && !c.ContainsStaticFire(map) &&
        DropCellFinder.IsGoodDropSpot(c,map,allowFogged:false,canRoofPunch:false) &&
        map.reachability.CanReachColony(c);

    internal IntVec3 LandingCell()
    {
        // The standard "near" pod helper may retry with roof punching enabled.
        // Search ourselves, then launch directly at the verified cell.
        var home=map.areaManager.Home;
        var origin=dropSpot;
        if(!origin.IsValid)
        {
            var anchor=map.listerBuildings.allBuildingsColonist.FirstOrDefault(b=>home[b.Position]);
            origin=anchor?.Position ?? map.mapPawns.FreeColonistsSpawned.FirstOrDefault()?.Position ?? map.Center;
        }
        foreach(var c in GenRadial.RadialCellsAround(origin,24,true))
            if(CanDrop(c)) return c;
        foreach(var c in home.ActiveCells)
            if(CanDrop(c)) return c;
        return IntVec3.Invalid;
    }

    internal bool Claim(NightReward reward,int index)
    {
        if(!rewards.Contains(reward) || index<0 || index>=reward.offers.Count ||
           (reward.Locked && reward.selected!=index)) return false;
        var pack=RewardPack.Get(reward.offers[index]);
        if(pack?.Available!=true)
        {
            Messages.Message("Reward content unavailable. Choose another offer or restore the missing content.",
                MessageTypeDefOf.RejectInput,false);
            return false;
        }
        reward.selected=index;
        var cell=LandingCell();
        if(!cell.IsValid)
        {
            Messages.Message("No clear outdoor landing site. Set a new drop spot in Watch and retry delivery.",
                MessageTypeDefOf.RejectInput,false);
            return false;
        }
        DropPodUtility.MakeDropPodAt(cell,map,pack.Cargo());
        rewards.Remove(reward);
        Messages.Message($"Night {reward.night} reward inbound — {pack.title}",new TargetInfo(cell,map),
            MessageTypeDefOf.PositiveEvent,false);
        return true;
    }
}
