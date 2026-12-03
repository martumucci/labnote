using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection;

namespace Labnote.Api.Common.Mvc;

public static class ApiControllerExtensions
{
    /// <summary>
    /// Adds controllers with the JSON and validation conventions both APIs share.
    /// </summary>
    public static IMvcBuilder AddApiControllers(this IServiceCollection services)
    {
        // The OpenAPI document is generated from these options, so they must match the controllers' below.
        services.ConfigureHttpJsonOptions(options =>
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));

        return services
            .AddControllers(options =>
            {
                // Required fields are checked by the FluentValidation validators; without this, MVC would
                // reject a missing field first with its own, differently worded message.
                options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
            })
            .AddJsonOptions(options =>
            {
                // Enums travel as their names ("InProgress"), not as numbers.
                options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));

                // The JSON parser's own messages name internal types; answer malformed values generically.
                options.AllowInputFormatterExceptionMessages = false;
            });
    }
}
