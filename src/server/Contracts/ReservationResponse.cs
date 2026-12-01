namespace Celd.Server.Contracts;

public sealed record ReservationResponse(
		int Id,
		int EquipmentItemId,
		string EquipmentName,
		string AssetCode,
		int StudentId,
		string StudentName,
		string Status,
		DateTime CreatedAtUtc,
		IReadOnlyList<HistoryEntryResponse> History);

public sealed record HistoryEntryResponse(string Status, string ActorName, DateTime OccurredAtUtc);