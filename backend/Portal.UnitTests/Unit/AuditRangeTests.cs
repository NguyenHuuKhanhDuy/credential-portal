using Portal.Application.Features.Audit.Queries.ListAuditLogs;
using Portal.Domain.Entities;
using Xunit;

namespace Portal.UnitTests.Unit;

public class AuditRangeTests
{
    [Fact]
    public void The_range_holds_its_first_instant_and_not_its_last()
    {
        var from = new DateTime(2026, 12, 11, 17, 0, 0, DateTimeKind.Utc);
        var to = from.AddDays(1);
        var entries = new[] { from.AddTicks(-1), from, to.AddTicks(-1), to }
            .Select(at => new AuditLog { At = at })
            .AsQueryable();

        var found = AuditQuery.Filter(entries, null, null, null, null, from, to).Select(a => a.At).ToList();

        Assert.Equal(new[] { from, to.AddTicks(-1) }, found);
    }
}
