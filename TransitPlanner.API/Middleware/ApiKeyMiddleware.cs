using System.Security.Cryptography;
using System.Text;
using TransitPlanner.API.Exceptions;

namespace TransitPlanner.API.Middleware;

public class ApiKeyMiddleware(RequestDelegate next, IConfiguration configuration)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var request = context.Request;
        if (request.Method is "POST" or "PUT" or "PATCH" or "DELETE")
        {
            var key = configuration["AdminApiKey"];
            var supplied = request.Headers["X-API-Key"];
            if (string.IsNullOrWhiteSpace(key) || supplied.Count != 1 ||
                !CryptographicOperations.FixedTimeEquals(
                    Encoding.UTF8.GetBytes(key), Encoding.UTF8.GetBytes(supplied.ToString())))
            {
                context.Response.Headers.WWWAuthenticate = "ApiKey";
                throw new ApiException(401, "Для изменения данных требуется действительный ключ X-API-Key.");
            }
        }

        await next(context);
    }
}
