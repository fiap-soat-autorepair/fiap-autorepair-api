using Asp.Versioning.Builder;
using Fiap.Workshop.Application.Commons;
using Fiap.Workshop.Application.Interfaces.Services;
using Fiap.Workshop.Application.Interfaces.UseCases;
using Fiap.Workshop.Application.UseCases.ServiceOrders.GetCustomerServiceOrder.Boundaries;
using Fiap.Workshop.Application.UseCases.ServiceOrders.GetCustomerServiceOrders.Boundaries;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace Fiap.Workshop.Api.Endpoints.Me;

public static class MeEndpoints
{
    public static void MapMeEndpoints(this IEndpointRouteBuilder app, ApiVersionSet apiVersion)
    {
        var group = app.MapGroup("api/v1/me")
            .WithApiVersionSet(apiVersion)
            .WithTags("Me");

        group.MapGet("service-orders",
            async (
                [FromServices] IGetCustomerServiceOrdersUseCase useCase,
                [FromServices] ICurrentUserService currentUser,
                CancellationToken cancellationToken
            ) =>
            {
                var result = await useCase.Handle(new GetCustomerServiceOrdersInput(Guid.NewGuid(), currentUser.CustomerId), cancellationToken);

                return Results.Ok(result);
            }
        )
        .WithSummary("Gets the authenticated customer's service orders.")
        .WithDescription("Requires a customer token (issued by the CPF sign-in function). Returns every service order of the customer in the token, in any status, newest first, without internal staff data. Returns an empty array if the customer has none. An inactive customer gets 403.")
        .Produces<Output>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status401Unauthorized)
        .Produces(StatusCodes.Status403Forbidden)
        .RequireAuthorization("CustomerOnly");

        group.MapGet("service-orders/{serviceOrderId}",
            async (
                [Required][FromRoute] Guid serviceOrderId,
                [FromServices] IGetCustomerServiceOrderUseCase useCase,
                [FromServices] ICurrentUserService currentUser,
                CancellationToken cancellationToken
            ) =>
            {
                var result = await useCase.Handle(new GetCustomerServiceOrderInput(Guid.NewGuid(), currentUser.CustomerId, serviceOrderId), cancellationToken);
                if (!result.IsValid)
                    return Results.NotFound(result);

                return Results.Ok(result);
            }
        )
        .WithSummary("Gets one of the authenticated customer's service orders.")
        .WithDescription("Requires a customer token (issued by the CPF sign-in function). Returns the service order only if it belongs to the customer in the token; an order of another customer returns the same 404 as a missing one, so its existence is never leaked. An inactive customer gets 403.")
        .Produces<Output>(StatusCodes.Status200OK)
        .Produces<Output>(StatusCodes.Status404NotFound)
        .Produces(StatusCodes.Status401Unauthorized)
        .Produces(StatusCodes.Status403Forbidden)
        .RequireAuthorization("CustomerOnly");
    }
}
