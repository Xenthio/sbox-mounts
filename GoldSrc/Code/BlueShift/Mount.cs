using GoldSrc.HalfLife;

namespace GoldSrc;

public partial class BlueShiftMount
{
	internal override string WeaponDefinitionMount => "hl1";

	private static readonly (string Name, string Title, string Model, string Grant, int? Armour)[] CampaignPickups =
	[
		("item_armorvest", "Armor Vest", "barney_vest", "item_battery", 60),
		("item_helmet", "Helmet", "barney_helmet", "item_battery", 40),
		("item_suit", "Suit", "w_suit", "item_suit", null),
		("item_healthkit", "Health Kit", "w_medkit", "item_healthkit", null)
	];

	protected override Task Mount( MountContext context )
	{
		base.Mount( context );
		foreach ( var (name, title, model, grant, armour) in CampaignPickups )
		{
			if ( FindMountPath( $"models/{model}.mdl" ) is not { } modelPath ) continue;
			var loader = new SuitItemLoader( grant, title, modelPath, armour );
			loader.Tags.Add( "item" );
			context.Add( ResourceType.PrefabFile, $"entities/items/{name}.prefab", loader );
		}
		return IsMounted ? Sandbox.Mounting.Directory.Mount( WeaponDefinitionMount ) : Task.CompletedTask;
	}
}
