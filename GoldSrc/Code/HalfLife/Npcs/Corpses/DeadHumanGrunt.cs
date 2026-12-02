using GoldSrc.Bsp;
using GoldSrc.Maps;

namespace GoldSrc.HalfLife;

[Title( "Dead Human Grunt" ), Category( "Half-Life" )]
[NpcDefinition( "monster_hgrunt_dead", "hgrunt", MonsterClass.HumanPassive, 8, 0, 0, 0 )]
public sealed class DeadHumanGrunt : PosedCorpse
{
	public enum Position { Stomach, Side, Sitting }
	[Property] public Position Pose { get; set; }
	internal override string PoseName => Pose switch
	{
		Position.Side => "deadside",
		Position.Sitting => "deadsitting",
		_ => "deadstomach"
	};

	[Property] public bool Commander { get; set; }
	[Property] public bool HasGun { get; set; } = true;
	[Property, Hide] public int PackedBody { get; set; } = -1;
	[Property, Hide] public int Skin { get; set; }

	internal override void ApplyMapProperties( Entity entity )
	{
		base.ApplyMapProperties( entity );
		Pose = (Position)entity.GetInt( "pose" );
		var body = entity.GetInt( "body" );
		// The first four values are legacy head and weapon presets.
		PackedBody = body >= 4 ? body : -1;
		Skin = PackedBody >= 0 ? entity.GetInt( "skin" ) : 0;
		Commander = (body & 1) != 0;
		HasGun = (body & 2) == 0;
	}

	internal override void SetBody()
	{
		if ( PackedBody >= 0 )
		{
			MapBuilder.ApplyBody( Renderer, PackedBody, Skin );
			return;
		}
		Renderer.SetBodyGroup( "heads", Commander ? 1 : 0 );
		Renderer.SetBodyGroup( "weapons", HasGun ? 0 : 2 );
	}
}
