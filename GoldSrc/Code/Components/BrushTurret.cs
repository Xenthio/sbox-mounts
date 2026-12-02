using System;
using GoldSrc.HalfLife;

namespace GoldSrc.Maps;

[Title( "GoldSrc Mounted Gun" )]
[Icon( "track_changes" )]
public sealed partial class BrushTurret : MapEntity
{
	[Property] public Angles Center { get; set; }
	[Property] public float YawRange { get; set; }
	[Property] public float PitchRange { get; set; }
	[Property] public float YawRate { get; set; }
	[Property] public float PitchRate { get; set; }
	[Property] public float YawTolerance { get; set; }
	[Property] public float PitchTolerance { get; set; }
	[Property] public Vector3 Barrel { get; set; }
	[Property] public float FireRate { get; set; } = 1;
	[Property] public float MinimumRange { get; set; }
	[Property] public float MaximumRange { get; set; }
	[Property] public float Persistence { get; set; }
	[Property] public bool StartOn { get; set; }
	[Property] public bool RequireBarrelSight { get; set; }
	[Property] public bool PlayerControlled { get; set; }
	[Property] public int Bullet { get; set; }
	[Property] public int BulletDamage { get; set; }
	[Property] public int Spread { get; set; }
	[Property] public ExplosionEffect MortarExplosion { get; set; }
	[Property] public int MortarMagnitude { get; set; }
	[Property] public string RocketModel { get; set; }
	[Property] public bool UsesLaser { get; set; }
	[Property] public BeamEffect LaserBeam { get; set; }
	[Property] public EffectSprite Flash { get; set; }
	[Property] public EffectSprite Smoke { get; set; }
	[Property] public float SpriteScale { get; set; }
	[Property] public Color SmokeTint { get; set; }
	[Property] public SoundEvent RotationSound { get; set; }

	private static readonly float[] Spreads = [0, 0.025f, 0.05f, 0.1f, 0.25f];
	private Angles _motion;
	private TimeUntil _nextThink;
	private bool _on;
	private float _lastSight = float.NegativeInfinity;
	private float? _lastFire;
	private Vector3 _lastTarget;
	private SoundHandle _rotation;

	private Vector3 Muzzle => WorldPosition + WorldRotation.Forward * Barrel.x
		+ WorldRotation.Right * Barrel.y + WorldRotation.Up * Barrel.z;

	protected override void OnStart()
	{
		if ( Networking.IsHost && UsesLaser && !LaserBeam.IsValid() )
		{
			Kill();
			return;
		}
		_on = StartOn;
		_nextThink = 1;
		_lastTarget = Muzzle;
	}

	protected override void OnDisabled()
	{
		if ( Networking.IsHost ) ReleaseController();
		ReleaseLocalControls();
		StopRotation();
	}

	public override void Trigger( GameObject activator = null ) => UseTurret( activator, UseType.Toggle );
	public override void TurnOn( GameObject activator = null ) => UseTurret( activator, UseType.On );
	public override void TurnOff( GameObject activator = null ) => UseTurret( activator, UseType.Off );

	private void UseTurret( GameObject activator, UseType use )
	{
		if ( !Networking.IsHost || !CanTrigger ) return;
		if ( !PlayerControlled )
		{
			SetRunning( use == UseType.Toggle ? !_on : use == UseType.On );
			return;
		}

		var player = activator?.GetComponentInParent<PlayerController>();
		if ( !player.IsValid() ) return;
		if ( Controller == player ) ReleaseController();
		else if ( use != UseType.Off ) TryTakeControl( player );
	}

