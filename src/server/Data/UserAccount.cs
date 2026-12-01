using System.Security.Cryptography;

namespace Celd.Server.Data;

public sealed class UserAccount
{
	public int Id { get; set; }
	public required string Email { get; set; }
	public required string DisplayName { get; set; }
	public required string Role { get; set; }
	public required string PasswordHash { get; set; }

	public static string HashPassword(string password)
	{
		var salt = RandomNumberGenerator.GetBytes(16);
		var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 120_000, HashAlgorithmName.SHA256, 32);
		return $"{Convert.ToBase64String(salt)}:{Convert.ToBase64String(hash)}";
	}

	public bool VerifyPassword(string password)
	{
		var parts = PasswordHash.Split(':', 2);
		if (parts.Length != 2)
		{
			return false;
		}

		try
		{
			var salt = Convert.FromBase64String(parts[0]);
			var expected = Convert.FromBase64String(parts[1]);
			var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, 120_000, HashAlgorithmName.SHA256, expected.Length);
			return CryptographicOperations.FixedTimeEquals(actual, expected);
		}
		catch (FormatException)
		{
			return false;
		}
	}
}