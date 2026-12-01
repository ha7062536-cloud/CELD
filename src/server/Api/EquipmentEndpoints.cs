using Celd.Server.Data.Items;
using Microsoft.AspNetCore.Mvc;

namespace Celd.Server.Api;

public static class EquipmentEndpoints
{
	public static void MapEquipmentEndpoints(this IEndpointRouteBuilder endpoints)
	{
		endpoints.MapGet("/api/equipment", async (
				[FromQuery] string? q,
				[FromQuery] string? category,
				ItemData items) => Results.Ok(await items.SearchEquipmentAsync(q, category)));

		endpoints.MapGet("/api/equipment/{id:int}", async (int id, ItemData items) =>
		{
			var item = await items.GetEquipmentDetailsAsync(id);
			return item is null ? Results.NotFound(new { error = "Equipment was not found." }) : Results.Ok(item);
		});
	}
}