using NovaPlatform.Domain.Common;
using NovaPlatform.Domain.Modules.Identity.Entities;

namespace NovaPlatform.Domain.Modules.Companies.Entities;

public class Company : BaseEntity
{
    public string Name { get; private set; }
    public string? Address { get; private set; }
    public string? Phone { get; private set; }
    public Guid TenantId { get; private set; }

    public Tenant? Tenant { get; private set; }

    public Company(string name, Guid tenantId) : this(name, tenantId, null, null) { }

    public Company(string name, Guid tenantId, string? address, string? phone)
    {
        Name = name ?? throw new ArgumentNullException(nameof(name));
        TenantId = tenantId;
        Address = address;
        Phone = phone;
    }

    public void UpdateDetails(string? address, string? phone)
    {
        Address = address;
        Phone = phone;
        SetUpdated();
    }
}
