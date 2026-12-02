using System.Runtime.CompilerServices;
using GoldSrc.HalfLife;
using GoldSrc.Maps;

namespace GoldSrc.OpposingForce;

public sealed partial class CtfPlayer
{
	private static readonly (string Mount, string Ammo, int Count)[] BackpackContents =
	[
		("hl1", "uranium", 20), ("hl1", "9mm", 17), ("hl1", "357", 6), ("hl1", "buckshot", 12),
		("hl1", "bolts", 5), ("hl1", "rockets", 1), ("hl1", "grenades", 5), ("hl1", "snarks", 5),
		("opfor", SporeLauncher.AmmoPool, 5), ("opfor", SniperRifle.AmmoPool, 5), ("opfor", MachineGun.AmmoPool, 200)
	];

	private sealed class RifleGrenadeTimer
	{
		public TimeUntil NextRound;
	}

	private static readonly ConditionalWeakTable<Rifle, RifleGrenadeTimer> RifleGrenadeTimers = new();
	private TimeUntil _nextBackpackRound;

	private bool HasBackpack => Powerup is { IsValid: true, Kind: CtfPowerupKind.Backpack } && Powerup.Carrier == GameObject;

	internal static void CollectBackpack( PlayerController player )
	{
		var inventory = player.GetComponent<BaseInventoryComponent>();
		if ( !inventory.IsValid() ) return;
		foreach ( var (mount, ammo, count) in BackpackContents )
		{
			var resource = GameResource.Load<BaseAmmoResource>( $"mount://{mount}/ammo/{ammo}.ammo" );
			if ( resource is not null ) inventory.GiveAmmo( resource, count );
		}
	}

	int IStudioReloadCapacity.ModifyReloadCapacity( StudioWeapon weapon, int capacity ) =>
		HasBackpack && RegeneratesAmmo( weapon ) ? capacity * 2 : capacity;

	private static bool RegeneratesAmmo( StudioWeapon weapon ) => weapon is
		Crossbow or GluonGun or GaussGun or HandGrenade or Rifle or Revolver or RocketLauncher or Shotgun
		or Displacer or DesertEagle or MachineGun or SniperRifle or SporeLauncher or Pistol;

	private void UpdateBackpack()
	{
		var inventory = GetComponent<BaseInventoryComponent>();
		if ( !inventory.IsValid() || inventory.ActiveItem is not StudioWeapon { IsValid: true } weapon ) return;

		if ( !HasBackpack )
		{
			if ( !RegeneratesAmmo( weapon ) || !weapon.UsesPrimaryClip || weapon.Clip1 <= weapon.PrimaryClipSize ) return;
			var excess = weapon.Clip1 - weapon.PrimaryClipSize;
			if ( weapon.IncrementalReloading ) weapon.CancelReload();
			weapon.Clip1 = weapon.PrimaryClipSize;
			inventory.GiveAmmo( weapon.PrimaryAmmoType, excess );
			return;
		}

		if ( _nextBackpackRound > 0 || weapon.Owner is not { IsValid: true } player
			|| MapState.PlayerVitals( player ) is not { Health: > 0 } ) return;
		_nextBackpackRound = 0.75f;
		if ( !RegeneratesAmmo( weapon ) || weapon.PrimaryAmmoType is null ) return;
		if ( inventory.GiveAmmo( weapon.PrimaryAmmoType, 1 ) > 0 )
			Powerup.Map.SourceMount?.NpcAudio.Emit( "ctf/pow_backpack.wav", WorldPosition, volume: 0.5f );

		if ( weapon is not Rifle rifle || rifle.SecondaryAmmoType is null ) return;
		var grenadeTimer = RifleGrenadeTimers.GetValue( rifle, static _ => new() );
		if ( grenadeTimer.NextRound > 0 ) return;
		grenadeTimer.NextRound = 10;
		inventory.GiveAmmo( rifle.SecondaryAmmoType, 1 );
	}
}
