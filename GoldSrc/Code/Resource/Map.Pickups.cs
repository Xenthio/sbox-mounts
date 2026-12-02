using GoldSrc.Bsp;
using GoldSrc.HalfLife;

namespace GoldSrc.Maps;

partial class MapBuilder
{
	private bool TrySpawnPickup( Entity entity )
	{
		var name = entity.ClassName.ToLowerInvariant();
		GameObject go;
		var transform = new Transform( entity.Origin, entity.Rotation );
		if ( name == "world_items" && entity.GetInt( "type" ) == 45 ) name = "item_suit";
		var itemPath = $"mount://{Host.Ident}/entities/items/{name}.prefab";
		var hasSuitPrefab = Host.GetByPath( itemPath ) is SuitItemLoader;
		if ( Host.WeaponDefinitionMount != "hl1" && !hasSuitPrefab ) return false;
		if ( name == "weaponbox" || hasSuitPrefab )
		{
			if ( name == "weaponbox" )
			{
				if ( LoadMountedModel( "models/w_weaponbox.mdl" ) is not { IsError: false } model ) return false;
				go = SuitItemLoader.Create( EntityName( entity ), name, model );
				go.WorldTransform = transform;
			}
			else
			{
				if ( PrefabFile.Load( itemPath ) is not { } prefab ) return false;
				go = GameObject.Clone( prefab, transform, startEnabled: false );
				go.Name = EntityName( entity );
			}
			var item = go.GetComponent<SuitItem>( true );
			item.ShortLogon = (entity.SpawnFlags & 1) != 0;
			ApplyPickupSequence( go, entity );
			if ( name == "weaponbox" )
			{
				item.SoundMount = Host.Ident;
				foreach ( var (key, value) in entity.KeyValues )
				{
					if ( !int.TryParse( value, out var count ) || count <= 0 || EntityFields.Contains( key ) ) continue;
					var pool = key.ToLowerInvariant() switch { "trip mine" => "tripmines", "satchel charge" => "satchels", "hand grenade" => "grenades", _ => key.ToLowerInvariant() };
					var ammoPath = $"mount://{Host.WeaponDefinitionMount}/ammo/{pool}.ammo";
					if ( GameResource.Load<BaseAmmoResource>( ammoPath ) is not null ) item.Ammo[ammoPath] = count;
				}
			}
			item.TargetName = entity.TargetName;
			RegisterTarget( entity, item, null, null, null, nameof( MapEntity.Kill ) );
			WireTrigger( entity, item );
			go.Enabled = true;
			return true;
		}
		if ( name.StartsWith( "weapon_", System.StringComparison.Ordinal ) )
		{
			var canonical = name switch { "weapon_glock" => "weapon_9mmhandgun", "weapon_mp5" => "weapon_9mmar", "weapon_python" => "weapon_357", _ => name };
			var path = $"mount://{Host.Ident}/entities/items/{canonical}.prefab";
			if ( Host.GetByPath( path ) is not WeaponPickupLoader || PrefabFile.Load( path ) is not { } prefab ) return false;
			go = GameObject.Clone( prefab, transform, startEnabled: false );
		}
		else
		{
			var canonical = name switch
			{
				"ammo_glockclip" => "ammo_9mmclip",
				"ammo_mp5clip" => "ammo_9mmar",
				"ammo_mp5grenades" => "ammo_argrenades",
				_ => name
			};
			var path = $"mount://{Host.Ident}/entities/items/{canonical}.prefab";
			if ( Host.GetByPath( path ) is not AmmoPickupLoader || PrefabFile.Load( path ) is not { } prefab ) return false;
			go = GameObject.Clone( prefab, transform, startEnabled: false );
		}

		go.Name = EntityName( entity );
		{
			var marker = go.AddComponent<Relay>();
			marker.TargetName = entity.TargetName;
			RegisterTarget( entity, marker, null, null, null, nameof( MapEntity.Kill ), applyRenderMode: true );
			WireTrigger( entity, marker );
		}
		go.Enabled = true;
		return true;
	}

	private void ApplyPickupSequence( GameObject pickup, Entity entity )
	{
		if ( pickup.GetComponent<SkinnedModelRenderer>( true ) is not { } renderer ||
			renderer.Model?.ResourcePath is not { } path || Host.GetByPath( path ) is not ModelLoader loader ) return;
		var index = entity.GetInt( "sequence" );
		var clip = loader.Sequences.ElementAtOrDefault( index ) ?? loader.Sequences.FirstOrDefault();
		if ( clip is null ) return;
		renderer.Sequence.Name = clip.Name;
		renderer.Sequence.PlaybackRate = 0;
	}
}
