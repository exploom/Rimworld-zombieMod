using Verse.Sound;
namespace Nightwatch;

static class Mutations
{
    public static bool Prey(Pawn target) => !NW.Undead(target) && target.RaceProps.Animal &&
        target.RaceProps.corpseDef != null;
}

public partial class Risen
{
    int nextScream;
    public bool HuntsAnimals => pawn.kindDef.defName=="NW_BeastHunter" || NW.Beast(pawn);
    public override string Description => pawn.kindDef.defName switch
    {
        "NW_Burster" => "A swollen mutant. When killed, its body sparks for two seconds and then explodes. Stay at least three cells away.",
        "NW_BeastHunter" => "Prefers living animals. Every damaging bite can start another case of animal gray fever.",
        "NW_Screamer" => "When it sees someone within 14 cells, it calls the nearby dead to their position. Can scream once an hour.",
        "NW_Animal_Boomalope" => $"Explodes in flames immediately on death. Keep more than {Rules.BoomRadius(boomStage):0.0} cells away. Its bite spreads gray fever.",
        "NW_Animal_Boomrat" => "Explodes in flames immediately on death. Keep at least two cells away. Its bite spreads gray fever.",
        "NW_Animal_Toxalope" when ModsConfig.BiotechActive => "Releases toxic gas on death. Its bite spreads gray fever.",
        "NW_Animal_Thrumbo" or "NW_Animal_AlphaThrumbo" => "Its dense hide and massive frame still resist damage. Its bite spreads gray fever. Direct sunlight slows and weakens it.",
        "NW_Animal_Cobra" => "Its venomous bite causes toxic buildup and spreads gray fever.",
        _ when NW.Beast(pawn) => "This animal has risen. Its bites spread gray fever to people and animals. Direct sunlight slows and weakens it.",
        _ => MutantTip(pawn.kindDef.defName) ?? base.Description
    };

    void Scream(WatchMap watch)
    {
        if (NW.Now<nextScream) return;
        foreach (var human in watch.Targets(false))
        {
            if (!human.RaceProps.Humanlike || human.Downed || !human.Position.InHorDistOf(pawn.Position,14) ||
                !GenSight.LineOfSight(pawn.Position,human.Position,pawn.Map)) continue;
            nextScream=NW.Now+Rules.Hour;
            watch.Noise(pawn.Position,32);
            FleckMaker.Static(pawn.Position,pawn.Map,FleckDefOf.PsycastAreaEffect,3f);
            DefDatabase<SoundDef>.GetNamed("Pawn_Warg_Angry").PlayOneShot(pawn);
            Messages.Message("A screamer has alerted the nearby dead!",pawn,MessageTypeDefOf.ThreatSmall,false);
            break;
        }
    }

    public override void Notify_PawnDied(DamageInfo? dinfo,Hediff culprit=null)
    {
        base.Notify_PawnDied(dinfo,culprit);
        if (pawn.Corpse is not {Spawned:true} body) return;
        DropDetached();
        if (pawn.kindDef.defName=="NW_Burster")
            body.Map.GetComponent<WatchMap>().ArmBurster(body);
        else if(pawn.kindDef.defName=="NW_Smoker")
            GenExplosion.DoExplosion(body.Position,body.Map,3.9f,DamageDefOf.Smoke,pawn,0,postExplosionGasType:GasType.BlindSmoke);
        else if (NW.Beast(pawn)) AnimalDeath(body);
    }
}

public partial class WatchMap
{
    List<Countdown> bursters=new();
    int nextOutbreakWarning;
    void SaveBursters()
    {
        Scribe_Collections.Look(ref bursters,"bursters",LookMode.Deep);
        bursters ??= new();
        Scribe_Values.Look(ref nextOutbreakWarning,"nextOutbreakWarning");
    }
    public void WarnWildOutbreak(Pawn beast)
    {
        if (NW.Now<nextOutbreakWarning) return;
        nextOutbreakWarning=NW.Now+Rules.Day;
        NW.Letter("Wildlife outbreak","An animal has risen. Its bites can spread gray fever to other animals and people. Keep your livestock sheltered.",beast,true);
    }
    public void ArmBurster(Corpse body)
    {
        bursters.Add(new Countdown{corpse=body,due=NW.Now+120});
        Messages.Message("Burster about to explode! Move three cells away.",body,MessageTypeDefOf.ThreatSmall,false);
        FleckMaker.ThrowMicroSparks(body.DrawPos,map);
    }
    void TickBursters()
    {
        for(int i=bursters.Count-1;i>=0;i--)
        {
            var timer=bursters[i];
            var body=timer.corpse;
            if (body==null || body.Destroyed || body.MapHeld!=map) { bursters.RemoveAt(i); continue; }
            var at=body.PositionHeld;
            if (NW.Now<timer.due) { FleckMaker.ThrowMicroSparks(at.ToVector3Shifted(),map); continue; }
            bursters.RemoveAt(i);
            body.Destroy();
            GenExplosion.DoExplosion(at,map,2.9f,DamageDefOf.Bomb,null,20,damageFalloff:true);
        }
    }
}
