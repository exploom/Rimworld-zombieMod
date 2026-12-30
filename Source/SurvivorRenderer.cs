using UnityEngine;
namespace Nightwatch;

// The ordinary zombie and the mutants share a race. Keep the normal
// animal body path for any kind without a human appearance.
public sealed class SurvivorNode : PawnRenderNode_AnimalPart_Body
{
    internal readonly record struct Piece(Material material,Mesh mesh,Matrix4x4 local,RenderSkipFlagDef skip,bool hat);
    internal List<Piece>[] layers;
    internal Color allegiance;
    internal readonly ulong[] coveredByHat=new ulong[4];

    public SurvivorNode(Pawn p,PawnRenderNodeProperties properties,PawnRenderTree tree)
        :base(p,properties,tree) {}

    public override GraphicMeshSet MeshSetFor(Pawn p)
    {
        if(!Risen.Person(p)) return base.MeshSetFor(p);
        float size=NW.State(p)?.look?.bodySize ?? 1.5f;
        return MeshPool.GetMeshSetForSize(size,size);
    }

    public override Graphic GraphicFor(Pawn p)
    {
        var look=Risen.Person(p) ? NW.State(p)?.look : null;
        if(look==null) return base.GraphicFor(p);
        return look.layers?.Find(l=>l.body)?.Resolve() ??
            GraphicDatabase.Get<Graphic_Multi>(look.body.bodyNakedGraphicPath,
                ShaderDatabase.Cutout,Vector2.one,Decay(look.skin));
    }

    internal static Color Decay(Color skin) =>
        Color.Lerp(skin,new Color(.39f,.53f,.38f),.57f);

    protected override IEnumerable<Graphic> GraphicsFor(Pawn p)
    {
        layers=null;
        yield return GraphicFor(p);
        var look=Risen.Person(p) ? NW.State(p)?.look : null;
        if(look==null) yield break;
        allegiance=look.allegiance;
        // This runs during graphics initialization. No content loads, apparel
        // lookups or health scans are needed during parallel drawing.
        var layout=new Outfit(p,look,coveredByHat);
        layers=new List<Piece>[4];
        foreach(var facing in Rot4.AllRotations)
        {
            var parts=layers[facing.AsInt]=new List<Piece>(12);
            layout.Compose(facing,parts);
        }
    }

    sealed class Outfit
    {
        readonly Pawn pawn;
        readonly SurvivorLook look;
        readonly List<(Graphic graphic,bool onHead)> clothes=new();
        readonly List<(SurvivorLayer layer,Graphic graphic,RenderSkipFlagDef skip)> original=new();
        readonly HashSet<string> wounded=new();
        readonly Graphic head,hair,beard;
        readonly float scale;
        readonly bool hasHead;
        readonly HediffSet health;
        Rot4 facing;
        List<Piece> parts;
        int direction;

        public Outfit(Pawn pawn,SurvivorLook look,ulong[] hidden)
        {
            this.pawn=pawn;
            this.look=look;
            health=pawn.health.hediffSet;

            scale=look.bodySize/1.5f;
            hasHead=health.HasHead && !Remains.Headless(pawn);
            foreach(var h in health.hediffs)
            {
                if(h is not (Hediff_MissingPart or Hediff_Injury)) continue;
                for(var part=h.Part;part!=null;part=part.parent)
                {
                    if(Replacement(part)!=null) break;
                    if(part.woundAnchorTag is "LeftShoulder" or "RightShoulder" or "LeftLeg" or "RightLeg")
                    {
                        wounded.Add(part.woundAnchorTag);
                        break;
                    }
                }
            }
            Array.Clear(hidden);
            if(look.layers!=null)
            foreach(var layer in look.layers)
            {
                if(layer.body || (layer.head && !hasHead)) continue;
                if(layer.item!=0 && pawn.apparel?.WornApparel.Any(i=>i.thingIDNumber==layer.item)!=true) continue;
                var part=layer.anchor.NullOrEmpty()?null:Part(layer.anchor);
                if(part==null && !layer.part.NullOrEmpty())
                    part=pawn.RaceProps.body.AllParts.Find(p=>p.def.defName==layer.part);
                if(part!=null && (health.PartIsMissing(part) || Replacement(part)!=null)) continue;
                var graphic=layer.Resolve();
                if(graphic==null) continue;
                var skip=layer.skip.NullOrEmpty()?null:DefDatabase<RenderSkipFlagDef>.GetNamedSilentFail(layer.skip);
                original.Add((layer,graphic,skip));
            }
            if(pawn.apparel!=null)
            foreach(var item in pawn.apparel.WornApparel)
            {
                var props=item.def.apparel;
                bool hat=props.LastLayer==ApparelLayerDefOf.Overhead;
                bool onHead=hat || props.LastLayer==ApparelLayerDefOf.EyeCover;
                if(onHead && !hasHead) continue;
                MaskHeadgear(props,hidden);
                if(original.Any(o=>o.layer.item==item.thingIDNumber)) continue;
                if(!ApparelGraphicRecordGetter.TryGetGraphicApparel(item,look.body,false,out var g)) continue;
                var worn=g.graphic;
                if(worn is Graphic_Multi && item.WornByCorpse)
                    worn=worn.GetColoredVersion(worn.Shader,look.Dye(item),worn.colorTwo);
                clothes.Add((worn,onHead));
            }
            if(!hasHead || original.Any(o=>o.layer.face)) return;
            head=look.head.GetGraphic(pawn,Decay(look.skin));
            hair=look.hair?.GraphicFor(pawn,look.hairColor);
            beard=look.beard?.GraphicFor(pawn,look.hairColor);
        }

