using UnityEngine;
namespace Nightwatch;

// Freeze the human render tree before it is discarded. Only asset names,
// colors, item IDs and local transforms go in the save. No live genes,
// human trackers, apparel copies or references to the dead pawn.
internal sealed class SurvivorLayer : IExposable
{
    internal string path, gene, part, anchor, skip;
    internal bool head, body, face, skin;
    internal int item;
    string mask, shader;
    Color color, secondary;
    bool single;
    Vector2 size;
    List<Pose> poses=new();

    internal sealed class Pose : IExposable
    {
        internal int facing, texture;
        internal bool flip;
        internal Matrix4x4 local=Matrix4x4.identity;

        public void ExposeData()
        {
            Scribe_Values.Look(ref facing,"f");
            Scribe_Values.Look(ref texture,"t");
            Scribe_Values.Look(ref flip,"flip");
            // Preserve sub-layer precision and non-uniform scaling in the XZ plane.
            Scribe_Values.Look(ref local.m00,"xx");
            Scribe_Values.Look(ref local.m02,"xz");
            Scribe_Values.Look(ref local.m03,"x");
            Scribe_Values.Look(ref local.m13,"y");
            Scribe_Values.Look(ref local.m20,"zx");
            Scribe_Values.Look(ref local.m22,"zz");
            Scribe_Values.Look(ref local.m23,"z");
        }
    }

    public void ExposeData()
    {
        Scribe_Values.Look(ref path,"path");
        Scribe_Values.Look(ref mask,"mask");
        Scribe_Values.Look(ref shader,"shader");
        Scribe_Values.Look(ref single,"single");
        Scribe_Values.Look(ref color,"color");
        Scribe_Values.Look(ref secondary,"secondary",Color.white);
        Scribe_Values.Look(ref size,"size");
        Scribe_Values.Look(ref gene,"gene");
        Scribe_Values.Look(ref part,"part");
        Scribe_Values.Look(ref anchor,"anchor");
        Scribe_Values.Look(ref skip,"skip");
        Scribe_Values.Look(ref item,"item");
        Scribe_Values.Look(ref head,"head");
        Scribe_Values.Look(ref body,"body");
        Scribe_Values.Look(ref face,"face");
        Scribe_Values.Look(ref skin,"skin");
        Scribe_Collections.Look(ref poses,"poses",LookMode.Deep);
    }

    internal Pose At(Rot4 facing)=>poses.Find(p=>p.facing==facing.AsInt);

    internal Graphic Resolve()
    {
        // A removed content pack should cost only the affected layer.
        if(path.NullOrEmpty() || (ContentFinder<Texture2D>.Get(path,false)==null &&
           (single || !directions.Any(d=>ContentFinder<Texture2D>.Get(path+d,false)!=null)))) return null;
        var material=shader switch {
            "complex"=>ShaderDatabase.CutoutComplex, "hair"=>ShaderDatabase.CutoutHair,
            "skin"=>ShaderDatabase.CutoutSkin, "overlay"=>ShaderDatabase.CutoutWithOverlay,
            null=>ShaderDatabase.Cutout,
            _=>DefDatabase<ShaderTypeDef>.GetNamedSilentFail(shader)?.Shader ?? ShaderDatabase.Cutout
        };
        // GraphicDatabase stores byte colors. Scribe writes Color to three
        // decimals, so restore the byte value before mixing the skin tone.
        var tint=skin ? SurvivorNode.Decay((Color32)color) : color;
        return GraphicDatabase.Get(single ? typeof(Graphic_Single) : typeof(Graphic_Multi),
            path,material,size,tint,secondary,mask);
    }
    static readonly string[] directions={"_south","_north","_east","_west"};

    static string ShaderName(Shader s,PawnRenderNode node)
    {
        if(s==ShaderDatabase.Cutout) return null;
        if(s==ShaderDatabase.CutoutComplex) return "complex";
        if(s==ShaderDatabase.CutoutHair) return "hair";
        if(s==ShaderDatabase.CutoutSkin) return "skin";
        if(s==ShaderDatabase.CutoutWithOverlay) return "overlay";
        return node.Props.shaderTypeDef?.defName ??
            DefDatabase<ShaderTypeDef>.AllDefsListForReading.Find(d=>d.Shader==s)?.defName;
    }

