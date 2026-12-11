using System.Collections.Generic;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Tassi.Exceptions;
using Tassi.Http;

namespace Tassi.Services;

/// <summary>Shipping rates.</summary>
public sealed class Rates : AbstractService
{
    internal Rates(HttpTransport transport)
        : base(transport)
    {
    }

    /// <summary>
    /// Gets the rates of every delivery option: <c>{rates, weights, international}</c>. The <c>total_price</c> of
    /// each option is the amount to charge: it is held on the wallet at confirmation.
    /// </summary>
    /// <param name="parameters">
    /// <c>{pickup_point_id, destination: {country_code, ...}, package: {weight, dimensions?}}</c>,
    /// as a dictionary or an anonymous object.
    /// </param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <exception cref="InvalidParametersException">A required field is missing.</exception>
    public Task<JsonObject> GetAsync(object parameters, CancellationToken cancellationToken = default)
    {
        var element = Json.ToElement(parameters);

        var problems = new List<string>();
        if (Params.IsBlank(Params.Get(element, "pickup_point_id")))
        {
            problems.Add("The pickup point is required.");
        }

        if (Params.IsBlank(Params.Get(Params.Get(element, "destination"), "country_code")))
        {
            problems.Add("The destination country is required.");
        }

        if (!Params.IsPositive(Params.Get(Params.Get(element, "package"), "weight")))
        {
            problems.Add("The package weight must be greater than 0 kg.");
        }

        if (problems.Count > 0)
        {
            throw new InvalidParametersException(problems);
        }

        // Creates nothing: safe to retry without a key.
        return Transport.SendAsync("POST", "/rates", body: element, retryable: true, cancellationToken: cancellationToken);
    }

    /// <summary>Finds the rate of an <see cref="OptionType"/> in a <see cref="GetAsync"/> response, or null.</summary>
    public static JsonObject? Find(JsonObject response, string optionType)
    {
        if (response["rates"] is not JsonArray rates)
        {
            return null;
        }

        foreach (var rate in rates)
        {
            if (rate is JsonObject candidate && Params.Text(candidate["option_type"]) == optionType)
            {
                return candidate;
            }
        }

        return null;
    }
}
