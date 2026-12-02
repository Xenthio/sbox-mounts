using GoldSrc.Maps;

namespace GoldSrc.OpposingForce;

[Hide]
public sealed class CtfControlTrigger : MapEntity
{
	[Property] public CtfTeam Team { get; set; }
	[Property] public int TeamPoints { get; set; }
	[Property] public float Cooldown { get; set; }

	private Collider _volume;
	private TimeUntil _ready;
	private readonly List<Collider> _touching = [];

	protected override void OnStart() => _volume = GetComponent<Collider>();

	protected override void OnFixedUpdate()
	{
		if ( !CanActivate() || !_volume.IsValid() ) return;
		_touching.Clear();
		_touching.AddRange( _volume.Touching );
		foreach ( var other in _touching )
		{
			var player = other.IsValid() ? other.GetComponentInParent<PlayerController>() : null;
			if ( !player.IsValid() || MapState.PlayerVitals( player ) is not { Health: > 0 } ) continue;
			var member = player.GetComponent<CtfPlayer>();
			if ( !member.IsValid() || member.Team == CtfTeam.Any || Team != CtfTeam.Any && member.Team != Team ) continue;
			Activate();
			return;
		}
	}

	public override void Trigger( GameObject activator = null )
	{
		if ( CanActivate() ) Activate();
	}

	public override void TurnOn( GameObject activator = null ) => Trigger();
	public override void TurnOff( GameObject activator = null ) => Trigger();

	private bool CanActivate() => Networking.IsHost && CanTrigger && _ready <= 0;

	private void Activate()
	{
		_ready = Cooldown;
		// The original sends the trigger itself as activator, including when a map button invokes it.
		Fire( OnTrigger, GameObject );
		if ( TeamPoints != 0 )
			Map.Entities.OfType<CtfMatch>().FirstOrDefault( match => match.IsValid() )?.AddTeamScore( Team, TeamPoints );
	}
}
