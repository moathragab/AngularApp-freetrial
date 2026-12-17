using FluentValidation;

namespace AngularApp_freetrial.Server.Common.Web;

public static class ValidationExtensions
{
    public static async Task<IResult?> ValidateRequestAsync<T>(
        this IValidator<T> validator,
        T request,
        CancellationToken cancellationToken)
    {
        var result = await validator.ValidateAsync(request, cancellationToken);
        if (result.IsValid)
        {
            return null;
        }

        return Results.ValidationProblem(result.ToDictionary());
    }
}
