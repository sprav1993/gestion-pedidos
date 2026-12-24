using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdersApi.Data;
using OrdersApi.Security;

namespace OrdersApi.Orders;

public static class OrderEndpoints
{
    private const int MaxPageSize = 100;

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

        var errors = Validate(key, request);
        if (errors.Count > 0)
            return Results.ValidationProblem(errors);

        var result = await registration.RegisterAsync(
            customerId, key!, request.Reference!.Trim(), request.Total, ct);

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
        OrdersDbContext db,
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

        var orders = await db.Orders
            .AsNoTracking()
            .Where(o => o.CustomerId == customerId)
            .OrderByDescending(o => o.CreatedAt)
            .ThenByDescending(o => o.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize + 1) // Una fila extra indica si hay otra oágina.
            .Select(o => new OrderDto(o.Id, o.Reference, o.Total, o.Status, o.CreatedAt))
            .ToListAsync(ct);

        return Results.Ok(new OrderPage([.. orders.Take(pageSize)], orders.Count > pageSize));
    }

    private static Dictionary<string, string[]> Validate(string? key, CreateOrderRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(key) || key.Length > 100)
            errors["Idempotency-Key"] = ["El encabezado es obligatorio y admite hasta 100 caracteres."];
        if (string.IsNullOrWhiteSpace(request.Reference) || request.Reference.Trim().Length > 50)
            errors["reference"] = ["La referencia es obligatoria y admite hasta 50 caracteres."];
        if (request.Total is <= 0 or > 1_000_000 || decimal.Round(request.Total, 2) != request.Total)
            errors["total"] = ["El total debe ser mayor que 0, hasta 1 000 000 y con máximo dos decimales."];
        return errors;
    }
}
