namespace Nightwatch;

public partial class WatchMap
{
    // Map events run before Launch and before GenExplosion sets its damage type.
    // Retain the spawn cell even for projectiles that hit during the same tick.
    readonly List<(Thing thing,IntVec3 cell)> battleSounds=new();
    // CE implements its own projectile class outside Verse.Projectile.
    static readonly Type ceShot=Type.GetType("CombatExtended.ProjectileCE, CombatExtended");
    static readonly System.Reflection.FieldInfo ceLauncher=ceShot?.GetField("launcher"),
        ceEquipment=ceShot?.GetField("equipmentDef");
    readonly Dictionary<IntVec3,(int tick,int range)> lastVolley=new();
    internal void FlushBattleSounds()
    {
        if(battleSounds.Count==0) return;
        foreach(var (thing,cell) in battleSounds)
        {
            if(thing is Explosion explosion)
            {
                if(explosion.doSoundEffects && explosion.damType is { } damage &&
                   damage!=DamageDefOf.Smoke && damage!=DamageDefOf.ToxGas &&
                   damage.defName is not ("Extinguish" or "Firefoam"))
                    Broadcast(cell,Rules.Loud,true);
                continue;
            }
            if(thing is ThrownLure) continue;
            var shot=thing as Projectile;
            var launcher=shot!=null ? shot.Launcher : ceLauncher?.GetValue(thing) as Thing;
            var weapon=shot!=null ? shot.EquipmentDef : ceEquipment?.GetValue(thing) as ThingDef;
            // Manned guns can report the operator as their launcher.
            var turret=launcher as Building_Turret ?? cell.GetEdifice(map) as Building_Turret;
            var mounted=turret?.def.building?.turretGunDef ?? weapon?.building?.turretGunDef;
            if(mounted!=null) Gunfire(cell,mounted,true);
            else if(shot==null && launcher is Pawn && weapon?.IsRangedWeapon==true)
                Gunfire(cell,weapon,false);
        }
        battleSounds.Clear();
    }

    internal void Gunfire(IntVec3 cell,ThingDef gun,bool turret)
    {
        if(gun==null || Count==0) return;
        int range=Rules.WeaponRange(gun.defName,turret);
        if(range==0) return;
        // Bound the cost of pellet volleys and automatic fire. A louder weapon
        // on the same tile still gets through.
        if(lastVolley.TryGetValue(cell,out var stamp) && NW.Now-stamp.tick is >=0 and <6 &&
           stamp.range>=range) return;
        if(lastVolley.Count>256) lastVolley.Clear();
        lastVolley[cell]=(NW.Now,range);
        Broadcast(cell,Math.Min(range,Rules.Loud),range>Rules.Loud);
    }
}

public partial class Risen
{
    internal IntVec3 bearing=IntVec3.Invalid;
    int bearingUntil;
    internal bool HasBearing => NW.Now<bearingUntil && bearing.IsValid;
    internal void HearDirection(IntVec3 source,bool shared=false)
    {
        // A distant report never revives an expired precise target. Every
        // listener (including the Broodmother) already hears a map-wide event.
        if(IsSearching) return;
        bearingUntil=NW.Now+Rules.Hour*2;
        if(shared) { bearing=source; return; }
        var size=pawn.Map.Size;
        int seed=Gen.HashCombineInt(pawn.thingIDNumber,source.GetHashCode());
        int dx=(seed&15)+6, dz=((seed>>4)&15)+6;
        int x=source.x+((seed&256)==0 ? dx : -dx);
        int z=source.z+((seed&512)==0 ? dz : -dz);
        if(x<0 || x>=size.x) x=2*source.x-x;
        if(z<0 || z>=size.z) z=2*source.z-z;
        bearing=new IntVec3(Math.Clamp(x,0,size.x-1),0,Math.Clamp(z,0,size.z-1));
    }
}
