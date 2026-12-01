using System.Security.Claims;

namespace Celd.Server.Infrastructure;

public static class SessionSecurity
{
	public static int GetActorId(ClaimsPrincipal user)
	{
		var id = user.FindFirstValue(ClaimTypes.NameIdentifier);
		return int.TryParse(id, out var actorId) ? actorId : 0;
	}
}