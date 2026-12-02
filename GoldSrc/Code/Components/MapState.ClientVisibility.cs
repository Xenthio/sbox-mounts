namespace GoldSrc.Maps;

public sealed partial class MapState
{
	[Property, Hide] public string BspScenePath { get; set; }

	private PlayerController _visibilityClient;
	private Vector3 _visibilityEye;
	private TimeUntil _nextVisibilityClient;

	internal Bsp.BspVisibility ClientVisibility => !string.IsNullOrEmpty( BspScenePath )
		? (SourceMount?.GetByPath( BspScenePath ) as MapLoader)?.ClientVisibility : null;

	internal PlayerController VisibleClient( Bsp.BspVisibility visibility, Vector3 point )
	{
		var client = ClientToCheck();
		return client.IsValid() && visibility.CanSee( _visibilityEye, WorldTransform.PointToLocal( point ) ) ? client : null;
	}

	private PlayerController ClientToCheck()
	{
		if ( _nextVisibilityClient > 0 && (_visibilityClient is null || _visibilityClient.IsValid()) )
			return _visibilityClient;

		_nextVisibilityClient = 0.1f;
		PlayerController first = null;
		var takeNext = !_visibilityClient.IsValid();
		foreach ( var player in Scene.GetAllComponents<PlayerController>() )
		{
			if ( PlayerVitals( player ) is { Health: <= 0 } ) continue;
			first ??= player;
			if ( takeNext )
			{
				first = player;
				break;
			}
			takeNext = player == _visibilityClient;
		}
		if ( first.IsValid() ) _visibilityEye = WorldTransform.PointToLocal( first.EyePosition );
		return _visibilityClient = first;
	}
}
