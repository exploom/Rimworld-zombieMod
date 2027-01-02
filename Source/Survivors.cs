using UnityEngine;
namespace Nightwatch;

// Only identity belongs here. Apparel lives in the normal tracker, anatomy
// in the hediff set. Never keep a reference to the destroyed human pawn.
public sealed class SurvivorLook : IExposable
{
    public BodyTypeDef body;
    public HeadTypeDef head;
    public HairDef hair;
    public BeardDef beard;
    public Color skin, hairColor, rags;
    public bool fadedOutfit;
    public float bodySize=1.5f, headSize=1.5f;
    internal List<SurvivorLayer> layers;
    internal Color allegiance;
    internal string xenotype;
    Dictionary<int,Color> dyes;
    List<int> dyeKeys;
    List<Color> dyeValues;

    public void ExposeData()
    {
        Scribe_Defs.Look(ref body,"body");
        Scribe_Defs.Look(ref head,"head");
        Scribe_Defs.Look(ref hair,"hair");
        Scribe_Defs.Look(ref beard,"beard");
        Scribe_Values.Look(ref skin,"skin");
        Scribe_Values.Look(ref hairColor,"hairColor");
        Scribe_Values.Look(ref rags,"rags");
        Scribe_Values.Look(ref fadedOutfit,"ragsVisible");
        Scribe_Values.Look(ref bodySize,"bodySize",1.5f);
        Scribe_Values.Look(ref headSize,"headSize",1.5f);
        Scribe_Values.Look(ref xenotype,"xenotype");
        Scribe_Values.Look(ref allegiance,"allegiance");
        Scribe_Collections.Look(ref layers,"layers",LookMode.Deep);
        Scribe_Collections.Look(ref dyes,"outfitDyes",LookMode.Value,LookMode.Value,ref dyeKeys,ref dyeValues);
    }

    public static SurvivorLook Capture(Pawn p)
    {
        var look=From(p);
        look.xenotype=p.genes?.Xenotype?.defName;
        look.allegiance=p.Faction?.AllegianceColor ?? Color.clear;
        if(!p.Dead) look.dyes=p.apparel?.WornApparel.ToDictionary(i=>i.thingIDNumber,i=>i.DrawColor);
        look.layers=SurvivorLayer.Capture(p);
        // Some xenotypes scale the entire body at the render node instead
        // of changing the life-stage width. Keep the torso and wound positions aligned.
        if(look.layers?.Find(l=>l.body)?.At(Rot4.South) is { } torso)
        {
            var width=Mathf.Abs(torso.local.m00);
            if(width>.01f) look.bodySize=width;
        }
        // A corpse already waiting in an older save has no pre-death record.
        // Rebuild its gear from the items to avoid baking in corpse colors.
        if(p.Dead) look.layers?.RemoveAll(l=>l.item!=0);
        return look;
    }

    internal Color Dye(Apparel item)
    {
        if(dyes!=null && dyes.TryGetValue(item.thingIDNumber,out var saved)) return saved;
        // Older saves only have the item. Recover its style, dye or fabric
        // without changing the corpse-worn flag or touching the actual item.
        if(!item.WornByCorpse) return item.DrawColor;
        if(item.StyleDef!=null && item.StyleDef.color!=default) return item.StyleDef.color;
        if(item.GetComp<CompColorable>() is {Active:true} dyed) return dyed.Color;
        foreach(var comp in item.AllComps)
            if(comp.ForceColor() is Color c) return c;
        return item.Stuff!=null ? item.def.GetColorForStuff(item.Stuff) : item.def.graphicData?.color ?? Color.white;
    }

    public static SurvivorLook From(Pawn p)
    {
        var story=p.story;
        return new SurvivorLook {
            body=story.bodyType,head=story.headType,hair=story.hairDef,beard=p.style?.beardDef,
            skin=story.SkinColor,hairColor=story.HairColor,
            bodySize=HumanlikeMeshPoolUtility.HumanlikeBodyWidthForPawn(p),
            headSize=HumanlikeMeshPoolUtility.HumanlikeHeadWidthForPawn(p)
        };
    }