        // The game only applies apparel visibility rules to humanlike races.
        // Resolve them here once per outfit, including open visors in profile.
        static void MaskHeadgear(ApparelProperties props,ulong[] hidden)
        {
            ulong mask=0;
            if(props.renderSkipFlags!=null)
            {
                foreach(var flag in props.renderSkipFlags)
                    if(flag!=RenderSkipFlagDefOf.None) mask|=flag;
            }
            else if(props.bodyPartGroups.Contains(BodyPartGroupDefOf.FullHead))
                mask=(ulong)RenderSkipFlagDefOf.Hair | RenderSkipFlagDefOf.Beard | RenderSkipFlagDefOf.Eyes;
            else if(props.bodyPartGroups.Contains(BodyPartGroupDefOf.UpperHead))
                mask=RenderSkipFlagDefOf.Hair;
            for(int i=0;i<4;i++)
            {
                hidden[i]|=mask;
                if(props.forceEyesVisibleForRotations.Contains(i)) hidden[i]&=~(ulong)RenderSkipFlagDefOf.Eyes;
            }
        }

        static Graphic Detail(string name,Color color) => GraphicDatabase.Get<Graphic_Single>(
            "Nightwatch/Parts/"+name,ShaderDatabase.Cutout,Vector2.one,color);

        void Add(Graphic graphic,float x,float z,float width,float height,float layer,
            RenderSkipFlagDef skip=null,bool hat=false)
        {
            if(graphic==null) return;
            bool mirror=((facing==Rot4.West && graphic.WestFlipped) || (facing==Rot4.East && graphic.EastFlipped));
            var mesh=mirror?MeshPool.GridPlaneFlip(Vector2.one):MeshPool.GridPlane(Vector2.one);
            var local=Matrix4x4.TRS(new Vector3(x*scale,PawnRenderUtility.AltitudeForLayer(layer),z*scale),
                Quaternion.identity,new Vector3(width*scale,1,height*scale));
            parts.Add(new Piece(graphic.MatAt(facing),mesh,local,skip,hat));
        }

        void Mark(string name,float x,float z,float size,float layer) =>
            Add(Detail(name,Color.white),x,z,size,size,layer);

        BodyPartRecord Part(string tag) => pawn.RaceProps.body.AllParts.Find(x=>x.woundAnchorTag==tag);
        Hediff_AddedPart Replacement(BodyPartRecord part) =>
            health.hediffs.OfType<Hediff_AddedPart>().FirstOrDefault(x=>x.Part==part);
        // Keep the normal pawn silhouette. RimWorld supplies the position on
        // the torso for each visible shoulder and hip for this body and facing.
        void Wounds()
        {
            if(look.body.woundAnchors==null || wounded.Count==0) return;
            foreach(var anchor in look.body.woundAnchors)
            {
                if(anchor.rotation!=facing || !wounded.Contains(anchor.tag)) continue;
                Mark("Blood",anchor.offset.x,anchor.offset.z,.17f,31);
            }
        }

