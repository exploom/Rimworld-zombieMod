using UnityEngine;
namespace Nightwatch;

public partial class WatchMap
{
    internal bool Watching => NW.Active && map.IsPlayerHome;
    internal string Countdown
    {
        get
        {
            if(trackingHorde) return $"Horde {night} active";
            // UntilHorde expects the local night counter to have advanced at dusk.
            int dayTick=GenLocalDate.DayTick(map);
            if(monitoring && lastHour==19 && dayTick>=20*Rules.Hour) dayTick=20*Rules.Hour-1;
            int ticks=Rules.UntilHorde(night,dayTick);
            int hours=(ticks+Rules.Hour-1)/Rules.Hour;
            return hours>=24 ? $"Horde in {hours/24}d {hours%24}h" : hours>0 ? $"Horde in {hours}h" : "Horde at dusk";
        }
    }
    internal int Estimate(int upcoming)=>Math.Max(FirstBossDue(upcoming)?1:0,Rules.Wave(upcoming,map.mapPawns.FreeColonistsSpawnedCount,
        NW.Game.settings.limit,Count,Math.Clamp(Find.Storyteller.difficulty.threatScale,.3f,2.5f),
        map.PlayerWealthForStoryteller));
    internal string Forecast
    {
        get
        {
            if(!map.IsPlayerHome) return "No settlement waves on this map.";
            if(!NW.Active) return $"Waves paused after night {night}. Select Mara to resume at dusk.";
            if(monitoring && !waitingForDusk && Rules.Night(lastHour))
            {
                string now=trackingHorde ? $"{arrivals} entered · {slain} killed · {breaches} breaches" :
                    Rules.Rest(night) ? "Recovery" : night<3 ? "Preparation" : "Nightfall";
                return $"{now}   ·   {pending} queued   ·   {Count+pending} potential threats";
            }
            int next=night+1, size=Estimate(next);
            string type=next<3 ? "Preparation" : Rules.Rest(next) ? "Recovery" : Rules.Horde(next) ? "Horde" : "Wave";
            string warning=Rules.Horde(next) && Count>0 ? " · Idle zombies approach" : "";
            string incoming=!Rules.Scheduled(next) ? "No wave" : size==0 ? "At limit · 0 incoming" : $"~{size} incoming";
            if(FirstBossDue(next)) incoming=Count>=NW.Game.settings.limit ? "1 boss over limit" : $"~{size} incl. boss";
            return $"Night {next} · {type} at 20:00 · {incoming} · ~{Count+size} total{warning}";
        }
    }
}

public sealed class Alert_NextHorde : Alert
{
    WatchMap CurrentWatch => Find.CurrentMap?.GetComponent<WatchMap>();
    public override AlertReport GetReport() => CurrentWatch?.Watching==true && WorldRendererUtility.DrawingMap;
    public override string GetLabel() => CurrentWatch?.Countdown ?? "Nightwatch";
    public override TaggedString GetExplanation()
    {
        var w=CurrentWatch;
        if(w==null) return "Nightwatch";
        int next=Rules.NextHorde(w.night);
        return w.Forecast+$"\n\n{w.Count} already here. Wave limit {NW.Game.settings.limit}."+
            (w.trackingHorde ? "" : $"\nNext horde · Night {next} · about {w.Estimate(next)} new arrivals.")+
            (w.FirstBossDue(next) ? "\nNight 7 reserves one boss even at the limit. Escorts need room." : "")+
            "\nEstimates change with defenders, wealth and room under the limit. Click to open Watch.";
    }
    protected override void OnClick() => Find.MainTabsRoot.SetCurrentTab(NW.Def<MainButtonDef>("Watch"));
}

public sealed class WatchPanel : MainTabWindow
{
    public override Vector2 RequestedTabSize => new(754,546);
    readonly Readiness readiness=new();
    bool defenses;
#if NW_TEST
    internal void ShowReadiness() { defenses=true; refresh=0; }
#endif
    int cursor,visible,ready,total,remote;
    readonly List<Fever> cases=new();
    Vector2 scroll;
    Map previous;
    int refresh;
    static readonly Color cyan=new(.49f,.86f,.94f), amber=new(1f,.75f,.4f);
    public override void PreOpen()
    {
        base.PreOpen();
        previous=null;
        defenses=false;
    }

