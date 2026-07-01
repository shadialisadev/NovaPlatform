using NovaPlatform.Domain.Common;

namespace NovaPlatform.Domain.Modules.Identity.Entities;

public class Tenant : BaseEntity
{
    public string Name { get; private set; }
    public string Subdomain { get; private set; }
    public bool IsActive { get; private set; }

    private readonly List<Companies.Entities.Company> _companies = new();
    public IReadOnlyCollection<Companies.Entities.Company> Companies => _companies.AsReadOnly();

    public Tenant(string name, string subdomain)
    {
        Name = name ?? throw new ArgumentNullException(nameof(name));
        Subdomain = subdomain ?? throw new ArgumentNullException(nameof(subdomain));
        IsActive = true;
    }

    public void AddCompany(Companies.Entities.Company company)
    {
        _companies.Add(company);
    }
}
