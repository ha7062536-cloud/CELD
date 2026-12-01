using Celd.Server.Data.Items;
using Microsoft.EntityFrameworkCore;

namespace Celd.Server.Data;

public static class SeedData
{
	public static async Task InitializeAsync(CeldDbContext database)
	{
		if (!await database.UserAccounts.AnyAsync())
		{
			database.UserAccounts.AddRange(
					new UserAccount
					{
						Email = "student@celd.edu",
						DisplayName = "Demo Student",
						Role = "Student",
						PasswordHash = UserAccount.HashPassword("Student123!")
					},
					new UserAccount
					{
						Email = "staff@celd.edu",
						DisplayName = "Demo Staff",
						Role = "Staff",
						PasswordHash = UserAccount.HashPassword("Staff123!")
					});
		}

		if (!await database.EquipmentItems.AnyAsync())
		{
			database.EquipmentItems.AddRange(
					new EquipmentItem
					{
						AssetCode = "CAM-001",
						Name = "Digital Camera",
						Category = "Camera",
						Description = "Entry-level camera for coursework and projects."
					},
					new EquipmentItem
					{
						AssetCode = "MIC-001",
						Name = "USB Microphone",
						Category = "Audio",
						Description = "Desktop microphone for interviews and recordings."
					},
					new EquipmentItem
					{
						AssetCode = "TRI-001",
						Name = "Camera Tripod",
						Category = "Support",
						Description = "Adjustable tripod with a standard camera mount."
					},
					new EquipmentItem
					{
						AssetCode = "REC-001",
						Name = "Portable Recorder",
						Category = "Audio",
						Description = "Portable stereo audio recorder."
					});
		}

		await database.SaveChangesAsync();
	}
}