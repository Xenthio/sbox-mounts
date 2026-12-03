using System;
using System.Globalization;
using Sandbox.Rendering;

namespace GoldSrc.OpposingForce;

internal sealed class CtfHud
{
	private const string HomeFlag = "item_ctfflagh";
	private static readonly Color32 BlackMesaTint = new( 255, 160, 0 );
	private static readonly Color32 OpposingForceTint = new( 0, 160, 0 );

	internal sealed class Sprite( string atlas, Rect source )
	{
		internal string Atlas => atlas;
		internal Rect Source => source;
		private Texture _texture;

		internal void Draw( Painter painter, Vector2 position, Color tint )
		{
			_texture ??= Texture.Load( Atlas );
			if ( _texture is not { IsError: false } || Source.Right > _texture.Width || Source.Bottom > _texture.Height ) return;
			CtfHudIcon.DrawSprite( painter, _texture, Source, position, tint );
		}
	}

	private readonly Dictionary<(int Tier, string Name), Sprite> _sprites = [];

	internal CtfHud( GameMount mount )
	{
		if ( mount.FindFile( "sprites/hud.txt" ) is not { } file ) return;
		foreach ( var line in mount.FileSystem.ReadAllText( file ).Split( '\n' ) )
		{
			var row = line.Split( (char[])null, StringSplitOptions.RemoveEmptyEntries );
			if ( row.Length < 7 || !int.TryParse( row[1], out var tier ) || tier is not (320 or 640) ||
				!int.TryParse( row[3], out var x ) || !int.TryParse( row[4], out var y ) ||
				!int.TryParse( row[5], out var width ) || !int.TryParse( row[6], out var height ) ||
				x < 0 || y < 0 || width <= 0 || height <= 0 ) continue;
			if ( mount.FindMountPath( $"sprites/{row[2]}.spr" ) is not { } atlas ) continue;
			_sprites.TryAdd( (tier, row[0]), new Sprite( $"mount://{mount.Ident}/{atlas}/frame0.vtex", new Rect( x, y, width, height ) ) );
		}
	}

	internal Sprite Find( int tier, string name ) => _sprites.GetValueOrDefault( (tier, name) );

	internal static (string Name, Color32 Tint) HeldIcon( CtfPowerupKind? kind ) => kind switch
	{
		CtfPowerupKind.JumpPack => ("item_ctfljump", BlackMesaTint),
		CtfPowerupKind.Shield => ("item_ctfphev", new Color32( 128, 160, 255 )),
		CtfPowerupKind.Health => ("item_ctfregen", new Color32( 0, 255, 0 )),
		CtfPowerupKind.Accelerator => ("item_ctfaccel", new Color32( 255, 0, 0 )),
		CtfPowerupKind.Backpack => ("item_ctfbpack", new Color32( 255, 255, 0 )),
		_ => default
	};

	internal static string ScoreIcon( CtfMatch match, CtfFlag flag, CtfTeam team, GameObject viewer )
	{
		if ( flag.IsValid() )
		{
			if ( flag.IsDropped ) return "item_ctfflagd";
			if ( !flag.Carrier.IsValid() ) return HomeFlag;
			return flag.Carrier == viewer ? "item_ctfflagg" : "item_ctfflagc";
		}

		var icon = team == CtfTeam.BlackMesa ? match.BlackMesaScoreIcon : match.OpposingForceScoreIcon;
		if ( !string.IsNullOrWhiteSpace( icon ) ) return icon;
		return string.IsNullOrWhiteSpace( match.ScoreIcon ) ? HomeFlag : match.ScoreIcon;
	}

	internal void Draw( CameraComponent camera, CtfMatch match )
	{
		using var painter = camera.BeginHud();
		painter.BlendMode = BlendMode.Lighten;
		var size = painter.Bounds.Size;
		var tier = size.x >= 640 ? 640 : 320;
		var left = CtfHudIcon.DrawVisible( painter, match.Map.Entities.OfType<CtfHudIcon>() );
		var members = match.Scene.GetAllComponents<CtfPlayer>().Where( member => member.Active && !member.IsProxy );
		var local = members.FirstOrDefault( member => member.Network.Owner == Connection.Local )
			?? members.FirstOrDefault( member => member.Network.Owner is null );
		if ( !local.IsValid() || local.Team == CtfTeam.Any ) return;

		var held = local.Powerup;
		if ( held.IsValid() && held.Carrier == local.GameObject )
		{
			var (name, tint) = HeldIcon( held.Kind );
			if ( Find( tier, name ) is { } sprite )
				sprite.Draw( painter, left - new Vector2( 0, sprite.Source.Height + 5 ), tint );
		}

		var flags = match.Map.Entities.OfType<CtfFlag>();
		var blackMesa = flags.FirstOrDefault( flag => flag.IsValid() && flag.Team == CtfTeam.BlackMesa );
		var opposing = flags.FirstOrDefault( flag => flag.IsValid() && flag.Team == CtfTeam.OpposingForce );
		var hasFlags = blackMesa.IsValid() || opposing.IsValid();
		var bottom = MathF.Floor( size.y ) - 64;
		if ( !hasFlags || blackMesa.IsValid() )
			bottom = DrawScore( painter, tier, ScoreIcon( match, blackMesa, CtfTeam.BlackMesa, local.GameObject ), match.BlackMesaScore, BlackMesaTint, bottom );
		if ( !hasFlags || opposing.IsValid() )
			DrawScore( painter, tier, ScoreIcon( match, opposing, CtfTeam.OpposingForce, local.GameObject ), match.OpposingForceScore, OpposingForceTint, bottom );
	}

	private float DrawScore( Painter painter, int tier, string name, int score, Color tint, float bottom )
	{
		if ( Find( tier, name ) is not { } icon ) return bottom;
		var iconTop = bottom - icon.Source.Height - 5;
		icon.Draw( painter, new Vector2( 5, iconTop ), tint );
		var position = new Vector2( icon.Source.Width + 10, iconTop + MathF.Floor( icon.Source.Height / 2 ) - 5 );
		if ( score < 10 && Find( tier, "number_0" ) is { } zero ) position.x += zero.Source.Width;
		foreach ( var digit in score.ToString( CultureInfo.InvariantCulture ) )
		{
			if ( Find( tier, $"number_{digit}" ) is not { } sprite ) continue;
			sprite.Draw( painter, position, tint );
			position.x += sprite.Source.Width;
		}
		return iconTop;
	}
}
