extern alias SchoolTests;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Vairas.Scheduling.Persistance;
using SchoolBusiness = Vairas.SchoolManagement.Business;
using SchoolDomain = Vairas.SchoolManagement.Domain;

namespace Vairas.LearningTracking.Tests;

public sealed partial class FiveServiceTests
{
    /// <summary>
    /// The coordination worker resumes every open operation, including the one a request is still carrying out.
    /// However the two interleave, the change must be applied once, both services must end Committed and
    /// Scheduling must not be left with a prepared transition.
    /// </summary>
    [Test]
    public async Task A_coordinated_change_resumed_concurrently_by_the_worker_is_applied_exactly_once()
    {
        Guid membership;
        await using (var db = env.OwnerDb())
        {
            membership = (
                await db.Set<SchoolDomain.SchoolMembership>()
                    .SingleAsync(x =>
                        x.SchoolId == school
                        && x.UserId == env.Administrator.UserId
                        && x.Role == SchoolDomain.SchoolRole.Administrator
                    )
            ).MembershipId;
        }

        var operation = Guid.NewGuid();
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/v1/schools/{school}/memberships/{membership}/permissions"
        );
        request.Headers.Authorization = new("Bearer", env.Administrator.Tokens.AccessToken);
        request.Headers.Add("Idempotency-Key", operation.ToString("D"));
        request.Content = JsonContent.Create(new { permission = "SchoolRuleOwner" });

        using var stop = new CancellationTokenSource();
        var failures = new System.Collections.Concurrent.ConcurrentBag<string>();
        // Four resumers hammer the same operation, exactly as the worker does, from before the row exists until it is finished.
        var resumers = Enumerable
            .Range(0, 4)
            .Select(_ =>
                Task.Run(async () =>
                {
                    while (!stop.IsCancellationRequested)
                    {
                        using var scope = env.Factory.Services.CreateScope();
                        try
                        {
                            await scope
                                .ServiceProvider.GetRequiredService<SchoolBusiness.ISchoolSchedulingService>()
                                .ResumeAsync(school, operation, default);
                        }
                        catch (SchoolBusiness.NotFoundException) { }
                        catch (SchoolBusiness.ServiceUnavailableException) { }
                        catch (Exception e)
                        {
                            failures.Add(e.GetType().Name + ": " + e.Message);
                        }
                    }
                })
            )
            .ToArray();
        using var response = await env.Client.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();
        await Task.Delay(300);
        stop.Cancel();
        await Task.WhenAll(resumers);

        Assert.That(response.IsSuccessStatusCode, Is.True, $"{(int)response.StatusCode} {body}");
        Assert.That(failures, Is.Empty);
        await using (var db = env.OwnerDb())
        {
            Assert.That(
                (
                    await db.Set<SchoolDomain.SchoolCoordination>()
                        .SingleAsync(x => x.SchoolId == school && x.OperationId == operation)
                ).State,
                Is.EqualTo("Committed")
            );
            Assert.That(
                await db.Set<SchoolDomain.MembershipPermissionGrant>()
                    .CountAsync(x => x.SchoolId == school && x.GrantedOperationId == operation),
                Is.EqualTo(1)
            );
            Assert.That(
                (
                    await db.Set<SchoolDomain.SchoolOperation>()
                        .SingleAsync(x => x.SchoolId == school && x.OperationId == operation)
                ).Status,
                Is.EqualTo(SchoolDomain.OperationStatus.Committed)
            );
        }
        await using var scheduling = new SchedulingDbContext(
            new DbContextOptionsBuilder<SchedulingDbContext>().UseScheduling(schedulingOwner).Options
        );
        Assert.That(
            (
                await scheduling.Set<Vairas.Scheduling.Domain.SchoolTransition>().SingleAsync(x => x.Id == operation)
            ).Status,
            Is.EqualTo("Committed")
        );
        Assert.That(
            (
                await scheduling.Set<Vairas.Scheduling.Domain.SchoolBarrier>().SingleAsync(x => x.SchoolId == school)
            ).PendingOperationId,
            Is.Null
        );
    }
}
