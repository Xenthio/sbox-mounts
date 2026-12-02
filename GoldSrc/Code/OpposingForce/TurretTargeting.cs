using GoldSrc.HalfLife;
using GoldSrc.Maps;
using Sandbox.Npcs;

namespace GoldSrc.OpposingForce;

[Hide]
public sealed class TurretTargeting : MountedGunTargeting
{
	[Property] public int EnemyType { get; set; }

	private const float AcquisitionRange = 2048;
	private GameObject _enemy;

	internal override float IdleInterval => 0.1f;

	internal override Vector3 AimPoint( GameObject target, Vector3 eyes ) => Npc.TargetBodyPosition( target );

	internal override GameObject FindTarget( BrushTurret gun )
	{
		var player = gun.SelectVisibleClient();
		if ( !player.IsValid() ) return null;
		if ( _enemy.IsValid() && IsAlive( _enemy ) ) return _enemy;

		var bestRange = AcquisitionRange;
		_enemy = null;
		if ( IsAlive( player.GameObject ) ) Consider( player.GameObject );
		if ( EnemyType == 0 && _enemy.IsValid() ) return _enemy;

		foreach ( var npc in Scene.GetAllComponents<BaseNpc>() )
		{
			if ( npc.Active && npc.Health > 0 && npc.GetDisposition( player.GameObject ) == Disposition.Friendly )
				Consider( npc.GameObject );
		}
		return _enemy;

		void Consider( GameObject candidate )
		{
			var range = candidate.WorldPosition.Distance( gun.WorldPosition );
			if ( range > bestRange || (_enemy.IsValid() && range == bestRange) || !gun.HasSight( candidate ) ) return;
			_enemy = candidate;
			bestRange = range;
		}
	}

	private static bool IsAlive( GameObject target )
	{
		if ( target.GetComponent<PlayerController>() is { IsValid: true } player )
			return player.Active && MapState.PlayerVitals( player ) is not { Health: <= 0 };
		return target.GetComponent<BaseNpc>() is { Active: true, Health: > 0 };
	}
}
