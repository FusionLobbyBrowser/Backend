using Microsoft.AspNetCore.Mvc;

using Swashbuckle.AspNetCore.Filters;

namespace FLB_API.Swagger
{
    public class ProblemDetailsExamples : IExamplesProvider<ProblemDetails>
    {
        public ProblemDetails GetExamples()
        {
            return new ProblemDetails()
            {
                Type = "https://tools.ietf.org/html/rfc9110#section-15.5.5",
                Detail = "You are not authorized to access this endpoint.",
                Title = "Not Authorized",
                Status = StatusCodes.Status401Unauthorized,
                Instance = "GET /steam/me",
                Extensions = new Dictionary<string, object?>(){
                                { "traceId", "0HNQASSCQ3483:00000003" },
                                { "timestamp", DateTime.UtcNow },
                            }
            };
        }
    }
}