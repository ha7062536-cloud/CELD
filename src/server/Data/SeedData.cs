using Celd.Server.Data.Items;
using Microsoft.EntityFrameworkCore;

namespace Celd.Server.Data;

public static class SeedData
{
	public static async Task InitializeAsync(CeldDbContext database, IConfiguration configuration)
	{
		if (!await database.UserAccounts.AnyAsync())
		{
			var studentPassword = GetRequiredSeedPassword(configuration, "CELD_SEED_STUDENT_PASSWORD");
			var secondStudentPassword = GetRequiredSeedPassword(configuration, "CELD_SEED_STUDENT2_PASSWORD");
			var staffPassword = GetRequiredSeedPassword(configuration, "CELD_SEED_STAFF_PASSWORD");

			database.UserAccounts.AddRange(
					new UserAccount
					{
						Email = "student@celd.edu",
						DisplayName = "Demo Student",
						Role = "Student",
						PasswordHash = UserAccount.HashPassword(studentPassword)
					},
					new UserAccount
					{
						Email = "student2@celd.edu",
						DisplayName = "Demo Student Two",
						Role = "Student",
						PasswordHash = UserAccount.HashPassword(secondStudentPassword)
					},
					new UserAccount
					{
						Email = "staff@celd.edu",
						DisplayName = "Demo Staff",
						Role = "Staff",
						PasswordHash = UserAccount.HashPassword(staffPassword)
					});
		}

		var existingAssetCodes = new HashSet<string>(
			await database.EquipmentItems.Select(item => item.AssetCode).ToArrayAsync(),
			StringComparer.OrdinalIgnoreCase);
		foreach (var item in CreateStarterEquipment())
		{
			if (existingAssetCodes.Add(item.AssetCode))
			{
				database.EquipmentItems.Add(item);
			}
		}

		await database.SaveChangesAsync();
	}

	private static EquipmentItem[] CreateStarterEquipment() =>
	[
		new()
		{
			AssetCode = "CAM-001",
			Name = "Digital Camera",
			Category = "Camera",
			Description = "Entry-level camera for coursework and projects."
		},
		new()
		{
			AssetCode = "MIC-001",
			Name = "USB Microphone",
			Category = "Audio",
			Description = "Desktop microphone for interviews and recordings."
		},
		new()
		{
			AssetCode = "TRI-001",
			Name = "Camera Tripod",
			Category = "Support",
			Description = "Adjustable tripod with a standard camera mount."
		},
		new()
		{
			AssetCode = "REC-001",
			Name = "Portable Recorder",
			Category = "Audio",
			Description = "Portable stereo audio recorder."
		},
		new()
		{
			AssetCode = "WEB-001",
			Name = "HD Webcam",
			Category = "Camera",
			Description = "USB webcam for online presentations and recordings."
		},
		new()
		{
			AssetCode = "LGT-001",
			Name = "LED Video Light",
			Category = "Support",
			Description = "Portable LED light for video and photography."
		},
		new()
		{
			AssetCode = "CAM-002",
			Name = "Mirrorless Camera",
			Category = "Camera",
			Description = "Mirrorless camera kit for photography and video projects."
		},
		new()
		{
			AssetCode = "CAM-003",
			Name = "Action Camera",
			Category = "Camera",
			Description = "Compact camera for fieldwork and motion recording."
		},
		new()
		{
			AssetCode = "CAM-004",
			Name = "DSLR Camera",
			Category = "Camera",
			Description = "Interchangeable-lens camera for coursework photography."
		},
		new()
		{
			AssetCode = "MIC-002",
			Name = "Wireless Lavalier Microphone",
			Category = "Audio",
			Description = "Clip-on wireless microphone kit for interviews."
		},
		new()
		{
			AssetCode = "MIC-003",
			Name = "Shotgun Microphone",
			Category = "Audio",
			Description = "Directional microphone for video production."
		},
		new()
		{
			AssetCode = "REC-002",
			Name = "Portable Audio Mixer",
			Category = "Audio",
			Description = "Compact mixer for multi-source audio recording."
		},
		new()
		{
			AssetCode = "TRI-002",
			Name = "Adjustable Light Stand",
			Category = "Support",
			Description = "Height-adjustable stand for lights and reflectors."
		},
		new()
		{
			AssetCode = "LGT-002",
			Name = "Ring Light",
			Category = "Support",
			Description = "Dimmable ring light for presentations and close-up video."
		},
		new()
		{
			AssetCode = "SUP-001",
			Name = "Camera Slider",
			Category = "Support",
			Description = "Compact slider for smooth camera movement."
		},
		new()
		{
			AssetCode = "SUP-002",
			Name = "Reflector Kit",
			Category = "Support",
			Description = "Portable reflector set for controlling light in photos."
		}
	];

	private static string GetRequiredSeedPassword(IConfiguration configuration, string key)
	{
		var password = configuration[key];
		if (string.IsNullOrWhiteSpace(password))
		{
			throw new InvalidOperationException(
				$"Set {key} through a secure configuration source before initializing an empty database.");
		}

		return password;
	}
}