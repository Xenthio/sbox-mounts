using System;

namespace GoldSrc.OpposingForce;

public sealed partial class CtfMatch
{
	private readonly record struct PlayerScore( int Frags, int Deaths, int ObjectivePoints );
	private readonly Dictionary<Guid, PlayerScore> _connectionScores = [];

	internal void AddPoints( CtfPlayer member, int points )
	{
		member.ObjectivePoints += points;
		SaveScore( member );
	}

	private void SaveScore( CtfPlayer member )
	{
		if ( member.Network.Owner is { } owner )
			_connectionScores[owner.Id] = new( member.Frags, member.Deaths, member.ObjectivePoints );
	}

	private void RestoreScore( CtfPlayer member, Connection owner )
	{
		if ( owner is null || !_connectionScores.TryGetValue( owner.Id, out var score ) ) return;
		member.Frags = score.Frags;
		member.Deaths = score.Deaths;
		member.ObjectivePoints = score.ObjectivePoints;
	}

	private CtfPlayer MemberOfMatch( GameObject pawn )
	{
		var member = pawn?.GetComponentInParent<CtfPlayer>();
		return member is { IsValid: true, Team: not CtfTeam.Any } && _assigned.Contains( member ) ? member : null;
	}

	void Component.IDamageable.IEvents.OnDamaged( Component.IDamageable.DamageEvent hit )
	{
		if ( !Networking.IsHost || !Map.IsValid() || hit.AcceptedDamage <= 0 || hit.DamageInfo.Tags.Has( "fall" ) ) return;
		var victim = MemberOfMatch( hit.Victim );
		var attacker = MemberOfMatch( hit.Instigator );
		if ( victim is null || attacker is null || victim.Team == attacker.Team ) return;
		CarriedBy( victim.GameObject )?.RecordCarrierHit( attacker );
	}

	void Component.IDamageable.IEvents.OnDied( Component.IDamageable.DeathEvent death )
	{
		if ( !Networking.IsHost || !Map.IsValid() || MemberOfMatch( death.Victim ) is not { } victim ) return;
		var attacker = MemberOfMatch( death.Instigator );
		++victim.Deaths;
		if ( attacker is null || attacker == victim || death.DamageInfo.Tags.Has( "fall" ) )
		{
			--victim.Frags;
			SaveScore( victim );
			return;
		}

		SaveScore( victim );
		if ( attacker.Team == victim.Team )
		{
			--attacker.Frags;
			SaveScore( attacker );
			return;
		}

		++attacker.Frags;
		// The retail rules increment the CTF tally twice when killing the opposing flag carrier.
		var points = CarriedBy( victim.GameObject ) is { IsValid: true } flag && flag.Team == attacker.Team ? 2 : 0;
		if ( IsNearBase( victim, attacker.Team ) ) ++points;

		foreach ( var carried in Map.Entities.OfType<CtfFlag>() )
		{
			if ( carried.IsValid() && carried.Team == victim.Team && carried.CarrierWasHitBy( victim, DefendCarrierTime ) &&
				MemberOfMatch( carried.Carrier )?.Team == attacker.Team )
				++points;
		}
		AddPoints( attacker, points );
	}

	private bool IsNearBase( CtfPlayer victim, CtfTeam team )
	{
		if ( BaseDefendDistance < 0 || victim.GetComponent<PlayerController>() is not { IsValid: true } player ) return false;
		var center = player.WorldPosition + player.BodyBox( MathF.Abs( player.WorldTransform.UniformScale ) ).Center;
		var radiusSquared = BaseDefendDistance * BaseDefendDistance;
		return Map.Entities.OfType<CtfFlagBase>().Any( home => home.IsValid() && home.Team == team &&
			home.WorldPosition.DistanceSquared( center ) <= radiusSquared );
	}
}
