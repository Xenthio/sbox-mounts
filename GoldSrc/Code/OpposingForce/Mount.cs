using GoldSrc.Bsp;
using GoldSrc.Maps;
using GoldSrc.OpposingForce;

namespace GoldSrc;

public partial class OpposingForceMount
{
	internal override bool SupportsMountedGuns => true;

	internal override string ResolveMountedGunClass( string name ) => name switch
	{
		"func_tank_of" => "func_tank",
		"func_tanklaser_of" => "func_tanklaser",
		"func_tankmortar_of" => "func_tankmortar",
		"func_tankrocket_of" => "func_tankrocket",
		"func_tankcontrols_of" => "func_tankcontrols",
		_ => name
	};

	internal override void ConfigureMountedGun( BrushTurret gun, Entity entity )
	{
		if ( entity.ClassName != ResolveMountedGunClass( entity.ClassName ) )
			gun.GameObject.AddComponent<TurretTargeting>().EnemyType = entity.GetInt( "enemytype" );
	}
}
