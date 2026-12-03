using System;
using GoldSrc.Maps;

namespace GoldSrc.OpposingForce;

[Hide]
public sealed partial class CtfPlayer : Component, PlayerController.IEvents, GoldSrc.HalfLife.IStudioReloadCapacity
{
	[Sync( SyncFlags.FromHost )] private int TeamNumber { get; set; }
	[Sync( SyncFlags.FromHost )] public int ObjectivePoints { get; internal set; }
	[Sync( SyncFlags.FromHost )] public int Frags { get; internal set; }
	[Sync( SyncFlags.FromHost )] public int Deaths { get; internal set; }
	[Sync( SyncFlags.FromHost )] public CtfPowerup Powerup { get; internal set; }

	private bool _drainHealth;
	private bool _drainArmour;
	private TimeUntil _nextCharge;
	private TimeUntil _duckWindow;
	private TimeUntil _nextJumpSound;

	private bool HasJumpPack => Powerup is { IsValid: true, Kind: CtfPowerupKind.JumpPack } && Powerup.Carrier == GameObject;

	void PlayerController.IEvents.PreInput()
	{
		if ( IsProxy || !HasJumpPack )
		{
			_duckWindow = 0;
			return;
		}
		var player = GetComponent<PlayerController>();
		if ( Input.Pressed( player.DuckButton ) ) _duckWindow = 1;
	}

	void PlayerController.IEvents.OnJumped()
	{
		if ( IsProxy || !HasJumpPack ) return;
		var player = GetComponent<PlayerController>();
		if ( player.IsSwimming || player.IsClimbing || !LongJumpModule.TryLaunch( player, _duckWindow ) ) return;
		PlayJumpPackSound();
	}

	[Rpc.Host( NetFlags.OwnerOnly )]
	private void PlayJumpPackSound()
	{
		if ( !HasJumpPack || _nextJumpSound > 0 ) return;
		_nextJumpSound = 0.25f;
		Powerup.Map.SourceMount?.NpcAudio.Emit( "ctf/pow_big_jump.wav", WorldPosition );
	}

	public CtfTeam Team
	{
		get => (CtfTeam)TeamNumber;
		set => TeamNumber = (int)value;
	}

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost ) return;
		UpdateBackpack();
		if ( _nextCharge > 0 ) return;
		_nextCharge = 0.5f;
		var player = GetComponent<PlayerController>();
		if ( !player.IsValid() || MapState.PlayerVitals( player ) is not { Health: > 0 } vitals )
		{
			_drainHealth = _drainArmour = false;
			return;
		}

		var kind = Powerup.IsValid() ? (CtfPowerupKind?)Powerup.Kind : null;
		if ( kind == CtfPowerupKind.Health )
		{
			_drainHealth = true;
			if ( vitals.Health < 150 )
			{
				vitals.Health = MathF.Min( 150, vitals.Health + 1 );
				Powerup.Map.SourceMount?.NpcAudio.Emit( "ctf/pow_health_charge.wav", WorldPosition );
			}
		}
		else if ( _drainHealth )
		{
			if ( vitals.Health > 100 ) vitals.Health = MathF.Max( 100, vitals.Health - 1 );
			else _drainHealth = false;
		}

		if ( kind == CtfPowerupKind.Shield )
		{
			_drainArmour = true;
			if ( vitals.Armour < 150 )
			{
				vitals.Armour = MathF.Min( 150, vitals.Armour + 1 );
				Powerup.Map.SourceMount?.NpcAudio.Emit( "ctf/pow_armor_charge.wav", WorldPosition );
			}
		}
		else if ( _drainArmour )
		{
			if ( vitals.Armour > 100 ) vitals.Armour = MathF.Max( 100, vitals.Armour - 1 );
			else _drainArmour = false;
		}
	}

	[ConCmd( "goldsrc_ctf_throw_powerup" )]
	public static void ThrowHeldPowerup()
	{
		Game.ActiveScene?.GetAllComponents<CtfPlayer>()
			.FirstOrDefault( member => !member.IsProxy && member.Powerup.IsValid() )?.RequestThrow();
	}

	[Rpc.Host( NetFlags.OwnerOnly )]
	private void RequestThrow()
	{
		if ( !Powerup.IsValid() || Powerup.Carrier != GameObject ) return;
		var player = GetComponent<PlayerController>();
		if ( !player.IsValid() || MapState.PlayerVitals( player ) is not { Health: > 0 } ) return;
		var match = Powerup.Map.Entities.OfType<CtfMatch>().FirstOrDefault( entry => entry.IsValid() );
		if ( match.IsValid() ) Powerup.Drop( match, player, thrown: true );
	}
}
