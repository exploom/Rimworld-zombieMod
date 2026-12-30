#if NW_TEST
using UnityEngine;
namespace Nightwatch;

public partial class WatchGame
{
    static int xenoStage;
    static readonly Dictionary<int,string> expectedLayers=new();
    static string Signature(SurvivorLook look)
    {
        Require(look.layers!=null && look.layers.Any(l=>l.face) && look.layers.Any(l=>l.body),"no capture "+look.xenotype);
        return string.Join("|",look.layers.Select(l=>{
            var g=l.Resolve();
            Require(g!=null && g!=BaseContent.BadGraphic,"missing graphic "+l.path);
            return $"{l.path}/{l.item}/{l.gene}/{g.color}/{g.colorTwo}/"+
                string.Join(",",Rot4.AllRotations.Select(r=>l.At(r)?.local.ToString()));
        }));
    }

    void XenotypeProbe(Map map,int n)
    {
        Find.TickManager.CurTimeSpeed=TimeSpeed.Paused;
        settings.sunlight=0;
        var center=map.Center+new IntVec3(18,0,8);
        var cases=DefDatabase<XenotypeDef>.AllDefsListForReading.ToList();
        cases.Add(XenotypeDefOf.Baseliner); // custom mix as the final sample
        var watch=map.GetComponent<WatchMap>();
        bool display=GenCommandLine.CommandLineArgPassed("nw-display");
        void Next(string save)
        {
            xenoStage++;
            step=-1;
            GameDataSaveLoader.SaveGame(save);
            GameDataSaveLoader.LoadGame(save);
        }
        if(n==0)
        {
            Require(ModsConfig.BiotechActive && cases.Count>=11,"Biotech required");
            if(xenoStage==0)
            {
                AtHour(map,12);
                foreach(var cell in CellRect.CenteredOn(center,10))
                {
                    cell.GetEdifice(map)?.Destroy();
                    cell.GetPlant(map)?.Destroy();
                    map.roofGrid.SetRoof(cell,null);
                    map.terrainGrid.SetTerrain(cell,TerrainDefOf.Concrete);
                    map.fogGrid.Unfog(cell);
                }
                for(int i=0;i<cases.Count;i++)
                {
                    var type=cases[i];
                    var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,
                        Faction.OfPlayer,forceGenerateNewPawn:true,fixedBiologicalAge:34,forcedXenotype:type));
                    Require(p.genes.Xenotype==type,"wrong xenotype "+type);
                    if(i==cases.Count-1)
                    {
                        foreach(string gene in new[]{"Ears_Pig","Headbone_MiniHorns","Tail_Furry"})
                            p.genes.AddGene(DefDatabase<GeneDef>.GetNamed(gene),true);
                    }
                    p.health.Reset();
                    p.apparel.DestroyAll();
                    GenSpawn.Spawn(p,center+new IntVec3((i%6)*2-5,0,2-(i/6)*2),map);
                    foreach(var id in new[]{"Pants","CollarShirt",i%2==0?"Jacket":"Duster"})
                    {
                        var d=DefDatabase<ThingDef>.GetNamed("Apparel_"+id);
                        var item=(Apparel)ThingMaker.MakeThing(d,ThingDefOf.Cloth);
                        item.SetColor(Color.HSVToRGB((i*.137f)%1f,.62f,.85f));
                        p.apparel.Wear(item);
                    }
                    p.health.AddHediff(NW.Def<HediffDef>("Fever"));
                    p.Rotation=Rot4.South;
                    samples.Add(p);
                }
            }
            if(xenoStage==1)
            {
                Require(dead.Count==cases.Count,"waiting corpse count "+dead.Count);
                foreach(var c in dead)
                {
                    var p=c.corpse.InnerPawn;
                    var a=p.health.hediffSet.hediffs.OfType<Fever>().Single().beforeDeath;
                    Require(Signature(a)==expectedLayers[p.thingIDNumber],"waiting graphics "+a.xenotype+" "+expectedLayers[p.thingIDNumber]+" now "+Signature(a));
                    var z=NW.Spawn(map,c.corpse.Position,p.LabelShort,former:p);
                    expectedLayers[z.thingIDNumber]=expectedLayers[p.thingIDNumber];
                    c.corpse.Destroy();
                }
                dead.Clear();
                Next("XenotypesRisen");
                return;
            }
            if(xenoStage==2)
            {
                Require(watch.Count==cases.Count,"missing returned pawns");
                foreach(var z in watch.Zombies)
                {
                    var a=NW.State(z).look;
                    Require(Signature(a)==expectedLayers[z.thingIDNumber],"changed after reload "+a.xenotype);
                    Require(z.apparel.WornApparelCount==3 && z.apparel.WornApparel.All(i=>i.WornByCorpse),"apparel loss");
                    z.Rotation=Rot4.South;
                }
            }
            Find.CameraDriver.config.sizeRange=new FloatRange(2f,60f);
            Find.CameraDriver.SetRootPosAndSize(center.ToVector3Shifted()+Vector3.back*(cases.Count>18?1:0),cases.Count>24?6.7f:4.8f);
            Messages.Clear();
        }
        if(xenoStage==0)
        {
            Messages.Clear();
            foreach(var p in samples) p.Rotation=Rot4.South;
            if(n==190 && display) ScreenshotTaker.TakeNonSteamShot("XenoLiving");
            if(n<210) return;
            foreach(var p in samples)
            {
                p.Kill(null);
                var a=p.health.hediffSet.hediffs.OfType<Fever>().Single().beforeDeath;
                expectedLayers[p.thingIDNumber]=Signature(a);
                var genes=a.layers.Where(l=>l.gene!=null).Select(l=>l.gene).Distinct().ToList();
                Note($"{a.xenotype}: {a.layers.Count} layers, genes {string.Join(",",genes)}");
                if(a.xenotype is "Yttakin" or "Pigskin" or "Impid" or "VRESaurids_Saurid")
                    Require(genes.Count>0,"missing gene layers "+a.xenotype);
                if(p==samples.Last()) Require(genes.Count>=3,"missing custom genes");
            }
            samples.Clear();
            Next("XenotypesWaiting");
            return;
        }
        if(display && n<320)
        {
            Messages.Clear();
            if(n>=160 && n%40==0)
                foreach(var z in watch.Zombies) z.Rotation=new Rot4((n/40+2)%4);
            if(n>=160 && n%40==25) ScreenshotTaker.TakeNonSteamShot("XenoRisen"+watch.Zombies.First().Rotation.AsInt);
            return;
        }
        if(display)
        foreach(var z in watch.Zombies)
        {
            var look=NW.State(z).look;
            var tree=z.Drawer.renderer.renderTree;
            tree.EnsureInitialized(PawnDrawParms.Default.flags);
            Require(tree.TryGetNodeByTag(PawnRenderNodeTagDefOf.Body,out var node),"no body node");
            var human=(SurvivorNode)node;
            foreach(var layer in look.layers.Where(l=>l.item!=0 || l.gene!=null))
            foreach(var facing in Rot4.AllRotations)
            {
                var pose=layer.At(facing);
                if(pose==null) continue;
                var mat=layer.Resolve().MatAt(new Rot4(pose.texture));
                Require(human.layers[facing.AsInt].Any(piece=>piece.material==mat && piece.local==pose.local),
                    $"missing rendered layer {look.xenotype} {layer.path} {facing}");
            }
        }
        Note($"Verified {cases.Count-1} xenotypes and one custom mix with gear through two reloads");
        Note("DONE");step=-1;Root.Shutdown();
    }
}
#endif
