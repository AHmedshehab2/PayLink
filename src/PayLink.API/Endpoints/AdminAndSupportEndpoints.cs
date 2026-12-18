using System.Security.Claims;
using PayLink.API.Authentication;
using PayLink.Application.Audit;
using PayLink.Application.Notifications;
using PayLink.Application.Payments;
using PayLink.Application.Reconciliation;
using PayLink.Application.SystemConfigs;
using PayLink.Domain.Entities;
using PayLink.Domain.Enums;

namespace PayLink.API.Endpoints;

public static class AdminAndSupportEndpoints
{
    public static IEndpointRouteBuilder MapAdminAndSupportEndpoints(this IEndpointRouteBuilder app)
    {
        var adminGroup = app.MapGroup("/api/admin").WithTags("Admin").RequireAuthorization("AdminOnly");

        adminGroup.MapGet("/configs", async (
            ISystemConfigService configService,
            CancellationToken cancellationToken) =>
        {
            var configs = await configService.GetAllAsync(cancellationToken);
            return Results.Ok(configs);
        })
        .WithName("GetSystemConfigs")
        .WithSummary("List configurable system fee and limit entries (Admin only).");

        adminGroup.MapPut("/configs/{configKey}", async (
            string configKey,
            UpdateSystemConfigRequest request,
            ClaimsPrincipal user,
            ISystemConfigService configService,
            IAuditLogRepository auditLogRepository,
            CancellationToken cancellationToken) =>
        {
            var adminId = user.GetRequiredUserId();
            await configService.SetValueAsync(configKey, request.ConfigValue, adminId, cancellationToken);

            await auditLogRepository.AddAsync(
                new AuditLog(
                    Guid.NewGuid(),
                    adminId,
                    AuditActorType.Admin,
                    "SYSTEM_CONFIG_UPDATED",
                    "SystemConfig",
                    configKey,
                    $"Updated config '{configKey}'."),
                cancellationToken);

            return Results.Ok(new { configKey, configValue = request.ConfigValue });
        })
        .WithName("UpdateSystemConfig")
        .WithSummary("Update a system configuration value without redeploying (Admin only).");

        adminGroup.MapGet("/reports/daily-totals", async (
            ClaimsPrincipal user,
            IGetDailyTotalsHandler handler,
            DateOnly? date = null,
            CancellationToken cancellationToken = default) =>
        {
            var targetDate = date ?? DateOnly.FromDateTime(DateTime.UtcNow);
            var report = await handler.HandleAsync(
                new GetDailyTotalsQuery(user.GetRequiredUserId(), targetDate),
                cancellationToken);
            return Results.Ok(report);
        })
        .WithName("GetDailyTotalsReport")
        .WithSummary("View daily payment totals, fees, commissions, and failures per biller (Admin only).");

        adminGroup.MapGet("/audit-logs", async (
            IAuditLogRepository auditLogRepository,
            int page = 1,
            int pageSize = 20,
            CancellationToken cancellationToken = default) =>
        {
            var logs = await auditLogRepository.GetRecentAsync(page, pageSize, cancellationToken);
            return Results.Ok(logs.Select(l => new
            {
                l.Id,
                l.ActorId,
                l.ActorType,
                l.Action,
                l.EntityType,
                l.EntityId,
                l.Reason,
                l.OccurredAt
            }));
        })
        .WithName("GetAuditLogs")
        .WithSummary("List recent audit log entries (Admin only).");

        app.MapGet("/api/support/reconciliation/discrepancies", async (
            ClaimsPrincipal user,
            IGetReconciliationDiscrepanciesHandler handler,
            DiscrepancyResolutionStatus? status = null,
            CancellationToken cancellationToken = default) =>
        {
            var discrepancies = await handler.HandleAsync(
                user.GetRequiredUserId(),
                status,
                cancellationToken);
            return Results.Ok(discrepancies);
        })
        .WithTags("Support")
        .WithName("GetReconciliationDiscrepancies")
        .WithSummary("Review settlement reconciliation discrepancies (Support/Admin).")
        .RequireAuthorization("SupportOrAdmin");

        app.MapGet("/api/notifications", async (
            ClaimsPrincipal user,
            IGetMyNotificationsHandler handler,
            int page = 1,
            int pageSize = 20,
            CancellationToken cancellationToken = default) =>
        {
            var notifications = await handler.HandleAsync(
                user.GetRequiredUserId(),
                page,
                pageSize,
                cancellationToken);
            return Results.Ok(notifications);
        })
        .WithTags("Notifications")
        .WithName("GetMyNotifications")
        .WithSummary("View notifications for the authenticated user.")
        .RequireAuthorization();

        return app;
    }
}
