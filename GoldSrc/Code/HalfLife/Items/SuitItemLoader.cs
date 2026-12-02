using GoldSrc.Maps;

namespace GoldSrc.HalfLife;

internal sealed class SuitItemLoader( string className, string title, string modelPath, int? armourCharge = null ) : ResourceLoader<GameMount>
{
	PrefabFile _prefab;

	protected override object Load()
	{
		var preview = $"mount://{Host.Ident}/{modelPath}.vmdl";
		if ( Model.Load( preview ) is not { IsError: false } model ) return null;

		var builder = new PrefabBuilder().WithName( Path )
			.WithMetadata( "Title", title )
			.WithMetadata( "PreviewModel", preview );
		using ( builder.Scope() )
		{
			Game.ActiveScene.Enabled = false;
			var root = Create( title, className, model, studio: armourCharge.HasValue );
			var item = root.GetComponent<SuitItem>( true );
			item.ArmourCharge = armourCharge;
			item.SoundMount = Host.Ident;
			root.NetworkMode = NetworkMode.Object;
			root.Enabled = true;
		}
		return _prefab = builder.Create();
	}

	internal static GameObject Create( string title, string className, Model model, bool studio = false )
	{
		var root = new GameObject( false, title );
		ModelRenderer renderer;
		if ( studio )
		{
			var skinned = root.AddComponent<SkinnedModelRenderer>();
			skinned.UseAnimGraph = false;
			renderer = skinned;
		}
		else renderer = root.AddComponent<ModelRenderer>();
		renderer.Model = model;
		var trigger = root.AddComponent<BoxCollider>();
		trigger.Center = Vector3.Up * 8;
		trigger.Scale = new Vector3( 32, 32, 16 );
		trigger.IsTrigger = true;
		root.AddComponent<SuitItem>().Item = className;
		return root;
	}

	protected override void Shutdown()
	{
		PrefabBuilder.Destroy( _prefab );
		_prefab = null;
		base.Shutdown();
	}
}
