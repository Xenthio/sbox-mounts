using System;
using System.Text.Json.Serialization;

namespace GoldSrc.Maps;

[Hide]
public sealed class RenderAppearance : Component
{
	public sealed class MaterialSlot
	{
		public ModelRenderer Renderer { get; set; }
		public int Index { get; set; }
		public Material OriginalOverride { get; set; }
		[JsonIgnore] public Material Material => OriginalOverride ?? Renderer.MaterialOverride ?? Renderer.Materials.GetOriginal( Index );
	}

	[Property] public List<ModelRenderer> Renderers { get; set; } = [];
	[Property] public List<MaterialSlot> Materials { get; set; } = [];
	[Property] public int InitialMode { get; set; }
	[Property] public int RenderMode { get; set; }
	[Property] public int RenderFx { get; set; }
	[Property] public float RenderAmount { get; set; }
	[Property] public Color RenderColor { get; set; }
	[Property] public bool Applied { get; set; }

	private readonly Dictionary<MaterialSlot, Material> _copies = [];
	private int _lastMode = -1;
	private bool _warnedMode;

	public void CaptureMaterials()
	{
		Materials.Clear();
		foreach ( var renderer in Renderers )
		{
			for ( int i = 0; i < renderer.Materials.Count; i++ )
			{
				var original = renderer.Materials.GetOverride( i );
				Materials.Add( new MaterialSlot
				{
					Renderer = renderer,
					Index = i,
					OriginalOverride = original
				} );
			}
		}
	}

	protected override void OnEnabled()
	{
		if ( Applied ) UpdateRenderer();
	}

	public void UpdateRenderer()
	{
		Applied = true;
		var tint = RenderMode == 1 ? RenderColor : Color.White;
		tint.a = RenderMode is 1 or 2 or 3 or 5 ? RenderAmount / 255f : 1f;
		foreach ( var renderer in Renderers )
		{
			if ( !renderer.IsValid() ) continue;
			renderer.Tint = tint;
			renderer.Attributes.Set( "StudioOpacity", tint.a );
		}

		if ( _lastMode == RenderMode ) return;
		_lastMode = RenderMode;
		var blend = Blend( RenderMode );
		var carriedBlend = blend == Blend( InitialMode ) && _copies.Count == 0;
		foreach ( var slot in Materials )
		{
			if ( !slot.Renderer.IsValid() || !slot.Material.IsValid() ) continue;
			var shader = System.IO.Path.GetFileNameWithoutExtension( slot.Material.ShaderName );
			var studio = string.Equals( shader, "goldsrc", StringComparison.OrdinalIgnoreCase );
			if ( carriedBlend && (!studio || blend == 0) ) continue;
			if ( !studio && !string.Equals( shader, "goldsrc_generic", StringComparison.OrdinalIgnoreCase ) )
			{
				if ( !_warnedMode )
				{
					_warnedMode = true;
					Log.Trace( $"GoldSrc: '{GameObject.Name}' cannot change blending for shader '{slot.Material.ShaderName}'." );
				}
				continue;
			}
			// Studio textures can be additive on their own. Returning to normal restores their original material.
			if ( studio && blend == 0 )
			{
				if ( _copies.TryGetValue( slot, out var previous ) && slot.Renderer.Materials.GetOverride( slot.Index ) == previous )
					slot.Renderer.Materials.SetOverride( slot.Index, slot.OriginalOverride );
				continue;
			}
			if ( !_copies.TryGetValue( slot, out var copy ) )
			{
				copy = slot.Material.CreateCopy();
				if ( copy is null )
					throw new InvalidOperationException( $"Could not copy GoldSrc material '{slot.Material.Name}'." );
				_copies.Add( slot, copy );
			}
			if ( studio )
			{
				copy.SetFeature( "F_ADDITIVE", blend == 2 ? 1 : 0 );
				copy.SetFeature( "F_STUDIO_FADE", blend == 1 ? 1 : 0 );
			}
			else
			{
				copy.SetFeature( "F_ADDITIVE_BLEND", 0 );
				copy.SetFeature( "F_TRANSLUCENT", blend == 0 ? 0 : 1 );
				copy.SetFeature( "F_ADDITIVE_BLEND", blend == 2 ? 1 : 0 );
			}
			slot.Renderer.Materials.SetOverride( slot.Index, copy );
		}
	}

	private static int Blend( int mode ) => mode switch { 1 or 2 => 1, 3 or 5 => 2, _ => 0 };

	protected override void OnDisabled()
	{
		foreach ( var renderer in Renderers )
			if ( renderer.IsValid() ) renderer.Attributes.Set( "StudioOpacity", 1f );
		foreach ( var (slot, copy) in _copies )
			if ( slot.Renderer.IsValid() && slot.Renderer.Materials.GetOverride( slot.Index ) == copy )
				slot.Renderer.Materials.SetOverride( slot.Index, slot.OriginalOverride );
		_copies.Clear();
		_lastMode = -1;
	}
}
