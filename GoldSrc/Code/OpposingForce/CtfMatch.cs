using System;
using GoldSrc.Maps;

namespace GoldSrc.OpposingForce;

[Hide]
public sealed partial class CtfMatch : MapEntity, Component.IDamageable.IEvents
{
	internal override bool NeedsBspContents => true;

	[Property] public float FlagReturnTime { get; set; } = 30;
	[Property] public float PowerupRespawnTime { get; set; } = 30;
	[Property] public float CaptureAssistTime { get; set; } = 10;
	[Property] public float DefendCarrierTime { get; set; } = 10;
	[Property] public float BaseDefendDistance { get; set; } = 192;
	[Property] public int MapScoreLimit { get; set; }
	[Property] public string ScoreIcon { get; set; }
	[Property] public string BlackMesaScoreIcon { get; set; }
	[Property] public string OpposingForceScoreIcon { get; set; }

	[Sync( SyncFlags.FromHost )] public int BlackMesaScore { get; private set; }
	[Sync( SyncFlags.FromHost )] public int OpposingForceScore { get; private set; }

	private const float SpawnClearance = 128;
	private readonly Dictionary<Guid, CtfTeam> _connectionTeams = [];
	private readonly HashSet<CtfPlayer> _assigned = [];
	private readonly Dictionary<PlayerController, CtfTeam> _placed = [];
	private readonly Dictionary<CtfTeam, CtfSpawn> _lastSpawn = [];
	private TimeUntil _nextRosterCheck;
	private CtfPowerupSpawn _lastPowerupSpawn;
	private CtfHud _hud;

