using Celd.Server.Contracts;
using Celd.Server.Data.Reservations;
using Celd.Server.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace Celd.Server.Api;

public static class ReservationEndpoints
{
	public static void MapReservationEndpoints(this IEndpointRouteBuilder endpoints)
	{
		var group = endpoints.MapGroup("/api/reservations")
				.RequireAuthorization(policy => policy.RequireRole("Student"));

		group.MapPost("/", async (ReservationRequest request, HttpContext context, ReservationData reservations) =>
		{
			if (request.EquipmentItemId < 1)
			{
				throw new AppException(StatusCodes.Status400BadRequest, "A valid equipment item is required.");
			}

			var reservation = await reservations.ReserveEquipmentAsync(
							request.EquipmentItemId,
							SessionSecurity.GetActorId(context.User));
			return Results.Created($"/api/reservations/mine/{reservation.Id}", reservation);
		});

		group.MapGet("/mine", async (HttpContext context, ReservationData reservations) =>
				Results.Ok(await reservations.ListForStudentAsync(SessionSecurity.GetActorId(context.User))));

		group.MapGet("/mine/{id:int}", async (int id, HttpContext context, ReservationData reservations) =>
		{
			var reservation = await reservations.GetForStudentAsync(id, SessionSecurity.GetActorId(context.User));
			return reservation is null ? Results.NotFound(new { error = "Reservation was not found." }) : Results.Ok(reservation);
		});

		group.MapPost("/{id:int}/cancel", async (int id, HttpContext context, ReservationData reservations) =>
				Results.Ok(await reservations.CancelForStudentAsync(id, SessionSecurity.GetActorId(context.User))));
	}
}