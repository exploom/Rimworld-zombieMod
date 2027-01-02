#if NW_TEST
namespace Nightwatch;

public partial class WatchGame
{
    static string savedRewards;
    static IntVec3 savedDrop;
    void RewardProbe(Map map,int n)
    {
        Find.TickManager.CurTimeSpeed=TimeSpeed.Paused;
        var w=map.GetComponent<WatchMap>();
        void At(int hour) { AtHour(map,hour); w.MapComponentTick(); }
        void Clear() { foreach(var z in w.Zombies.ToArray()) z.Kill(null); }
        string Snapshot() => string.Join("/",w.rewards.Select(r=>r.night+":"+string.Join(",",r.offers)));
        void Defer()
        {
            w.MapComponentTick();
            Require(Find.WindowStack.IsOpen<RewardWindow>(),"missing victory window");
            Find.WindowStack.WindowOfType<RewardWindow>().Close();
        }
        bool display=GenCommandLine.CommandLineArgPassed("nw-display");
        if(GenCommandLine.CommandLineArgPassed("nw-old"))
        {
            if(!reloading)
            {
                reloading=true;
                step=-1;
                GameDataSaveLoader.LoadGame("OldHorde");
                return;
            }
            Require(w.night==7 && w.Count>0 && w.ProbePending>0 && w.rewards.Count==0 &&
                !w.dropSpot.IsValid && settings.limit==100,"legacy defaults");
            Clear();
            Require(w.rewards.Count==0,"legacy partial wave paid");
            At(6);
            Require(w.rewards.Count==1 && w.rewards[0].offers.Count==4,"legacy dawn queue expiry");
            Note("Legacy mid-horde save and dawn expiry passed");
            Note("DONE");step=-1;Root.Shutdown();
            return;
        }
        if(!reloading)
        {
            Find.Storyteller.def=NW.Def<StorytellerDef>("Mara");
            Find.Storyteller.Notify_DefChanged();
            settings.mutantPercent=0;
            At(19);
            savedDrop=w.LandingCell();
            Require(savedDrop.IsValid && w.CanDrop(savedDrop),"automatic landing");
            w.dropSpot=savedDrop;
            foreach(var pack in RewardPack.All) Require(pack.Available && pack.Icon!=null,"missing "+pack.id);
            for(int j=0;j<500;j++)
            {
                var r=NightReward.Roll(j%2==0?7:8);
                Require(r.offers.Distinct().Count()==(j%2==0?4:3),"repeated offer");
                Require(j%2!=0 || r.offers.Any(id=>RewardPack.Get(id).tier>=2),"no good horde reward");
            }
            Note("Catalog and 500 offer sets passed");
            At(20); At(6);
            NW.Spawn(map,savedDrop).Kill(null);
            Require(w.rewards.Count==0,"empty night or daytime-only kill");
            At(20);
            var sun=NW.Spawn(map,savedDrop);
            At(6); At(13);
            Require(savedDrop.InSunlight(map),"test cell shaded");
            for(int i=0;i<100 && !sun.Dead;i++) NW.State(sun).PostTickInterval(90);
            Require(!sun.Dead && w.rewards.Count==0,"preparation reward or lethal sun");
            At(20);
            Require(w.night==3 && w.Count>1 && w.rewards.Count==0,"ordinary wave");
            At(6);
            Require(w.rewards.Count==1 && w.rewards[0].night==3 && !sun.Dead,"no-kill survival");
            Defer();
            Clear();
            Require(w.rewards.Count==1,"duplicate payout");
            w.night=6;
            At(19); At(20);
            Require(w.ProbePending>0,"expected multiple batches");
            while(w.ProbePending>0)
            {
                Clear();
                Require(w.rewards.Count==1,"paid between batches");
                Find.TickManager.DebugSetTicksGame(NW.Now+30);
                w.MapComponentTick();
            }
            Require(w.Count>0,"missing final batch");
            Clear();
            Require(w.rewards.Count==1,"early clear paid before dawn");
            At(6);
            Require(w.rewards.Count==2 && w.rewards[1].night==7 && w.rewards[1].offers.Count==4,"horde survival");
            Defer();
            NW.Spawn(map,savedDrop);
            At(20); At(6);
            Require(w.night==8 && w.Count==1 && w.rewards.Count==2,"recovery paid");
            w.night=13;
            At(19); At(20);
            Require(w.Count>1,"missing survivors");
            At(6);
            Require(w.rewards.Count==3 && w.rewards[2].night==14,"persistent horde");
            Defer();
            Clear();
            Note("Preparation, nonlethal sun, no kills, early clear, recovery and persistent horde passed");
            savedRewards=Snapshot();
            reloading=true;
            GameDataSaveLoader.SaveGame("NightwatchRewards");
            step=-1;
            GameDataSaveLoader.LoadGame("NightwatchRewards");
            return;
        }
        if(n==0)
        {
            Require(w.dropSpot==savedDrop && Snapshot()==savedRewards && w.rewards.All(r=>!r.announce),"offers changed on load");
            NW.Spawn(map,savedDrop).Kill(null);
            Require(w.rewards.Count==3,"duplicate after reload");
            Note("Saved spot and three deferred choices restored");
            if(display)
            {
                CameraJumper.TryJump(new TargetInfo(w.dropSpot,map));
                // Exercise the full range of icons in the graphical capture.
                w.rewards[1].offers=new() {"repairs","shotgun","survivor","thrumbo"};
                Find.WindowStack.Add(new RewardWindow(w,w.rewards[1]));
            }
        }
        if(display)
        {
            if(n==24) Messages.Clear();
            if(n==50) ScreenshotTaker.TakeNonSteamShot("Reward");
            if(n==76)
            {
                Find.WindowStack.WindowOfType<RewardWindow>().Close();
                Find.MainTabsRoot.SetCurrentTab(NW.Def<MainButtonDef>("Watch"));
            }
            if(n==96) Messages.Clear();
            if(n==110) ScreenshotTaker.TakeNonSteamShot("RewardWatch");
            if(n<140) return;
            Find.WindowStack.WindowOfType<WatchPanel>().Close();
        }
        map.roofGrid.SetRoof(savedDrop,RoofDefOf.RoofConstructed);
        var alternate=w.LandingCell();
        Require(alternate.IsValid && alternate!=savedDrop && !alternate.Roofed(map),"unsafe landing fallback");
        map.roofGrid.SetRoof(savedDrop,null);
        Require(w.LandingCell()==savedDrop,"did not use marker");
        var visible=GenRadial.RadialCellsAround(savedDrop,24,true).Concat(map.areaManager.Home.ActiveCells)
            .Distinct().Where(c=>c.InBounds(map) && !c.Fogged(map)).ToArray();
        foreach(var c in visible) map.fogGrid.Refog(CellRect.SingleCell(c));
        var blocked=w.rewards.Last();
        blocked.offers[0]="missing_content";
        Require(!w.Claim(blocked,0) && blocked.selected==-1,"missing offer locked selection");
        blocked.selected=0;
        Require(!blocked.Locked,"missing legacy selection locked alternatives");
        blocked.selected=-1;
        blocked.offers[0]="survivor";
        Require(!w.Claim(blocked,0) && blocked.selected==0 && w.rewards.Contains(blocked),"lost blocked delivery");
        foreach(var c in visible) map.fogGrid.Unfog(c);
        Require(!w.Claim(blocked,1) && w.LandingCell()==savedDrop,"changed locked choice");
        Note("Blocked delivery retained and selection locked");
        int colonists=map.mapPawns.FreeColonistsSpawnedCount;
        int dogs=map.mapPawns.AllPawnsSpawned.Count(p=>p.kindDef.defName=="LabradorRetriever" && p.Faction==Faction.OfPlayer);
        int Steel() => map.listerThings.ThingsOfDef(ThingDefOf.Steel).Sum(t=>t.stackCount);
        int steel=Steel();
        var packs=new[]{"survivor","dog","fortify"};
        foreach(var id in packs)
        {
            var r=w.rewards.Last();
            r.offers[0]=id;
            Require(w.Claim(r,0) && !w.Claim(r,0),"delivery "+id);
        }
        Require(w.rewards.Count==0,"claimed entries remain");
        for(int i=0;i<450;i++) Find.TickManager.DoSingleTick();
        Require(map.mapPawns.FreeColonistsSpawnedCount==colonists+1,"colonist delivery");
        Require(map.mapPawns.AllPawnsSpawned.Count(p=>p.kindDef.defName=="LabradorRetriever" && p.Faction==Faction.OfPlayer)==dogs+1,"animal delivery");
        Require(Steel()>=steel+150,"multi-stack reward delivery");
        Note("Roof fallback and reverse claims passed. Joined colonist and tame dog verified");
        Note("DONE");step=-1;Root.Shutdown();
    }
}
#endif