    static SurvivorLayer Describe(PawnRenderNode n,Graphic g)
    {
        var props=n.Props;
        var layer=new SurvivorLayer {
            path=g.path,mask=g.maskPath,single=g is Graphic_Single,shader=ShaderName(g.Shader,n),
            size=g.drawSize,color=g.color,secondary=g.colorTwo,
            body=props.tagDef==PawnRenderNodeTagDefOf.Body,face=props.tagDef==PawnRenderNodeTagDefOf.Head,
            part=n.bodyPart?.def.defName,anchor=n.bodyPart?.woundAnchorTag ?? props.anchorTag,
            skip=props.skipFlag==RenderSkipFlagDefOf.None ? null : props.skipFlag?.defName
        };
        for(var parent=n;parent!=null;parent=parent.parent)
        {
            if(parent.hediff!=null) return null; // injuries are drawn from current anatomy
            if(parent.apparel!=null) layer.item=parent.apparel.thingIDNumber;
            layer.gene ??= parent.gene?.def.defName;
            var tag=parent.Props.tagDef;
            if(tag==PawnRenderNodeTagDefOf.Head || tag==PawnRenderNodeTagDefOf.ApparelHead) layer.head=true;
        }
        layer.skin=layer.item==0 && props.colorType==PawnRenderNodeProperties.AttachmentColorType.Skin;
        return layer;
    }

    internal static List<SurvivorLayer> Capture(Pawn pawn)
    {
        var result=new Dictionary<(PawnRenderNode,Graphic),SurvivorLayer>();
        try
        {
            var tree=pawn.Drawer.renderer.renderTree;
            var parms=PawnDrawParms.Default;
            parms.pawn=pawn;
            parms.matrix=Matrix4x4.identity;
            // Evaluate unmasked, so losing a helmet can reveal hair or horns later.
            if(pawn.genes?.TattoosVisible==false) parms.skipFlags|=RenderSkipFlagDefOf.Tattoos;
            tree.EnsureInitialized(parms.flags);
            var requests=new List<PawnGraphicDrawRequest>();
            foreach(var rot in Rot4.AllRotations)
            {
                parms.facing=rot;
                requests.Clear();
                tree.rootNode?.AppendRequests(parms,requests);
                foreach(var r in requests)
                {
                    var n=r.node;
                    if(r.material==null || r.mesh==null || n.PrimaryGraphic==null || !n.Props.useGraphic) continue;
                    try
                    {
                        var tex=n.Props.flipGraphic && rot.IsHorizontal ? rot.Opposite : rot;
                        var g=n.Graphics.FirstOrDefault(x=>x!=null && x.MatAt(tex)==r.material) ?? n.PrimaryGraphic;
                        if(g.path.NullOrEmpty() || g==BaseContent.BadGraphic) continue;
                        if(!tree.TryGetMatrix(n,parms,out var local)) continue;
                        var mesh=MeshPool.GetMetaData(r.mesh);
                        if(!result.TryGetValue((n,g),out var layer))
                        {
                            layer=Describe(n,g);
                            if(layer==null) continue;
                            result.Add((n,g),layer);
                        }
                        layer.poses.Add(new Pose {facing=rot.AsInt,texture=tex.AsInt,flip=mesh.flipped,
                            local=local*Matrix4x4.Scale(new Vector3(mesh.size.x,1,mesh.size.y))});
                    }
                    catch(Exception e)
                    {
                        Log.WarningOnce($"Nightwatch skipped unsupported render node {n.GetType().Name}: {e.Message}",n.GetType().GetHashCode());
                    }
                }
            }
        }
        catch(Exception e)
        {
            Log.WarningOnce($"Nightwatch using basic survivor graphics: {e}",873402);
            return null;
        }
        return result.Count==0 ? null : result.Values.ToList();
    }
}
