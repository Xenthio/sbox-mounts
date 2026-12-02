using System;
using GoldSrc.Bsp;
using GoldSrc.OpposingForce;

namespace GoldSrc.Maps;

partial class MapBuilder
{
	private bool TrySpawnGenericItem( Entity entity )
	{
		if ( LoadMountedModel( entity.GetString( "model" ) ) is not { IsError: false } model ) return false;

		var go = CreatePoint( entity );
		var renderer = go.AddComponent<SkinnedModelRenderer>();
		renderer.Model = model;
		renderer.UseAnimGraph = false;
		renderer.Sequence.Name = model.AnimationNames.FirstOrDefault();
		renderer.Sequence.PlaybackRate = 0;
		ApplyBody( renderer, entity );

		var item = go.AddComponent<GenericItem>();
		item.Renderer = renderer;
		item.TargetName = entity.TargetName;
		item.DropToFloor = (entity.SpawnFlags & 1) != 0;
		if ( entity.GetString( "sequencename" ) is { Length: > 0 } sequence &&
			Host.GetByPath( model.ResourcePath ) is ModelLoader loader )
			item.IdleSequence = loader.Sequences.FirstOrDefault( clip =>
				clip.Description.Fps > 0 && clip.Description.NumFrames > 1 &&
				clip.Name.Equals( sequence, StringComparison.OrdinalIgnoreCase ) )?.Name;

		if ( item.DropToFloor || !string.IsNullOrEmpty( item.TargetName ) )
			go.NetworkMode = NetworkMode.Object;
		RegisterTarget( entity, item );
		return true;
	}
}
