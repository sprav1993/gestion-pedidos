using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderManagement.Api.Auth;
using OrderManagement.Application.Orders;

namespace OrderManagement.Api.Orders;

public record CreateOrderRequest(string? Reference, decimal Total);

public static class OrderEndpoints
{
    private const int MaxPageSize = 100;
    private const int MaxKeyLength = 100;

    public static void MapOrders(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/orders", CreateAsync).RequireAuthorization();
        app.MapGet("/api/customers/{customerId:int}/orders", ListAsync).RequireAuthorization();
    }

    private static async Task<IResult> CreateAsync(
        [FromHeader(Name = "Idempotency-Key")] string? key,
        CreateOrderRequest request,
        HttpContext http,
        OrderRegistrationService registration,
        CancellationToken ct)
    {
        // El cliente sale del token, nunca del cuerpo de la solicitud.
        if (http.User.GetCustomerId() is not { } customerId)
            return Results.Forbid();

        var errors = OrderValidator.Validate(request.Reference, request.Total);
        if (string.IsNullOrWhiteSpace(key) || key.Length > MaxKeyLength)
            errors["Idempotency-Key"] = ["El encabezado es obligatorio y admite hasta 100 caracteres."];
        if (errors.Count > 0)
            return Results.ValidationProblem(errors);

        var result = await registration.RegisterAsync(
            customerId, key!, request.Reference!, request.Total, ct);

        switch (result.Outcome)
        {
            case RegistrationOutcome.Created:
            case RegistrationOutcome.Replayed:
                if (result.Outcome == RegistrationOutcome.Replayed)
                    http.Response.Headers["Idempotency-Replayed"] = "true";
                return Results.Created($"/api/customers/{customerId}/orders", result.Order);

            case RegistrationOutcome.KeyReusedWithDifferentData:
                return Results.Problem(
                    statusCode: StatusCodes.Status422UnprocessableEntity,
                    title: "La clave de idempotencia ya se usó con otros datos.");

            default:
                return Results.Problem(
                    statusCode: StatusCodes.Status409Conflict,
                    title: "Ya existe un pedido con esa referencia.");
        }
    }

    private static async Task<IResult> ListAsync(
        int customerId,
        HttpContext http,
        IAuthorizationService authorization,
        OrderService orders,
        CancellationToken ct,
        int page = 1,
        int pageSize = 20)
    {
        // Autorización sobre el recurso, antes de tocar la base de datos.
        var access = await authorization.AuthorizeAsync(
            http.User, new CustomerResource(customerId), new CustomerAccessRequirement());
        if (!access.Succeeded)
            return Results.NotFound(); // 404 y no 403: no revela si el cliente existe.

        if (page is < 1 or > 10_000 || pageSize is < 1 or > MaxPageSize)
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["page"] = [$"page debe estar entre 1 y 10000, y pageSize entre 1 y {MaxPageSize}."]
            });

        return Results.Ok(await orders.ListAsync(customerId, page, pageSize, ct));
    }
}
