using GoldSrc.Bsp;
using GoldSrc.Maps;

namespace GoldSrc.HalfLife;

[Title( "Dead Security Guard" ), Category( "Half-Life" )]
[NpcDefinition( "monster_barney_dead", "barney", MonsterClass.HumanPassive, 8, 0, 0, 0 )]
public sealed class DeadSecurityGuard : PosedCorpse
{
	public enum Position { Back, Side, Stomach }
	[Property] public Position Pose { get; set; }
	[Property, Hide] public int Body { get; set; }
	[Property, Hide] public int Skin { get; set; }

	internal override string PoseName => Pose switch
	{
		Position.Side => "lying_on_side",
		Position.Stomach => "lying_on_stomach",
		_ => "lying_on_back"
	};

	internal override void ApplyMapProperties( Entity entity )
	{
		base.ApplyMapProperties( entity );
		Pose = (Position)entity.GetInt( "pose" );
		Body = entity.GetInt( "body" );
		Skin = entity.GetInt( "skin" );
	}

	internal override void SetBody() => MapBuilder.ApplyBody( Renderer, Body, Skin );
}
