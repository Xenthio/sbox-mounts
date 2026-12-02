using GoldSrc.Bsp;
using GoldSrc.Maps;
using GoldSrc.OpposingForce;

namespace GoldSrc;

public partial class OpposingForceMount
{
	private MapEntity CreateCtfEntity( Entity entity )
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

			case "ctf_hudicon":
				go.NetworkMode = NetworkMode.Object;
				var icon = go.AddComponent<CtfHudIcon>();
				icon.Slot = entity.GetInt( "icon_index" );
				icon.Source = new Rect( entity.GetInt( "icon_left" ), entity.GetInt( "icon_top" ),
					entity.GetInt( "icon_width" ), entity.GetInt( "icon_height" ) );
				var rgb = entity.RenderColor / 255f;
				icon.Tint = new Color( rgb.x, rgb.y, rgb.z );
				if ( FindMountPath( $"sprites/{entity.GetString( "icon_name" )}.spr" ) is { } atlas )
					icon.Atlas = $"mount://{Ident}/{atlas}/frame0.vtex";
				return icon;

			case "item_ctfflag":
			case "item_ctfbase":
				return CreateFlagObjective( go, entity );

			default:
				go.NetworkMode = NetworkMode.Object;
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

	private MapEntity CreateFlagObjective( GameObject go, Entity entity )
	{
		var isFlag = entity.ClassName == "item_ctfflag";
		var team = ParseCtfTeam( entity.GetInt( "goal_no" ) );
		var extent = isFlag ? 16 : 32;
		var bounds = new BBox(
			entity.GetVector3( "goal_min", new Vector3( -extent, -extent, 0 ) ),
			entity.GetVector3( "goal_max", new Vector3( extent, extent, 72 ) ) );
		var model = entity.GetString( "model" );
		go.WorldRotation = entity.Rotation;
		var visual = isFlag ? new GameObject( go, true, "Flag model" ) : go;
		var renderer = visual.AddComponent<SkinnedModelRenderer>();
		renderer.UseAnimGraph = false;
		if ( !string.IsNullOrWhiteSpace( model ) && FindMountPath( model ) is { } path )
		{
			renderer.Model = Model.Load( $"mount://{Ident}/{path}.vmdl" );
			renderer.MaterialGroup = $"Skin {entity.GetInt( "skin" )}";
			renderer.Sequence.Name = isFlag ? "flag_positioned" : "on_ground";
			renderer.Sequence.Looping = true;
		}
		if ( !isFlag )
		{
			var flagBase = go.AddComponent<CtfFlagBase>();
			flagBase.Team = team;
			flagBase.GoalBounds = bounds;
			return flagBase;
		}
		go.NetworkMode = NetworkMode.Object;
		var flag = go.AddComponent<CtfFlag>();
		flag.Team = team;
		flag.GoalBounds = bounds;
		flag.Home = entity.Origin;
		flag.Renderer = renderer;
		return flag;
	}

	private CtfPowerup CreateCtfPowerup( Entity entity )
	{
		var (kind, model) = entity.ClassName switch
		{
			"item_ctflongjump" => (CtfPowerupKind.JumpPack, "w_jumppack"),
			"item_ctfportablehev" => (CtfPowerupKind.Shield, "w_porthev"),
			"item_ctfregeneration" => (CtfPowerupKind.Health, "w_health"),
			"item_ctfaccelerator" => (CtfPowerupKind.Accelerator, "w_accelerator"),
			"item_ctfbackpack" => (CtfPowerupKind.Backpack, "w_backpack"),
			_ => (default, null)
		};
		if ( model is null ) return null;

		var go = new GameObject( true, entity.ClassName ) { WorldPosition = entity.Origin, NetworkMode = NetworkMode.Object };
		var pickup = go.AddComponent<CtfPowerup>();
		pickup.Kind = kind;
		pickup.Team = ReadCtfTeam( entity );
		pickup.Home = entity.Origin;
		pickup.StartAtMarker = (entity.SpawnFlags & 4) != 0;
		pickup.StayAtHome = (entity.SpawnFlags & 8) != 0;
		if ( FindMountPath( $"models/{model}.mdl" ) is { } path )
		{
			var renderer = go.AddComponent<SkinnedModelRenderer>( false );
			renderer.Model = Model.Load( $"mount://{Ident}/{path}.vmdl" );
			renderer.UseAnimGraph = false;
			renderer.Sequence.Name = "idle";
			renderer.Sequence.Looping = true;
			pickup.Renderer = renderer;
		}
		return pickup;
	}

	internal static CtfControlTrigger CreateCtfControl( GameObject go, Entity entity )
	{
		var control = go.AddComponent<CtfControlTrigger>();
		control.TargetName = entity.TargetName;
		control.Team = ReadCtfTeam( entity );
		control.TeamPoints = (int)entity.GetFloat( "team_score" );
		var delay = entity.GetFloat( "trigger_delay", 5 );
		control.Cooldown = delay == 0 ? 5 : delay;
		return control;
	}

	private static CtfTeam ReadCtfTeam( Entity entity ) => ParseCtfTeam( entity.GetInt( "team_no" ) );

	private static CtfTeam ParseCtfTeam( int number ) => number switch
	{
		1 => CtfTeam.BlackMesa,
		2 => CtfTeam.OpposingForce,
		_ => CtfTeam.Any
	};
}
