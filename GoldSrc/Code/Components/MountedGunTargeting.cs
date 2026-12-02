namespace GoldSrc.Maps;

[Hide]
public abstract class MountedGunTargeting : Component
{
	internal abstract GameObject FindTarget( BrushTurret gun );
	internal virtual float IdleInterval => 2f;
	internal virtual Vector3 AimPoint( GameObject target, Vector3 eyes ) => eyes;
}
