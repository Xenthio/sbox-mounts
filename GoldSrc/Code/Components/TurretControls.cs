namespace GoldSrc.Maps;

[Title( "GoldSrc Turret Controls" ), Icon( "control_camera" )]
public sealed class TurretControls : MapEntity, Component.IPressable
{
	[Property] public BrushTurret Turret { get; set; }

	bool IPressable.CanPress( IPressable.Event e ) => e.Source is PlayerController player && CanUse( player );

	bool IPressable.Press( IPressable.Event e )
	{
		if ( e.Source is not PlayerController player || !CanUse( player ) ) return false;
		PressControls( player );
		return true;
	}

	[Rpc.Host]
	private void PressControls( PlayerController player )
	{
		if ( !player.IsValid() || (Rpc.Caller is { } caller && (player.Network.Owner ?? Connection.Local) != caller)
			|| !CanUse( player ) || GetComponent<BoxCollider>() is not { } zone ) return;

		var eye = player.EyePosition;
		var point = zone.FindClosestPoint( eye );
		if ( point.DistanceSquared( eye ) > player.ReachLength * player.ReachLength ) return;
		var trace = Scene.Trace.Ray( eye, point ).IgnoreGameObjectHierarchy( player.GameObject ).Run();
		if ( trace.Hit && trace.EndPosition.DistanceSquared( point ) > 1 ) return;

		Trigger( player.GameObject );
	}

	private bool CanUse( PlayerController player ) => CanTrigger && Turret.IsValid() && Turret.PlayerControlled
		&& (!Turret.Controller.IsValid() || Turret.Controller == player);

	public override void Trigger( GameObject activator = null ) => Turret?.Trigger( activator );
	public override void TurnOn( GameObject activator = null ) => Turret?.TurnOn( activator );
	public override void TurnOff( GameObject activator = null ) => Turret?.TurnOff( activator );
	public override void SetValue( float value, GameObject activator = null ) => Turret?.SetValue( value, activator );
}
