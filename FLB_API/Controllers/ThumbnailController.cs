using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

using FLB_API.Managers;
using FLB_API.Swagger;

using Microsoft.AspNetCore.Mvc;

using NetCord;

using Swashbuckle.AspNetCore.Filters;

namespace FLB_API.Controllers
{
    [ApiController]
    [Route("thumbnail/{modId}")]
    public class ThumbnailController : ControllerBase
    {
#pragma warning disable S1192

        public static Dictionary<string, string> Vanilla { get; } = new()
        {
            // Avatars
            ["fa534c5a83ee4ec6bd641fec424c4142.Avatar.Heavy"] = "Heavy",
            ["fa534c5a83ee4ec6bd641fec424c4142.Avatar.Fast"] = "Fast",
            ["fa534c5a83ee4ec6bd641fec424c4142.Avatar.CharFurv4GB"] = "Short",
            ["fa534c5a83ee4ec6bd641fec424c4142.Avatar.CharTallv4"] = "Tall",
            ["fa534c5a83ee4ec6bd641fec424c4142.Avatar.Strong"] = "Strong",
            ["SLZ.BONELAB.Content.Avatar.Anime"] = "Light",
            ["SLZ.BONELAB.Content.Avatar.CharJimmy"] = "Jay",
            ["SLZ.BONELAB.Content.Avatar.FordBW"] = "Ford",
            ["SLZ.BONELAB.Content.Avatar.CharFord"] = "Ford",
            ["SLZ.BONELAB.Core.Avatar.PeasantFemaleA"] = "Peasant",
            ["c3534c5a-10bf-48e9-beca-4ca850656173"] = "Peasant",
            ["c3534c5a-2236-4ce5-9385-34a850656173"] = "Peasant",
            ["c3534c5a-87a3-48b2-87cd-f0a850656173"] = "Peasant",
            ["c3534c5a-f12c-44ef-b953-b8a850656173"] = "Peasant",
            ["c3534c5a-3763-4ddf-bd86-6ca850656173"] = "Peasant",
            ["SLZ.BONELAB.Content.Avatar.Nullbody"] = "Nullbody",
            ["fa534c5a83ee4ec6bd641fec424c4142.Avatar.Charskeleton"] = "Skeleton",
            ["c3534c5a-d388-4945-b4ff-9c7a53656375"] = "Security Guard",
            ["c3534c5a-94b2-40a4-912a-24a8506f6c79"] = "PolyBlank",

            // Maps
            ["c2534c5a-80e1-4a29-93ca-f3254d656e75"] = "Main Menu",
            ["c2534c5a-4197-4879-8cd3-4a695363656e"] = "Descent",
            ["c2534c5a-6b79-40ec-8e98-e58c5363656e"] = "BONELAB Hub",
            ["c2534c5a-56a6-40ab-a8ce-23074c657665"] = "LongRun",
            ["c2534c5a-54df-470b-baaf-741f4c657665"] = "Mine Dive",
            ["c2534c5a-7601-4443-bdfe-7f235363656e"] = "Big Anomaly",
            ["SLZ.BONELAB.Content.Level.LevelStreetPunch"] = "Street Puncher",
            ["SLZ.BONELAB.Content.Level.SprintBridge04"] = "Sprint Bridge",
            ["SLZ.BONELAB.Content.Level.SceneMagmaGate"] = "Magma Gate",
            ["SLZ.BONELAB.Content.Level.MoonBase"] = "Moon Base",
            ["SLZ.BONELAB.Content.Level.LevelKartRace"] = "Monogon Motorway",
            ["c2534c5a-c056-4883-ac79-e051426f6964"] = "Pillar Climb",
            ["SLZ.BONELAB.Content.Level.LevelBigAnomalyB"] = "Big Anomaly B",
            ["c2534c5a-db71-49cf-b694-24584c657665"] = "Ascent",
            ["fa534c5a868247138f50c62e424c4144.Level.VoidG114"] = "VoidG114",
            ["c2534c5a-61b3-4f97-9059-79155363656e"] = "Baseline",
            ["c2534c5a-2c4c-4b44-b076-203b5363656e"] = "Tuscany",
            ["fa534c5a83ee4ec6bd641fec424c4142.Level.LevelMuseumBasement"] = "Museum Basement",
            ["fa534c5a83ee4ec6bd641fec424c4142.Level.LevelHalfwayPark"] = "Halfway Park",
            ["fa534c5a83ee4ec6bd641fec424c4142.Level.LevelGunRange"] = "Gun Range",
            ["fa534c5a83ee4ec6bd641fec424c4142.Level.LevelHoloChamber"] = "HoloChamber",
            ["fa534c5a83ee4ec6bd641fec424c4142.Level.LevelKartBowling"] = "Big Bone Bowling",
            ["SLZ.BONELAB.Content.Level.LevelMirror"] = "Mirror",
            ["c2534c5a-4f3b-480e-ad2f-69175363656e"] = "Neon District Tac Trial",
            ["c2534c5a-de61-4df9-8f6c-416954726547"] = "Drop Pit",
            ["c2534c5a-c180-40e0-b2b7-325c5363656e"] = "Tunnel Tipper",
            ["fa534c5a868247138f50c62e424c4144.Level.LevelArenaMin"] = "Fantasy Arena",
            ["c2534c5a-162f-4661-a04d-975d5363656e"] = "Container Yard",
            ["c2534c5a-5c2f-4eef-a851-66214c657665"] = "Dungeon Warrior",
            ["c2534c5a-c6ac-48b4-9c5f-b5cd5363656e"] = "Rooftops",
            ["fa534c5a83ee4ec6bd641fec424c4142.Level.SceneparkourDistrictLogic"] = "Neon District Parkour",
        };

#pragma warning restore S1192