	private void SetRunning( bool active )
	{
		if ( _on == active ) return;
		_on = active;
		_lastFire = null;
		_nextThink = 0.1f;
		if ( !active )
		{
			_motion = default;
			StopRotation();
		}
	}

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost ) return;
		if ( PlayerControlled )
		{
			if ( !UpdateController() ) return;
		}
		else
		{
			if ( !_on ) return;
			if ( _nextThink <= 0 ) TrackTarget();
		}
		if ( !CanTrigger ) return;
		var angles = WorldRotation.Angles();
		angles.pitch = ClampAngle( angles.pitch + _motion.pitch * Time.Delta, Center.pitch, PitchRange );
		angles.yaw = ClampAngle( angles.yaw + _motion.yaw * Time.Delta, Center.yaw, YawRange );
		WorldRotation = angles.ToRotation();
		if ( MathF.Abs( _motion.pitch ) > 1 || MathF.Abs( _motion.yaw ) > 1 )
		{
			if ( !_rotation.IsValid() && RotationSound is not null ) _rotation = Sound.Play( RotationSound, WorldPosition );
		}
		else StopRotation();
	}

	private void TrackTarget()
	{
		_motion = default;
		var muzzle = Muzzle;
		var targeting = GetComponent<MountedGunTargeting>();
		var player = targeting.IsValid() ? null : SelectPlayer( muzzle );
		var target = targeting.IsValid() ? targeting.FindTarget( this ) : player?.GameObject;
		_nextThink = target.IsValid() ? 0.1f : targeting?.IdleInterval ?? 2f;
		if ( !target.IsValid() )
		{
			_lastFire = null;
			return;
		}

		var eyes = player?.EyePosition ?? Npc.TargetEyePosition( target );
		var distance = eyes.Distance( muzzle );
		if ( distance < MinimumRange || MaximumRange > 0 && distance > MaximumRange )
		{
			_lastFire = null;
			return;
		}
		var visible = HasSight( muzzle, eyes, target );
		var targetPosition = visible ? targeting?.AimPoint( target, eyes ) ?? eyes : _lastTarget;
		var delta = targetPosition - WorldPosition;
		var aim = Rotation.LookAt( delta ).Angles();
		aim.yaw += BarrelAngle( Barrel.y, delta.Length - Barrel.z );
		aim.pitch += BarrelAngle( Barrel.z, delta.Length - Barrel.z );
		if ( visible )
		{
			_lastTarget = targetPosition;
			if ( MathF.Abs( AngleDistance( aim.yaw, Center.yaw ) ) <= YawRange ) _lastSight = Time.Now;
		}

		var angles = WorldRotation.Angles();
		var error = AimError( aim, angles );
		UpdateAim( error );
		var linedUp = RequireBarrelSight
			? HitTarget( Trace( muzzle, muzzle + WorldRotation.Forward * delta.Length ), target )
			: MathF.Abs( error.yaw ) < YawTolerance && MathF.Abs( error.pitch ) < PitchTolerance;
		if ( Time.Now - _lastSight < Persistence && linedUp ) FireWhenReady();
		else _lastFire = null;
	}

	private PlayerController SelectPlayer( Vector3 muzzle )
	{
		if ( Map.IsValid() && Map.ClientVisibility is { } visibility )
			// GoldSrc checks the gun's origin against the selected client's visibility row.
			return Map.VisibleClient( visibility, WorldPosition );
		return Scene.GetAllComponents<PlayerController>()
			.Where( player => MapState.PlayerVitals( player ) is not { Health: <= 0 } )
			.OrderBy( player => player.EyePosition.DistanceSquared( muzzle ) )
			.FirstOrDefault();
	}

	internal PlayerController SelectVisibleClient() => SelectPlayer( Muzzle );

	internal bool HasSight( GameObject target ) => HasSight( Muzzle, Npc.TargetEyePosition( target ), target );

	private bool HasSight( Vector3 muzzle, Vector3 eyes, GameObject target )
	{
		var sight = Trace( muzzle, eyes );
		return !sight.Hit || HitTarget( sight, target );
	}

	private void FireWhenReady()
	{
		var now = Time.Now;
		if ( _lastFire is not { } last )
		{
			_lastFire = now;
			return;
		}
		var count = (int)((now - last) * FireRate);
		if ( count <= 0 ) return;
		_lastFire = now;
		FireBurst( count, GameObject );
	}

	private Angles AimError( Angles aim, Angles angles ) => new(
		AngleDistance( ClampAngle( aim.pitch, Center.pitch, PitchRange ), angles.pitch ),
		AngleDistance( ClampAngle( aim.yaw, Center.yaw, YawRange ), angles.yaw ), 0 );

	private void UpdateAim( Angles error )
	{
		_motion.yaw = Math.Clamp( error.yaw * 10, -MathF.Abs( YawRate ), MathF.Abs( YawRate ) );
		_motion.pitch = Math.Clamp( error.pitch * 10, -MathF.Abs( PitchRate ), MathF.Abs( PitchRate ) );
	}

	private void FireBurst( int count, GameObject attacker )
	{
		var muzzle = Muzzle;
		if ( MortarExplosion.IsValid() )
		{
			var trace = TraceShot( muzzle );
			// Leave the blast seed on the open side of the impact plane.
			var position = trace.Hit ? trace.EndPosition + trace.Normal * (1f / 32f) : trace.EndPosition;
			DetonateMortar( position );
		}
		else if ( !string.IsNullOrEmpty( RocketModel ) )
		{
			for ( var i = 0; i < count; i++ )
				NpcProjectile.Fire<PlayerRocket>( GameObject, RocketModel, 100, null, muzzle, WorldRotation.Forward, 250, ParentRocket );
		}
		else if ( LaserBeam.IsValid() )
		{
			var end = muzzle;
			for ( var i = 0; i < count && LaserBeam.IsValid() && CanTrigger; i++ )
			{
				var trace = TraceShot( muzzle );
				end = trace.EndPosition;
				LaserBeam.DamagePulse( trace );
			}
			if ( CanTrigger && LaserBeam.IsValid() ) ShowLaserPulse( muzzle, end );
		}
		else if ( Bullet is >= 1 and <= 3 )
			for ( var i = 0; i < count; i++ ) ShootBullet( muzzle, attacker );
		if ( !CanTrigger ) return;
		ShowMuzzleEffects( muzzle );
		Fire( OnTrigger, GameObject );
	}

	private void ParentRocket( PlayerRocket rocket )
	{
		if ( Map.IsValid() ) rocket.GameObject.SetParent( Map.GameObject, true );
	}

	[Rpc.Broadcast( NetFlags.HostOnly )]
	private void DetonateMortar( Vector3 position ) => MortarExplosion?.DetonateAt( position, MortarMagnitude );

	[Rpc.Broadcast( NetFlags.HostOnly )]
	private void ShowLaserPulse( Vector3 start, Vector3 end )
		=> LaserBeam?.ShowPulse( start, end, PlayerControlled ? 0.05f : 0.1f );

	[Rpc.Broadcast( NetFlags.HostOnly )]
	private void ShowMuzzleEffects( Vector3 muzzle )
	{
		Flash?.Spawn( Map, muzzle, SpriteScale, 60, 5, Color.White );
		Smoke?.Spawn( Map, muzzle, SpriteScale, Game.Random.Float( 15, 20 ), 4, SmokeTint, Vector3.Up * Game.Random.Float( 40, 80 ) );
	}

	private void ShootBullet( Vector3 muzzle, GameObject attacker )
	{
		var trace = TraceShot( muzzle );
		BulletEffects.Tracer( muzzle, trace.EndPosition );
		BulletEffects.ApplyHit( trace, attacker, GameObject, muzzle, BulletDamage == 0 ? DefaultDamage() : BulletDamage );
	}

	private SceneTraceResult TraceShot( Vector3 muzzle )
	{
		var spread = Spread >= 0 && Spread < Spreads.Length ? Spreads[Spread] : 0;
		float x, y;
		do
		{
			x = Game.Random.Float( -0.5f, 0.5f ) + Game.Random.Float( -0.5f, 0.5f );
			y = Game.Random.Float( -0.5f, 0.5f ) + Game.Random.Float( -0.5f, 0.5f );
		} while ( x * x + y * y > 1 );

		var direction = WorldRotation.Forward + spread * (WorldRotation.Right * x + WorldRotation.Up * y);
		return Trace( muzzle, muzzle + direction * 4096 );
	}

	private float DefaultDamage() => (Bullet, SuitItem.Skill) switch
	{
		(1, 3) => 8,
		(1, _) => 5,
		(2, 1) => 3,
		(2, 3) => 5,
		(2, _) => 4,
		(3, 1) => 8,
		_ => 10
	};

	private SceneTraceResult Trace( Vector3 start, Vector3 end ) => Scene.Trace.Ray( start, end )
		.IgnoreGameObjectHierarchy( GameObject ).WithCollisionRules( "bullet" )
		.WithoutTags( "playercontroller" ).UseHitboxes().Run();

	private static bool HitTarget( SceneTraceResult trace, GameObject target )
	{
		for ( var hit = trace.GameObject; hit.IsValid(); hit = hit.Parent )
		{
			if ( hit == target ) return true;
		}
		return false;
	}

	private static float AngleDistance( float angle, float center ) => MathF.IEEERemainder( angle - center, 360 );
	private static float ClampAngle( float angle, float center, float range ) =>
		center + Math.Clamp( AngleDistance( angle, center ), -MathF.Abs( range ), MathF.Abs( range ) );

	private static float BarrelAngle( float offset, float distance ) => offset == 0 ? 0
		: MathF.Atan2( offset, MathF.Sqrt( MathF.Max( 0, distance * distance - offset * offset ) ) ) * (180f / MathF.PI);

	private void StopRotation()
	{
		_rotation?.Stop();
		_rotation = null;
	}

	internal sealed record SavedGun( bool Active, Angles Motion, float Think, float? SightAge, float? FireAge, Vector3 Target );

	internal SavedGun CaptureGun() => new( _on, _motion, _nextThink, float.IsFinite( _lastSight ) ? Time.Now - _lastSight : null,
		_lastFire is { } last ? Time.Now - last : null, _lastTarget );

	internal void RestoreGun( Transform transform, SavedGun state )
	{
		ReleaseController();
		StopRotation();
		WorldTransform = transform;
		Transform.ClearInterpolation();
		_on = state.Active;
		_motion = state.Motion;
		_nextThink = state.Think;
		_lastSight = state.SightAge is { } sight ? Time.Now - sight : float.NegativeInfinity;
		_lastFire = state.FireAge is { } fire ? Time.Now - fire : null;
		_lastTarget = state.Target;
	}
}
