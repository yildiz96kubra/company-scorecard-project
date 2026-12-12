using Microsoft.AspNetCore.Antiforgery;
using ScoreCard.Organizations.Accounts;

namespace ScoreCard.Host.Security;

/// <summary>
/// CSRF (docs/security.md, AuthN): <c>/api</c> altındaki her güvensiz istek geçerli bir
/// <c>X-XSRF-TOKEN</c> başlığı taşımalı; yoksa 400 ve işlem yapılmaz.
/// </summary>
internal sealed class AntiforgeryFilter(IAntiforgery antiforgery) : IEndpointFilter
{
    public const string HeaderName = "X-XSRF-TOKEN";

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var method = context.HttpContext.Request.Method;
        if (HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method) || HttpMethods.IsTrace(method))
        {
            return await next(context);
        }

        try
        {
            await antiforgery.ValidateRequestAsync(context.HttpContext);
        }
        catch (AntiforgeryValidationException)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                extensions: new Dictionary<string, object?>(StringComparer.Ordinal) { ["code"] = AuthProblemCodes.Antiforgery });
        }

        return await next(context);
    }
}
