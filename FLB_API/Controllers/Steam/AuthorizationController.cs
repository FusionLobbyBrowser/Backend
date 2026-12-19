using System.ComponentModel;
using System.Security.Claims;

using FLB_API.Swagger;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using Swashbuckle.AspNetCore.Filters;

namespace FLB_API.Controllers.Steam
{
    [ApiController]
    [Route("steam")]
    public class AuthorizationController : ControllerBase
    {
        [EndpointSummary("Log in using Steam")]
        [HttpGet("login", Name = "SteamLogin"), HttpPost("login", Name = "SteamLogin")]
        [Tags("Steam", "Authorization")]
        public async Task<IActionResult> SignIn(
            [FromQuery(Name = "redirectURL")][Description("The URL to redirect to after logging in. If not provided, the user will be redirected to the home page.")] string redirectUrl = "")
            => Challenge(new AuthenticationProperties { RedirectUri = (string.IsNullOrWhiteSpace(redirectUrl) ? "https://fusion.hahoos.dev/" : redirectUrl), IsPersistent = true, ExpiresUtc = DateTimeOffset.UtcNow.AddYears(1) }, "Steam");

        [EndpointSummary("Log out")]
        [HttpGet("logout", Name = "SteamLogout"), HttpPost("logout", Name = "SteamLogout")]
        [Tags("Steam", "Authorization")]
        public IActionResult SignOutCurrentUser(
            [FromQuery(Name = "redirectURL")][Description("The URL to redirect to after logging out. If not provided, the user will be redirected to the home page.")] string redirectUrl = "")
            => SignOut(new AuthenticationProperties { RedirectUri = (string.IsNullOrWhiteSpace(redirectUrl) ? "https://fusion.hahoos.dev/" : redirectUrl) },
                CookieAuthenticationDefaults.AuthenticationScheme);

        [Authorize]
        [HttpGet("me", Name = "GetSteamMe")]
        [Tags("Steam")]
        [EndpointSummary("Get the Steam profile of the currently authenticated user")]
        [ProducesResponseType<SteamUser>(200, "application/json", Description = "Returns the Steam profile of the currently authenticated user")]
        [ProducesResponseType<ProblemDetails>(400, contentType: "application/problem+json", Description = "Steam API returned no profile for the authenticated user")]
        [SwaggerResponseExample(400, typeof(ProblemDetailsExamples))]
        [ProducesResponseType<ProblemDetails>(401, contentType: "application/problem+json", Description = "The user is not authenticated")]
        [SwaggerResponseExample(401, typeof(ProblemDetailsExamples))]
        public async Task<IActionResult> GetMe()
        {
            var profile = await User.GetSteamProfile();
            if (profile?.Profile == null || profile?.ProfileJson == null)
                return Problem("Steam API returned no profile for such ID!", statusCode: 400, title: "No Profile");

            return Program.CreateResult(profile.ProfileJson, contentType: "application/json");
        }
    }

    public static class SteamHelper
    {
        extension(ClaimsPrincipal user)
        {
            public long GetSteamId()
            {
                if (user?.Identity?.IsAuthenticated != true)
                    return -1;

                var link = user?.Claims?.FirstOrDefault(x => x.Type == "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier");
                if (link == null)
                    return -1;

                return long.Parse(link.Value.Replace("https://steamcommunity.com/openid/id/", string.Empty));
            }

            public async Task<ProfileCache?> GetSteamProfile()
            {
                var id = user.GetSteamId();
                if (id == -1)
                    return null;
                return await ProfileController.GetProfile((ulong)id);
            }
        }
    }
}