    // A bounded palette keeps the shared material cache small even on large maps.
    static readonly Color32[] skins={new(239,202,162,255),new(195,147,103,255),new(122,83,62,255),
        new(88,60,49,255),new(216,162,126,255),new(167,115,77,255)};
    static readonly Color32[] hairs={new(44,33,28,255),new(34,35,38,255),new(108,69,44,255),
        new(165,76,38,255),new(197,165,104,255),new(134,126,117,255),new(221,207,175,255)};
    static readonly Color32[] cloth={new(87,110,117,255),new(153,91,75,255),new(181,146,85,255),
        new(98,111,77,255),new(109,90,118,255),new(68,79,91,255),new(168,160,142,255)};
    static HeadTypeDef[] heads;
    static HairDef[] styles;
    static BeardDef[] beards;
    public static SurvivorLook Generate(int id)
    {
        heads ??= DefDatabase<HeadTypeDef>.AllDefsListForReading.Where(x=>x.randomChosen && x.requiredGenes.NullOrEmpty()
            && !x.graphicPath.NullOrEmpty() && x.modContentPack?.IsCoreMod==true).ToArray();
        styles ??= DefDatabase<HairDef>.AllDefsListForReading.Where(x=>x.modContentPack?.IsCoreMod==true && !x.noGraphic).ToArray();
        beards ??= DefDatabase<BeardDef>.AllDefsListForReading.Where(x=>x.modContentPack?.IsCoreMod==true && !x.noGraphic).ToArray();
        var random=new System.Random(id ^ 0x5171CE);
        T Pick<T>(T[] values) => values.Length==0 ? default : values[random.Next(values.Length)];
        var head=Pick(heads) ?? DefDatabase<HeadTypeDef>.AllDefsListForReading[0];
        bool female=head.gender==Gender.Female;
        return new SurvivorLook {
            head=head, body=random.Next(10) switch {
                0=>BodyTypeDefOf.Fat,1=>BodyTypeDefOf.Hulk,2 or 3=>BodyTypeDefOf.Thin,
                _=>female?BodyTypeDefOf.Female:BodyTypeDefOf.Male },
            hair=random.Next(9)==0?null:Pick(styles),beard=!female && random.Next(3)==0?Pick(beards):null,
            hairColor=Pick(hairs),skin=Pick(skins),rags=Pick(cloth),fadedOutfit=true
        };
    }
}

public partial class Risen
{
    internal SurvivorLook look;
    // Verse removes apparel that no longer fits before damage notifications.
    // Track original items until they are dropped, stripped or destroyed.
    List<Apparel> fitted;

    internal static bool Person(Pawn p) => p.kindDef?.defName is "NW_Risen" or "NW_Returned" or "NW_Headless";

    List<int> pendingGear;
    void SaveAppearance()
    {
        Scribe_Deep.Look(ref look,"nwSurvivor");
        if(pendingGear!=null || Scribe.mode!=LoadSaveMode.Saving)
            Scribe_Collections.Look(ref pendingGear,"nwPendingGear",LookMode.Value);
        if(Scribe.mode!=LoadSaveMode.PostLoadInit || !Person(pawn)) return;
        look ??= SurvivorLook.Generate(pawn.thingIDNumber);
        if(look.body==null || look.head==null)
        {
            var other=SurvivorLook.Generate(pawn.thingIDNumber);
            look.body ??= other.body;
            look.head ??= other.head;
        }
        RememberGear();
        pawn.Drawer.renderer.SetAllGraphicsDirty();
    }

