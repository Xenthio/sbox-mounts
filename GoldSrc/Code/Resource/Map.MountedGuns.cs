using GoldSrc.Bsp;

namespace GoldSrc.Maps;

partial class MapBuilder
{
	private ExplosionEffect _mortarExplosion;

	private bool IsMountedGun( string name ) => Host.ResolveMountedGunClass( name ) is
		"func_tank" or "func_tankmortar" or "func_tankrocket" or "func_tanklaser";

	private bool TrySpawnStudioGun( Entity entity )
	{
		if ( LoadMountedModel( entity.GetString( "model" ) ) is not { IsError: false } model ) return false;
		var go = CreatePoint( entity );
		var renderer = go.AddComponent<SkinnedModelRenderer>();
		renderer.Model = model;
		renderer.UseAnimGraph = false;
		renderer.Sequence.Name = model.AnimationNames.FirstOrDefault();
		renderer.Sequence.PlaybackRate = 0;
		ApplyBody( renderer, entity );

		var bounds = model.Bounds;
		if ( Host.GetByPath( model.ResourcePath ) is ModelLoader { Sequences: [{ Description: var idle }, ..] }
			&& (idle.Max - idle.Min).LengthSquared > 0 )
			bounds = new( idle.Min, idle.Max );
		if ( bounds.Size.LengthSquared > 0 )
		{
			var collider = go.AddComponent<BoxCollider>();
			collider.Center = bounds.Center;
			collider.Scale = bounds.Size;
		}
		AddMountedGun( go, entity );
		if ( entity.RenderMode != 0 )
			_wiring.Add( () => go.GetComponent<RenderAppearance>()?.UpdateRenderer() );
		return true;
	}

	private void AddTurretControls( Entity entity, Vector3 mins, Vector3 maxs )
	{
		var go = new GameObject( true, EntityName( entity ) ) { IsStatic = true, WorldPosition = entity.Origin, NetworkMode = NetworkMode.Object };
		var controls = go.AddComponent<TurretControls>();
		controls.TargetName = entity.TargetName;
		var zone = go.AddComponent<BoxCollider>();
		zone.Center = (mins + maxs) * 0.5f;
		zone.Scale = maxs - mins;
		zone.Static = true;
		zone.IsTrigger = true;
		RegisterTarget( entity, controls );
		_wiring.Add( () => controls.Turret = _mapState.FindAll( entity.Target ).OfType<BrushTurret>().FirstOrDefault() );
	}

	private void AddMountedGun( GameObject go, Entity entity )
	{
		go.NetworkMode = NetworkMode.Object;
		var gun = go.AddComponent<BrushTurret>();
		gun.TargetName = entity.TargetName;
		gun.Center = entity.Angles;
		gun.YawRate = entity.GetFloat( "yawrate" );
		gun.YawRange = entity.GetFloat( "yawrange" );
		gun.YawTolerance = entity.GetFloat( "yawtolerance" );
		gun.PitchRate = entity.GetFloat( "pitchrate" );
		gun.PitchRange = entity.GetFloat( "pitchrange" );
		gun.PitchTolerance = entity.GetFloat( "pitchtolerance" );
		gun.Barrel = new( entity.GetFloat( "barrel" ), entity.GetFloat( "barrely" ), entity.GetFloat( "barrelz" ) );
		gun.FireRate = entity.GetFloat( "firerate" );
		if ( gun.FireRate <= 0 ) gun.FireRate = 1;
		gun.Persistence = entity.GetFloat( "persistence" );
		gun.MinimumRange = entity.GetFloat( "minRange" );
		gun.MaximumRange = entity.GetFloat( "maxRange" );
		gun.Bullet = entity.GetInt( "bullet" );
		gun.BulletDamage = entity.GetInt( "bullet_damage" );
		gun.Spread = entity.GetInt( "firespread" );
		gun.StartOn = (entity.SpawnFlags & 1) != 0;
		gun.RequireBarrelSight = (entity.SpawnFlags & 16) != 0;
		gun.PlayerControlled = (entity.SpawnFlags & 32) != 0;
		gun.SpriteScale = entity.GetFloat( "spritescale" );
		if ( entity.GetString( "spriteflash" ) is { Length: > 0 } flash ) gun.Flash = LoadEffectSprite( flash );
		if ( entity.GetString( "spritesmoke" ) is { Length: > 0 } smoke ) gun.Smoke = LoadEffectSprite( smoke );
		gun.SmokeTint = new Color( entity.RenderColor.x / 255f, entity.RenderColor.y / 255f, entity.RenderColor.z / 255f );
		gun.RotationSound = BuildSoundEvent( entity.GetString( "rotatesound" ) );
		var gunClass = Host.ResolveMountedGunClass( entity.ClassName );
		if ( gunClass == "func_tankmortar" )
		{
			gun.MortarMagnitude = entity.GetInt( "iMagnitude" );
			gun.MortarExplosion = PrepareMortarExplosion();
		}
		if ( gunClass == "func_tankrocket" && Host.FindMountPath( "models/rpgrocket.mdl" ) is { } rocket )
			gun.RocketModel = $"mount://{Host.Ident}/{rocket}.vmdl";
		if ( gunClass == "func_tanklaser" )
		{
			gun.UsesLaser = true;
			_wiring.Add( () =>
			{
				var name = entity.GetString( "laserentity" );
				gun.LaserBeam = _mapState.FindAll( name ).OfType<BeamEffect>().FirstOrDefault( beam => beam.Laser );
				if ( gun.LaserBeam.IsValid() ) gun.LaserBeam.StartOn = false;
				else Log.Trace( $"{FilePath}: {EntityName( entity )} has no env_laser named '{name}'." );
			} );
		}

		Host.ConfigureMountedGun( gun, entity );
		RegisterTarget( entity, gun );
		WireTrigger( entity, gun );
	}

	private ExplosionEffect PrepareMortarExplosion()
	{
		if ( _mortarExplosion.IsValid() ) return _mortarExplosion;
		_mortarExplosion = _mapState.GameObject.AddComponent<ExplosionEffect>( false );
		_mortarExplosion.Map = _mapState;
		ConfigureExplosion( _mortarExplosion );
		return _mortarExplosion;
	}
}
