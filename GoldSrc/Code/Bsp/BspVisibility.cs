namespace GoldSrc.Bsp;

/// <summary>Potential visibility from one point in the world BSP to another.</summary>
internal sealed class BspVisibility( BspFile bsp )
{
	private readonly Node[] _nodes = bsp.Nodes;
	private readonly Plane[] _planes = bsp.Planes;
	private readonly Leaf[] _leaves = bsp.Leaves;
	private readonly byte[] _compressedRows = bsp.Visibility;
	private readonly int _root = (int)bsp.Models[0].HeadNode0;
	private readonly int _rowLength = (bsp.Models[0].VisLeafCount + 7) / 8;
	private readonly Dictionary<int, byte[]> _rows = [];

	internal bool CanSee( Vector3 observer, Vector3 point )
	{
		var targetLeaf = FindLeaf( _nodes, _planes, _root, point );
		if ( targetLeaf <= 0 || targetLeaf >= _leaves.Length ) return false;
		var observerLeaf = FindLeaf( _nodes, _planes, _root, observer );
		if ( observerLeaf < 0 || observerLeaf >= _leaves.Length ) return false;
		var offset = _leaves[observerLeaf].VisOffset;
		if ( offset < 0 || _compressedRows.Length == 0 ) return true;
		if ( !_rows.TryGetValue( offset, out var row ) )
			_rows.Add( offset, row = DecodeRow( _compressedRows, offset, _rowLength ) );
		return ContainsLeaf( row, targetLeaf );
	}

	internal static int FindLeaf( Node[] nodes, Plane[] planes, int index, Vector3 point )
	{
		for ( var steps = 0; index >= 0; steps++ )
		{
			if ( index >= nodes.Length || steps >= nodes.Length ) return -1;
			var node = nodes[index];
			if ( (uint)node.PlaneNum >= (uint)planes.Length ) return -1;
			var plane = planes[node.PlaneNum];
			index = node.Child( Vector3.Dot( plane.Normal, point ) > plane.Distance ? 0 : 1 );
		}
		return ~index;
	}

	internal static byte[] DecodeRow( byte[] visibility, int offset, int length )
	{
		// A zero byte is followed by the number of empty bytes in the run.
		var row = new byte[length];
		for ( var i = 0; i < row.Length && offset < visibility.Length; )
		{
			var value = visibility[offset++];
			if ( value != 0 ) row[i++] = value;
			else if ( offset < visibility.Length ) i += visibility[offset++];
		}
		return row;
	}

	internal static bool ContainsLeaf( byte[] row, int leaf )
	{
		// The solid leaf at index zero has no visibility bit.
		var bit = leaf - 1;
		return bit >= 0 && bit / 8 < row.Length && (row[bit / 8] & (1 << (bit % 8))) != 0;
	}
}
