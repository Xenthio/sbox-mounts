using GoldSrc.HalfLife;
using GoldSrc.Maps;

namespace GoldSrc.OpposingForce;

[Hide]
public sealed class NuclearBombConsole : MapEntity, Component.IPressable
{
	internal const string TickingSample = "common/nuke_ticking.wav";
	private const float FirstFlash = 0.5f, FlashInterval = 0.1f;
	private static readonly BBox Bounds = new( new Vector3( -16, -16, 0 ), new Vector3( 16, 16, 32 ) );

	[Property] public ModelRenderer Timer { get; set; }
	[Property] public ModelRenderer Button { get; set; }
	[Property] public float Wait { get; set; }
	[Property, Sync( SyncFlags.FromHost )] public bool Armed { get; set; }
	[Sync( SyncFlags.FromHost )] public bool Used { get; private set; }
	[Sync( SyncFlags.FromHost )] public TimeSince ArmedFor { get; private set; }

	private TimeUntil _ready;
	private bool _restored, _playingTick;
	private SoundHandle _tick;
	private int _timerSkin = -1, _buttonSkin = -1;
	private GameMount Mount => Map?.SourceMount;
	private bool CanUse => CanTrigger && (Wait >= 0 || !Used) && _ready <= 0;

	internal static NuclearBombConsole Create( GameMount mount, Bsp.Entity entity )
	{
		var go = new GameObject( false, "Nuclear bomb console" )
		{
			WorldPosition = entity.Origin,
			WorldRotation = entity.Rotation,
			NetworkMode = NetworkMode.Object
		};
		ModelRenderer AddModel( GameObject owner, string file )
		{
			var renderer = owner.AddComponent<ModelRenderer>();
			if ( mount.FindMountPath( $"models/{file}.mdl" ) is { } model )
				renderer.Model = Model.Load( $"mount://{mount.Ident}/{model}.vmdl" );
			return renderer;
		}

		AddModel( go, "nuke_case" );
		var collider = go.AddComponent<BoxCollider>();
		collider.Static = true;
		collider.Scale = Bounds.Size;
		collider.Center = Bounds.Center;
		var console = go.AddComponent<NuclearBombConsole>();
		console.Timer = AddModel( new GameObject( go, true, "Timer" ), "nuke_timer" );
		console.Button = AddModel( new GameObject( go, true, "Switch" ), "nuke_button" );
		console.Armed = entity.GetInt( "initialstate" ) != 0;
		console.Wait = entity.GetFloat( "wait" );
		console.OutputDelay = entity.GetFloat( "delay" );
		console.OutputKillTarget = entity.GetString( "killtarget" );
		console.ArmedFor = 0;
		console.UpdatePresentation();
		go.Enabled = true;
		return console;
	}

	protected override void OnStart()
	{
		if ( !Networking.IsHost || _restored ) return;
		ArmedFor = 0;
		var floor = Scene.Trace.Box( Bounds, WorldPosition, WorldPosition + Vector3.Down * 256 )
			.IgnoreGameObjectHierarchy( GameObject ).WithoutTags( "trigger" ).Run();
		if ( floor.StartedSolid ) return;
		if ( floor.Hit ) WorldPosition = floor.EndPosition;
		else Kill();
	}

	public override void Trigger( GameObject activator = null )
	{
		if ( !Networking.IsHost || !CanUse ) return;
		Used = true;
		Armed = !Armed;
		if ( Armed ) ArmedFor = 0;
		_ready = System.Math.Max( 0, Wait );
		Mount?.NpcAudio.Emit( Armed ? "buttons/button6.wav" : "buttons/button4.wav", WorldPosition );
		Fire( Map?.BuildOutput( Target, UseType.Toggle, OutputDelay, OutputKillTarget ), activator );
	}

	public override void TurnOn( GameObject activator = null )
	{
		if ( !Armed ) Trigger( activator );
	}

	public override void TurnOff( GameObject activator = null )
	{
		if ( Armed ) Trigger( activator );
	}

	bool IPressable.CanPress( IPressable.Event e ) => e.Source is PlayerController && CanUse;

	bool IPressable.Press( IPressable.Event e )
	{
		if ( e.Source is not PlayerController player || !CanUse ) return false;
		PressConsole( player );
		return true;
	}

	[Rpc.Host]
	private void PressConsole( PlayerController player )
	{
		if ( !player.IsValid() || (Rpc.Caller is { } caller && (player.Network.Owner ?? Connection.Local) != caller)
			|| !CanUse || GetComponent<BoxCollider>() is not { } collider ) return;
		var eye = player.EyePosition;
		var point = collider.FindClosestPoint( eye );
		if ( point.DistanceSquared( eye ) > player.ReachLength * player.ReachLength ) return;
		var trace = Scene.Trace.Ray( eye, point ).IgnoreGameObjectHierarchy( player.GameObject ).WithoutTags( "trigger" ).Run();
		if ( trace.Hit && trace.GameObject != GameObject && trace.EndPosition.DistanceSquared( point ) > 1 ) return;
		Trigger( player.GameObject );
	}

	protected override void OnUpdate() => UpdatePresentation();

	private void UpdatePresentation()
	{
		var age = (float)ArmedFor;
		var timer = !Armed ? 3 : age < FirstFlash ? 0 : (1 + (int)((age - FirstFlash) / FlashInterval)) % 3;
		if ( Timer.IsValid() && _timerSkin != timer )
		{
			_timerSkin = timer;
			Timer.MaterialGroup = $"Skin {timer}";
		}
		var button = Armed ? 1 : 0;
		if ( Button.IsValid() && _buttonSkin != button )
		{
			_buttonSkin = button;
			Button.MaterialGroup = $"Skin {button}";
		}

		if ( Application.IsDedicatedServer ) return;
		var ticking = Armed && age >= FirstFlash + 2 * FlashInterval;
		if ( ticking == _playingTick || (ticking && !Map.IsValid()) ) return;
		_playingTick = ticking;
		if ( ticking ) _tick = NpcAudio.Play( Mount?.NpcAudio.Find( TickingSample ), WorldPosition, 0.75f, attenuation: GoldSrcSoundEvents.Idle );
		else _tick?.Stop();
	}

	protected override void OnDisabled()
	{
		_tick?.Stop();
		_playingTick = false;
	}

	internal sealed record SavedState( bool Armed, bool Used, float ArmedFor, float ReadyIn );
	internal SavedState Capture() => new( Armed, Used, ArmedFor, _ready );

	internal void Restore( SavedState saved )
	{
		_restored = true;
		Armed = saved.Armed;
		Used = saved.Used;
		ArmedFor = saved.ArmedFor;
		_ready = saved.ReadyIn;
		UpdatePresentation();
	}
}
