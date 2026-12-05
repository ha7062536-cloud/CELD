using Celd.Server.Data.Reservations;
using Celd.Server.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace Celd.Server.Api;

public static class LendingEndpoints
{
	public static void MapLendingEndpoints(this IEndpointRouteBuilder endpoints)
	{
		var group = endpoints.MapGroup("/api/staff/reservations")
				.RequireAuthorization(policy => policy.RequireRole("Staff"));

		group.MapGet("/", async ([FromQuery] string? status, ReservationData reservations) =>
				Results.Ok(await reservations.ListForStaffAsync(status)));

		group.MapGet("/{id:int}", async (int id, ReservationData reservations) =>
		{
			var reservation = await reservations.GetForStaffAsync(id);
			return reservation is null ? Results.NotFound(new { error = "Reservation was not found." }) : Results.Ok(reservation);
		});

		group.MapPost("/{id:int}/pickup", async (int id, HttpContext context, ReservationData reservations) =>
				Results.Ok(await reservations.RecordPickupAsync(id, SessionSecurity.GetActorId(context.User))));

		group.MapPost("/{id:int}/return", async (int id, HttpContext context, ReservationData reservations) =>
				Results.Ok(await reservations.RecordReturnAsync(id, SessionSecurity.GetActorId(context.User))));
	}
}