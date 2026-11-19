using Microsoft.Extensions.Configuration;

namespace DigiTask.Application.Common.Helpers
{
    public static class ClientAppUrlHelper
    {
        public static string GetTaskUrl(IConfiguration configuration, int taskId) =>
            $"{GetBaseUrl(configuration)}/dashboard?taskId={taskId}";

        public static string GetPasswordResetUrl(
            IConfiguration configuration,
            string token,
            string email) =>
            $"{GetBaseUrl(configuration)}/reset-password?token={Uri.EscapeDataString(token)}&email={Uri.EscapeDataString(email)}";

        private static string GetBaseUrl(IConfiguration configuration)
        {
            var baseUrl = configuration["ClientApp:BaseUrl"];
            if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                throw new InvalidOperationException(
                    "ClientApp:BaseUrl must be configured as an absolute HTTP or HTTPS URL.");
            }

            return uri.GetLeftPart(UriPartial.Path).TrimEnd('/');
        }
    }
}
