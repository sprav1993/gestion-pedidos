using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderManagement.Api.Auth;
using OrderManagement.Application.Orders;
using OrderManagement.Domain.Orders;

namespace OrderManagement.Api.Orders;

public record CreateOrderRequest(string? Reference, decimal Total);

public record UpdateOrderRequest(string? Reference, decimal Total, uint Version);

public record CancelOrderRequest(uint Version);

public static class OrderEndpoints
{
    private const int MaxPageSize = 100;
    private const int MaxKeyLength = 100;

    public static void MapOrders(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/customers/{customerId:int}/orders", ListAsync).RequireAuthorization();

        // En estas rutas el cliente sale del token, nunca de la solicitud.
        var orders = app.MapGroup("/api/orders").RequireAuthorization();
        orders.MapPost("", CreateAsync);
        orders.MapGet("{id:int}", GetAsync);
        orders.MapPut("{id:int}", UpdateAsync);
        orders.MapPost("{id:int}/cancel", CancelAsync);
    }

    private static async Task<IResult> CreateAsync(
        [FromHeader(Name = "Idempotency-Key")] string? key,
        CreateOrderRequest request,
        HttpContext http,
        OrderRegistrationService registration,
        CancellationToken ct)
    {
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
                return Results.Created($"/api/orders/{result.Order!.Id}", result.Order);

            case RegistrationOutcome.KeyReusedWithDifferentData:
                return Results.Problem(
                    statusCode: StatusCodes.Status422UnprocessableEntity,
                    title: "La clave de idempotencia ya se usó con otros datos.");

            default:
                return DuplicateReference();
        }
    }

    private static async Task<IResult> ListAsync(
        int customerId,
        HttpContext http,
        IAuthorizationService authorization,
        OrderService orders,
        CancellationToken ct,
        string? status = null,
        string? reference = null,
        int page = 1,
        int pageSize = 20)
    {
        // Autorización sobre el recurso, antes de tocar la base de datos.
        var access = await authorization.AuthorizeAsync(
            http.User, new CustomerResource(customerId), new CustomerAccessRequirement());
        if (!access.Succeeded)
            return Results.NotFound(); // 404 y no 403: no revela si el cliente existe.

        var errors = new Dictionary<string, string[]>();
        if (page is < 1 or > 10_000 || pageSize is < 1 or > MaxPageSize)
            errors["page"] = [$"page debe estar entre 1 y 10000, y pageSize entre 1 y {MaxPageSize}."];
        if (!string.IsNullOrEmpty(status) && !OrderStatus.IsValid(status))
            errors["status"] = ["El estado debe ser Pending, Processed o Cancelled."];
        if (reference?.Length > Order.MaxReferenceLength)
            errors["reference"] = ["La búsqueda admite hasta 50 caracteres."];
        if (errors.Count > 0)
            return Results.ValidationProblem(errors);

        var filter = new OrderFilter(
            string.IsNullOrEmpty(status) ? null : status,
            string.IsNullOrWhiteSpace(reference) ? null : reference.Trim());
        return Results.Ok(await orders.ListAsync(customerId, filter, page, pageSize, ct));
    }

    private static async Task<IResult> GetAsync(int id, HttpContext http, OrderService orders, CancellationToken ct) =>
        http.User.GetCustomerId() is { } customerId && await orders.GetAsync(id, customerId, ct) is { } order
            ? Results.Ok(order)
            : Results.NotFound();

    private static async Task<IResult> UpdateAsync(
        int id, UpdateOrderRequest request, HttpContext http, OrderService orders, CancellationToken ct)
    {
        if (http.User.GetCustomerId() is not { } customerId)
            return Results.Forbid();

        var errors = OrderValidator.Validate(request.Reference, request.Total);
        if (errors.Count > 0)
            return Results.ValidationProblem(errors);

        return ToResponse(await orders.UpdateAsync(
            id, customerId, request.Reference!, request.Total, request.Version, ct));
    }

    private static async Task<IResult> CancelAsync(
        int id, CancelOrderRequest request, HttpContext http, OrderService orders, CancellationToken ct) =>
        http.User.GetCustomerId() is { } customerId
            ? ToResponse(await orders.CancelAsync(id, customerId, request.Version, ct))
            : Results.Forbid();

    private static IResult ToResponse(ChangeResult result) => result.Outcome switch
    {
        ChangeOutcome.Saved => Results.Ok(result.Order),
        ChangeOutcome.NotFound => Results.NotFound(),
        ChangeOutcome.DuplicateReference => DuplicateReference(),
        ChangeOutcome.NotPending => Conflict("not_pending", "El pedido ya no está pendiente."),
        _ => Conflict("version_conflict", "Otra persona cambió el pedido después de que lo abriste.")
    };

    private static IResult DuplicateReference() =>
        Conflict("duplicate_reference", "Ya existe un pedido con esa referencia.");

    /// <summary>El código permite que la pantalla distinga los tres motivos de un 409.</summary>
    private static IResult Conflict(string code, string title) =>
        Results.Problem(
            statusCode: StatusCodes.Status409Conflict,
            title: title,
            extensions: new Dictionary<string, object?> { ["code"] = code });
}
