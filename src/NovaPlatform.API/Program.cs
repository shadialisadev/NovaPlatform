using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using NovaPlatform.API.Data;
using NovaPlatform.API.Data.Seed;
using NovaPlatform.API.Services;
using NovaPlatform.Domain.Modules.Projects.Entities;
using NovaPlatform.Domain.Modules.Subcontractors.Entities;
using NovaPlatform.Domain.Modules.WorkOrders.Entities;
using NovaPlatform.Domain.Modules.Contracts.Entities;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .WriteTo.Console()
    .CreateLogger();

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseSerilog();

// DbContext
builder.Services.AddDbContext<NovaDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// Services
builder.Services.AddScoped<AuthService>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<CurrentTenantService>();

// JWT
var jwtKey = builder.Configuration["Jwt:Key"] ?? "NovaPlatform-SuperSecretKey-2026-ChangeInProduction-32chars!";
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "NovaPlatform";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "NovaPlatform-Clients";

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true, ValidateAudience = true, ValidateLifetime = true, ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer, ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });
builder.Services.AddAuthorization();

var app = builder.Build();

// Apply migrations and seed
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<NovaDbContext>();
    await db.Database.MigrateAsync();
    await NovaSeedData.Initialize(db);
}

app.UseAuthentication();
app.UseAuthorization();

// ===== Health Check =====
app.MapGet("/health", () => Results.Ok(new { Status = "Healthy" }));

// ===== Auth =====
app.MapPost("/auth/login", async (LoginRequest request, AuthService authService) =>
{
    var token = await authService.LoginAsync(request.Username, request.Password);
    return token is not null ? Results.Ok(token) : Results.Unauthorized();
});

// ===== Multi‑Tenant Projects =====
app.MapPost("/projects", async (CreateProjectRequest req, NovaDbContext db, CurrentTenantService currentTenant) =>
{
    var tenantId = currentTenant.TenantId;
    var company = await db.Companies.FirstOrDefaultAsync(c => c.TenantId == tenantId);
    if (company is null) return Results.NotFound("No company found for current tenant");

    var project = new Project
    {
        Name = req.Name,
        Description = req.Description,
        StartDate = req.StartDate,
        EndDate = req.EndDate,
        CompanyId = company.Id
    };
    db.Projects.Add(project);
    await db.SaveChangesAsync();
    return Results.Created($"/projects/{project.Id}", project);
})
.RequireAuthorization();

app.MapGet("/projects", async (NovaDbContext db, CurrentTenantService currentTenant) =>
{
    var tenantId = currentTenant.TenantId;
    var projects = await db.Projects
        .Where(p => p.Company.TenantId == tenantId)
        .ToListAsync();
    return Results.Ok(projects);
})
.RequireAuthorization();

// ===== Multi‑Tenant Subcontractors =====
app.MapPost("/subcontractors", async (CreateSubcontractorRequest req, NovaDbContext db, CurrentTenantService currentTenant) =>
{
    var tenantId = currentTenant.TenantId;
    var sub = new Subcontractor
    {
        Name = req.Name,
        Phone = req.Phone,
        Email = req.Email,
        TenantId = tenantId
    };
    db.Subcontractors.Add(sub);
    await db.SaveChangesAsync();
    return Results.Created($"/subcontractors/{sub.Id}", sub);
})
.RequireAuthorization();

app.MapGet("/subcontractors", async (NovaDbContext db, CurrentTenantService currentTenant) =>
{
    var tenantId = currentTenant.TenantId;
    var subs = await db.Subcontractors
        .Where(s => s.TenantId == tenantId)
        .ToListAsync();
    return Results.Ok(subs);
})
.RequireAuthorization();

// ===== Multi‑Tenant WorkOrders =====
app.MapPost("/workorders", async (CreateWorkOrderRequest req, NovaDbContext db, CurrentTenantService currentTenant) =>
{
    var tenantId = currentTenant.TenantId;
    var project = await db.Projects
        .Where(p => p.Company.TenantId == tenantId && p.Id == req.ProjectId)
        .FirstOrDefaultAsync();
    if (project is null) return Results.NotFound("Project not found");

    var wo = new WorkOrder
    {
        Title = req.Title,
        Description = req.Description,
        StartDate = req.StartDate,
        EndDate = req.EndDate,
        ProjectId = req.ProjectId,
        SubcontractorId = req.SubcontractorId
    };
    db.WorkOrders.Add(wo);
    await db.SaveChangesAsync();
    return Results.Created($"/workorders/{wo.Id}", wo);
})
.RequireAuthorization();

app.MapGet("/workorders", async (NovaDbContext db, CurrentTenantService currentTenant) =>
{
    var tenantId = currentTenant.TenantId;
    var orders = await db.WorkOrders
        .Where(w => w.Project.Company.TenantId == tenantId)
        .ToListAsync();
    return Results.Ok(orders);
})
.RequireAuthorization();

// ===== Multi‑Tenant Contracts =====
app.MapPost("/contracts", async (CreateContractRequest req, NovaDbContext db, CurrentTenantService currentTenant) =>
{
    var tenantId = currentTenant.TenantId;
    var project = await db.Projects
        .Where(p => p.Company.TenantId == tenantId && p.Id == req.ProjectId)
        .FirstOrDefaultAsync();
    if (project is null) return Results.NotFound("Project not found");

    var sub = await db.Subcontractors
        .Where(s => s.TenantId == tenantId && s.Id == req.SubcontractorId)
        .FirstOrDefaultAsync();
    if (sub is null) return Results.NotFound("Subcontractor not found");

    var contract = new Contract
    {
        ContractNumber = req.ContractNumber,
        Amount = req.Amount,
        SignedDate = req.SignedDate,
        ProjectId = req.ProjectId,
        SubcontractorId = req.SubcontractorId
    };
    db.Contracts.Add(contract);
    await db.SaveChangesAsync();
    return Results.Created($"/contracts/{contract.Id}", contract);
})
.RequireAuthorization();

app.MapGet("/contracts", async (NovaDbContext db, CurrentTenantService currentTenant) =>
{
    var tenantId = currentTenant.TenantId;
    var contracts = await db.Contracts
        .Where(c => c.Project.Company.TenantId == tenantId)
        .ToListAsync();
    return Results.Ok(contracts);
})
.RequireAuthorization();

app.Run();

public record LoginRequest(string Username, string Password);
public record CreateProjectRequest(string Name, string? Description, DateTime StartDate, DateTime? EndDate);
public record CreateSubcontractorRequest(string Name, string? Phone, string? Email);
public record CreateWorkOrderRequest(string Title, string? Description, DateTime StartDate, DateTime? EndDate, Guid ProjectId, Guid? SubcontractorId);
public record CreateContractRequest(string ContractNumber, decimal Amount, DateTime SignedDate, Guid ProjectId, Guid SubcontractorId);
