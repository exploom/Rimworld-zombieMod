namespace Nightwatch;

public class Fever : HediffWithComps
{
    float progress;
    bool warned;
    internal float Deadline=>Rules.Deadline(Hours,LocalHours,RequiresSerum);
    internal SurvivorLook beforeDeath;
    int Course => pawn.RaceProps.Animal ? Rules.AnimalCourse : Rules.Course;
    internal float Hours => Math.Max(0,Course-progress)/Rules.Hour;
    internal float LocalHours => Math.Max(0,Rules.LocalWindow-ageTicks)/(float)Rules.Hour;
    internal bool RequiresSerum => pawn.health.hediffSet.hediffs.Any(h=>h is Fever f && (f.Part==null || f.LocalHours<=0));
    public override bool TryMergeWith(Hediff other) => false;
    public override string LabelInBrackets => $"{Math.Max(0, Course-progress)/Rules.Hour:F1} h untreated remaining" +
        (Part==null ? " · systemic" : RequiresSerum ? " · serum required" : $" · {LocalHours:F1} h to amputate");
    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref progress,"progress");
        Scribe_Values.Look(ref warned,"nwSurgeryWarning");
        if(beforeDeath!=null || Scribe.mode!=LoadSaveMode.Saving)
            Scribe_Deep.Look(ref beforeDeath,"nwBeforeDeath");
    }
    // Verse calls this before Notify_PawnKilled on the clothing. At that point
    // the actual living outfit (including any already tainted pieces) is intact.
    public override void Notify_PawnKilled()
    {
        base.Notify_PawnKilled();
        if(pawn.story!=null && pawn.RaceProps.Humanlike &&
           pawn.health.hediffSet.hediffs.OfType<Fever>().FirstOrDefault()==this)
            beforeDeath=SurvivorLook.Capture(pawn);
    }
    public static void Infect(Pawn victim,BodyPartRecord hit)
    {
        if (Mutations.Prey(victim))
        {
            var fever=NW.Def<HediffDef>("AnimalFever");
            if (victim.health.hediffSet.HasHediff(fever)) return;
            victim.health.AddHediff(fever);
            if (victim.Faction==Faction.OfPlayer)
                NW.Letter("Animal gray fever",victim.LabelShort+" was bitten. Untreated animal fever kills in six hours. Keep it away from the herd and destroy the remains before they rise.",victim,true);
            return;
        }
        if (!victim.RaceProps.Humanlike) return;
        var existing=victim.health.hediffSet.hediffs.OfType<Fever>().ToList();
        // Anchor finger and foot wounds to a limb the surgery menu can remove.
        BodyPartRecord limb = hit;
        while(limb!=null && limb.def!=BodyPartDefOf.Arm && limb.def!=BodyPartDefOf.Leg)
            limb=limb.parent;
        if(existing.Any(f=>f.Part==null || f.Part==limb)) return;
        victim.health.AddHediff(NW.Def<HediffDef>("Fever"),limb);
        if(victim.Faction != Faction.OfPlayer) return;
        NW.Letter("Gray fever: "+victim.LabelShort,
            (limb==null ? "The infection is systemic." : "Remove the infected "+limb.Label+" within six hours to stop local spread.")+
            " Without treatment the fever kills in 48 hours. Tend to slow it, or administer dawn serum.",victim,true);
        if(existing.Count==0 && NW.Active && victim.MapHeld!=null)
            victim.MapHeld.GetComponent<WatchMap>().RequestRescue();
    }
    public override void PostTickInterval(int delta)
    {
        base.PostTickInterval(delta);
        if(pawn.Dead) return;
        if(!warned && Part!=null && LocalHours is >0 and <=1 && pawn.Faction==Faction.OfPlayer && !RequiresSerum)
        {
            var infections=pawn.health.hediffSet.hediffs.OfType<Fever>().ToArray();
            if(!infections.Any(f=>f.warned))
                NW.Letter("Gray fever · urgent treatment",
                    $"{pawn.LabelShort} has under an hour to stop the first infection from spreading. Remove all infected limbs before their deadlines or use dawn serum. Tending does not extend the surgical window.",pawn,true);
            foreach(var infection in infections.Where(f=>f.LocalHours<=1)) infection.warned=true;
        }
        if(Part!=null && ageTicks>=Rules.LocalWindow)
        {
            Part=null;
            pawn.health.hediffSet.DirtyCache();
            if(pawn.Faction==Faction.OfPlayer)
                Messages.Message(pawn.LabelShort+": the fever has spread. Only dawn serum can cure it.",pawn,MessageTypeDefOf.NegativeEvent);
        }
        var tend=this.TryGetComp<HediffComp_TendDuration>();
        progress += delta * Rules.Rate(tend?.IsTended==true ? tend.tendQuality : 0);
        Severity=Math.Max(.001f,progress/Course);
        if(progress>=Course && !pawn.Dead) pawn.Kill(null,this);
    }
    public override void Notify_PawnDied(DamageInfo? dinfo,Hediff culprit=null)
    {
        base.Notify_PawnDied(dinfo,culprit);
        if(pawn.Corpse is Corpse body && !body.Destroyed) NW.Game.Register(body);
    }
}
public class Cure : IngestionOutcomeDoer
{
    protected override void DoIngestionOutcomeSpecial(Pawn pawn,Thing ingested,int ingestedCount)
    {
        foreach(var fever in pawn.health.hediffSet.hediffs.OfType<Fever>().ToArray()) pawn.health.RemoveHediff(fever);
        Messages.Message(pawn.LabelShort+" received dawn serum.",pawn,MessageTypeDefOf.PositiveEvent);
    }
}
public class SerumStock : StockGenerator
{
    public override bool HandlesThingDef(ThingDef def) => def.defName=="NW_Serum";
    public override IEnumerable<Thing> GenerateThings(PlanetTile forTile,Faction faction=null)
    {
        if(NW.Active && Rand.Chance(.18f)) yield return ThingMaker.MakeThing(NW.Def<ThingDef>("Serum"));
    }
}

