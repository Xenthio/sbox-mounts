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

	internal static Vector2 DrawVisible( Painter painter, IEnumerable<CtfHudIcon> icons )
	{
		var visible = icons.Where( icon => icon.IsValid() && icon.Visible ).OrderBy( icon => icon.Slot );
		var size = painter.Bounds.Size;
		var centerY = System.MathF.Floor( size.y / 2 );
		var left = new Vector2( 5, centerY + 32 );
		foreach ( var icon in visible )
		{
			if ( icon.Slot is >= 0 and < 5 ) left.y -= icon.Draw( painter, left, stack: true );
			else if ( icon.Slot is >= 5 and < 8 ) icon.Draw( painter, new Vector2( 100, centerY ), stack: false );
			else if ( icon.Slot is >= 8 and < 11 ) icon.Draw( painter, new Vector2( size.x - 100, centerY ), stack: false );
		}
		return left;
	}

	private float Draw( Painter painter, Vector2 position, bool stack )
	{
		if ( string.IsNullOrEmpty( Atlas ) ) return 0;
		_texture ??= Texture.Load( Atlas );
		if ( _texture is not { IsError: false } ) return 0;
		var size = Vector2.Min( Source.Size, _texture.Size - Source.Position );
		if ( size.x <= 0 || size.y <= 0 ) return 0;
		if ( stack ) position.y -= size.y + 5;
		DrawSprite( painter, _texture, new Rect( Source.Position, size ), position, Tint );
		return size.y + 5;
	}

	internal static void DrawSprite( Painter painter, Texture texture, Rect source, Vector2 position, Color tint )
	{
		using var scope = painter.Scope();
		painter.Clip( new Rect( position, source.Size ) );
		painter.Texture( texture, new Rect( position - source.Position, texture.Size ), tint, FilterMode.Point );
	}
}
