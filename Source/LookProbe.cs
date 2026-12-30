#if NW_TEST
using UnityEngine;
namespace Nightwatch;

public partial class WatchGame
{
    static int lookStage,vestID,helmetID,vestHP;
    static string priorLooks,waitingName,waitingHead;
    static readonly List<Pawn> samples=new();

    // Every drawn piece must be from the pawn or a small zombie detail.
    // This catches a return of separate limb sprites even after amputation.
    static void CheckPawnShape(Pawn z)
    {
        var tree=z.Drawer.renderer.renderTree;
        tree.EnsureInitialized(PawnDrawParms.Default.flags);
        Require(tree.TryGetNodeByTag(PawnRenderNodeTagDefOf.Body,out var node),"no zombie torso");
        var human=(SurvivorNode)node;
        var details=new[]{"Eye","Optic","Socket","Blood","Rips","Neck"}
            .Select(name=>ContentFinder<Texture2D>.Get("Nightwatch/Parts/"+name)).ToHashSet();
        foreach(var rot in Rot4.AllRotations)
        {
            var originals=NW.State(z).look.layers.Where(l=>l.At(rot)!=null)
                .Select(l=>l.Resolve().MatAt(new Rot4(l.At(rot).texture))).ToHashSet();
            foreach(var piece in human.layers[rot.AsInt])
                Require(originals.Contains(piece.material) || details.Contains(piece.material.mainTexture as Texture2D),
                    $"unexpected body piece {piece.material.mainTexture.name} on {z} facing {rot}");
        }
    }

    static string AppearanceOf(Pawn z)
    {
        var a=NW.State(z).look;
        var gear=z.apparel?.WornApparel.Select(i=>$"{i.thingIDNumber}-{i.HitPoints}") ?? Array.Empty<string>();
        return $"{z.thingIDNumber}/{z.Name}/{a.head}/{a.body}/{a.hair}/{a.beard}/{a.skin}/{a.hairColor}/"+
            string.Join(",",z.health.hediffSet.GetMissingPartsCommonAncestors().Select(x=>x.Part.Index))+"/"+string.Join(",",gear);
    }

