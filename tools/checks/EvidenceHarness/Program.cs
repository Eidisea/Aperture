// Final round P7 harness for Check-Evidence.ps1. Runs ONLY against a LocalDB connection string (refuses anything else).
//   actions <cs>  : creates a retention action for up to 60 customers (every rule, plus customers no rule matched) with the
//                   same evidence writer RetentionRepository and EmailRepository use, in one SaveChanges per batch.
//   stamp <cs>    : records a purchase today for E7 and E8 and runs the conversion stamp twice (it must be idempotent).
// PromotionEvidence is internal to Aperture.infrastructure, so it is reached by reflection; nothing in the product changes for the check.
using System.Reflection;
using Aperture.Domain.Entities;
using Aperture.Domain.Entities.Manager.ReportsAndAnalytics;
using Aperture.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

if (args.Length != 2 || !args[1].Contains("(localdb)", StringComparison.OrdinalIgnoreCase))
{
    Console.Error.WriteLine("usage: EvidenceHarness actions|stamp <LocalDB connection string>");
    return 2;
}
var options = new DbContextOptionsBuilder<TenantCrmDbContext>().UseSqlServer(args[1]).Options;
var pe = typeof(TenantCrmDbContext).Assembly.GetType("Aperture.Infrastructure.Repositories.PromotionEvidence", true)!;
MethodInfo M(string name) => pe.GetMethod(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)!;

await using var db = new TenantCrmDbContext(options);
if (args[0] == "actions")
{
    var picks = await db.CustomerRisk.AsNoTracking().Where(r => !db.Customers.Any(c => c.CustomerId == r.CustomerId && c.CustomerCode.StartsWith("E")))
        .OrderBy(r => r.MatchedRuleId == null).ThenBy(r => r.MatchedRuleId).ThenBy(r => r.CustomerId)
        .Select(r => new { r.CustomerId, r.MatchedRuleId, r.Reasons }).ToListAsync();
    var chosen = picks.GroupBy(p => p.MatchedRuleId).SelectMany(g => g.Take(g.Key == null ? 5 : 14)).ToList();
    var ids = chosen.Select(c => c.CustomerId).ToList();
    var load = (Task)M("LoadAsync").Invoke(null, new object?[] { db, ids, CancellationToken.None })!;
    await load;
    var batch = load.GetType().GetProperty("Result")!.GetValue(load)!;
    var settings = await db.TenantSettings.AsNoTracking().FirstAsync();
    var typeId = await db.RetentionActionTypes.Where(t => t.Code != ActionTypeCodes.EmailOffer).Select(t => t.ActionTypeId).FirstAsync();
    var user = await db.Users.Select(u => u.UserId).FirstAsync();
    var rows = 0;
    foreach (var c in chosen)
    {
        var action = new RetentionAction
        {
            CustomerId = c.CustomerId, ActionTypeId = typeId, InsightSource = "At-risk customers", RiskReasons = c.Reasons, Justification = "Evidence check action",
            AssignedToUserId = user, DueDate = DateTime.Today.AddDays(7), Status = RetentionStatus.Pending, CreatedByUserId = user,
            CreatedAt = DateTime.Now, TriggeredRuleId = c.MatchedRuleId
        };
        db.RetentionActions.Add(action);
        var ev = (System.Collections.IEnumerable)M("For").Invoke(null, new object[] { batch, c.CustomerId, action, settings })!;
        foreach (RetentionActionEvidence e in ev) { db.RetentionActionEvidence.Add(e); rows++; }
    }
    await db.SaveChangesAsync();
    Console.WriteLine($"actions|{chosen.Count}");
    Console.WriteLine($"evidenceRows|{rows}");
    return 0;
}
if (args[0] == "stamp")
{
    var today = DateTime.Today;
    var cat = await db.ProductCategories.Select(c => c.CategoryId).FirstAsync();
    var user = await db.Users.Select(u => u.UserId).FirstAsync();
    foreach (var code in new[] { "E7", "E8" })
    {
        var cid = await db.Customers.Where(c => c.CustomerCode == code).Select(c => c.CustomerId).FirstAsync();
        var no = code + "-T";
        await db.Database.ExecuteSqlInterpolatedAsync($@"INSERT dbo.Receipts (CustomerId, ReceiptNo, PurchaseDate, CreatedBy, PaymentMethod) VALUES ({cid}, {no}, {today}, {user}, N'Cash');
INSERT dbo.Purchases (ItemName, CategoryId, Quantity, Amount, IsVoided, ReceiptId) VALUES (N'Harness item', {cat}, 1, 3000, 0, SCOPE_IDENTITY());");
        for (var i = 0; i < 2; i++)
            await (Task)M("StampConversionAsync").Invoke(null, new object[] { db, cid, no, today })!;
    }
    Console.WriteLine("stamp|done");
    return 0;
}
Console.Error.WriteLine("unknown mode " + args[0]);
return 2;