        [HttpGet(Name = "GetThumbnail")]
        [Tags("Thumbnail")]
        [EndpointSummary("Get the thumbnail of a specified mod from ModIO, you can also get the thumbnails of vanilla levels/avatars if you provide the barcode")]
        [ProducesResponseType<FileStreamResult>(200, "image/png", Description = "Returns the thumbnail of the specified mod or vanilla level/avatar")]
        [ProducesResponseType<ProblemDetails>(400, contentType: "application/problem+json", Description = "The provided mod id is invalid or missing.")]
        [SwaggerResponseExample(400, typeof(ProblemDetailsExamples))]
        [ProducesResponseType<ProblemDetails>(404, contentType: "application/problem+json", Description = "Thumbnail was not found, most often occurs when the mod is unlisted")]
        [SwaggerResponseExample(404, typeof(ProblemDetailsExamples))]
        [ProducesResponseType<ProblemDetails>(500, contentType: "application/problem+json", Description = "The server has encountered an error while fetching the thumbnail")]
        [SwaggerResponseExample(500, typeof(ProblemDetailsExamples))]
        [ProducesResponseType<ProblemDetails>(501, contentType: "application/problem+json", Description = "The requested thumbnail was from mod.io, while the server has the fetching from the external source disabled")]
        [SwaggerResponseExample(501, typeof(ProblemDetailsExamples))]
        public async Task<IActionResult> Get(
            [FromRoute(Name = "modId")][Description("ID of the mod for which to get the thumbnail")][Required] string modId,
            [FromQuery(Name = "barcode")][Description("The barcode of the avatar/level you want to get the thumbnail of, include when possible for more successful requests")] string barcode = "")
        {
            barcode = barcode.Replace(Environment.NewLine, string.Empty);
            var validationIssue = Validate(modId, barcode, out var modIdNum);
            if (validationIssue != null)
                return validationIssue;

            MemoryThumbnail? thumbnail;
            if (modIdNum != -1 || string.IsNullOrWhiteSpace(barcode) || !Vanilla.TryGetValue(barcode, out var fileName))
            {
                if (Program.Settings?.ModIo?.Enabled == false)
                    return Problem("The server does not support fetching mod.io thumbnails as the functionality has been disabled by the person hosting", statusCode: 501, title: "Feature Disabled");

                try
                {
                    thumbnail = await ThumbnailManager.GetModThumbnail(modIdNum, barcode);
                    if (thumbnail == null)
                        return Problem("Thumbnail not found.", statusCode: 404, title: "Not Found");
                }
                catch (Exception ex)
                {
                    Program.Logger?.Error(ex, "Error fetching thumbnail for {0}", modIdNum);
                    return Problem("An error occurred while fetching the thumbnail", statusCode: 500, title: "Server Exception");
                }
            }
            else
            {
                var file = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Vanilla", $"{fileName}.webp");
                if (!System.IO.File.Exists(file))
                {
                    Program.Logger?.Error("The directory/file for the vanilla thumbnail was not found! Barcode: {0} ... File Name: {1}.webp", barcode, fileName);
                    return Problem("Thumbnail not found. (Vanilla thumbnail missing)", statusCode: 404, title: "Invalid Barcode");
                }

                thumbnail = new MemoryThumbnail(-1, await System.IO.File.ReadAllBytesAsync(file), null);
            }

            Response.Headers.Append("X-ModIO-Maturity", MaturityHeader(thumbnail.IsNsfw));

            var name = GetThumbnailName(thumbnail.ModId, barcode);
            if (thumbnail.Image != null)
                return File(thumbnail.Image, "image/png", name);

            Program.Logger?.Error("The thumbnail for {0} was null.", modIdNum);
            return Problem("An error occurred while fetching the thumbnail", statusCode: 500, title: "Server Exception");
        }

        private ObjectResult? Validate(string modId, string barcode, out long modIdNum)
        {
            modIdNum = -1;

            if (string.IsNullOrWhiteSpace(modId) && string.IsNullOrWhiteSpace(barcode))
                return Problem("modId is required.", statusCode: 400, title: "Missing Mod ID");

            if (!long.TryParse(modId, out modIdNum) && string.IsNullOrWhiteSpace(barcode))
                return Problem("modId is not valid.", statusCode: 400, title: "Invalid Mod ID");

            return null;
        }

        private static string GetThumbnailName(long modId, string barcode = "") => $"thumbnail_{(modId != -1 ? modId : barcode)}.png";

        private static string MaturityHeader(bool isNsfw) => isNsfw ? "nsfw" : "safe";
    }
}