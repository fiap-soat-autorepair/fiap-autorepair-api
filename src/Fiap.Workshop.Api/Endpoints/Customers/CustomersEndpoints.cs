using Asp.Versioning.Builder;
using Fiap.Workshop.Api.Filters;
using Fiap.Workshop.Api.Mappers;
using Fiap.Workshop.Api.Requests.Customers;
using Fiap.Workshop.Application.Commons;
using Fiap.Workshop.Application.DTOs.Customer;
using Fiap.Workshop.Application.Interfaces.Services;
using Fiap.Workshop.Application.Interfaces.UseCases;
using Fiap.Workshop.Application.UseCases.Customers.DeleteCustomer.Boundaries;
using Fiap.Workshop.Application.UseCases.Customers.GetCustomer.Boundaries;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace Fiap.Workshop.Api.Endpoints.Customers;

public static class CustomersEndpoints
{
    public static void MapCustomersEndpoints(this IEndpointRouteBuilder app, ApiVersionSet apiVersion)
    {
        var group = app.MapGroup("api/v1/customers")
            .WithApiVersionSet(apiVersion)
            .WithTags("Customers");

        group.MapGet("",
            async (
                [FromServices] IGetCustomersUseCase getAllUseCase,
                CancellationToken cancellationToken
            ) =>
            {
                var result = await getAllUseCase.Handle(Guid.NewGuid(), cancellationToken);

                return Results.Ok(result);
            }
        )
        .WithSummary("Gets all customers.")
        .WithDescription("Returns all existing customers, an empty array if none exist.")
        .Produces<Output>(StatusCodes.Status200OK)
        .RequireAuthorization("AttendantOnly");

        group.MapGet("{customerId}",
            async (
                [Required][FromRoute] Guid customerId,
                [FromServices] IGetCustomerUseCase getByIdUseCase,
                CancellationToken cancellationToken
            ) =>
            {
                var result = await getByIdUseCase.Handle(new GetCustomerInput(Guid.NewGuid(), customerId), cancellationToken);
                if (!result.IsValid)
                    return Results.NotFound(result);

                return Results.Ok(result);
            }
        )
        .WithSummary("Gets a customer by id.")
        .WithDescription("Returns the customer that matches the given identifier.")
        .Produces<Output>(StatusCodes.Status200OK)
        .Produces<Output>(StatusCodes.Status404NotFound)
        .RequireAuthorization("AttendantOnly");

        group.MapPost("",
            async (
                [FromBody] CreateCustomerRequest request,
                [FromServices] ICreateCustomerUseCase createUseCase,
                CancellationToken cancellationToken
            ) =>
            {
                var result = await createUseCase.Handle(request.MapToInput(), cancellationToken);
                if (!result.IsValid)
                    return Results.BadRequest(result);

                return Results.Created($"/api/v1/customers/{result.GetResult<CustomerResponse>()?.Id}", result);
            }
        )
        .WithSummary("Creates a new customer.")
        .WithDescription("Creates a new customer record. Fails if the request data is invalid or a customer with the same document already exists.")
        .Produces<Output>(StatusCodes.Status201Created)
        .Produces<Output>(StatusCodes.Status400BadRequest)
        .RequireAuthorization("AttendantOnly")
        .WithValidation<CreateCustomerRequest>();

        group.MapPut("{customerId}",
            async (
                [Required][FromRoute] Guid customerId,
                [FromBody] UpdateCustomerRequest request,
                [FromServices] IUpdateCustomerUseCase useCase,
                CancellationToken cancellationToken
            ) =>
            {
                var result = await useCase.Handle(request.MapToInput(customerId), cancellationToken);
                if (!result.IsValid)
                    return Results.BadRequest(result);

                return Results.Ok(result);
            }
        )
        .WithSummary("Updates an existing customer.")
        .WithDescription("Updates name, email and phone of an existing customer. The document (CPF/CNPJ) cannot be changed. Fails if the customer does not exist or the new email/phone already belongs to another customer.")
        .Produces<Output>(StatusCodes.Status200OK)
        .Produces<Output>(StatusCodes.Status400BadRequest)
        .RequireAuthorization("AttendantOnly")
        .WithValidation<UpdateCustomerRequest>();

        group.MapPost("{customerId}/activation",
            async (
                [Required][FromRoute] Guid customerId,
                [FromBody] ActivateCustomerRequest request,
                [FromServices] IActivateCustomerUseCase useCase,
                [FromServices] ICurrentUserService currentUser,
                CancellationToken cancellationToken
            ) =>
            {
                var result = await useCase.Handle(request.MapToInput(customerId, currentUser.UserId), cancellationToken);
                if (!result.IsValid)
                    return Results.BadRequest(result);

                return Results.Ok(result);
            }
        )
        .WithSummary("Activates a customer.")
        .WithDescription("Reactivates an inactive customer, allowing them to sign in with their CPF again. Only this route changes the customer's status; the update route never does. Idempotent: activating an already active customer returns 200 with the message \"Customer already active\" and no changes. Fails if the customer does not exist.")
        .Produces<Output>(StatusCodes.Status200OK)
        .Produces<Output>(StatusCodes.Status400BadRequest)
        .RequireAuthorization("AttendantOnly")
        .WithValidation<ActivateCustomerRequest>();

        group.MapPost("{customerId}/deactivation",
            async (
                [Required][FromRoute] Guid customerId,
                [FromBody] DeactivateCustomerRequest request,
                [FromServices] IDeactivateCustomerUseCase useCase,
                [FromServices] ICurrentUserService currentUser,
                CancellationToken cancellationToken
            ) =>
            {
                var result = await useCase.Handle(request.MapToInput(customerId, currentUser.UserId), cancellationToken);
                if (!result.IsValid)
                    return Results.BadRequest(result);

                return Results.Ok(result);
            }
        )
        .WithSummary("Deactivates a customer.")
        .WithDescription("Deactivates a customer, blocking them from signing in with their CPF. The customer's record, vehicles and service orders are kept. Only this route changes the customer's status; the update route never does. Idempotent: deactivating an already inactive customer returns 200 with the message \"Customer already inactive\" and no changes. Fails if the customer does not exist.")
        .Produces<Output>(StatusCodes.Status200OK)
        .Produces<Output>(StatusCodes.Status400BadRequest)
        .RequireAuthorization("AttendantOnly")
        .WithValidation<DeactivateCustomerRequest>();

        group.MapDelete("{customerId}",
            async (
                [Required][FromRoute] Guid customerId,
                [FromServices] IDeleteCustomerUseCase useCase,
                CancellationToken cancellationToken
            ) =>
            {
                var result = await useCase.Handle(new DeleteCustomerInput(Guid.NewGuid(), customerId), cancellationToken);
                if (!result.IsValid)
                    return Results.BadRequest(result);

                return Results.NoContent();
            }
        )
        .WithSummary("Deletes an existing customer.")
        .WithDescription("Deletes an existing customer by id. Idempotent: returns No Content whether the customer existed or not. Fails if the customer has vehicles associated.")
        .Produces(StatusCodes.Status204NoContent)
        .Produces<Output>(StatusCodes.Status400BadRequest)
        .RequireAuthorization("AttendantOnly");
    }
}
