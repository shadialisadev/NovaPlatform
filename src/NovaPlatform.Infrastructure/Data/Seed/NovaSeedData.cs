using NovaPlatform.Domain.Modules.Identity.Entities;
using NovaPlatform.Domain.Modules.Companies.Entities;

namespace NovaPlatform.Infrastructure.Data.Seed;

public static class NovaSeedData
{
    public static async Task Initialize(NovaDbContext context)
    {
        if (context.Tenants.Any()) return;

        var tenant = new Tenant("Nova Sham", "novasham");
        context.Tenants.Add(tenant);
        await context.SaveChangesAsync();

        var company = new Company("Nova Sham Contracting", tenant.Id, "Sofia, Bulgaria", "+359-000-000");
        context.Companies.Add(company);
        await context.SaveChangesAsync();
    }
}
