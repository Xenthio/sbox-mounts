using System;
using GoldSrc.Maps;

namespace GoldSrc.OpposingForce;

public enum CtfPowerupKind
{
	JumpPack,
	Shield,
	Health,
	Accelerator,
	Backpack
}

[Hide]
public sealed class CtfPowerup : MapEntity
{
	[Property] public CtfPowerupKind Kind { get; set; }
	[Property] public CtfTeam Team { get; set; }
	[Property] public Vector3 Home { get; set; }
	[Property] public bool StartAtMarker { get; set; }
	[Property] public bool StayAtHome { get; set; }
	[Property] public SkinnedModelRenderer Renderer { get; set; }

	[Sync( SyncFlags.FromHost )] public GameObject Carrier { get; private set; }
	[Sync( SyncFlags.FromHost )] public bool Available { get; private set; }

	private const float ReclaimDelay = 5;
	private static readonly BBox PickupBounds = new( new Vector3( -16, -16, 0 ), new Vector3( 16, 16, 48 ) );
	private CtfPlayer _member;
	private GameObject _previousOwner;
	private TimeUntil _reclaim;
	private TimeUntil _return;
	private bool _initialized;
	private bool _relocating;
	private bool _airborne;
	private float _flightStartHeight;
	private Vector3 _velocity;
	private Vector3 _lastPosition;

	protected override void OnUpdate()
	{
		if ( Renderer.IsValid() && Renderer.Enabled != Available ) Renderer.Enabled = Available;
	}

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost || !_airborne ) return;
		var dt = Time.Delta;
		_velocity += Vector3.Down * (800 * dt);
		var hit = Scene.Trace.Ray( WorldPosition + Vector3.Up, WorldPosition + Vector3.Up + _velocity * dt )
			.WithTag( "world" ).Run();
		if ( hit.StartedSolid || _flightStartHeight - WorldPosition.z > 1024 )
		{
			_airborne = Available = false;
			_return = ReclaimDelay;
			return;
		}

		WorldPosition = hit.EndPosition - Vector3.Up;
		if ( hit.Hit )
		{
			_airborne = false;
			WorldRotation = Rotation.Identity;
		}
		else
		{
			WorldRotation = Rotation.FromPitch( 400 * dt ) * WorldRotation;
		}
	}

	internal void Tick( CtfMatch match, PlayerController[] players )
	{
		if ( !CanTrigger ) return;
		if ( !_initialized )
		{
			_initialized = true;
			Place( StartAtMarker ? match.ChoosePowerupSpawn( this ) : Home );
		}
		if ( Carrier.IsValid() || _member is not null )
		{
			var player = Carrier?.GetComponent<PlayerController>();
			if ( player.IsValid() ) _lastPosition = player.WorldPosition;
			if ( !player.IsValid() || !_member.IsValid() || _member.Team == CtfTeam.Any || !players.Contains( player ) )
				Drop( match, player, thrown: false );
			return;
		}
		if ( _relocating && _return <= 0 )
			Place( match.ChoosePowerupSpawn( this ) );

		if ( !Available ) return;
		var bounds = PickupBounds + WorldPosition;
		foreach ( var player in players )
		{
			if ( player.GameObject == _previousOwner && _reclaim > 0 ) continue;
			var member = player.GetComponent<CtfPlayer>();
			if ( !member.IsValid() || member.Team == CtfTeam.Any || member.Powerup.IsValid()
				|| Team != CtfTeam.Any && member.Team != Team ) continue;
			if ( !bounds.Overlaps( player.BodyBox( MathF.Abs( player.WorldTransform.UniformScale ) ) + player.WorldPosition ) ) continue;

			_member = member;
			_member.Powerup = this;
			Carrier = player.GameObject;
			_lastPosition = player.WorldPosition;
			Available = _airborne = _relocating = false;
			if ( Kind == CtfPowerupKind.Health && MapState.PlayerVitals( player ) is { Health: < 100 } vitals )
				vitals.Health = MathF.Min( 100, vitals.Health + (SuitItem.Skill >= 3 ? 10 : 15) );
			if ( Kind == CtfPowerupKind.Backpack ) CtfPlayer.CollectBackpack( player );
			Map.SourceMount?.NpcAudio.Emit( "items/ammopickup1.wav", player.WorldPosition );
			Fire( Map.BuildOutput( Target ), player.GameObject );
			return;
		}
	}

	internal void Drop( CtfMatch match, PlayerController player, bool thrown )
	{
		_previousOwner = Carrier;
		_reclaim = ReclaimDelay;
		if ( _member.IsValid() ) _member.Powerup = null;
		_member = null;
		Carrier = null;
		_relocating = Available = _airborne = true;
		_return = match.PowerupRespawnTime;
		_velocity = Vector3.Zero;
		var pos = player.IsValid() ? player.WorldPosition : _lastPosition;
		WorldPosition = pos + Vector3.Up * (thrown ? 52 : 16);
		_flightStartHeight = WorldPosition.z;
		if ( thrown )
		{
			_velocity = player.EyeTransform.Rotation.Forward * 274 + player.Body.Velocity;
			Map.SourceMount?.NpcAudio.Emit( "ctf/itemthrow.wav", WorldPosition );
		}
	}

	private void Place( Vector3 position )
	{
		var trace = Scene.Trace.Ray( position + Vector3.Up, position + Vector3.Down * 256 ).WithTag( "world" ).Run();
		if ( trace.StartedSolid && position != Home )
		{
			Place( Home );
			return;
		}
		WorldPosition = trace.Hit && !trace.StartedSolid ? trace.EndPosition : position;
		WorldRotation = Rotation.Identity;
		_airborne = _relocating = false;
		_previousOwner = null;
		Available = true;
	}

	protected override void OnDisabled()
	{
		if ( Networking.IsHost && _member.IsValid() ) _member.Powerup = null;
	}
}
