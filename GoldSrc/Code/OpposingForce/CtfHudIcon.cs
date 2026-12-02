using GoldSrc.Maps;
using Sandbox.Rendering;

namespace GoldSrc.OpposingForce;

[Hide]
public sealed class CtfHudIcon : MapEntity
{
	[Property] public int Slot { get; set; }
	[Property] public string Atlas { get; set; }
	[Property] public Rect Source { get; set; }
	[Property] public Color Tint { get; set; }
	[Sync( SyncFlags.FromHost )] public bool Visible { get; private set; }

	private Texture _texture;

	public override void Trigger( GameObject activator = null ) => SetVisible( !Visible, activator );
	public override void TurnOn( GameObject activator = null ) => SetVisible( true, activator );
	public override void TurnOff( GameObject activator = null ) => SetVisible( false, activator );

	private void SetVisible( bool visible, GameObject activator )
	{
		if ( !Networking.IsHost || !CanTrigger || !IsMasterTriggered( activator ) ) return;
		Visible = visible;
		if ( !visible ) return;
		foreach ( var icon in Map.Entities.OfType<CtfHudIcon>() )
			if ( icon.IsValid() && icon != this && icon.Slot == Slot ) icon.Visible = false;
	}

	internal static void DrawVisible( CameraComponent camera, IEnumerable<CtfHudIcon> icons )
	{
		var visible = icons.Where( icon => icon.IsValid() && icon.Visible ).OrderBy( icon => icon.Slot );
		using var iterator = visible.GetEnumerator();
		if ( !iterator.MoveNext() ) return;

		using var painter = camera.BeginHud();
		painter.BlendMode = Sandbox.BlendMode.Lighten;
		var size = painter.Bounds.Size;
		var centerY = System.MathF.Floor( size.y / 2 );
		var left = new Vector2( 5, centerY + 32 );
		do
		{
			var icon = iterator.Current;
			if ( icon.Slot is >= 0 and < 5 ) left.y -= icon.Draw( painter, left, stack: true );
			else if ( icon.Slot is >= 5 and < 8 ) icon.Draw( painter, new Vector2( 100, centerY ), stack: false );
			else if ( icon.Slot is >= 8 and < 11 ) icon.Draw( painter, new Vector2( size.x - 100, centerY ), stack: false );
		} while ( iterator.MoveNext() );
	}

	private float Draw( Painter painter, Vector2 position, bool stack )
	{
		if ( string.IsNullOrEmpty( Atlas ) ) return 0;
		_texture ??= Texture.Load( Atlas );
		if ( _texture is not { IsError: false } ) return 0;
		var size = Vector2.Min( Source.Size, _texture.Size - Source.Position );
		if ( size.x <= 0 || size.y <= 0 ) return 0;
		if ( stack ) position.y -= size.y + 5;
		using var scope = painter.Scope();
		painter.Clip( new Rect( position, size ) );
		painter.Texture( _texture, new Rect( position - Source.Position, _texture.Size ), Tint, FilterMode.Point );
		return size.y + 5;
	}
}
