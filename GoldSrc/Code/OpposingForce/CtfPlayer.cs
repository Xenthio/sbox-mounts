namespace GoldSrc.OpposingForce;

[Hide]
public sealed class CtfPlayer : Component
{
	[Sync( SyncFlags.FromHost )] private int TeamNumber { get; set; }

	[Sync( SyncFlags.FromHost )] public int ObjectivePoints { get; private set; }

	internal void AddPoints( int amount ) => ObjectivePoints += amount;

	public CtfTeam Team
	{
		get => (CtfTeam)TeamNumber;
		set => TeamNumber = (int)value;
	}
}
