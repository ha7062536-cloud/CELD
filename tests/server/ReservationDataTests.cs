using System.Diagnostics;
using Celd.Server.Data;
using Celd.Server.Data.History;
using Celd.Server.Data.Items;
using Celd.Server.Data.Reservations;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Xunit;
using Xunit.Abstractions;

namespace Celd.Server.Tests;

public sealed class ReservationDataTests
{
	private readonly ITestOutputHelper output;

	public ReservationDataTests(ITestOutputHelper output)
	{
		this.output = output;
	}

	[Fact]
	public async Task Starter_equipment_is_added_to_existing_database_without_duplicates()
	{
		await using var connection = new SqliteConnection("Data Source=:memory:");
		await connection.OpenAsync();
		var options = new DbContextOptionsBuilder<CeldDbContext>()
			.UseSqlite(connection)
			.Options;

		await using var database = new CeldDbContext(options);
		await database.Database.EnsureCreatedAsync();
		database.UserAccounts.Add(new UserAccount
		{
			Email = "existing@test.celd",
			DisplayName = "Existing User",
			Role = "Student",
			PasswordHash = "not-used"
		});
		database.EquipmentItems.Add(new EquipmentItem
		{
			AssetCode = "CAM-001",
			Name = "Digital Camera",
			Category = "Camera"
		});
		await database.SaveChangesAsync();

		var configuration = new ConfigurationBuilder().Build();
		await SeedData.InitializeAsync(database, configuration);
		await SeedData.InitializeAsync(database, configuration);

		var equipmentCodes = await database.EquipmentItems
			.Select(item => item.AssetCode)
			.ToListAsync();
		Assert.Equal(16, equipmentCodes.Count);
		Assert.Equal(16, equipmentCodes.Distinct(StringComparer.OrdinalIgnoreCase).Count());
		Assert.Contains("SUP-002", equipmentCodes);
	}

	[Fact]
	public async Task Catalog_name_search_is_case_insensitive()
	{
		await using var connection = new SqliteConnection("Data Source=:memory:");
		await connection.OpenAsync();
		var options = new DbContextOptionsBuilder<CeldDbContext>()
			.UseSqlite(connection)
			.Options;

		await using var database = new CeldDbContext(options);
		await database.Database.EnsureCreatedAsync();
		database.EquipmentItems.Add(new EquipmentItem
		{
			AssetCode = "CAM-001",
			Name = "Digital Camera",
			Category = "Camera",
			Description = "A camera for coursework"
		});
		await database.SaveChangesAsync();

		var items = await new ItemData(database).SearchEquipmentAsync("dIGITAL cAMERA", null);

		Assert.Single(items);
		Assert.Equal("Digital Camera", items[0].Name);
	}

	[Fact]
	public async Task History_insert_failure_rolls_back_reservation_status_change()
	{
		await using var connection = new SqliteConnection("Data Source=:memory:");
		await connection.OpenAsync();
		var options = new DbContextOptionsBuilder<CeldDbContext>()
			.UseSqlite(connection)
			.Options;

		int reservationId;
		int staffId;
		await using (var database = new CeldDbContext(options))
		{
			await database.Database.EnsureCreatedAsync();
			var student = new UserAccount
			{
				Email = "student@test.celd",
				DisplayName = "Test Student",
				Role = "Student",
				PasswordHash = "not-used"
			};
			var staff = new UserAccount
			{
				Email = "staff@test.celd",
				DisplayName = "Test Staff",
				Role = "Staff",
				PasswordHash = "not-used"
			};
			var item = new EquipmentItem
			{
				AssetCode = "TEST-001",
				Name = "Test Equipment",
				Category = "Test"
			};
			database.AddRange(student, staff, item);
			await database.SaveChangesAsync();

			var reservation = new Reservation
			{
				EquipmentItem = item,
				Student = student,
				Status = ReservationStatus.Reserved,
				CreatedAtUtc = DateTime.UtcNow
			};
			database.Reservations.Add(reservation);
			database.HistoryEvents.Add(new HistoryEvent
			{
				Reservation = reservation,
				ResultingStatus = ReservationStatus.Reserved,
				Actor = student,
				OccurredAtUtc = DateTime.UtcNow
			});
			await database.SaveChangesAsync();
			reservationId = reservation.Id;
			staffId = staff.Id;

			await database.Database.ExecuteSqlRawAsync(
				"""
				CREATE TRIGGER FailHistoryInsert
				BEFORE INSERT ON HistoryEvents
				BEGIN
					SELECT RAISE(ABORT, 'forced history persistence failure');
				END;
				""");
		}

		await using (var database = new CeldDbContext(options))
		{
			var service = new ReservationData(database, new HistoryData(database));
			await Assert.ThrowsAsync<DbUpdateException>(
				() => service.RecordPickupAsync(reservationId, staffId));
		}

		await using (var database = new CeldDbContext(options))
		{
			var reservation = await database.Reservations.SingleAsync();
			Assert.Equal(ReservationStatus.Reserved, reservation.Status);
			Assert.Equal(1, await database.HistoryEvents.CountAsync());
		}
	}