    internal void Refresh(WatchMap watch)
    {
        cases.Clear();
        foreach(var p in watch.Targets(true).Concat(watch.RescuedPatients()))
        {
            if(watch.PatientLocation(p) is not Pawn at || at.Position.Fogged(watch.map)) continue;
            foreach(var h in p.health.hediffSet.hediffs)
                if(h is Fever f) cases.Add(f);
        }
        cases.Sort((a,b)=>a.Deadline.CompareTo(b.Deadline));
        visible=watch.Zombies.Count(z=>watch.Trackable(z));
        total=ready=remote=0;
        bool online=watch.Online;
        foreach(var d in watch.fort)
            if(d.Decoy && d.Owned) { total++; if(!d.Busy) ready++; if(online && d.receiver && !d.Busy && d.Power.PowerOn) remote++; }
        readiness.Refresh(watch.map);
        refresh=NW.Now+60;
    }

    static void Label(float x,float y,float width,string text,Color? color=null,float h=26)
    {
        var old=GUI.color;
        if(color.HasValue) GUI.color=color.Value;
        Widgets.Label(new Rect(x,y,width,h),text);
        GUI.color=old;
    }

    public override void WindowUpdate()
    {
        base.WindowUpdate();
        if(Find.CurrentMap?.GetComponent<WatchMap>() is WatchMap watch && watch.dropSpot.IsValid &&
           WorldRendererUtility.DrawingMap) GenDraw.DrawTargetHighlight(watch.dropSpot);
    }

    void RewardBar(WatchMap watch,float w,float y)
    {
        int count=watch.rewards.Count;
        if(count==0) Label(0,y+5,186,"No rewards pending");
        else if(Widgets.ButtonText(new Rect(0,y,180,34),$"Rewards  ({count})"))
        {
            void Show(NightReward reward) => Find.WindowStack.Add(new RewardWindow(watch,reward));
            if(count==1) Show(watch.rewards[0]);
            else Find.WindowStack.Add(new FloatMenu(watch.rewards.Select(r=>new FloatMenuOption(
                $"Night {r.night}  /  "+(r.Locked ? "Retry delivery" : $"{r.offers.Count(id=>RewardPack.Get(id)?.Available==true)} choices"),()=>Show(r))).ToList()));
        }
        if(!watch.map.IsPlayerHome) return;
        var spot=watch.dropSpot;
        if(spot.IsValid)
        {
            if(Widgets.ButtonText(new Rect(190,y,166,34),$"Spot  ({spot.x}, {spot.z})"))
                CameraJumper.TryJump(new TargetInfo(spot,watch.map));
            if(Widgets.ButtonText(new Rect(w-90,y,90,34),"Clear")) watch.dropSpot=IntVec3.Invalid;
        }
        else Label(190,y+5,170,"Automatic landing",cyan);
        if(Widgets.ButtonText(new Rect(366,y,w-466,34),spot.IsValid ? "Move drop spot" : "Set reward drop spot"))
        {
            Close();
            Find.Targeter.BeginTargeting(TargetingParameters.ForCell(),t=>
            {
                if(Find.CurrentMap!=watch.map || !watch.CanDrop(t.Cell))
                {
                    Messages.Message("Choose a clear, reachable outdoor tile.",MessageTypeDefOf.RejectInput,false);
                    return;
                }
                watch.dropSpot=t.Cell;
                Messages.Message("Reward drop spot set.",new TargetInfo(t.Cell,watch.map),MessageTypeDefOf.PositiveEvent,false);
            });
        }
    }

