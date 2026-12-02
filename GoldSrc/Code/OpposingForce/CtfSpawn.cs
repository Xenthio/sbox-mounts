using GoldSrc.Maps;

namespace GoldSrc.OpposingForce;

public enum CtfTeam
{
	Any,
	BlackMesa,
	OpposingForce
}

[Hide]
public sealed class CtfSpawn : MapEntity
{
	[Property] public CtfTeam Team { get; set; }
	[Property] public SpawnPoint Start { get; set; }

	internal bool AvailableTo( PlayerController player ) => Active && Start is { IsValid: true, Active: true }
		&& IsMasterTriggered( player.GameObject );

	public override void Trigger( GameObject activator = null ) => SetAvailable( Start.IsValid() && !Start.Enabled );
	public override void TurnOn( GameObject activator = null ) => SetAvailable( true );
	public override void TurnOff( GameObject activator = null ) => SetAvailable( false );

	private void SetAvailable( bool enabled )
	{
		if ( Networking.IsHost && CanTrigger && Start.IsValid() ) Start.Enabled = enabled;
	}
}

[Hide]
public sealed class CtfPowerupSpawn : MapEntity
{
	[Property] public CtfTeam Team { get; set; }
}
