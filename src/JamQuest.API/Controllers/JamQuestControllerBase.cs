using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using JamQuest.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace JamQuest.API.Controllers;

public abstract class JamQuestControllerBase : ControllerBase
{
    protected int CurrentUserId
    {
        get
        {
            var value = User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);

            if (int.TryParse(value, out var userId) && userId > 0)
                return userId;

            throw new AuthenticationException("A valid authenticated user is required.");
        }
    }
}
