using Sandbox;

namespace GoldSrc.Maps;

/// <summary>
/// CCineMonster - a scripted_sequence. It takes possession of the monster named by "m_iszEntity"
/// and holds it in an animation, which is how Half-Life poses its opening cast.
/// </summary>
[Category( "GoldSrc" )]
[Icon( "movie" )]
public sealed class ScriptedSequence : MapEntity
{
	/// <summary>The monster this script possesses, from "m_iszEntity".</summary>
	[Property] public int MoveTo { get; set; }
	[Property] public Monster Actor { get; set; }
	[Property] public string ActorName { get; set; }

	/// <summary>"m_iszPlay" - what the monster does once the script is triggered.</summary>
	[Property] public string PlaySequence { get; set; }
	[Property, Hide] public bool LeaveCorpse { get; set; }

	private TimeUntil? _autoStart;
	private GameObject _pendingActivator;
	[Property, Hide] public Transform? StartupCorpseMark { get; set; }

	internal bool RunsOnStartup => string.IsNullOrEmpty( TargetName ) &&
		(!string.IsNullOrEmpty( PlaySequence ) || MoveTo is 1 or 2 || !string.IsNullOrEmpty( Target ));

	protected override void OnStart()
	{
		if ( Networking.IsHost && RunsOnStartup ) _autoStart = 1;
	}

	protected override void OnFixedUpdate()
	{
		if ( _autoStart is not { } remaining || remaining > 0 ) return;
		_autoStart = null;
		Trigger( _pendingActivator );
	}

	public override void Trigger( GameObject activator = null )
	{
		if ( !CanTrigger || !Networking.IsHost ) return;
		_autoStart = null;
		_pendingActivator = null;
		if ( !Actor.IsValid() ) Actor = Map.FindAll( ActorName ).OfType<Monster>().FirstOrDefault();
		if ( !Actor.IsValid() )
		{
			if ( string.IsNullOrEmpty( ActorName ) ) return;
			_pendingActivator = activator;
			_autoStart = 1;
			return;
		}
		if ( Actor.Npc.IsValid() )
			Actor.Npc.StartScript( this, activator );
		else
			Actor.Play( PlaySequence );
	}

	public override void TurnOff( GameObject activator = null ) => Trigger( activator );

	internal void Finish( GameObject activator ) => Fire( OnTrigger, activator );
}
