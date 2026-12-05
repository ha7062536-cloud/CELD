using Celd.Server.Contracts;
using Celd.Server.Data.History;
using Celd.Server.Data.Items;
using Celd.Server.Data;
using Celd.Server.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Celd.Server.Data.Reservations;

public sealed class ReservationData(CeldDbContext database, HistoryData historyData)
{
	public async Task<ReservationResponse> ReserveEquipmentAsync(int equipmentItemId, int studentId)
	{
		if (!await database.EquipmentItems.AnyAsync(item => item.Id == equipmentItemId))
		{
			throw new AppException(StatusCodes.Status404NotFound, "Equipment was not found.");
		}

		var isReserved = await database.Reservations.AnyAsync(reservation =>
				reservation.EquipmentItemId == equipmentItemId
				&& (reservation.Status == ReservationStatus.Reserved || reservation.Status == ReservationStatus.CheckedOut));
		if (isReserved)
		{
			throw new AppException(StatusCodes.Status409Conflict, "That equipment is already reserved.");
		}

		await using var transaction = await database.Database.BeginTransactionAsync();
		var reservation = new Reservation
		{
			EquipmentItemId = equipmentItemId,
			StudentId = studentId,
			Status = ReservationStatus.Reserved,
			CreatedAtUtc = DateTime.UtcNow
		};
		database.Reservations.Add(reservation);
		historyData.Append(reservation, ReservationStatus.Reserved, studentId);
		await database.SaveChangesAsync();
		await transaction.CommitAsync();

		return await GetResponseAsync(reservation.Id) ?? throw new InvalidOperationException("Saved reservation could not be reloaded.");
	}

	public async Task<IReadOnlyList<ReservationResponse>> ListForStudentAsync(int studentId)
	{
		var reservations = await WithDetails()
				.Where(reservation => reservation.StudentId == studentId)
				.OrderByDescending(reservation => reservation.CreatedAtUtc)
				.ToListAsync();
		return reservations.Select(ToResponse).ToList();
	}

	public Task<ReservationResponse?> GetForStudentAsync(int reservationId, int studentId) =>
			GetResponseAsync(reservationId, reservation => reservation.StudentId == studentId);

	public async Task<IReadOnlyList<ReservationResponse>> ListForStaffAsync(string? status = null)
	{
		var query = WithDetails();
		if (!string.IsNullOrWhiteSpace(status))
		{
			if (!Enum.TryParse<ReservationStatus>(status, ignoreCase: true, out var parsedStatus)
					|| !Enum.IsDefined(parsedStatus))
			{
				throw new AppException(StatusCodes.Status400BadRequest, "A valid reservation status is required.");
			}

			query = query.Where(reservation => reservation.Status == parsedStatus);
		}

		var reservations = await query
				.OrderByDescending(reservation => reservation.CreatedAtUtc)
				.ToListAsync();
		return reservations.Select(ToResponse).ToList();
	}

	public Task<ReservationResponse?> GetForStaffAsync(int reservationId) => GetResponseAsync(reservationId);

	public Task<ReservationResponse> CancelForStudentAsync(int reservationId, int studentId) =>
			TransitionAsync(reservationId, studentId, ReservationStatus.Reserved, ReservationStatus.Cancelled, ownerOnly: true);

	public Task<ReservationResponse> RecordPickupAsync(int reservationId, int staffId) =>
			TransitionAsync(reservationId, staffId, ReservationStatus.Reserved, ReservationStatus.CheckedOut, ownerOnly: false);

	public Task<ReservationResponse> RecordReturnAsync(int reservationId, int staffId) =>
			TransitionAsync(reservationId, staffId, ReservationStatus.CheckedOut, ReservationStatus.Returned, ownerOnly: false);

	private async Task<ReservationResponse> TransitionAsync(
			int reservationId,
			int actorId,
			ReservationStatus expected,
			ReservationStatus resulting,
			bool ownerOnly)
	{
		await using var transaction = await database.Database.BeginTransactionAsync();
		var query = WithDetails().Where(reservation => reservation.Id == reservationId);
		if (ownerOnly)
		{
			query = query.Where(reservation => reservation.StudentId == actorId);
		}

		var reservation = await query.SingleOrDefaultAsync();
		if (reservation is null)
		{
			throw new AppException(StatusCodes.Status404NotFound, "Reservation was not found.");
		}

		if (reservation.Status != expected)
		{
			throw new AppException(StatusCodes.Status409Conflict, $"Only {expected} reservations can become {resulting}.");
		}

		reservation.Status = resulting;
		reservation.Version++;
		historyData.Append(reservation, resulting, actorId);
		await database.SaveChangesAsync();
		await transaction.CommitAsync();
		return await GetResponseAsync(reservationId)
			?? throw new InvalidOperationException("Updated reservation could not be reloaded.");
	}

	private async Task<ReservationResponse?> GetResponseAsync(int reservationId, System.Linq.Expressions.Expression<Func<Reservation, bool>>? condition = null)
	{
		var query = WithDetails().Where(reservation => reservation.Id == reservationId);
		if (condition is not null)
		{
			query = query.Where(condition);
		}

		var reservation = await query.SingleOrDefaultAsync();
		return reservation is null ? null : ToResponse(reservation);
	}

	private IQueryable<Reservation> WithDetails() => database.Reservations
			.Include(reservation => reservation.EquipmentItem)
			.Include(reservation => reservation.Student)
			.Include(reservation => reservation.History)
					.ThenInclude(history => history.Actor);

	private static ReservationResponse ToResponse(Reservation reservation) => new(
			reservation.Id,
			reservation.EquipmentItemId,
			reservation.EquipmentItem.Name,
			reservation.EquipmentItem.AssetCode,
			reservation.StudentId,
			reservation.Student.DisplayName,
			reservation.Status.ToString(),
			reservation.CreatedAtUtc,
			reservation.History.OrderBy(history => history.OccurredAtUtc)
					.Select(history => new HistoryEntryResponse(
							history.ResultingStatus.ToString(),
							history.Actor.DisplayName,
							history.OccurredAtUtc))
					.ToList());
}