	protected override void OnUpdate()
	{
		if ( Application.IsHeadless || !Map.IsValid() || Scene.Camera is not { IsValid: true } camera ||
			Map.SourceMount is not { } mount ) return;
		_hud ??= new CtfHud( mount );
		_hud.Draw( camera, this );
	}

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost || !Map.IsValid() || _nextRosterCheck > 0 ) return;
		_nextRosterCheck = 0.1f;
		var players = Scene.GetAllComponents<PlayerController>().Where( p => p.Active && MapState.PlayerVitals( p ) is { Health: > 0 } ).ToArray();
		var living = players.ToHashSet();
		foreach ( var pawn in _placed.Keys.Where( p => !living.Contains( p ) ).ToArray() ) _placed.Remove( pawn );
		var participants = players.Select( p => p.GetComponent<CtfPlayer>() ).Where( p => p.IsValid() ).ToList();
		var reserved = new List<Vector3>();
		_assigned.RemoveWhere( p => !p.IsValid() );

		foreach ( var player in players )
		{
			var owner = player.Network.Owner;
			var member = player.GetComponent<CtfPlayer>();
			if ( member.IsValid() && member.Team == CtfTeam.Any ) continue;
			var team = member.IsValid() ? member.Team : owner is not null && _connectionTeams.TryGetValue( owner.Id, out var previous )
				? previous : FewestPlayers( participants );
			if ( _placed.TryGetValue( player, out var placedTeam ) && placedTeam == team ) continue;

			var destination = SelectSpawn( player, team, players, reserved ) ?? SelectSpawn( player, CtfTeam.Any, players, reserved );
			if ( destination is not { } start ) continue;

			if ( !member.IsValid() )
			{
				member = player.GameObject.AddComponent<CtfPlayer>();
				member.Team = team;
				RestoreScore( member, owner );
				_assigned.Add( member );
				participants.Add( member );
				player.GameObject.Network.Refresh( member );
			}
			if ( owner is not null ) _connectionTeams[owner.Id] = team;
			_placed[player] = team;
			reserved.Add( start.Position );
			DisplacerTravel.MovePlayer( player, start.Position, start.Rotation.Angles(), null );
		}

		foreach ( var flag in Map.Entities.OfType<CtfFlag>() )
			if ( flag.IsValid() ) flag.Tick( this, players );
		foreach ( var pickup in Map.Entities.OfType<CtfPowerup>() )
			if ( pickup.IsValid() ) pickup.Tick( this, players );
	}

	void Component.IDamageable.IEvents.OnDamaging( Component.IDamageable.DamageEvent hit )
	{
		if ( !Networking.IsHost || hit.Cancelled || hit.AcceptedDamage <= 0 || !Map.IsValid() ) return;
		if ( hit.DamageInfo.Tags.Has( "fall" ) ) return;
		if ( hit.Victim?.GetComponentInParent<CtfPlayer>() is not { IsValid: true, Team: not CtfTeam.Any } ) return;
		if ( hit.Instigator?.GetComponentInParent<CtfPlayer>() is not { IsValid: true, Team: not CtfTeam.Any } attacker ) return;
		if ( attacker.Powerup is not { IsValid: true, Kind: CtfPowerupKind.Accelerator } powerup
			|| powerup.Map != Map || powerup.Carrier != attacker.GameObject ) return;
		if ( attacker.GetComponent<PlayerController>() is not { IsValid: true } player
			|| MapState.PlayerVitals( player ) is not { Health: > 0 } ) return;

		hit.AcceptedDamage *= 1.6f;
		Map.SourceMount?.NpcAudio.Emit( "turret/tu_ping.wav", hit.Victim.WorldPosition );
	}

	internal Vector3 ChoosePowerupSpawn( CtfPowerup pickup )
	{
		if ( pickup.StayAtHome ) return pickup.Home;
		var loose = Map.Entities.OfType<CtfPowerup>().Where( p => p.IsValid() && p != pickup && p.Available ).ToArray();
		var available = Map.Entities.OfType<CtfPowerupSpawn>().Where( start => start.IsValid() && start.Active
			&& loose.All( p => p.WorldPosition.DistanceSquared( start.WorldPosition ) >= SpawnClearance * SpawnClearance ) ).ToArray();
		if ( available.Length == 0 ) return pickup.Home;
		var lead = BlackMesaScore - OpposingForceScore;
		var trailing = lead > 0 ? CtfTeam.OpposingForce : CtfTeam.BlackMesa;
		var deficit = Math.Abs( lead );
		var preferred = deficit == 0 ? available : available.Where( start => start.Team == trailing || deficit == 1 && start.Team == CtfTeam.Any ).ToArray();
		var choices = preferred.Length == 0 ? available : preferred;
		var alternatives = choices.Where( start => start != _lastPowerupSpawn ).ToArray();
		if ( alternatives.Length > 0 ) choices = alternatives;
		_lastPowerupSpawn = choices[Game.Random.Int( 0, choices.Length - 1 )];
		return _lastPowerupSpawn.WorldPosition;
	}

	internal CtfFlag CarriedBy( GameObject player ) =>
		Map.Entities.OfType<CtfFlag>().FirstOrDefault( flag => flag.IsValid() && flag.Carrier == player );

	internal bool CaptureAtHome( CtfFlag home, PlayerController player, CtfPlayer member )
	{
		if ( !home.IsHome || CarriedBy( player.GameObject ) is not { IsValid: true } stolen || stolen.Team == home.Team )
			return false;

		stolen.ReturnHome();
		home.AwardAssist( this, member );
		AddPoints( member, 10 );
		AddTeamScore( home.Team, 1 );
		return true;
	}

	internal void AddTeamScore( CtfTeam team, int points )
	{
		if ( team == CtfTeam.BlackMesa ) BlackMesaScore += points;
		if ( team == CtfTeam.OpposingForce ) OpposingForceScore += points;
	}

	private static CtfTeam FewestPlayers( List<CtfPlayer> players ) =>
		players.Count( p => p.Team == CtfTeam.BlackMesa ) <= players.Count( p => p.Team == CtfTeam.OpposingForce )
			? CtfTeam.BlackMesa : CtfTeam.OpposingForce;

	private DisplacerTravel.Destination? SelectSpawn( PlayerController player, CtfTeam team, PlayerController[] players, List<Vector3> reserved )
	{
		var starts = Map.Entities.OfType<CtfSpawn>().Where( s => s.IsValid() && s.Team == team ).ToArray();
		if ( starts.Length == 0 ) return null;

		var previous = Array.IndexOf( starts, _lastSpawn.GetValueOrDefault( team ) );
		var first = (previous + Game.Random.Int( 1, 5 )) % starts.Length;
		for ( var i = 0; i < starts.Length; ++i )
		{
			var candidate = starts[(first + i) % starts.Length];
			if ( !candidate.AvailableTo( player ) ) continue;
			var position = candidate.WorldPosition;
			if ( reserved.Any( origin => origin.DistanceSquared( position ) < SpawnClearance * SpawnClearance )
				|| players.Any( other => other != player && other.WorldPosition.DistanceSquared( position ) < SpawnClearance * SpawnClearance ) ) continue;

			var landing = DisplacerTravel.FindLanding( player, candidate.Start );
			if ( landing is null ) continue;
			_lastSpawn[team] = candidate;
			return landing;
		}
		return null;
	}

	protected override void OnDisabled()
	{
		foreach ( var member in _assigned )
		{
			if ( !member.IsValid() ) continue;
			var owner = member.GameObject;
			member.Destroy();
			if ( Networking.IsHost && owner.IsValid() ) owner.Network.Refresh();
		}
		_assigned.Clear();
		_connectionTeams.Clear();
		_connectionScores.Clear();
		_placed.Clear();
		_lastSpawn.Clear();
	}
}
