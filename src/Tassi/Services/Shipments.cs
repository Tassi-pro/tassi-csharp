using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Tassi.Exceptions;
using Tassi.Http;

namespace Tassi.Services;

/// <summary>
/// Shipments. <see cref="CreateAsync"/> returns the delivery options; <see cref="ConfirmAsync"/> with the
/// <c>route.id</c> of the chosen option holds the funds.
/// Warning: in <c>delivery_options</c>, <c>cost</c> is the price WITHOUT the commission.
/// The amount held is the <c>total_price</c> from <see cref="Rates.GetAsync"/> for the same option.
/// </summary>
public sealed class Shipments : AbstractService
{
    internal Shipments(HttpTransport transport)
        : base(transport)
    {
    }

    /// <summary>Creates a shipment and returns its delivery options.</summary>
    /// <param name="parameters">
    /// <c>{pickup_point_id | pickup_point, customer_id | customer, package: {weight, items: [...]}}</c>,
    /// as a dictionary or an anonymous object.
    /// </param>
    /// <param name="international">True if destination and pickup are in different countries: an HS code is then required per item.</param>
    /// <param name="options">Idempotency key; a random one is generated when absent.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns><c>{shipment: {...}, delivery_options: [...]}</c>.</returns>
    /// <exception cref="InvalidParametersException">Parameters are missing or invalid; every problem is listed.</exception>
    public Task<JsonObject> CreateAsync(
        object parameters,
        bool international = false,
        RequestOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ValidateCreate(Json.ToElement(parameters), international);

        return Transport.SendAsync("POST", "/shipments", body: parameters, idempotencyKey: Key(options), cancellationToken: cancellationToken);
    }

    /// <summary>Chooses a delivery option and holds the funds.</summary>
    /// <param name="routeId">The <c>route.id</c> of the chosen delivery option.</param>
    /// <param name="options">Idempotency key; a random one is generated when absent.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns><c>{message, data: {package, confirmed_route, transport_requests}}</c>.</returns>
    public Task<JsonObject> ConfirmAsync(long routeId, RequestOptions? options = null, CancellationToken cancellationToken = default)
    {
        _ = Id(routeId);

        return Transport.SendAsync(
            "POST",
            "/shipments/confirm",
            body: new Dictionary<string, object?> { ["route_id"] = routeId },
            idempotencyKey: Key(options),
            cancellationToken: cancellationToken);
    }

