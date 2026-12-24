using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using OrderManagement.Infrastructure.Security;

namespace OrderManagement.Api.Auth;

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
    public static int? GetCustomerId(this ClaimsPrincipal user) =>
        int.TryParse(user.FindFirstValue(TokenClaims.CustomerId), NumberStyles.None, CultureInfo.InvariantCulture, out var id)
            ? id
            : null;
}
