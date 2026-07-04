using NovaPlatform.Domain.Modules.Identity.Entities;
using NovaPlatform.Domain.Modules.Companies.Entities;
using Microsoft.EntityFrameworkCore;

namespace NovaPlatform.API.Data.Seed;

public static class NovaSeedData
{
    public static async Task Initialize(NovaDbContext context)
    {
        if (await context.Tenants.AnyAsync()) return;

        var tenant = new Tenant { Name = "Nova Sham", Subdomain = "novasham", IsActive = true };
        context.Tenants.Add(tenant);
        await context.SaveChangesAsync();

        var company = new Company { Name = "Nova Sham Contracting", TenantId = tenant.Id };
        context.Companies.Add(company);

        var adminRole = new Role { Name = "Admin" };
        context.Roles.Add(adminRole);

        var adminUser = new User
        {
            Username = "admin",
            Email = "admin@novasham.bg",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@123"),
            IsActive = true,
            TenantId = tenant.Id
        };
        adminUser.Roles.Add(adminRole);
        context.Users.Add(adminUser);

        await context.SaveChangesAsync();
    }
}
