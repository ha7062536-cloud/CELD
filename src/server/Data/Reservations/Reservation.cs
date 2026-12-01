using Celd.Server.Data.History;
using Celd.Server.Data.Items;

namespace Celd.Server.Data.Reservations;

public sealed class Reservation
{
	public int Id { get; set; }
	public int EquipmentItemId { get; set; }
	public EquipmentItem EquipmentItem { get; set; } = null!;
	public int StudentId { get; set; }
	public UserAccount Student { get; set; } = null!;
	public ReservationStatus Status { get; set; }
	public DateTime CreatedAtUtc { get; set; }
	public int Version { get; set; }
	public List<HistoryEvent> History { get; set; } = [];
}