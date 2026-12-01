namespace Celd.Server.Infrastructure;

public sealed class AppException(int statusCode, string message) : Exception(message)
{
	public int StatusCode { get; } = statusCode;
}