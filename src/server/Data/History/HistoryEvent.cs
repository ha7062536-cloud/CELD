using Celd.Server.Data.Reservations;

namespace Celd.Server.Data.History;

public sealed class HistoryEvent
{
	public int Id { get; set; }
	public int ReservationId { get; set; }
	public Reservation Reservation { get; set; } = null!;
	public ReservationStatus ResultingStatus { get; set; }
	public int ActorId { get; set; }
	public UserAccount Actor { get; set; } = null!;
	public DateTime OccurredAtUtc { get; set; }
}