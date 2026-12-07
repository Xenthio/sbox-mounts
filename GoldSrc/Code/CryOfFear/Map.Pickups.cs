using GoldSrc.Bsp;
using GoldSrc.HalfLife;

using GoldSrc.Maps;
using static GoldSrc.Maps.MapBuilder;

namespace GoldSrc;

public partial class CryOfFearMount
{
	internal override bool TrySpawnPickup( MapBuilder map, Entity entity )
	{
		var name = entity.ClassName.ToLowerInvariant();
		var phoneBattery = name == "item_phonebattery";
		var valve = name == "item_key" && entity.GetString( "message" ) == CryOfFear.ValvePickup.ItemFile;
		var storyItem = !valve && name == "item_key"
			? CryOfFear.StoryItem.Definition.Read( this, entity.GetString( "message" ) ) : null;
		var weapon = name.StartsWith( "weapon_", System.StringComparison.Ordinal ) ||
			name.StartsWith( "tf_weapon_", System.StringComparison.Ordinal );
		var customAmmo = GetCustomAmmo( name );
		if ( !weapon && !phoneBattery && !valve && storyItem is null && customAmmo.Model is null ) return false;
		GameObject go;
		var transform = new Transform( entity.Origin, entity.Rotation );
		if ( phoneBattery )
		{
			var model = map.LoadMountedModel( "models/items/phone_battery.mdl" );
			if ( model is not { IsError: false } ) return false;
			go = CryOfFear.PhoneBattery.Create( transform, model );
		}
		else if ( valve )
		{
			var model = map.LoadMountedModel( entity.GetString( "model" ) ?? CryOfFear.ValvePickup.ItemModel );
			if ( model is not { IsError: false } ) return false;
			go = CryOfFear.ValvePickup.Create( transform, model );
		}
		else if ( storyItem is not null )
		{
			var model = map.LoadMountedModel( entity.GetString( "model" ) ?? storyItem.Model );
			if ( model is not { IsError: false } ) return false;
			go = CryOfFear.StoryItem.Create( transform, storyItem, model, entity.GetString( "customsound" ) ).GameObject;
		}
		else if ( weapon )
		{
			var path = GetWeaponPickupPath( name );
			if ( path is null ) return false;
			go = GameObject.Clone( PrefabFile.Load( path ), transform, startEnabled: false );
			if ( go.GetComponent<CryOfFear.Syringe>( true ) is { } syringe )
				syringe.StartingAmmo = System.Math.Max( 1, entity.GetInt( "frags" ) );
			else if ( go.GetComponent<CryOfFear.EmergencyFlare>( true ) is { } flare )
				flare.StartingAmmo = System.Math.Max( 1, entity.GetInt( "frags" ) );
			else if ( go.GetComponent<CryOfFear.Famas>( true ) is { } famas )
				famas.ApplyMapAmmo( entity.GetInt( "frags" ) );
			else if ( go.GetComponent<CryOfFear.WheelchairBrowning>( true ) is { } browning )
				browning.ApplyMapAmmo( entity.GetInt( "frags" ) );
			else if ( go.GetComponent<CryOfFear.PhotoCamera>( true ) is { } camera )
				camera.WideFlash = (entity.SpawnFlags & 1) != 0;
			else if ( go.GetComponent<CryOfFear.Mp5>( true ) is { } mp5 )
				mp5.ApplyMapAmmo( entity.GetInt( "frags" ) );
			else if ( go.GetComponent<CryOfFear.Revolver>( true ) is { } revolver )
				revolver.ApplyMapAmmo( entity.GetInt( "frags" ) );
		}
		else
		{
			var (model, pool, amount) = customAmmo;
			if ( model is null ) return false;
			var ammoPath = $"mount://{Ident}/ammo/{pool}.ammo";
			const bool requiresAmmoResource = true;
			if ( requiresAmmoResource && GetByPath( ammoPath ) is null ) return false;
			var resource = map.LoadMountedModel( $"models/{model}.mdl" );
			if ( resource is not { IsError: false } ) return false;
			var ammo = GameResource.Load<BaseAmmoResource>( ammoPath );
			if ( requiresAmmoResource && ammo is null ) return false;
			go = HalfLife.AmmoPickup.Create( transform, resource, ammo, amount, pool );
			var pickup = go.GetComponent<HalfLife.AmmoPickup>();
			pickup.SoundMount = Ident;
			pickup.PickupSound = "weapons/item_get.wav";
		}

		go.Name = EntityName( entity );
		{
			var marker = go.AddComponent<Relay>();
			marker.TargetName = entity.TargetName;
			map.RegisterTarget( entity, marker, null, null, null, nameof( MapEntity.Kill ) );
			map.WireTrigger( entity, marker );
		}
		go.Enabled = true;
		return true;
	}

	internal string GetWeaponPickupPath( string name )
	{
		var path = $"mount://{Ident}/entities/items/{name}.prefab";
		return GetByPath( path ) is WeaponPickupLoader ? path : null;
	}

	private static (string Model, string Pool, int Amount) GetCustomAmmo( string name ) =>
		name switch
		{
			"ammo_glock" => ("ammo/clip", "glock", 15),
			"ammo_shells" => ("ammo/ammo_shotshells", "buckshot", 9),
			"ammo_p345" => ("ammo/p345_clip", "p345", 8),
			"ammo_vp70" => ("ammo/vp70_clip", "vp70", 18),
			"ammo_m16" => ("ammo/ammo_m16", "m16", 20),
			"ammo_tmp" => ("ammo/ammo_tmp", "tmp", 30),
			"ammo_revolver" => ("ammo/ammo_revolver", "revolver", 5),
			"ammo_g43" => ("ammo/ammo_g43", "g43", 10),
			"ammo_rifle" => ("ammo/ammo_rifle", "rifle", 5),
			_ => default
		};
}
