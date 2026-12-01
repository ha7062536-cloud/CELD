namespace Celd.Server.Data.Items;

public sealed class EquipmentItem
{
	public int Id { get; set; }
	public required string AssetCode { get; set; }
	public required string Name { get; set; }
	public required string Category { get; set; }
	public string Description { get; set; } = "";
}