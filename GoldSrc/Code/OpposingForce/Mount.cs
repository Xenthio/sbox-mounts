using System;
using GoldSrc.Bsp;
using GoldSrc.Maps;
using GoldSrc.OpposingForce;

namespace GoldSrc;

public partial class OpposingForceMount
{
	internal override bool UsesHalfLifeSuitItems => true;

	private static readonly string[] SuitPickupModels =
	[
		"models/w_medkit.mdl", "models/w_battery.mdl", "models/w_longjump.mdl", "models/w_suit.mdl"
	];

	private const string CrateGibModel = "models/med_crategibs.mdl";

	private static readonly string[] TurretSprites =
	[
		"sprites/laserbeam.spr", "sprites/muzzleflash.spr", "sprites/muzzleflash2.spr",
		"sprites/zerogxplode.spr", "sprites/steam1.spr"
	];

	private static readonly string[] MortarSounds =
	[
		"sound/weapons/explode3.wav", "sound/weapons/explode4.wav", "sound/weapons/explode5.wav"
	];

	protected override string FindFallbackFile( string relativePath )
	{
		if ( !TurretSprites.Contains( relativePath, StringComparer.OrdinalIgnoreCase ) &&
			!MortarSounds.Contains( relativePath, StringComparer.OrdinalIgnoreCase ) &&
			!SuitPickupModels.Contains( relativePath, StringComparer.OrdinalIgnoreCase ) &&
			!relativePath.Equals( CrateGibModel, StringComparison.OrdinalIgnoreCase ) ) return null;

		var path = $"valve/{relativePath}";
		return HasContent( path ) ? path : null;
	}

	protected override Task Mount( MountContext context )
	{
		base.Mount( context );
		foreach ( var sprite in TurretSprites )
		{
			if ( FindFile( sprite ) is { } path && path.StartsWith( "valve/", StringComparison.Ordinal ) )
				MountSprite( context, path );
		}
		foreach ( var sample in MortarSounds )
		{
			if ( FindFile( sample ) is { } path && path.StartsWith( "valve/", StringComparison.Ordinal ) )
				context.Add( ResourceType.Sound, path, new WavSoundLoader( path ) );
		}
		if ( FindFile( CrateGibModel ) is { } model && model.StartsWith( "valve/", StringComparison.Ordinal ) )
			context.Add( ResourceType.Model, model, new ModelLoader( model ) );
		return IsMounted ? Sandbox.Mounting.Directory.Mount( "hl1" ) : Task.CompletedTask;
	}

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
