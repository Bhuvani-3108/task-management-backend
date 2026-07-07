using DigiTask.Application.Common.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Http;

namespace DigiTask.Infrastructure.Authorization
{
    public class CustomAuthorizationMiddlewareResultHandler
        : IAuthorizationMiddlewareResultHandler
    {
        private readonly AuthorizationMiddlewareResultHandler _defaultHandler =
            new();

        public async Task HandleAsync(
            RequestDelegate next,
            HttpContext context,
            AuthorizationPolicy policy,
            PolicyAuthorizationResult authorizeResult)
        {
            if (authorizeResult.Forbidden)
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                context.Response.ContentType = "application/json";

                await context.Response.WriteAsJsonAsync(
                    ApiResponse<string>.FailureResponse(
                        "You do not have permission to perform this action.",
                        StatusCodes.Status403Forbidden));

                return;
            }

            await _defaultHandler.HandleAsync(
                next,
                context,
                policy,
                authorizeResult);
        }
    }
}