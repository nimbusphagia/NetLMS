using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace NetLMS.Api.Serialization;

// The client sends enum values as Spring names them (RETURNED_DAMAGED), not as C# does (ReturnedDamaged)
internal sealed class SnakeCaseEnumModelBinder : IModelBinder
{
    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        string? value = bindingContext.ValueProvider.GetValue(bindingContext.ModelName).FirstValue;
        if (string.IsNullOrEmpty(value))
        {
            return Task.CompletedTask;
        }
        Type type = bindingContext.ModelMetadata.UnderlyingOrModelType;
        if (char.IsLetter(value[0]) && Enum.TryParse(type, value.Replace("_", ""), ignoreCase: true, out object? parsed))
        {
            bindingContext.Result = ModelBindingResult.Success(parsed);
        }
        else
        {
            bindingContext.ModelState.TryAddModelError(bindingContext.ModelName, $"Invalid value '{value}'");
        }
        return Task.CompletedTask;
    }

    internal sealed class Provider : IModelBinderProvider
    {
        public IModelBinder? GetBinder(ModelBinderProviderContext context)
        {
            return context.Metadata.UnderlyingOrModelType.IsEnum ? new SnakeCaseEnumModelBinder() : null;
        }
    }
}