	[Fact]
	public async Task Catalog_and_reservation_queries_meet_two_second_warm_bound()
	{
		var databasePath = Path.Combine(Path.GetTempPath(), $"celd-perf-{Guid.NewGuid():N}.db");
		try
		{
			await using var connection = new SqliteConnection($"Data Source={databasePath};Pooling=False");
			await connection.OpenAsync();
			var options = new DbContextOptionsBuilder<CeldDbContext>()
				.UseSqlite(connection)
				.Options;

			await using var database = new CeldDbContext(options);
			await database.Database.EnsureCreatedAsync();

			var student = new UserAccount
			{
				Email = "student@test.celd",
				DisplayName = "Test Student",
				Role = "Student",
				PasswordHash = "not-used"
			};
			var staff = new UserAccount
			{
				Email = "staff@test.celd",
				DisplayName = "Test Staff",
				Role = "Staff",
				PasswordHash = "not-used"
			};
			var items = Enumerable.Range(1, 50)
				.Select(index => new EquipmentItem
				{
					AssetCode = $"TEST-{index:D3}",
					Name = $"Test Equipment {index:D2}",
					Category = index % 2 == 0 ? "Audio" : "Camera",
					Description = "Performance test item"
				})
				.ToArray();
			database.AddRange(student, staff);
			database.EquipmentItems.AddRange(items);
			await database.SaveChangesAsync();

			for (var index = 0; index < 100; index++)
			{
				var reservation = new Reservation
				{
					EquipmentItem = items[index % items.Length],
					Student = student,
					Status = ReservationStatus.Returned,
					CreatedAtUtc = DateTime.UtcNow.AddMinutes(-index)
				};
				database.Reservations.Add(reservation);
				database.HistoryEvents.Add(new HistoryEvent
				{
					Reservation = reservation,
					ResultingStatus = ReservationStatus.Returned,
					Actor = staff,
					OccurredAtUtc = reservation.CreatedAtUtc.AddMinutes(1)
				});
			}

			await database.SaveChangesAsync();

			var itemData = new ItemData(database);
			var reservationData = new ReservationData(database, new HistoryData(database));
			_ = await itemData.SearchEquipmentAsync(null, null);
			_ = await reservationData.ListForStaffAsync();

			var catalogTimer = Stopwatch.StartNew();
			var catalog = await itemData.SearchEquipmentAsync(null, null);
			catalogTimer.Stop();

			var reservationTimer = Stopwatch.StartNew();
			var reservations = await reservationData.ListForStaffAsync();
			reservationTimer.Stop();

			Assert.Equal(50, catalog.Count);
			Assert.Equal(100, reservations.Count);
			output.WriteLine(
				"Warm file-backed SQLite catalog: {0:F0} ms; reservation list: {1:F0} ms; items: {2}; historical reservations: {3}.",
				catalogTimer.Elapsed.TotalMilliseconds,
				reservationTimer.Elapsed.TotalMilliseconds,
				catalog.Count,
				reservations.Count);
			Assert.True(catalogTimer.Elapsed < TimeSpan.FromSeconds(2),
				$"Catalog request took {catalogTimer.Elapsed.TotalMilliseconds:F0} ms.");
			Assert.True(reservationTimer.Elapsed < TimeSpan.FromSeconds(2),
				$"Reservation list request took {reservationTimer.Elapsed.TotalMilliseconds:F0} ms.");
		}
		finally
		{
			if (File.Exists(databasePath))
			{
				File.Delete(databasePath);
			}
		}
	}
}
