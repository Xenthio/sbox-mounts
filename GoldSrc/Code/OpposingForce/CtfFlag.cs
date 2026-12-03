using System;
using GoldSrc.Maps;

namespace GoldSrc.OpposingForce;

[Hide]
public sealed class CtfFlagBase : MapEntity
{
	[Property] public CtfTeam Team { get; set; }
	[Property] public BBox GoalBounds { get; set; }
}

[Hide]
public sealed class CtfFlag : MapEntity
{
	[Property] public CtfTeam Team { get; set; }
	[Property] public BBox GoalBounds { get; set; }
	[Property] public Vector3 Home { get; set; }
	[Property] public SkinnedModelRenderer Renderer { get; set; }

	[Sync( SyncFlags.FromHost )] public GameObject Carrier { get; private set; }
	[Sync( SyncFlags.FromHost )] public bool IsDropped { get; private set; }
	public bool IsHome => !Carrier.IsValid() && !IsDropped;

	private bool _wasCarried;
	private Vector3 _lastCarrierPosition;
	private TimeUntil _returnIn;
	private CtfPlayer _lastReturner;
	private TimeUntil _assistIn;
	private CtfPlayer _lastAttacker;
	private TimeSince _attacked;

	protected override void OnUpdate()
	{
		if ( !Renderer.IsValid() ) return;

		var holder = Carrier?.GetComponent<PlayerController>();
		if ( holder.IsValid() )
		{
			// GoldSrc follows the carrier at their hull origin. Sandbox pawns are rooted at their feet.
			var center = holder.BodyBox( MathF.Abs( holder.WorldTransform.UniformScale ) ).Center;
			Renderer.WorldPosition = holder.WorldPosition + center;
			Renderer.WorldRotation = Rotation.FromYaw( holder.EyeAngles.yaw );
		}
		else
		{
			Renderer.WorldPosition = WorldPosition;
			Renderer.WorldRotation = IsDropped ? Rotation.Identity : WorldRotation;
		}

		var sequence = holder.IsValid() ? "carried" : IsDropped ? "not_carried" : "flag_positioned";
		if ( Renderer.Sequence.Name != sequence ) Renderer.Sequence.Name = sequence;
	}

	internal void Tick( CtfMatch match, PlayerController[] players )
	{
		if ( !CanTrigger || Team == CtfTeam.Any ) return;
		if ( _wasCarried )
		{
			var holder = Carrier?.GetComponent<PlayerController>();
			if ( holder.IsValid() ) _lastCarrierPosition = holder.WorldPosition;
			if ( !holder.IsValid() || !players.Contains( holder ) || holder.GetComponent<CtfPlayer>() is not { Team: var team }
				|| team == Team || team == CtfTeam.Any )
				Drop( match, Carrier );
			return;
		}

		if ( IsDropped && _returnIn <= 0 ) ReturnHome();

		var bounds = GoalBounds + WorldPosition;
		foreach ( var player in players )
		{
			if ( !bounds.Overlaps( player.BodyBox( MathF.Abs( player.WorldTransform.UniformScale ) ) + player.WorldPosition )
				|| player.GetComponent<CtfPlayer>() is not { Team: not CtfTeam.Any } member ) continue;

			if ( member.Team == Team )
			{
				if ( IsDropped )
				{
					ReturnHome();
					_lastReturner = member;
					_assistIn = match.CaptureAssistTime;
					match.AddPoints( member, 1 );
					return;
				}
				if ( match.CaptureAtHome( this, player, member ) ) return;
				continue;
			}

			if ( match.CarriedBy( player.GameObject ).IsValid() ) continue;
			// Recovering a flag dropped by a teammate does not count as a second steal.
			if ( IsHome ) match.AddPoints( member, 1 );
			_lastCarrierPosition = player.WorldPosition;
			_lastAttacker = null;
			Carrier = player.GameObject;
			_wasCarried = true;
			IsDropped = false;
			var sample = member.Team == CtfTeam.BlackMesa ? "ctf/bm_flagtaken.wav" : "ctf/soldier_flagtaken.wav";
			if ( Sandbox.Mounting.Directory.Get( "opfor" ) is GameMount mount )
				mount.NpcAudio.Emit( sample, player.WorldPosition, attenuation: 0 );
			return;
		}
	}

	internal void AwardAssist( CtfMatch match, CtfPlayer capturer )
	{
		if ( _assistIn > 0 && _lastReturner.IsValid() && _lastReturner != capturer && _lastReturner.Team == Team )
			match.AddPoints( _lastReturner, 1 );
		_lastReturner = null;
	}

	internal void RecordCarrierHit( CtfPlayer attacker )
	{
		_lastAttacker = attacker;
		_attacked = 0;
	}

	internal bool CarrierWasHitBy( CtfPlayer attacker, float seconds ) =>
		Carrier.IsValid() && _lastAttacker == attacker && _attacked < seconds;

	internal void ReturnHome()
	{
		Carrier = null;
		_wasCarried = IsDropped = false;
		WorldPosition = Home;
	}

	private void Drop( CtfMatch match, GameObject carrier )
	{
		Carrier = null;
		_wasCarried = false;
		var trace = Scene.Trace.Ray( _lastCarrierPosition + Vector3.Up * 24, _lastCarrierPosition + Vector3.Down * 256 )
			.IgnoreGameObjectHierarchy( GameObject ).WithoutTags( "trigger", "player", "playercontroller", "npc" );
		if ( carrier.IsValid() ) trace = trace.IgnoreGameObjectHierarchy( carrier );
		var floor = trace.Run();
		if ( !floor.Hit || floor.StartedSolid )
		{
			ReturnHome();
			return;
		}
		WorldPosition = floor.EndPosition;
		IsDropped = true;
		_returnIn = MathF.Max( 0, match.FlagReturnTime );
	}
}
