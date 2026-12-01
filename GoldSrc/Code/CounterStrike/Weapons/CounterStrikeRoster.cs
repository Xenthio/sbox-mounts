using GoldSrc.HalfLife;

namespace GoldSrc.CounterStrike;

[Title( "AK-47" ), Category( "Counter-Strike" )]
[WeaponPickup( "ak47", "762nato", 90, Bucket = 0, Weight = 25, Mount = "cstrike" )]
public sealed class Ak47 : Ak47Weapon;

[Title( "AUG" ), Category( "Counter-Strike" )]
[WeaponPickup( "aug", "556nato", 90, Bucket = 0, Weight = 25, Mount = "cstrike" )]
public sealed class Aug : AugWeapon;

[Title( "AWP" ), Category( "Counter-Strike" )]
[WeaponPickup( "awp", "338magnum", 30, Bucket = 0, Weight = 30, Mount = "cstrike" )]
public sealed class Awp : AwpWeapon;

[Title( "Desert Eagle" ), Category( "Counter-Strike" )]
[WeaponPickup( "deagle", "50ae", 35, Bucket = 1, Weight = 7, Mount = "cstrike" )]
public sealed class DesertEagle : DesertEagleWeapon;

[Title( "Dual Berettas" ), Category( "Counter-Strike" )]
[WeaponPickup( "elite", "9mm", 120, Bucket = 1, Weight = 5, Mount = "cstrike" )]
public sealed class Elite : EliteWeapon;

[Title( "FAMAS" ), Category( "Counter-Strike" )]
[WeaponPickup( "famas", "556nato", 90, Bucket = 0, Weight = 75, Mount = "cstrike" )]
public sealed class Famas : FamasWeapon;

[Title( "Five-SeveN" ), Category( "Counter-Strike" )]
[WeaponPickup( "fiveseven", "57mm", 100, Bucket = 1, Weight = 5, Mount = "cstrike" )]
public sealed class FiveSeven : FiveSevenWeapon;

[Title( "Flashbang" ), Category( "Counter-Strike" )]
[WeaponPickup( "flashbang", "flashbang", 2, Bucket = 3, Weight = 1, Mount = "cstrike" )]
public sealed class Flashbang : FlashbangWeapon;

[Title( "G3SG1" ), Category( "Counter-Strike" )]
[WeaponPickup( "g3sg1", "762nato", 90, Bucket = 0, Weight = 30, Mount = "cstrike" )]
public sealed class G3sg1 : G3sg1Weapon;

[Title( "Galil" ), Category( "Counter-Strike" )]
[WeaponPickup( "galil", "556nato", 90, Bucket = 0, Weight = 25, Mount = "cstrike" )]
public sealed class Galil : GalilWeapon;

[Title( "Glock-18" ), Category( "Counter-Strike" )]
[WeaponPickup( "glock18", "9mm", 120, Bucket = 1, Weight = 5, Mount = "cstrike" )]
public sealed class Glock18 : Glock18Weapon;

[Title( "HE Grenade" ), Category( "Counter-Strike" )]
[WeaponPickup( "hegrenade", "hegrenade", 1, Bucket = 3, Weight = 2, Mount = "cstrike" )]
public sealed class HeGrenade : HeGrenadeWeapon;

[Title( "Knife" ), Category( "Counter-Strike" )]
[WeaponPickup( "knife", null, 0, Bucket = 2, Weight = 0, Mount = "cstrike" )]
public sealed class Knife : KnifeWeapon;

[Title( "M249" ), Category( "Counter-Strike" )]
[WeaponPickup( "m249", "556natobox", 200, Bucket = 0, Weight = 25, Mount = "cstrike" )]
public sealed class M249 : M249Weapon;

[Title( "M3" ), Category( "Counter-Strike" )]
[WeaponPickup( "m3", "buckshot", 32, Bucket = 0, Weight = 20, Mount = "cstrike" )]
public sealed class M3 : M3Weapon;

[Title( "M4A1" ), Category( "Counter-Strike" )]
[WeaponPickup( "m4a1", "556nato", 90, Bucket = 0, Weight = 25, Mount = "cstrike" )]
public sealed class M4a1 : M4a1Weapon;

[Title( "MAC-10" ), Category( "Counter-Strike" )]
[WeaponPickup( "mac10", "45acp", 100, Bucket = 0, Weight = 25, Mount = "cstrike" )]
public sealed class Mac10 : Mac10Weapon;

[Title( "MP5 Navy" ), Category( "Counter-Strike" )]
[WeaponPickup( "mp5", "9mm", 120, ClassName = "mp5navy", Bucket = 0, Weight = 25, Mount = "cstrike" )]
public sealed class Mp5Navy : Mp5NavyWeapon;

[Title( "P228" ), Category( "Counter-Strike" )]
[WeaponPickup( "p228", "357sig", 52, Bucket = 1, Weight = 5, Mount = "cstrike" )]
public sealed class P228 : P228Weapon;

[Title( "P90" ), Category( "Counter-Strike" )]
[WeaponPickup( "p90", "57mm", 100, Bucket = 0, Weight = 25, Mount = "cstrike" )]
public sealed class P90 : P90Weapon;

[Title( "Scout" ), Category( "Counter-Strike" )]
[WeaponPickup( "scout", "762nato", 90, Bucket = 0, Weight = 30, Mount = "cstrike" )]
public sealed class Scout : ScoutWeapon;

[Title( "SG 550" ), Category( "Counter-Strike" )]
[WeaponPickup( "sg550", "556nato", 90, Bucket = 0, Weight = 30, Mount = "cstrike" )]
public sealed class Sg550 : Sg550Weapon;

[Title( "SG 552" ), Category( "Counter-Strike" )]
[WeaponPickup( "sg552", "556nato", 90, Bucket = 0, Weight = 25, Mount = "cstrike" )]
public sealed class Sg552 : Sg552Weapon;

[Title( "Smoke Grenade" ), Category( "Counter-Strike" )]
[WeaponPickup( "smokegrenade", "smokegrenade", 1, Bucket = 3, Weight = 1, Mount = "cstrike" )]
public sealed class SmokeGrenade : SmokeGrenadeWeapon;

[Title( "TMP" ), Category( "Counter-Strike" )]
[WeaponPickup( "tmp", "9mm", 120, Bucket = 0, Weight = 25, Mount = "cstrike" )]
public sealed class Tmp : TmpWeapon;

[Title( "UMP45" ), Category( "Counter-Strike" )]
[WeaponPickup( "ump45", "45acp", 100, Bucket = 0, Weight = 25, Mount = "cstrike" )]
public sealed class Ump45 : Ump45Weapon;

[Title( "USP" ), Category( "Counter-Strike" )]
[WeaponPickup( "usp", "45acp", 100, Bucket = 1, Weight = 5, Mount = "cstrike" )]
public sealed class Usp : UspWeapon;

[Title( "XM1014" ), Category( "Counter-Strike" )]
[WeaponPickup( "xm1014", "buckshot", 32, Bucket = 0, Weight = 20, Mount = "cstrike" )]
public sealed class Xm1014 : Xm1014Weapon;
