using GoldSrc.HalfLife;
using GoldSrc.Maps;

namespace GoldSrc.OpposingForce;

[Hide]
public sealed class DisplacerTarget : MapEntity
{
	[Property] public bool Xen { get; set; }
}

[Hide]
public sealed class XenReturn : MapEntity, Component.ITriggerListener
{
	private readonly HashSet<PlayerController> _pending = [];

	void ITriggerListener.OnTriggerEnter( Collider other )
	{
		if ( !Networking.IsHost || !CanTrigger || !other.IsValid() ) return;
		var player = other.GetComponentInParent<PlayerController>();
		if ( player.IsValid() ) _pending.Add( player );
	}

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost || !CanTrigger || _pending.Count == 0 ) return;
		foreach ( var player in _pending )
		{
			if ( player.IsValid() ) DisplacerTravel.Return( player, Map );
		}
		_pending.Clear();
	}
}

[Hide]
public sealed class DisplacerTravel : Component
{
	private Vector3 Departure { get; set; }
	internal readonly record struct Destination( Vector3 Position, Rotation Rotation, bool Xen );

	internal static Destination? Select( PlayerController player )
	{
		var maps = player.Scene.GetAllComponents<MapState>().Where( map => map.MountIdent == "opfor" );
		foreach ( var map in maps )
		{
			if ( map.Entities.OfType<DisplacerTarget>().FirstOrDefault( target => target.IsValid() && target.Active && target.Xen ) is { } entry )
				return new( entry.WorldPosition + Vector3.Up, entry.WorldRotation, true );
		}

		return WeaponDamage.Deathmatch ? SelectMultiplayerSpawn( player ) : null;
	}

	internal static Destination? SelectMultiplayerSpawn( PlayerController player )
	{
		var isExpansionMap = player.Scene.GetAllComponents<MapState>().Any( map => map.MountIdent == "opfor" );
		var candidates = player.Scene.GetAllComponents<SpawnPoint>()
			.Where( spawn => spawn.Active && (!isExpansionMap || spawn.GameObject.Name == "info_player_deathmatch") )
			.OrderBy( _ => Game.Random.Float() );
		foreach ( var spawn in candidates )
		{
			if ( FindLanding( player, spawn ) is { } landing ) return landing;
		}
		return null;
	}

	internal static Destination? FindLanding( PlayerController player, SpawnPoint spawn )
	{
		var floor = player.Scene.Trace.Ray( spawn.WorldPosition, spawn.WorldPosition + Vector3.Down * 100 )
			.IgnoreGameObjectHierarchy( player.GameObject ).WithoutTags( "trigger", "player", "playercontroller", "npc" ).Run();
		var landing = (floor.Hit ? floor.EndPosition : spawn.WorldPosition) + Vector3.Up;
		var hull = BBox.FromPositionAndSize( Vector3.Up * 35, new Vector3( 30, 30, 68 ) );
		var blocked = player.Scene.Trace.Box( hull, landing, landing ).IgnoreGameObjectHierarchy( player.GameObject ).WithoutTags( "trigger" ).Run();
		return blocked.Hit || blocked.StartedSolid ? null : new( landing, spawn.WorldRotation, false );
	}

	internal static void Depart( PlayerController player, Destination destination )
	{
		if ( destination.Xen ) player.GameObject.GetOrAddComponent<DisplacerTravel>().Departure = player.WorldPosition;
		MovePlayer( player, destination.Position, destination.Rotation.Angles(), destination.Xen ? 0.6f : null );
	}

	internal static void Return( PlayerController player, MapState map )
	{
		if ( !map.IsValid() ) return;
		var travel = player.GetComponent<DisplacerTravel>();
		var from = travel.IsValid() ? travel.Departure : player.WorldPosition;
		var landing = map.Entities.OfType<DisplacerTarget>()
			.Where( target => target.IsValid() && target.Active && !target.Xen && target.WorldPosition.DistanceSquared( from ) < 8192f * 8192f )
			.OrderBy( target => target.WorldPosition.DistanceSquared( from ) ).FirstOrDefault();
		if ( !landing.IsValid() ) return;

		travel?.Destroy();
		MovePlayer( player, landing.WorldPosition + Vector3.Up, landing.WorldRotation.Angles(), 1 );
		map.SourceMount?.NpcAudio.Emit( "weapons/displacer_self.wav", landing.WorldPosition );
	}

	[Rpc.Broadcast( NetFlags.HostOnly )]
	internal static void MovePlayer( PlayerController player, Vector3 position, Angles angles, float? gravity )
	{
		if ( !player.IsValid() || player.IsProxy ) return;
		player.PreventGrounding( 0.1f );
		player.WorldPosition = position;
		player.WorldRotation = Rotation.FromYaw( angles.yaw );
		player.EyeAngles = angles;
		if ( player.Body.IsValid() )
		{
			player.Body.Velocity = Vector3.Zero;
			if ( gravity.HasValue ) player.Body.GravityScale = gravity.Value;
		}
		player.Transform.ClearInterpolation();
	}
}
