namespace GoldSrc.OpposingForce;

[Hide]
public sealed class CtfPlayer : Component
{
	[Property, Sync( SyncFlags.FromHost )] public CtfTeam Team { get; set; }
}
