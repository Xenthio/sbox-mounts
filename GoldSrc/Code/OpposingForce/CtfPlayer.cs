namespace GoldSrc.OpposingForce;

[Hide]
public sealed class CtfPlayer : Component
{
	[Sync( SyncFlags.FromHost )] private int TeamNumber { get; set; }

	public CtfTeam Team
	{
		get => (CtfTeam)TeamNumber;
		set => TeamNumber = (int)value;
	}
}
