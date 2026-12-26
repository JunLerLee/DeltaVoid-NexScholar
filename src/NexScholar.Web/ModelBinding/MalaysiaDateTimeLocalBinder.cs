using Microsoft.AspNetCore.Mvc.ModelBinding;
using NexScholar.Web.Models;

namespace NexScholar.Web.ModelBinding;

public sealed class MalaysiaDateTimeLocalBinder : IModelBinder
{
    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        var name = bindingContext.ModelName;
        var value = bindingContext.ValueProvider.GetValue(name);
        if (value == ValueProviderResult.None)
        {
            return Task.CompletedTask;
        }

        bindingContext.ModelState.SetModelValue(name, value);

        if (value.Values.Count == 1 && string.IsNullOrEmpty(value.FirstValue))
        {
            bindingContext.Result = ModelBindingResult.Success(null);
        }
        else if (value.Values.Count == 1 && MalaysiaEventTime.TryParseLocalInput(value.FirstValue, out var malaysiaTime))
        {
            bindingContext.Result = ModelBindingResult.Success(malaysiaTime);
        }
        else
        {
            bindingContext.ModelState.TryAddModelError(name,
                "Enter a complete date and time in MYT (UTC+8), for example 2027-01-20T09:00.");
            bindingContext.Result = ModelBindingResult.Failed();
        }

        return Task.CompletedTask;
    }
}
