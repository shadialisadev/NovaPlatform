using System.Security.Claims;

namespace NovaPlatform.API.Services;

public class CurrentTenantService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentTenantService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public Guid TenantId
    {
        get
        {
            var tenantClaim = _httpContextAccessor.HttpContext?.User?.FindFirst("tenant_id");
            if (tenantClaim is null || !Guid.TryParse(tenantClaim.Value, out var tenantId))
                throw new UnauthorizedAccessException("Tenant ID not found in token.");
            return tenantId;
        }
    }
}
