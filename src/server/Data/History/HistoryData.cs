using Celd.Server.Data.Reservations;
using Celd.Server.Data;

namespace Celd.Server.Data.History;

public sealed class HistoryData(CeldDbContext database)
{
	public void Append(Reservation reservation, ReservationStatus resultingStatus, int actorId)
	{
		database.HistoryEvents.Add(new HistoryEvent
		{
			Reservation = reservation,
			ResultingStatus = resultingStatus,
			ActorId = actorId,
			OccurredAtUtc = DateTime.UtcNow
		});
	}
}