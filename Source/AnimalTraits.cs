namespace Nightwatch;

// HediffDef stages are shared. Copy only the lists we change and keep the
// existing pain suppression and randomized speed curve on each animal.
public class RisenStage : HediffStage
{
    public HediffStage ForAnimal(ThingDef body,ThingDef species)
    {
        var stage=(RisenStage)MemberwiseClone();
        stage.statFactors=statFactors?.ToList() ?? new();
        stage.statOffsets=statOffsets?.ToList() ?? new();
        float speed=body.statBases.GetStatValueFromList(StatDefOf.MoveSpeed,4f);
        float livingSpeed=species.statBases.GetStatValueFromList(StatDefOf.MoveSpeed,4f);
        stage.statFactors.Add(new StatModifier {stat=StatDefOf.IncomingDamageFactor,
            value=Rules.BeastDamage(body.race.baseHealthScale,species.race.baseHealthScale)});
        stage.statOffsets.Add(new StatModifier {stat=StatDefOf.MoveSpeed,
            value=Rules.BeastSpeedOffset(speed,livingSpeed)});
        foreach(var armor in new[]{StatDefOf.ArmorRating_Sharp,StatDefOf.ArmorRating_Blunt})
        {
            float bonus=Rules.BeastArmor(species.statBases.GetStatValueFromList(armor,0));
            if(bonus>0) stage.statOffsets.Add(new StatModifier {stat=armor,value=bonus});
        }
        return stage;
    }
}

public partial class Risen
{
    const string AnimalPrefix="NW_Animal_";
    HediffStage animalTraits;
    string straySpecies;
    int boomStage=2;
    public override HediffStage CurStage => animalTraits ?? base.CurStage;

    public void InheritAnimal(Pawn former)
    {
        if(former!=null)
        {
            if(pawn.kindDef.defName=="NW_Stray") straySpecies=former.def.defName;
            if(pawn.kindDef.defName is "NW_Animal_Boomalope" or "NW_Animal_Toxalope")
                boomStage=former.ageTracker.CurLifeStageIndex;
        }
        // Species-specific kinds also identify animals turned in older saves.
        string kind=pawn.kindDef.defName;
        string id=kind.StartsWith(AnimalPrefix,StringComparison.Ordinal) ? kind.Substring(AnimalPrefix.Length) : straySpecies;
        if(id==null) return;
        var species=DefDatabase<ThingDef>.GetNamedSilentFail(id);
        if(species?.race?.Animal==true && base.CurStage is RisenStage stage)
            animalTraits=stage.ForAnimal(pawn.def,species);
    }

    void SaveAnimalTraits()
    {
        Scribe_Values.Look(ref straySpecies,"straySpecies");
        Scribe_Values.Look(ref boomStage,"boomStage",2);
        if(Scribe.mode==LoadSaveMode.PostLoadInit && NW.Beast(pawn)) InheritAnimal(null);
    }

    // Zombie bodies have only one life stage. Use the original age for the
    // blast instead of treating every turned boomalope as a newborn.
    void AnimalDeath(Corpse body)
    {
        switch(pawn.kindDef.defName)
        {
            case "NW_Animal_Boomalope":
                GenExplosion.DoExplosion(body.Position,body.Map,Rules.BoomRadius(boomStage),DamageDefOf.Flame,pawn);
                break;
            case "NW_Animal_Boomrat":
                GenExplosion.DoExplosion(body.Position,body.Map,1.9f,DamageDefOf.Flame,pawn);
                break;
            case "NW_Animal_Toxalope" when ModsConfig.BiotechActive:
                GenExplosion.DoExplosion(body.Position,body.Map,boomStage switch {0=>.9f,1=>2.9f,_=>1.9f},
                    DamageDefOf.ToxGas,pawn,postExplosionGasType:GasType.ToxGas);
                break;
        }
    }
}
