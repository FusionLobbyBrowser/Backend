using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;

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
            if (modIdNum != -1 || string.IsNullOrWhiteSpace(barcode) || !ThumbnailManager.TryGetLocal(barcode, out LocalThumbnailEntry entry))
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
                var file = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Vanilla", entry.FileName);
                if (!System.IO.File.Exists(file))
                {
                    Program.Logger?.Error("The directory/file for the vanilla thumbnail was not found! Barcode: {0} ... File Name: {1}", barcode, entry.FileName);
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