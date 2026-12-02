using GoldSrc.Maps;

namespace GoldSrc.OpposingForce;

[Hide]
public sealed class GenericItem : MapEntity
{
	[Property] public SkinnedModelRenderer Renderer { get; set; }
	[Property] public string IdleSequence { get; set; }
	[Property] public bool DropToFloor { get; set; }

	private TimeUntil _startAnimation;
	private bool _waitingForAnimation;
	private TimeUntil? _removeAt;

	protected override void OnStart()
	{
		_waitingForAnimation = !string.IsNullOrEmpty( IdleSequence );
		_startAnimation = 0.1f;

		if ( !DropToFloor || !Networking.IsHost ) return;
		var trace = Scene.Trace.Ray( WorldPosition, WorldPosition + Vector3.Down * 256 )
			.WithTag( "world" ).Run();
		if ( trace.StartedSolid ) return;
		if ( trace.Hit ) WorldPosition = trace.EndPosition;
		else Kill();
	}

	protected override void OnFixedUpdate()
	{
		if ( _removeAt is { } remove && remove <= 0 )
		{
			Kill();
			return;
		}

		if ( !_waitingForAnimation || _startAnimation > 0 ) return;
		_waitingForAnimation = false;
		if ( !Renderer.IsValid() ) return;
		Renderer.Sequence.Name = IdleSequence;
		Renderer.Sequence.Looping = true;
		Renderer.Sequence.PlaybackRate = 1;
	}

	public override void Trigger( GameObject activator = null )
	{
		if ( Networking.IsHost && CanTrigger ) _removeAt = 0.1f;
	}

	public override void TurnOff( GameObject activator = null ) => Trigger( activator );
}
