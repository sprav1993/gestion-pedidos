using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;

namespace OrdersApi.Security;

public record CustomerResource(int CustomerId);

public class CustomerAccessRequirement : IAuthorizationRequirement;

/// <summary>Concede acceso solo si el cliente solicitado es el del token.</summary>
public class CustomerAccessHandler : AuthorizationHandler<CustomerAccessRequirement, CustomerResource>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context, CustomerAccessRequirement requirement, CustomerResource resource)
    {
        if (context.User.GetCustomerId() == resource.CustomerId)
            context.Succeed(requirement);
        return Task.CompletedTask;
    }
}

public static class ClaimsExtensions
{
    public const string CustomerIdClaim = "customer_id";
    public const string RoleClaim = "role";

    public static int? GetCustomerId(this ClaimsPrincipal user) =>
        int.TryParse(user.FindFirstValue(CustomerIdClaim), NumberStyles.None, CultureInfo.InvariantCulture, out var id)
            ? id
            : null;
}
