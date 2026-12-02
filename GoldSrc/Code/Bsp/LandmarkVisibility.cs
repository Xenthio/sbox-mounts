namespace GoldSrc.Bsp;

/// <summary>The BSP planes and visibility row needed to test moving entities against a landmark's PVS.</summary>
internal sealed class LandmarkVisibility( Node[] nodes, Plane[] planes, byte[] visible )
{
	internal static LandmarkVisibility From( BspFile bsp, Vector3 origin )
	{
		if ( bsp.Nodes.Length == 0 ) return null;
		var leaf = BspVisibility.FindLeaf( bsp.Nodes, bsp.Planes, 0, origin );
		if ( leaf < 0 || leaf >= bsp.Leaves.Length ) return null;
		var offset = bsp.Leaves[leaf].VisOffset;
		if ( offset < 0 || bsp.Visibility.Length == 0 ) return null;

		var row = BspVisibility.DecodeRow( bsp.Visibility, offset, (bsp.Models[0].VisLeafCount + 7) / 8 );
		return new( bsp.Nodes, bsp.Planes, row );
	}

	internal bool Contains( BBox bounds ) => Intersects( 0, bounds.Center, bounds.Size * 0.5f );

	private bool Intersects( int index, Vector3 center, Vector3 halfSize )
	{
		if ( index < 0 ) return BspVisibility.ContainsLeaf( visible, ~index );
		var node = nodes[index];
		var plane = planes[node.PlaneNum];
		float distance = Vector3.Dot( plane.Normal, center ) - plane.Distance;
		float extent = Vector3.Dot( plane.Normal.Abs(), halfSize );
		return (distance + extent >= 0 && Intersects( node.Child0, center, halfSize ))
			|| (distance - extent <= 0 && Intersects( node.Child1, center, halfSize ));
	}
}
