using Tassi.Exceptions;

namespace Tassi.Tests;

public class ErrorTests
{
    [Fact]
    public void Reads_a_simple_message()
    {
        var e = ApiException.FromResponse(404, """{"message":"Shipment not found","errors":{}}""");

        Assert.IsType<NotFoundException>(e);
        Assert.Equal(new[] { "Shipment not found" }, e.Messages);
        Assert.Equal("Shipment not found", e.Message);
        Assert.Equal(404, e.StatusCode);
    }

    [Fact]
    public void Reads_a_list_of_messages_and_keeps_only_scalars()
    {
        var e = ApiException.FromResponse(422, """{"message":["Name missing",null,42,["nested"]]}""");

        Assert.IsType<UnprocessableEntityException>(e);
        Assert.Equal(new[] { "Name missing", "42" }, e.Messages);
        Assert.Equal("Name missing; 42", e.Message);
    }

    [Fact]
    public void Adds_the_error_details_which_carry_the_real_reason()
    {
        // Real sandbox answer for an international parcel without HS code.
        var e = ApiException.FromResponse(
            400,
            """
            {"message":"Package invalid","errors":{"base":["every item must carry an HS code for international shipments"],"weight":["must be positive"]},"model":"Package"}
            """);

        Assert.Equal(
            "Package invalid: every item must carry an HS code for international shipments; weight: must be positive",
            e.Message);
        Assert.Equal("Package", e.Model);
        Assert.Equal(2, e.Errors.Count);
    }

    [Fact]
    public void Handles_a_body_that_is_not_json()
    {
        var e = ApiException.FromResponse(502, "<html>Bad gateway</html>");

        Assert.IsType<ServerException>(e);
        Assert.Equal("HTTP error 502 returned by the Tassi API", e.Message);
        Assert.Equal("<html>Bad gateway</html>", e.ResponseBody);
        Assert.Empty(e.Messages);
    }

    [Fact]
    public void Handles_a_json_body_that_is_not_an_object()
    {
        var e = ApiException.FromResponse(500, "[1]");

        Assert.Equal("HTTP error 500 returned by the Tassi API", e.Message);
    }

    [Theory]
    [InlineData(400, false, typeof(InvalidRequestException))]
    [InlineData(401, false, typeof(AuthenticationException))]
    [InlineData(403, false, typeof(PermissionException))]
    [InlineData(404, false, typeof(NotFoundException))]
    [InlineData(409, false, typeof(ConflictException))]
    [InlineData(409, true, typeof(IdempotencyException))]
    [InlineData(422, false, typeof(UnprocessableEntityException))]
    [InlineData(429, false, typeof(RateLimitException))]
    [InlineData(500, false, typeof(ServerException))]
    [InlineData(503, false, typeof(ServerException))]
    [InlineData(418, false, typeof(ApiException))]
    public void Maps_a_status_to_its_class_like_the_php_library(int status, bool withKey, Type expected)
    {
        var e = ApiException.FromResponse(status, "{}", withKey);

        Assert.Equal(expected, e.GetType());
        Assert.IsAssignableFrom<ApiException>(e);
        Assert.IsAssignableFrom<TassiException>(e);
    }

    [Fact]
    public void An_idempotency_exception_is_a_temporary_conflict()
    {
        var e = ApiException.FromResponse(409, "{}", withIdempotencyKey: true);

        Assert.IsAssignableFrom<ConflictException>(e);
        Assert.True(e.IsTemporary);
        Assert.False(ApiException.FromResponse(409, "{}").IsTemporary);
        Assert.True(ApiException.FromResponse(429, "{}").IsTemporary);
        Assert.True(ApiException.FromResponse(503, "{}").IsTemporary);
        Assert.False(ApiException.FromResponse(404, "{}").IsTemporary);
    }

    [Fact]
    public void Invalid_parameters_hold_every_problem()
    {
        var e = new InvalidParametersException(new[] { "A.", "B." });

        Assert.Equal(new[] { "A.", "B." }, e.Problems);
        Assert.Equal("A. B.", e.Message);
        Assert.IsAssignableFrom<TassiException>(e);
    }

    [Fact]
    public void Network_and_signature_exceptions_belong_to_the_hierarchy()
    {
        Assert.IsAssignableFrom<TassiException>(new NetworkException("down"));
        Assert.IsAssignableFrom<TassiException>(new SignatureVerificationException("bad"));
        Assert.False(typeof(ApiException).IsAssignableFrom(typeof(NetworkException)));
    }
}
