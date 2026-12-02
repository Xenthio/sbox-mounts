using System;
using GoldSrc.Bsp;
using GoldSrc.HalfLife;
using GoldSrc.Maps;
using GoldSrc.OpposingForce;

namespace GoldSrc;

public partial class OpposingForceMount
{
	internal override bool UsesHalfLifeSuitItems => true;
	internal override string WeaponDefinitionMount => "hl1";
	internal override bool IsLoopingSound( string path ) => path == "sound/" + NuclearBombConsole.TickingSample;
	internal override bool IsAnimatedGameplayModel( string relativePath ) => relativePath.Equals( SporePlant.ModelFile, StringComparison.OrdinalIgnoreCase );

	internal override GibPresentation? GetGibPresentation( string modelPath ) =>
		modelPath.EndsWith( "/models/strooper.mdl.vmdl", StringComparison.OrdinalIgnoreCase )
			? new( "mount://opfor/gearbox/models/strooper_gibs.mdl.vmdl", Head: -1, PieceCount: 6 )
			: base.GetGibPresentation( modelPath );

	internal const string GrappleSurfaceRoot = "mount://opfor/surfaces/grapple/";

	internal override string MapCollisionSurfacePath( char type, string textureName ) =>
		textureName.StartsWith( "xeno_grapple", StringComparison.OrdinalIgnoreCase )
			? $"{GrappleSurfaceRoot}{GoldSrcSurfaces.Get( type ).Name}.surface"
			: base.MapCollisionSurfacePath( type, textureName );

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
			!relativePath.StartsWith( "models/", StringComparison.OrdinalIgnoreCase ) ) return null;

		var path = $"valve/{relativePath}";
		return HasContent( path ) ? path : null;
	}

	protected override Task Mount( MountContext context )
	{
		var mount = base.Mount( context );
		if ( !IsMounted ) return mount;
		foreach ( var surface in GoldSrcSurfaces.GetDefinitions( SurfaceProfile ) )
			context.Add( ResourceType.GameResource, $"surfaces/grapple/{surface.Name}.surface", new GoldSrcSurfaceLoader( surface ) );
		MountRifleAmmo( context, "5.56mm Belt", "w_saw_clip", MachineGun.AmmoPool, MachineGun.MagazineSize );
		MountRifleAmmo( context, "7.62mm Magazine", "w_m40a1clip", SniperRifle.AmmoPool, SniperRifle.MagazineSize );
		if ( FindMountPath( SporePlant.ModelFile ) is { } sporePlant )
		{
			var loader = new SporePlantLoader( sporePlant );
			loader.Tags.Add( "item" );
			context.Add( ResourceType.PrefabFile, "entities/items/ammo_spore.prefab", loader );
		}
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
		foreach ( var relative in new[] { CrateGibModel, "models/shotgunshell.mdl" } )
		{
			if ( FindFile( relative ) is { } model && model.StartsWith( "valve/", StringComparison.Ordinal ) )
				context.Add( ResourceType.Model, model, new ModelLoader( model ) );
		}
		return IsMounted ? Sandbox.Mounting.Directory.Mount( WeaponDefinitionMount ) : Task.CompletedTask;
	}

	private void MountRifleAmmo( MountContext context, string title, string model, string pool, int amount )
	{
		if ( FindMountPath( $"models/{model}.mdl" ) is not { } path ) return;
		var loader = new AmmoPickupLoader( title, path, pool, amount );
		loader.Tags.Add( "item" );
		context.Add( ResourceType.PrefabFile, $"entities/items/ammo_{pool}.prefab", loader );
	}

	internal override MapEntity CreatePointEntity( Entity entity )
	{
		if ( entity.ClassName == "item_nuclearbomb" ) return NuclearBombConsole.Create( this, entity );
		if ( CreateCtfPowerup( entity ) is { } powerup ) return powerup;
		if ( entity.ClassName is "info_ctfspawn" or "info_ctfspawn_powerup" or "info_ctfdetect" or "item_ctfflag" or "item_ctfbase" or "ctf_hudicon" )
			return CreateCtfEntity( entity );
		if ( entity.ClassName is not ("info_displacer_xen_target" or "info_displacer_earth_target") )
			return base.CreatePointEntity( entity );
		var marker = new GameObject( true, entity.ClassName ) { WorldPosition = entity.Origin, WorldRotation = entity.Rotation };
		var target = marker.AddComponent<DisplacerTarget>();
		target.Xen = entity.ClassName == "info_displacer_xen_target";
		return target;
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
