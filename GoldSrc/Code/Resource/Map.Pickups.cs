using GoldSrc.Bsp;
using GoldSrc.HalfLife;
using GoldSrc.OpposingForce;

namespace GoldSrc.Maps;

partial class MapBuilder
{
	private bool TrySpawnPickup( Entity entity )
	{
		if ( Host is OpposingForceMount && entity.ClassName == "item_generic" ) return TrySpawnGenericItem( entity );
		var name = entity.ClassName.ToLowerInvariant();
		GameObject go;
		var transform = new Transform( entity.Origin, entity.Rotation );
		if ( name == "world_items" ) name = entity.GetInt( "type" ) switch
		{
			44 => "item_battery",
			45 => "item_suit",
			_ => name
		};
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
			if ( go.GetComponent<ModelRenderer>( true ) is { } renderer ) ApplyBody( renderer, entity );
			if ( name == "weaponbox" )
			{
				item.SoundMount = Host.Ident;
				foreach ( var (key, value) in entity.KeyValues )
				{
					if ( !int.TryParse( value, out var count ) || count <= 0 || EntityFields.Contains( key ) ) continue;
					var pool = key.ToLowerInvariant() switch { "trip mine" => "tripmines", "satchel charge" => "satchels", "hand grenade" => "grenades", _ => key.ToLowerInvariant() };
					var ammoPath = $"mount://{Host.Ident}/ammo/{pool}.ammo";
					if ( Host.GetByPath( ammoPath ) is null )
						ammoPath = $"mount://{Host.WeaponDefinitionMount}/ammo/{pool}.ammo";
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
			var loader = Host.GetByPath( path );
			if ( loader is not (AmmoPickupLoader or SporePlantLoader) || PrefabFile.Load( path ) is not { } prefab ) return false;
			if ( loader is SporePlantLoader )
				transform = new Transform( entity.Origin + Vector3.Up * 16, (entity.Rotation.Angles() + new Angles( -90, 0, 0 )).ToRotation() );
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
}