    public override void DoWindowContents(Rect r)
    {
        var map=Find.CurrentMap;
        if(map==null) return;
        var watch=map.GetComponent<WatchMap>();
        if(previous!=map) { previous=map; cursor=0; scroll=Vector2.zero; Refresh(watch); }
        else if(NW.Now>=refresh) Refresh(watch);
        float w=r.width;
        Text.Font=GameFont.Medium;
        Label(0,0,w-353,("Nightwatch   /   "+map.Parent.LabelCap).Truncate(w-354),cyan,34);
        Text.Font=GameFont.Small;
        if(watch.Watching) Label(w-181,6,180,watch.Countdown,amber);
        if(Widgets.ButtonText(new Rect(w-346,0,149,32),"Sound preview"))
        {
            Close();
            SoundPreview.Choose(map);
            return;
        }
        Label(0,39,w,watch.Forecast);
        bool light=!Rules.Night(GenLocalDate.HourInteger(map));
        string status=light && watch.Watching
            ? $"{watch.Count} here   ·   Limit {NW.Game.settings.limit}" : watch.Report;
        if(!light && watch.AwaitingDawn) status+="   ·   Survive until 06:00";
        if(light && watch.Count>0)
        {
            status+=visible==0?"   ·   None visible":$"   ·   {visible} visible";
            status+="   ·   Cleanup optional";
            if(visible>0 && Widgets.ButtonText(new Rect(w-125,62,125,29),"Find next"))
            {
                var next=watch.NextRisen(ref cursor);
                if(next!=null) CameraJumper.TryJump(new TargetInfo(next.Position,map));
                Refresh(watch);
            }
        }
        Label(0,65,w-130,status);
        Widgets.DrawLineHorizontal(0,95,w);
        if(Widgets.ButtonText(new Rect(w-205,100,205,29),defenses?$"Gray fever ({cases.Count})":$"Defense readiness ({readiness.issues.Count})"))
        {
            defenses=!defenses;
            scroll=Vector2.zero;
            Refresh(watch);
        }
        if(defenses)
        {
            readiness.Draw(r,ref scroll,map);
            RewardBar(watch,w,r.height-37);
            return;
        }
        int urgent=cases.Count(f=>f.Deadline<=1);
        string devices=total>0 ? $"   |   Decoys {ready}/{total} idle · {remote} remote" : "";
        Label(0,105,w-210,$"Gray fever {cases.Count} · {urgent} urgent"+devices,
            urgent>0 ? amber : cyan);
        Label(0,131,202,"Patient");
        Label(205,131,145,"Location");
        Label(350,131,150,"Untreated time");
        Label(502,131,190,"Treatment");
        float bottom=r.height-144;
        var view=new Rect(0,158,w,bottom-158);
        Widgets.BeginScrollView(view,ref scroll,new Rect(0,0,w-18,Math.Max(view.height,cases.Count*36)));
        if(cases.Count==0) Label(0,8,w-24,"No visible cases of gray fever.");
        for(int i=0;i<cases.Count;i++)
        {
            var f=cases[i];
            if(watch.PatientLocation(f.pawn) is not Pawn at || at.Position.Fogged(map)) continue;
            float y=i*36;
            if((i&1)==0) Widgets.DrawLightHighlight(new Rect(0,y,w-20,34));
            if(Widgets.ButtonText(new Rect(2,y+2,193,30),f.pawn.LabelShort.Truncate(178)))
            {
                Close();
                CameraJumper.TryJumpAndSelect(at);
                break;
            }
            Label(205,y+5,142,(f.Part?.Label ?? "Systemic").Truncate(138));
            Label(350,y+5,147,$"{f.Hours:F1} h"+(f.TryGetComp<HediffComp_TendDuration>()?.IsTended==true?"  ·  tended":""),
                f.Hours<=6 ? amber : null);
            string time=f.LocalHours<=1 ? $"{Math.Ceiling(60*f.LocalHours)} min" : $"{f.LocalHours:F1} h";
            Label(502,y+5,195,f.RequiresSerum ? "Serum required" : $"Serum or amputate ≤ {time}",f.Deadline<=1?amber:null);
        }
        Widgets.EndScrollView();
        Widgets.DrawLineHorizontal(0,bottom+4,w);
        Label(0,bottom+13,w,"Last horde report",cyan);
        if((watch.currentBreaches.Count>0 || watch.lastBreaches.Count>0) &&
            Widgets.ButtonText(new Rect(w-195,bottom+8,195,30),"Locate breaches"))
        {
            IEnumerable<FloatMenuOption> Locations(List<IntVec3> cells,string period) =>
                cells.Where(c=>c.InBounds(map)).GroupBy(c=>c).Select(g=>
                new FloatMenuOption($"{period} · {g.Key.x}, {g.Key.z}  ×{g.Count()}",()=>{
                    Close();
                    CameraJumper.TryJump(new TargetInfo(g.Key,map));
                }));
            var locations=Locations(watch.currentBreaches,"Active horde")
                .Concat(Locations(watch.lastBreaches,"Last horde")).ToList();
            if(locations.Count>0) Find.WindowStack.Add(new FloatMenu(locations));
        }
        Label(0,bottom+42,w,watch.lastReport ?? "A report will appear after the first horde ends.",h:52);
        RewardBar(watch,w,r.height-37);
    }
}
