using GoldSrc.Bsp;
using GoldSrc.Maps;
using GoldSrc.OpposingForce;

namespace GoldSrc;

public partial class OpposingForceMount
{
	private static MapEntity CreateCtfEntity( Entity entity )
	{
		var go = new GameObject( true, entity.ClassName )
		{
			WorldPosition = entity.Origin,
			WorldRotation = Rotation.FromYaw( entity.Angles.yaw )
		};

		switch ( entity.ClassName )
		{
			case "info_ctfspawn":
				var player = go.AddComponent<CtfSpawn>();
				player.Team = ReadCtfTeam( entity );
				player.Start = go.AddComponent<SpawnPoint>();
				return player;

			case "info_ctfspawn_powerup":
				var powerup = go.AddComponent<CtfPowerupSpawn>();
				powerup.Team = ReadCtfTeam( entity );
				return powerup;

			default:
				var match = go.AddComponent<CtfMatch>();
				match.FlagReturnTime = entity.GetFloat( "flagreturntime", match.FlagReturnTime );
				match.PowerupRespawnTime = entity.GetFloat( "poweruprespawntime", match.PowerupRespawnTime );
				match.CaptureAssistTime = entity.GetFloat( "captureassisttime", match.CaptureAssistTime );
				match.DefendCarrierTime = entity.GetFloat( "defendcarriertime", match.DefendCarrierTime );
				match.BaseDefendDistance = entity.GetFloat( "basedefenddist", match.BaseDefendDistance );
				match.MapScoreLimit = entity.GetInt( "map_score_max" );
				match.ScoreIcon = entity.GetString( "score_icon_name" );
				match.BlackMesaScoreIcon = entity.GetString( "score_icon_namebm" );
				match.OpposingForceScoreIcon = entity.GetString( "score_icon_nameof" );
				return match;
		}
	}

	private static CtfTeam ReadCtfTeam( Entity entity ) => entity.GetInt( "team_no" ) switch
	{
		1 => CtfTeam.BlackMesa,
		2 => CtfTeam.OpposingForce,
		_ => CtfTeam.Any
	};
}