    void LookProbe(Map map,int n)
    {
        Find.TickManager.CurTimeSpeed=TimeSpeed.Paused;
        var w=map.GetComponent<WatchMap>();
        bool display=GenCommandLine.CommandLineArgPassed("nw-display");
        string Snapshot()=>string.Join("|",w.Zombies.Where(Risen.Person).OrderBy(p=>p.thingIDNumber).Select(AppearanceOf));
        void Reload(string name)
        {
            priorLooks=Snapshot();
            lookStage++;
            step=-1;
            GameDataSaveLoader.SaveGame(name);
            GameDataSaveLoader.LoadGame(name);
        }
        void Finish(){Note("DONE");step=-1;Root.Shutdown();}
        if(GenCommandLine.CommandLineArgPassed("nw-old"))
        {
            if(lookStage==0) {lookStage=1;step=-1;GameDataSaveLoader.LoadGame("Before");return;}
            Require(w.ProbePending>0 && w.Count>0,"old wave lost");
            if(lookStage==1)
            {
                Require(w.Zombies.Where(Risen.Person).All(z=>NW.State(z).look.fadedOutfit && z.apparel?.AnyApparel!=true),"free gear");
                Require(w.Zombies.Any(z=>z.kindDef.defName=="NW_Headless" && !z.health.hediffSet.HasHead),"missing old headless zombie");
                var pending=dead.Single().corpse.InnerPawn;
                waitingName=pending.LabelShort;
                waitingHead=pending.story.headType.defName;
                savedPending=w.ProbePending;
                Reload("Converted");
                return;
            }
            Require(Snapshot()==priorLooks && w.ProbePending==savedPending,"old save changed");
            if(lookStage==2)
            {
                dead.Single().due=NW.Now;
                CheckDead();
                Require(w.Zombies.Any(z=>z.LabelShort==waitingName && NW.State(z).look.head.defName==waitingHead),"waiting corpse identity");
                Reload("ConvertedAgain");
                return;
            }
            Note($"Legacy appearance, waiting corpse and {savedPending} pending arrivals stable across two reloads");
            Finish();
            return;
        }

        var center=map.Center+new IntVec3(20,0,10);
        BodyPartRecord Tag(Pawn p,string id)=>p.RaceProps.body.AllParts.First(x=>x.woundAnchorTag==id);
        void Lose(Pawn p,BodyPartRecord part)=>p.health.AddHediff(HediffDefOf.MissingBodyPart,part);
        void Camera()
        {
            Find.CameraDriver.config.sizeRange=new FloatRange(2f,60f);
            Find.CameraDriver.SetRootPosAndSize(center.ToVector3Shifted(),3.8f);
            Messages.Clear();
        }
        if(lookStage==0)
        {
            if(n==0)
            {
                Find.Storyteller.def=NW.Def<StorytellerDef>("Mara");
                Find.Storyteller.Notify_DefChanged();
                settings.sunlight=0;
                AtHour(map,12);
                foreach(var cell in CellRect.CenteredOn(center,9))
                {
                    map.roofGrid.SetRoof(cell,null);
                    cell.GetEdifice(map)?.Destroy();
                    cell.GetPlant(map)?.Destroy();
                    map.terrainGrid.SetTerrain(cell,TerrainDefOf.Concrete);
                    map.fogGrid.Unfog(cell);
                }
                for(int i=0;i<5;i++)
                {
                    var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,
                        Faction.OfPlayer,fixedGender:i==0?Gender.Male:null,fixedBiologicalAge:34));
                    p.health.Reset();
                    p.apparel.DestroyAll();
                    GenSpawn.Spawn(p,center+new IntVec3(i*2-4,0,0),map);
                    p.Rotation=Rot4.South;
                    samples.Add(p);
                    Apparel Wear(string id)
                    {
                        var d=DefDatabase<ThingDef>.GetNamed("Apparel_"+id);
                        var ap=(Apparel)ThingMaker.MakeThing(d,d.MadeFromStuff?(id=="SimpleHelmet"?ThingDefOf.Steel:ThingDefOf.Cloth):null);
                        ap.HitPoints=ap.MaxHitPoints-17;
                        p.apparel.Wear(ap);
                        return ap;
                    }
                    Wear("Pants");
                    Wear("CollarShirt");
                    if(i==0)
                    {
                        p.story.HairColor=new Color(.84f,.29f,.1f);
                        p.story.hairDef=DefDatabase<HairDef>.AllDefs.First(h=>!h.noGraphic);
                        p.style.beardDef=DefDatabase<BeardDef>.AllDefs.First(h=>!h.noGraphic);
                        Lose(p,Tag(p,"RightShoulder").parts.First(x=>x.def==BodyPartDefOf.Arm));
                        Wear("Jacket").SetColor(new Color(.31f,.60f,.62f));
                    }
                    if(i==1)
                    {
                        var vest=Wear("FlakVest");
                        vestID=vest.thingIDNumber;vestHP=vest.HitPoints;
                        helmetID=Wear("SimpleHelmet").thingIDNumber;
                    }
                    if(i==2)
                    {
                        p.health.AddHediff(DefDatabase<HediffDef>.GetNamed("BionicArm"),Tag(p,"LeftShoulder"));
                        Lose(p,Tag(p,"RightEye"));
                    }
                    if(i==3){Lose(p,Tag(p,"LeftLeg"));Wear("Parka");}
                    if(i==4) Wear("FlakVest");
                    p.Drawer.renderer.SetAllGraphicsDirty();
                }
                Camera();
            }
            if(n==270)
            {
                foreach(var cell in CellRect.CenteredOn(center,7))
                foreach(var item in cell.GetThingList(map).Where(t=>t.def.category==ThingCategory.Item).ToArray())
                    item.Position=center+IntVec3.North*9;
            }
            foreach(var p in samples) p.Rotation=Rot4.South;
            if(display && n==295) ScreenshotTaker.TakeNonSteamShot("Alive");
            if(n<310) return;
            for(int i=0;i<samples.Count;i++)
            {
                var p=samples[i];
                var a=SurvivorLook.From(p);
                var pos=p.Position;
                Fever.Infect(p,p.RaceProps.body.corePart);
                var dyes=p.apparel.WornApparel.ToDictionary(x=>x.thingIDNumber,x=>x.DrawColor);
                p.Kill(null);
                if(i==4)
                {
                    // Keep the comparison shots clear of the discarded outfit.
                    var removed=p.apparel.WornApparel.ToArray();
                    p.Corpse.Strip();
                    foreach(var item in removed)
                    {
                        Require(item.Spawned,"pre-strip failed");
                        item.Position=center+IntVec3.North*9;
                    }
                }
                int count=p.apparel.WornApparelCount;
                var z=NW.Spawn(map,pos,"Test"+i,former:p);
                p.Corpse.Destroy();
                samples[i]=z;
                var b=NW.State(z).look;
                Require(b.layers?.Any(l=>l.face)==true && b.layers.Any(l=>l.body),"missing captured head or body");
                foreach(var item in z.apparel?.WornApparel ?? new List<Apparel>())
                {
                    Require(b.Dye(item)==dyes[item.thingIDNumber],"original dye lost");
                    if(item.WornGraphicPath.NullOrEmpty()) continue;
                    var layer=b.layers.First(l=>l.item==item.thingIDNumber);
                    Require(layer.Resolve().color==(Color)(Color32)dyes[item.thingIDNumber] &&
                        Rot4.AllRotations.All(r=>layer.At(r)!=null),$"outfit changed {item} {layer.path} {layer.Resolve().color} vs {dyes[item.thingIDNumber]}");
                }
                Require(b.head==a.head && b.hair==a.hair && b.beard==a.beard && a.body==b.body && a.hairColor==b.hairColor,"identity");
                Require((z.apparel?.WornApparelCount??0)==count && (i!=4 || count==0),"transfer or pre-strip");
                z.Rotation=Rot4.South;
            }
            Note("Identity, gear transfer and pre-stripping passed");
            Reload("AfterRise");return;
        }
        if(n==0)
        {
            Require(Snapshot()==priorLooks,"changed after reload: "+priorLooks+" now "+Snapshot());
            samples.Clear();
            samples.AddRange(w.Zombies.OrderBy(p=>p.Name.ToString()));
            if(display)
            {
                foreach(var z in samples) CheckPawnShape(z);
                Note("Original pawn silhouette in all four directions, stage "+lookStage);
            }
            Camera();
        }
        var armored=samples[1];
        if(lookStage==1)
        {
            if(display && (n-=300)<0) return;
            if(n<140 && n%36==0)
            {
                Messages.Clear();
                foreach(var z in samples) z.Rotation=new Rot4((2+n/36)%4);
            }
            if(display && n<140 && n%36==23) ScreenshotTaker.TakeNonSteamShot("Risen"+samples[0].Rotation.AsInt);
            if(n<140) return;
            if(n>140)
            {
                if(n==158 && display) ScreenshotTaker.TakeNonSteamShot("LiveLoss");
                if(n==180) Reload("AfterLoss");
                return;
            }
            var vest=armored.apparel.WornApparel.Single(i=>i.thingIDNumber==vestID);
            Require(vest.HitPoints==vestHP && vest.Wearer==armored,"condition lost");
            if(display)
                Require(armored.Drawer.renderer.renderTree.TryGetNodeByTag(PawnRenderNodeTagDefOf.Body,out var node) &&
                    node is SurvivorNode human && human.coveredByHat.All(mask=>mask.HasFlag(RenderSkipFlagDefOf.Hair)),
                    "helmet must hide hair on every side");
            bool resisted=false;
            for(int k=0;k<8 && !resisted;k++)
            {
                var def=DamageDefOf.Bullet;
                resisted=ArmorUtility.GetPostArmorDamage(armored,10,0,armored.RaceProps.body.corePart,ref def,out _,out _)<10;
            }
            Require(resisted && vest.HitPoints<vestHP,"armor protection and wear");
            Lose(armored,armored.RaceProps.body.AllParts.First(x=>x.def==BodyPartDefOf.Head));
            NW.State(armored).Notify_PawnPostApplyDamage(new DamageInfo(DamageDefOf.Cut,15),15);
            Lose(samples[2],Tag(samples[2],"RightShoulder"));
            Lose(samples[4],samples[4].RaceProps.body.AllParts.First(p=>p.def.defName=="Hand"));
            Lose(samples[4],samples[4].RaceProps.body.AllParts.Last(p=>p.def.defName=="Foot"));
            Require(!armored.Dead && map.listerThings.AllThings.Count(t=>t.thingIDNumber==helmetID)==1,"helmet drop");
            Require(samples[2].health.hediffSet.hediffs.Any(h=>h.def.defName=="BionicArm"),"missing bionic arm");
            Note("Vest mitigated damage, lost durability, helmet fell once");
            foreach(var z in samples) z.Rotation=Rot4.South;
            Messages.Clear();
            return;
        }
        if(display && (n-=300)<0) return;
        if(display && n==24) ScreenshotTaker.TakeNonSteamShot("Injuries");
        if(n<45)return;
        Require(map.listerThings.AllThings.Count(t=>t.thingIDNumber==helmetID)==1,"helmet missing on reload");
        armored.Kill(null);
        var body=armored.Corpse;
        Require(body.AnythingToStrip() && armored.apparel.WornApparel.Any(i=>i.thingIDNumber==vestID),"corpse cannot be stripped");
        body.Strip();
        Require(map.listerThings.AllThings.Count(t=>t.thingIDNumber==vestID)==1,"vest dropped incorrectly");
        var exposed=samples[0];
        var covered=samples[3];
        var burned=exposed.apparel.WornApparel.First();
        var kept=covered.apparel.WornApparel.First();
        exposed.Kill(null);covered.Kill(null);
        map.roofGrid.SetRoof(covered.Corpse.Position,RoofDefOf.RoofConstructed);
        settings.sunlight=100;
        for(int k=0;k<20;k++) w.ProbeSun();
        Require(burned.Destroyed && !kept.Destroyed && kept.Wearer==covered,"sunlight or roof");
        Note("Stripping, sunlight, roof and reload passed");
        Finish();
    }
}
public partial class WatchMap { public void ProbeSun()=>BurnRemains(); }
#endif
