using System;
using GoldSrc.Maps;

namespace GoldSrc.OpposingForce;

internal struct CtfDrop
{
	internal const float HazardDelay = 5;
	private const float WorldLimit = 4096;
	private Vector3 _velocity;
	private float _pitchRate;
	private TimeUntil _checkIn;
	private bool _flying;
	private bool _failed;
	private bool _checkPending;

	internal static Vector3 Origin( PlayerController player )
	{
		var center = player.BodyBox( MathF.Abs( player.WorldTransform.UniformScale ) ).Center;
		return player.WorldPosition + center + Vector3.Up * (player.IsDucking ? 34 : 16);
	}

	internal void Begin( MapEntity item, Vector3 position, Vector3 velocity, float pitchRate = 0 )
	{
		item.WorldPosition = position;
		_velocity = velocity;
		_pitchRate = pitchRate;
		_flying = _checkPending = true;
		_failed = false;
		_checkIn = HazardDelay;
	}

	internal void Advance( MapEntity item )
	{
		if ( !_flying ) return;
		var dt = Time.Delta;
		_velocity += Vector3.Down * (800 * dt);
		var start = item.WorldPosition + Vector3.Up;
		var hit = item.Scene.Trace.Ray( start, start + _velocity * dt ).WithTag( "world" ).Run();
		var position = hit.Hit ? hit.EndPosition + hit.Normal * 0.05f : hit.EndPosition - Vector3.Up;
		var local = item.Map.WorldTransform.PointToLocal( position );
		_failed = hit.StartedSolid || MathF.Abs( local.x ) >= WorldLimit || MathF.Abs( local.y ) >= WorldLimit ||
			MathF.Abs( local.z ) >= WorldLimit;
		if ( _failed )
		{
			_flying = false;
			return;
		}

		item.WorldPosition = position;
		if ( hit.Hit )
		{
			_flying = false;
			if ( _pitchRate != 0 ) item.WorldRotation = Rotation.Identity;
		}
		else if ( _pitchRate != 0 )
		{
			item.WorldRotation = Rotation.FromPitch( _pitchRate * dt ) * item.WorldRotation;
		}
	}

	internal bool NeedsEarlyReturn( MapEntity item )
	{
		if ( !_checkPending || _checkIn > 0 ) return false;
		_checkPending = false;
		if ( _failed ) return true;
		var contents = item.Map.GetComponent<ExplosionEnvironment>()?.Contents( item.WorldPosition );
		return contents is -2 or -4 or -5 or -6; // Solid, slime, lava, sky.
	}
}
