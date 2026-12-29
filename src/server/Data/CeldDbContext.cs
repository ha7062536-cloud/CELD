using Celd.Server.Data.History;
using Celd.Server.Data.Items;
using Celd.Server.Data.Reservations;
using Microsoft.EntityFrameworkCore;

namespace Celd.Server.Data;

public sealed class CeldDbContext(DbContextOptions<CeldDbContext> options) : DbContext(options)
{
	public DbSet<EquipmentItem> EquipmentItems => Set<EquipmentItem>();
	public DbSet<UserAccount> UserAccounts => Set<UserAccount>();
	public DbSet<Reservation> Reservations => Set<Reservation>();
	public DbSet<HistoryEvent> HistoryEvents => Set<HistoryEvent>();
	public DbSet<LoginAttempt> LoginAttempts => Set<LoginAttempt>();

	protected override void OnModelCreating(ModelBuilder modelBuilder)
	{
		modelBuilder.Entity<EquipmentItem>()
				.HasIndex(item => item.AssetCode)
				.IsUnique();

		modelBuilder.Entity<Reservation>()
				.Property(reservation => reservation.Status)
				.HasConversion<string>();
		modelBuilder.Entity<Reservation>()
				.Property(reservation => reservation.Version)
				.IsConcurrencyToken();
		modelBuilder.Entity<Reservation>()
				.HasIndex(reservation => reservation.EquipmentItemId)
				.IsUnique()
				.HasFilter("\"Status\" IN ('Reserved', 'CheckedOut')");

		modelBuilder.Entity<HistoryEvent>()
				.Property(history => history.ResultingStatus)
				.HasConversion<string>();
		modelBuilder.Entity<HistoryEvent>()
				.HasOne(history => history.Actor)
				.WithMany()
				.HasForeignKey(history => history.ActorId)
				.OnDelete(DeleteBehavior.Restrict);

				modelBuilder.Entity<LoginAttempt>()
   					 .HasIndex(attempt => attempt.Email)
    				 .IsUnique();
	}
}