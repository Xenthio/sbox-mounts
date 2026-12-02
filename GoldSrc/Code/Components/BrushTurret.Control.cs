namespace GoldSrc.Maps;

public sealed partial class BrushTurret
{
	[Sync( SyncFlags.FromHost ), Change( nameof( OnControllerChanged ) )]
	public PlayerController Controller { get; private set; }

	private Vector3 _controlOrigin;
	private BaseInventoryComponent _inventory;
	private BaseInventoryItem _heldItem;
	private TimeUntil _nextManualShot;
	private TimeUntil _triggerHeld;
	private PlayerController _localController;
	private bool _previousPressing;
	private bool _releaseArmed;
	private bool _sentTrigger;
	private TimeUntil _nextTriggerUpdate;

	private void TryTakeControl( PlayerController player )
	{
		if ( Controller.IsValid() || !CanOperate( player ) || !IsMasterTriggered( player.GameObject ) ) return;
		if ( Scene.GetAllComponents<BrushTurret>().Any( gun => gun != this && gun.Controller == player ) ) return;

		_controlOrigin = player.WorldPosition;
		_nextThink = 0.05f;
		_nextManualShot = 0;
		_triggerHeld = 0;
		_inventory = player.GetComponentInChildren<BaseInventoryComponent>();
		_heldItem = _inventory?.ActiveItem;
		_inventory?.ForceHolster();
		Controller = player;
	}

	private void ReleaseController()
	{
		var player = Controller;
		Controller = null;
		if ( CanOperate( player ) && _heldItem.IsValid() && _inventory.IsValid() && _inventory.Items.Contains( _heldItem ) )
			_inventory.Switch( _heldItem );
		_inventory = null;
		_heldItem = null;
		_motion = default;
		_triggerHeld = 0;
		StopRotation();
	}

	private static bool CanOperate( PlayerController player ) => player.IsValid() && player.Active
		&& MapState.PlayerVitals( player ) is not { Health: <= 0 };

	private bool WithinControlRange() => CanOperate( Controller )
		&& Controller.WorldPosition.DistanceSquared( _controlOrigin ) < 30 * 30;

	private bool UpdateController()
	{
		if ( Controller is null ) return false;
		if ( !WithinControlRange() )
		{
			ReleaseController();
			return false;
		}
		if ( _inventory.IsValid() && _inventory.ActiveItem.IsValid() ) _inventory.ForceHolster();
		if ( _nextThink <= 0 )
		{
			UpdateAim( AimError( Controller.EyeAngles, WorldRotation.Angles() ) );
			_nextThink = 0.05f;
		}
		if ( _triggerHeld > 0 && _nextManualShot <= 0 )
		{
			_nextManualShot = 1 / FireRate;
			FireBurst( 1, Controller.GameObject );
		}
		return true;
	}

	private void OnControllerChanged( PlayerController previous, PlayerController current )
	{
		ReleaseLocalControls();
		if ( !current.IsValid() || current.IsProxy ) return;
		_localController = current;
		_previousPressing = current.EnablePressing;
		current.EnablePressing = false;
		_releaseArmed = false;
		_sentTrigger = false;
		_nextTriggerUpdate = 0;
	}

	private void ReleaseLocalControls()
	{
		if ( _localController.IsValid() ) _localController.EnablePressing = _previousPressing;
		_localController = null;
	}

	protected override void OnUpdate()
	{
		if ( Application.IsDedicatedServer || !_localController.IsValid() || _localController.IsProxy ) return;
		var use = _localController.UseButton;
		if ( !string.IsNullOrWhiteSpace( use ) )
		{
			if ( !Input.Down( use ) ) _releaseArmed = true;
			if ( _releaseArmed && Input.Pressed( use ) )
			{
				RequestDismount();
				return;
			}
		}
		var held = Input.Down( "attack1" );
		if ( held != _sentTrigger || (held && _nextTriggerUpdate <= 0) )
		{
			_sentTrigger = held;
			_nextTriggerUpdate = 0.2f;
			UpdateTrigger( held );
		}
	}

	private bool IsOperatorCaller() => CanOperate( Controller )
		&& (Rpc.Caller is null || (Controller.Network.Owner ?? Connection.Local) == Rpc.Caller);

	[Rpc.Host]
	private void RequestDismount()
	{
		if ( IsOperatorCaller() ) ReleaseController();
	}

	[Rpc.Host]
	private void UpdateTrigger( bool held )
	{
		if ( !IsOperatorCaller() || !WithinControlRange() ) return;
		// Expire held input if the operator's updates stop reaching the host.
		_triggerHeld = held ? 0.5f : 0;
	}
}
