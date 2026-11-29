using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;

namespace JamQuest.API.Controllers;

public abstract class JamQuestControllerBase : ControllerBase
{
    protected int CurrentUserId
    {
        get
        {
            var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (int.TryParse(value, out var userId)) return userId;
            throw new UnauthorizedAccessException("A valid authenticated user is required.");
        }
    }
}