    /// <summary>Cancels before the package departs. Held funds are released.</summary>
    /// <param name="id">The shipment id.</param>
    /// <param name="reason">Why the shipment is cancelled.</param>
    /// <param name="options">Idempotency key; a random one is generated when absent.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The API answer.</returns>
    public Task<JsonObject> CancelAsync(
        long id,
        string? reason = null,
        RequestOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Transport.SendAsync(
            "POST",
            $"/shipments/{Id(id)}/cancel",
            body: reason is null ? null : new Dictionary<string, object?> { ["reason"] = reason },
            idempotencyKey: Key(options),
            cancellationToken: cancellationToken);

    /// <summary>Gets a package.</summary>
    /// <param name="id">The package id.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns><c>{package: {...}}</c>.</returns>
    public Task<JsonObject> GetAsync(long id, CancellationToken cancellationToken = default) =>
        Transport.SendAsync("GET", $"/packages/{Id(id)}", cancellationToken: cancellationToken);

    /// <summary>Searches shipments.</summary>
    /// <param name="query">Free text, e.g. a tracking number.</param>
    /// <param name="page">Page number.</param>
    /// <param name="perPage">Page size.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns><c>{data: [...], pagination: {...}}</c>.</returns>
    public Task<JsonObject> SearchAsync(
        string? query = null,
        int? page = null,
        int? perPage = null,
        CancellationToken cancellationToken = default) =>
        Transport.SendAsync(
            "GET",
            "/shipments/search",
            Query(("q", query), ("page", page), ("per_page", perPage)),
            cancellationToken: cancellationToken);

    /// <summary>Finds a delivery option by its type in the <see cref="CreateAsync"/> response. Never charge its <c>cost</c>.</summary>
    /// <param name="createResponse">The response of <see cref="CreateAsync"/>.</param>
    /// <param name="optionType">One of <see cref="OptionType"/>.</param>
    /// <returns>The delivery option, or null.</returns>
    public static JsonObject? FindOption(JsonObject createResponse, string optionType)
    {
        if (createResponse["delivery_options"] is not JsonArray deliveryOptions)
        {
            return null;
        }

        foreach (var node in deliveryOptions)
        {
            if (node is JsonObject option && Params.Text(option["option_type"]) == optionType)
            {
                return option;
            }
        }

        return null;
    }

    private static void ValidateCreate(JsonElement parameters, bool international)
    {
        var problems = new List<string>();

        if (Params.Get(parameters, "pickup_point_id") is null && Params.Get(parameters, "pickup_point") is null)
        {
            problems.Add("The pickup point is required.");
        }

        // An existing customer (customer_id) or a new one (customer).
        if (Params.Get(parameters, "customer_id") is null)
        {
            AddCustomerProblems(Params.Get(parameters, "customer"), problems);
        }

        var package = Params.Get(parameters, "package");
        if (package is not { ValueKind: JsonValueKind.Object })
        {
            problems.Add("The package is required.");
        }
        else
        {
            AddPackageProblems(package.Value, international, problems);
        }

        if (problems.Count > 0)
        {
            throw new InvalidParametersException(problems);
        }
    }

    private static void AddCustomerProblems(JsonElement? customer, List<string> problems)
    {
        if (customer is not { ValueKind: JsonValueKind.Object })
        {
            problems.Add("The customer is required.");

            return;
        }

        var required = new (string Field, string Label)[]
        {
            ("firstname", "first name"),
            ("lastname", "last name"),
            ("email", "email"),
            ("phone_number", "phone number"),
            ("address", "address"),
        };

        foreach (var (field, label) in required)
        {
            if (Params.IsBlank(Params.Get(customer, field)))
            {
                var suffix = field == "address" ? ", even with GPS coordinates" : string.Empty;
                problems.Add($"Customer: {label} is required{suffix}.");
            }
        }
    }

    private static void AddPackageProblems(JsonElement package, bool international, List<string> problems)
    {
        if (!Params.IsPositive(Params.Get(package, "weight")))
        {
            problems.Add("The package weight must be greater than 0 kg.");
        }

        if (Params.Get(package, "currency") is { } currency
            && !string.Equals(currency.ToString(), Currency.Eur, System.StringComparison.OrdinalIgnoreCase))
        {
            problems.Add("Only the euro (EUR) is accepted.");
        }

        if (Params.Get(package, "items") is not { ValueKind: JsonValueKind.Array } items || items.GetArrayLength() == 0)
        {
            problems.Add("The package must contain at least one item.");

            return;
        }

        var position = 0;
        foreach (var item in items.EnumerateArray())
        {
            position++; // "Item 1", more natural than "Item 0"
            if (item.ValueKind != JsonValueKind.Object)
            {
                problems.Add($"Item {position}: invalid format.");
                continue;
            }

            if (Params.IsBlank(Params.Get(item, "description")))
            {
                problems.Add($"Item {position}: description is required.");
            }

            if (!Params.IsPositiveInteger(Params.Get(item, "quantity")))
            {
                problems.Add($"Item {position}: quantity must be an integer of at least 1.");
            }

            if (!Params.IsNonNegative(Params.Get(item, "unit_value")))
            {
                problems.Add($"Item {position}: unit value is required.");
            }

            if (international && Params.IsBlank(Params.Get(item, "hs_code")))
            {
                problems.Add($"Item {position}: HS code is required for an international shipment.");
            }
        }
    }
}
