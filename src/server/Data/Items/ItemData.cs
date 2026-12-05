using Celd.Server.Contracts;
using Celd.Server.Data;
using Celd.Server.Data.Reservations;
using Microsoft.EntityFrameworkCore;

namespace Celd.Server.Data.Items;

public sealed class ItemData(CeldDbContext database)
{
	public async Task<IReadOnlyList<EquipmentResponse>> SearchEquipmentAsync(string? query, string? category)
	{
		var items = database.EquipmentItems.AsNoTracking();
		if (!string.IsNullOrWhiteSpace(query))
		{
			var search = query.Trim().ToLowerInvariant();
			items = items.Where(item => item.Name.ToLower().Contains(search)
					|| item.AssetCode.ToLower().Contains(search)
					|| item.Description.ToLower().Contains(search));
		}

		if (!string.IsNullOrWhiteSpace(category))
		{
			items = items.Where(item => item.Category == category);
		}

		var results = await items.OrderBy(item => item.Name).ToListAsync();
		var reservedItemIds = await database.Reservations.AsNoTracking()
				.Where(reservation => reservation.Status == ReservationStatus.Reserved
						|| reservation.Status == ReservationStatus.CheckedOut)
				.Select(reservation => reservation.EquipmentItemId)
				.ToListAsync();
		var reserved = reservedItemIds.ToHashSet();

		return results.Select(item => new EquipmentResponse(
				item.Id,
				item.AssetCode,
				item.Name,
				item.Category,
				item.Description,
				!reserved.Contains(item.Id))).ToList();
	}

	public async Task<EquipmentResponse?> GetEquipmentDetailsAsync(int id)
	{
		var item = await database.EquipmentItems.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id);
		if (item is null)
		{
			return null;
		}

		var isReserved = await database.Reservations.AsNoTracking().AnyAsync(reservation =>
				reservation.EquipmentItemId == id
				&& (reservation.Status == ReservationStatus.Reserved || reservation.Status == ReservationStatus.CheckedOut));

		return new EquipmentResponse(item.Id, item.AssetCode, item.Name, item.Category, item.Description, !isReserved);
	}
}