        void Face()
        {
            float x=direction*look.body.headOffset.x, z=look.body.headOffset.y;
            float size=look.headSize/scale;
            var face=original.Find(o=>o.layer.face).layer?.At(facing);
            if(face!=null)
            {
                x=face.local.m03/scale;
                z=face.local.m23/scale;
                size=Mathf.Abs(face.local.m00)/scale;
            }
            if(!hasHead)
            {
                Mark("Neck",x,.145f,.27f,54);
                return;
            }
            Add(head,x,z,size,size,50);
            if(facing!=Rot4.North)
            {
                Mark("Blood",x+direction*.12f-.035f,z-.158f,.175f,53);
                foreach(bool left in new[]{false,true})
                {
                    if(facing.IsHorizontal && left!=(direction<0)) continue;
                    var part=Part(left?"LeftEye":"RightEye");
                    if(part==null) continue;
                    float dx=direction==0?(left?.095f:-.095f):direction*(look.head.eyeOffsetEastWest?.x??.15f);
                    string name=Replacement(part)!=null?"Optic":health.PartIsMissing(part)?"Socket":"Eye";
                    if(name=="Eye" && original.Any(o=>o.layer.anchor==part.woundAnchorTag &&
                        o.layer.gene!=null && o.layer.At(facing)!=null)) continue;
                    float eyeSize=(name=="Socket"?.145f:.114f)*size/1.5f;
                    Add(Detail(name,Color.white),x+dx*size/1.5f,z-.08f*size/1.5f,eyeSize,eyeSize,55,skip:RenderSkipFlagDefOf.Eyes);
                }
                if(beard!=null)
                {
                    var offset=look.head.beardOffset+look.beard.GetOffset(look.head,facing);
                    var mesh=look.head.beardMeshSize*size/1.5f;
                    Add(beard,x+offset.x+direction*look.head.beardOffsetXEast,z+offset.z,mesh.x,mesh.y,58,skip:RenderSkipFlagDefOf.Beard);
                }
            }
            var hairMesh=look.head.hairMeshSize*size/1.5f;
            Add(hair,x,z,hairMesh.x,hairMesh.y,60,skip:RenderSkipFlagDefOf.Hair);
            float layer=68;
            foreach(var piece in clothes)
                if(piece.onHead) Add(piece.graphic,x,z,size,size,layer+=2,hat:true);
        }

        internal void Compose(Rot4 rot,List<Piece> output)
        {
            facing=rot;
            direction=rot==Rot4.East?1:rot==Rot4.West?-1:0;
            parts=output;
            foreach(var (layer,graphic,skip) in original)
            {
                var pose=layer.At(rot);
                if(pose==null) continue;
                parts.Add(new Piece(graphic.MatAt(new Rot4(pose.texture)),MeshPool.GridPlane(Vector2.one,pose.flip),
                    pose.local,skip,layer.head && layer.item!=0));
            }

            float front=4;
            if(look.fadedOutfit)
                Add(GraphicDatabase.Get<Graphic_Multi>(look.body.bodyNakedGraphicPath,ShaderDatabase.Cutout,Vector2.one,look.rags),0,0,1.5f,1.5f,front);
            foreach(var piece in clothes)
                if(!piece.onHead) Add(piece.graphic,0,0,1.5f,1.5f,front+=2);
            if(look.layers==null || health.hediffs.Any(h=>h is Hediff_Injury && h.Part==pawn.RaceProps.body.corePart))
            {
                Mark("Rips",-.04f,-.125f,.31f,28);
                Mark("Blood",.065f,-.028f,.22f,29);
            }
            Wounds();

            Face();
        }
    }
}

public sealed class SurvivorWorker : PawnRenderNodeWorker_AnimalBody
{
    public override void PostDraw(PawnRenderNode node,PawnDrawParms parms,Mesh mesh,Matrix4x4 matrix)
    {
        base.PostDraw(node,parms,mesh,matrix);
        var survivor=(SurvivorNode)node;
        var layers=survivor.layers;
        if(layers==null) return;
        var block=node.MatPropBlock;
        bool hats=PawnRenderNodeWorker_Apparel_Head.HeadgearVisible(parms);
        ulong skip=parms.skipFlags | (hats?survivor.coveredByHat[parms.facing.AsInt]:0);
        foreach(var part in layers[parms.facing.AsInt])
        {
            if(part.skip!=null && skip.HasFlag(part.skip)) continue;
            if(part.hat && !hats) continue;
            var mat=part.material;
            if(!parms.Portrait && parms.flags.FlagSet(PawnRenderFlags.Invisible)) mat=InvisibilityMatPool.GetInvisibleMat(mat);
            block.SetColor(ShaderPropertyIDs.Color,parms.statueColor??parms.tint*mat.color);
            if(mat.shader==ShaderDatabase.CutoutWithOverlay)
                PawnRenderUtility.SetMatPropBlockOverlay(block,survivor.allegiance,
                    survivor.allegiance.a>0 && mat.GetMaskTexture()!=null ? .5f : 0);
            GenDraw.DrawMeshNowOrLater(part.mesh,matrix*part.local,mat,parms.DrawNow,block);
            block.Clear();
        }
    }
}
