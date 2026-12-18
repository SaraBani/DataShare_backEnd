using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace DataShare.Api.Errors;

internal static class ErrorSetup
{
    private const string InvalidValue = "Valeur invalide.";

    public static void AddApiErrors(this IServiceCollection services)
    {
        services.AddProblemDetails();
        services.AddExceptionHandler<ErrorHandler>();
        services.AddSingleton<IAuthorizationMiddlewareResultHandler, UnauthorizedHandler>();

        // Champs manquants ou mal remplis : notre format, au lieu de celui d'ASP.NET Core.
        services.PostConfigure<ApiBehaviorOptions>(options =>
            options.InvalidModelStateResponseFactory = context =>
                new BadRequestObjectResult(ApiError.Validation(ReadErrors(context.ModelState))));

        // Les champs obligatoires sont ceux qui portent [Required], avec un message en français.
        services.Configure<MvcOptions>(options =>
        {
            options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
            var messages = options.ModelBindingMessageProvider;
            messages.SetAttemptedValueIsInvalidAccessor((_, _) => InvalidValue);
            messages.SetNonPropertyAttemptedValueIsInvalidAccessor(_ => InvalidValue);
            messages.SetValueMustNotBeNullAccessor(_ => InvalidValue);
        });
    }

    private static List<FieldError> ReadErrors(ModelStateDictionary state) =>
    [
        .. from entry in state
           from error in entry.Value!.Errors
           let technical = error.Exception is not null || entry.Key.Length == 0 || entry.Key.StartsWith('$')
           select new FieldError(
               JsonNamingPolicy.CamelCase.ConvertName(entry.Key.TrimStart('$', '.')),
               technical ? InvalidValue : error.ErrorMessage),
    ];

    private sealed class UnauthorizedHandler : IAuthorizationMiddlewareResultHandler
    {
        private readonly AuthorizationMiddlewareResultHandler _default = new();

        public Task HandleAsync(
            RequestDelegate next, HttpContext http, AuthorizationPolicy policy, PolicyAuthorizationResult result) =>
            result.Challenged
                ? ApiError.Unauthorized.WriteAsync(http, http.RequestAborted)
                : _default.HandleAsync(next, http, policy, result);
    }
}
