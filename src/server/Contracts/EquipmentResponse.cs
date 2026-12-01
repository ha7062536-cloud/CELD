namespace Celd.Server.Contracts;

public sealed record EquipmentResponse(
		int Id,
		string AssetCode,
		string Name,
		string Category,
		string Description,
		bool IsAvailable);