public class Countdown : IExposable
{
    public Corpse corpse;
    public int due;
    public void ExposeData()
    {
        Scribe_References.Look(ref corpse,"corpse");
        Scribe_Values.Look(ref due,"due");
    }
}
public partial class WatchGame
{
    List<Countdown> dead = new();
    void SaveDead()
    {
        Scribe_Collections.Look(ref dead,"dead",LookMode.Deep);
        dead ??= new();
    }
    public void Register(Corpse corpse)
    {
        if(dead.Any(d=>d.corpse==corpse)) return;
        dead.Add(new Countdown{corpse=corpse,due=NW.Now+Rand.RangeInclusive(Rules.Hour,3*Rules.Hour)});
        if(corpse.InnerPawn.Faction==Faction.OfPlayer)
            NW.Letter("Infected remains",corpse.InnerPawn.LabelShort+" will rise within one to three hours. Destroy the remains or seal them in a stone sarcophagus.",corpse,true);
    }
    void CheckDead()
    {
        for(int i=dead.Count-1;i>=0;i--)
        {
            var c=dead[i].corpse;
            if(c==null || c.Destroyed || c.InnerPawn?.Dead!=true) { dead.RemoveAt(i); continue; }
            if(NW.Now < dead[i].due) continue;

            if(c.GetCaravan() is Caravan team && team.Spawned)
            {
                if(!CaravanIncidentUtility.CanFireIncidentWhichWantsToGenerateMapAt(team.Tile)) continue;
                var field=CaravanIncidentUtility.GetOrGenerateMapForIncident(team,new IntVec3(100,1,100),WorldObjectDefOf.Ambush);
                if(field==null) continue;
                MultipleCaravansCellFinder.FindStartingCellsFor2Groups(field,out var start,out _);
                CaravanEnterMapUtility.Enter(team,field,_=>CellFinder.RandomSpawnCellForPawnNear(start,field),
                    CaravanDropInventoryMode.DoNotDrop,draftColonists:true);
            }
            var map=c.MapHeld;
            if(map==null || !c.PositionHeld.InBounds(map)) continue;
            if(c.ParentHolder is Building_Grave grave)
            {
                if(grave.def.defName=="Sarcophagus" && grave.Stuff?.stuffProps.categories?.Any(k=>k.defName=="Stony")==true) continue;
                grave.EjectContents();
            }
            if(c.Destroyed || c.MapHeld==null) continue;
            var pos=CellFinder.RandomClosewalkCellNear(c.PositionHeld,map,2);
            string name=c.InnerPawn.LabelShort;
            dead.RemoveAt(i);
            bool animal=c.InnerPawn.RaceProps.Animal;
            bool warn=!animal || c.InnerPawn.Faction==Faction.OfPlayer;
            var risen=NW.Spawn(map,pos,name,assault:animal && Rules.Night(GenLocalDate.HourInteger(map)),
                former:c.InnerPawn,wealth:map.PlayerWealthForStoryteller);
            NW.State(risen).Hear(pos);
            c.Destroy();
            if(warn) NW.Letter("The dead rise",name+" has risen. Keep your distance.",risen,true);
            else map.GetComponent<WatchMap>().WarnWildOutbreak(risen);
        }
    }
}
