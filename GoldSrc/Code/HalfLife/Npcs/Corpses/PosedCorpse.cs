using GoldSrc.Bsp;

namespace GoldSrc.HalfLife;

[Hide]
public abstract class PosedCorpse : NpcCorpse
{
	[Property, Hide] public BoxCollider PlacedCollider { get; set; }
	private bool _boundsReady;

	internal virtual void ApplyMapProperties( Entity entity )
	{
		var hull = new GameObject( GameObject, true, "corpse hull" );
		hull.WorldRotation = Rotation.Identity;
		PlacedCollider = hull.AddComponent<BoxCollider>( false );
	}

	internal override void SetPoseBounds( StudioSequence sequence )
	{
		if ( !PlacedCollider.IsValid() ) return;
		var local = new BBox( sequence.Description.Min, sequence.Description.Max );
		var transform = new Transform( Vector3.Zero, Rotation.FromYaw( WorldRotation.Yaw() ) );
		var bounds = local.Transform( transform );
		var flat = new BBox( bounds.Mins.WithZ( 0 ), bounds.Maxs.WithZ( 1 ) );
		if ( flat.Size.x <= 0 || flat.Size.y <= 0 ) return;
		PlacedCollider.WorldRotation = Rotation.Identity;
		PlacedCollider.Center = flat.Center;
		PlacedCollider.Scale = flat.Size;
		_boundsReady = true;
	}

	protected override void OnFixedUpdate()
	{
		base.OnFixedUpdate();
		if ( !_boundsReady || !Landed || !PlacedCollider.IsValid() || PlacedCollider.Enabled ) return;
		PlacedCollider.Enabled = true;
		if ( GetComponent<BoxCollider>( true ) is { } trigger ) trigger.Enabled = false;
	}
}
