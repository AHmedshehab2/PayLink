using System.Security.Claims;
using PayLink.API.Authentication;
using PayLink.Application.Billers;

namespace PayLink.API.Endpoints;

public static class BillerEndpoints
{
    public static IEndpointRouteBuilder MapBillerEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/billers").WithTags("Billers");

        group.MapGet("/", async (
            IGetActiveBillersHandler handler,
            CancellationToken cancellationToken) =>
        {
            var billers = await handler.HandleAsync(
                new GetActiveBillersQuery(), cancellationToken);
            return Results.Ok(billers);
        })
        .WithName("GetActiveBillers")
        .WithSummary("List active billers, their services, and required input fields.")
        .AllowAnonymous();

        group.MapPost("/", async (
            CreateBillerRequest request,
            ClaimsPrincipal user,
            ICreateBillerHandler handler,
            CancellationToken cancellationToken) =>
        {
            var biller = await handler.HandleAsync(
                new CreateBillerCommand(
                    user.GetRequiredUserId(),
                    request.Code,
                    request.Name,
                    request.Category,
                    request.AdapterType,
                    request.BaseUrl),
                cancellationToken);
            return Results.Created($"/api/billers/{biller.Id}", biller);
        })
        .WithName("CreateBiller")
        .WithSummary("Add a new biller to the catalog (Admin only).")
        .RequireAuthorization("AdminOnly");

        group.MapPost("/{billerId:guid}/services", async (
            Guid billerId,
            AddBillerServiceRequest request,
            ClaimsPrincipal user,
            IAddBillerServiceHandler handler,
            CancellationToken cancellationToken) =>
        {
            var service = await handler.HandleAsync(
                new AddBillerServiceCommand(
                    user.GetRequiredUserId(),
                    billerId,
                    request.Code,
                    request.Name,
                    request.RequiredFieldsJson,
                    request.MinAmount,
                    request.MaxAmount,
                    request.FeeType,
                    request.FeeValue,
                    request.MinFee,
                    request.TierThreshold,
                    request.TierFeeAboveThreshold),
                cancellationToken);
            return Results.Created($"/api/billers/{billerId}/services/{service.Id}", service);
        })
        .WithName("AddBillerService")
        .WithSummary("Add a billable service under an existing biller (Admin only).")
        .RequireAuthorization("AdminOnly");

        group.MapPost("/{billerId:guid}/disable", async (
            Guid billerId,
            ClaimsPrincipal user,
            ISetBillerStatusHandler handler,
            CancellationToken cancellationToken) =>
        {
            var biller = await handler.HandleAsync(
                new SetBillerStatusCommand(user.GetRequiredUserId(), billerId, false),
                cancellationToken);
            return Results.Ok(biller);
        })
        .WithName("DisableBiller")
        .WithSummary("Disable a biller in the catalog (Admin only).")
        .RequireAuthorization("AdminOnly");

        group.MapPost("/{billerId:guid}/activate", async (
            Guid billerId,
            ClaimsPrincipal user,
            ISetBillerStatusHandler handler,
            CancellationToken cancellationToken) =>
        {
            var biller = await handler.HandleAsync(
                new SetBillerStatusCommand(user.GetRequiredUserId(), billerId, true),
                cancellationToken);
            return Results.Ok(biller);
        })
        .WithName("ActivateBiller")
        .WithSummary("Activate a disabled biller in the catalog (Admin only).")
        .RequireAuthorization("AdminOnly");

        group.MapPost("/services/{serviceId:guid}/inquiry", async (
            Guid serviceId,
            BillInquiryRequest request,
            IBillInquiryHandler handler,
            CancellationToken cancellationToken) =>
        {
            var inquiry = await handler.HandleAsync(
                new BillInquiryQuery(serviceId, request.AccountIdentifier, request.BillAmount),
                cancellationToken);
            return Results.Ok(inquiry);
        })
        .WithName("BillInquiry")
        .WithSummary("Preview bill amount, service fee, promotion discount, and total before paying.")
        .RequireAuthorization("CustomerOrAgent");

        return app;
    }
}