    internal void Dress(Pawn former,Map map,IntVec3 at,int waveNight)
    {
        look=former?.story==null ? SurvivorLook.Generate(pawn.thingIDNumber) :
            former.health.hediffSet.hediffs.OfType<Fever>().FirstOrDefault(f=>f.beforeDeath!=null)?.beforeDeath
            ?? SurvivorLook.Capture(former);
        if(former?.apparel?.AnyApparel==true)
        {
            var source=former.apparel;
            pawn.apparel ??= new Pawn_ApparelTracker(pawn);
            foreach(var item in source.WornApparel.ToArray())
            {
                bool locked=source.IsLocked(item);
                // This is the same body, including child-sized and biocoded
                // clothing. Transfer ownership intact, without re-equipping a copy.
                if(
#if NW_TEST
                   !blockGearDrop &&
#endif
                   ApparelUtility.HasPartsToWear(pawn,item.def) &&
                   source.GetDirectlyHeldThings().TryTransferToContainer(item,pawn.apparel.GetDirectlyHeldThings(),1,false)==1)
                {
                    if(locked) pawn.apparel.Lock(item);
                    continue;
                }
                // Save unmatched gear in inventory before the old corpse is destroyed.
                pawn.inventory ??= new Pawn_InventoryTracker(pawn);
                if(source.GetDirectlyHeldThings().TryTransferToContainer(item,pawn.inventory.innerContainer,1,false)==1)
                {
                    if(!TryReleaseGear(item,at,map)) (pendingGear??=new()).Add(item.thingIDNumber);
                }
                else if(!source.TryDrop(item,out _,at,false))
                    Log.Error($"Nightwatch could not transfer or drop {item} near {at} on {map}.");
            }
        }
        else if(former==null && waveNight>0)
        {
            var random=new System.Random(pawn.thingIDNumber ^ 0x153DE);
            Rand.PushState(pawn.thingIDNumber);
            try
            {
                pawn.apparel ??= new Pawn_ApparelTracker(pawn);
                void Equip(string id,bool cloth)
                {
                    if(id==null) return;
                    var def=DefDatabase<ThingDef>.GetNamed(id);
                    if(!ApparelUtility.HasPartsToWear(pawn,def)) return;
                    var stuff=def.MadeFromStuff?(cloth?ThingDefOf.Cloth:ThingDefOf.Steel):null;
                    var item=(Apparel)ThingMaker.MakeThing(def,stuff);
                    if(cloth) item.SetColor(look.rags);
                    item.HitPoints=Math.Max(1,item.MaxHitPoints*random.Next(24,cloth?49:66)/100);
                    item.WornByCorpse=def.apparel.careIfWornByCorpse;
                    pawn.apparel.Wear(item);
                }
                string armor=Rules.WaveArmor(waveNight,random.Next(100),random.Next(100));
                Equip("Apparel_Pants",true);
                Equip(random.Next(2)==0?"Apparel_BasicShirt":"Apparel_CollarShirt",true);
                if(random.Next(3)==0 && armor!="Apparel_FlakVest")
                    Equip(random.Next(2)==0?"Apparel_Jacket":"Apparel_Parka",true);
                Equip(armor,false);
                look.fadedOutfit=false;
            }
            finally {Rand.PopState();}
        }
        RememberGear();
    }

#if NW_TEST
    internal static bool blockGearDrop;
#endif
    bool TryReleaseGear(Apparel item,IntVec3 cell,Map map)
    {
#if NW_TEST
        if(blockGearDrop) return false;
#endif
        return pawn.inventory.innerContainer.TryDrop(item,cell,map,ThingPlaceMode.Near,out _);
    }

    internal void ReleaseGear()
    {
        if(pendingGear==null) return;
        for(int i=pendingGear.Count-1;i>=0;i--)
        {
            int id=pendingGear[i];
            if(pawn.inventory?.innerContainer.FirstOrDefault(t=>t.thingIDNumber==id) is not Apparel gear ||
                TryReleaseGear(gear,pawn.Position,pawn.Map)) pendingGear.RemoveAt(i);
        }
        if(pendingGear.Count==0) pendingGear=null;
    }

    void RememberGear()
    {
        if(pawn.apparel?.AnyApparel==true) fitted=new List<Apparel>(pawn.apparel.WornApparel);
    }

    public override void Notify_PawnCorpseSpawned()
    {
        base.Notify_PawnCorpseSpawned();
        DropDetached();
    }

    internal void DropDetached()
    {
        if(fitted==null || fitted.Count==0 || fitted.Count==pawn.apparel?.WornApparelCount) return;
        for(int i=fitted.Count-1;i>=0;i--)
        {
            var item=fitted[i];
            if(item.Wearer==pawn) continue;
            if(!item.Destroyed && !item.Spawned && item.holdingOwner==null &&
                !ApparelUtility.HasPartsToWear(pawn,item.def))
            {
                var location=pawn.Corpse as Thing ?? pawn;
                if(location.MapHeld==null || !GenPlace.TryPlaceThing(item,location.PositionHeld,location.MapHeld,ThingPlaceMode.Near)) continue;
            }
            fitted.RemoveAt(i);
        }
    }
}
