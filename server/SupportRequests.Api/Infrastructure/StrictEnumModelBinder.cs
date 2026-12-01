using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace SupportRequests.Api.Infrastructure;

/// <summary>
/// Binds enum values from the query string/route by their defined English name only
/// (case-insensitive). Numeric values ("1"), undefined values and comma-combined values
/// are rejected with a model-state error, so <c>[ApiController]</c> returns a 400
/// ValidationProblemDetails. The default binder would accept "1" or "99".
/// </summary>
public sealed class StrictEnumModelBinder : IModelBinder
{
    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        var valueResult = bindingContext.ValueProvider.GetValue(bindingContext.ModelName);
        if (valueResult == ValueProviderResult.None)
        {
            return Task.CompletedTask;
        }

        bindingContext.ModelState.SetModelValue(bindingContext.ModelName, valueResult);

        var metadata = bindingContext.ModelMetadata;
        var raw = valueResult.FirstValue;

        if (string.IsNullOrWhiteSpace(raw))
        {
            if (metadata.IsReferenceOrNullableType)
            {
                bindingContext.Result = ModelBindingResult.Success(null);
            }
            else
            {
                bindingContext.ModelState.TryAddModelError(
                    bindingContext.ModelName,
                    metadata.ModelBindingMessageProvider.ValueMustNotBeNullAccessor(raw ?? string.Empty));
            }

            return Task.CompletedTask;
        }

        var enumType = metadata.UnderlyingOrModelType;
        var candidate = raw.Trim();
        var name = Enum.GetNames(enumType)
            .FirstOrDefault(n => string.Equals(n, candidate, StringComparison.OrdinalIgnoreCase));

        if (name is null)
        {
            bindingContext.ModelState.TryAddModelError(
                bindingContext.ModelName,
                metadata.ModelBindingMessageProvider.AttemptedValueIsInvalidAccessor(
                    raw, metadata.DisplayName ?? metadata.Name ?? bindingContext.ModelName));
            bindingContext.Result = ModelBindingResult.Failed();
            return Task.CompletedTask;
        }

        bindingContext.Result = ModelBindingResult.Success(Enum.Parse(enumType, name));
        return Task.CompletedTask;
    }
}

public sealed class StrictEnumModelBinderProvider : IModelBinderProvider
{
    private static readonly StrictEnumModelBinder Binder = new();

    public IModelBinder? GetBinder(ModelBinderProviderContext context) =>
        context.Metadata.UnderlyingOrModelType.IsEnum ? Binder : null;
}
