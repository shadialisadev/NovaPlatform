using Microsoft.EntityFrameworkCore;
using NovaPlatform.Domain.Modules.Identity.Entities;
using NovaPlatform.Domain.Modules.Companies.Entities;
using NovaPlatform.Domain.Modules.Projects.Entities;
using NovaPlatform.Domain.Modules.Subcontractors.Entities;
using NovaPlatform.Domain.Modules.WorkOrders.Entities;
using NovaPlatform.Domain.Modules.Contracts.Entities;
using NovaPlatform.Domain.Modules.Finance.Entities;
using NovaPlatform.Domain.Modules.Notifications.Entities;
using NovaPlatform.Domain.Modules.Security.Entities;
using NovaPlatform.Domain.Modules.Settings.Entities;
using NovaPlatform.Domain.Modules.Localization.Entities;
using NovaPlatform.Domain.Modules.Audit.Entities;
using NovaPlatform.Domain.Modules.Documents.Entities;
using NovaPlatform.Domain.Modules.HR.Entities;
using NovaPlatform.Domain.Modules.Inventory.Entities;
using NovaPlatform.Domain.Modules.Equipment.Entities;
using NovaPlatform.Domain.Modules.Procurement.Entities;
using NovaPlatform.Domain.Modules.Clients.Entities;

namespace NovaPlatform.API.Data;

public class NovaDbContext : DbContext
{
    public NovaDbContext(DbContextOptions<NovaDbContext> options) : base(options) { }

    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<Company> Companies => Set<Company>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<Subcontractor> Subcontractors => Set<Subcontractor>();
    public DbSet<WorkOrder> WorkOrders => Set<WorkOrder>();
    public DbSet<Contract> Contracts => Set<Contract>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<LoginAttempt> LoginAttempts => Set<LoginAttempt>();
    public DbSet<Setting> Settings => Set<Setting>();
    public DbSet<LocalizedString> LocalizedStrings => Set<LocalizedString>();
    public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();
    public DbSet<Document> Documents => Set<Document>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();
    public DbSet<Equipment> Equipment => Set<Equipment>();
    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();
    public DbSet<PurchaseOrderItem> PurchaseOrderItems => Set<PurchaseOrderItem>();
    public DbSet<Client> Clients => Set<Client>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Tenant
        modelBuilder.Entity<Tenant>(e =>
        {
            e.HasKey(t => t.Id);
            e.Property(t => t.Name).HasMaxLength(200).IsRequired();
            e.Property(t => t.Subdomain).HasMaxLength(100).IsRequired();
        });

        // Company -> Tenant
        modelBuilder.Entity<Company>(e =>
        {
            e.HasKey(c => c.Id);
            e.Property(c => c.Name).HasMaxLength(200).IsRequired();
            e.HasOne(c => c.Tenant).WithMany(t => t.Companies).HasForeignKey(c => c.TenantId);
        });

        // User -> Tenant
        modelBuilder.Entity<User>(e =>
        {
            e.HasKey(u => u.Id);
            e.Property(u => u.Username).HasMaxLength(100).IsRequired();
            e.HasOne(u => u.Tenant).WithMany(t => t.Users).HasForeignKey(u => u.TenantId);
            e.HasMany(u => u.Roles).WithMany(r => r.Users);
        });

        // Role -> Permission
        modelBuilder.Entity<Role>(e =>
        {
            e.HasKey(r => r.Id);
            e.Property(r => r.Name).HasMaxLength(100).IsRequired();
            e.HasMany(r => r.Permissions).WithMany(p => p.Roles);
        });

        modelBuilder.Entity<Permission>(e =>
        {
            e.HasKey(p => p.Id);
            e.Property(p => p.Name).HasMaxLength(100).IsRequired();
        });

        // Project -> Company
        modelBuilder.Entity<Project>(e =>
        {
            e.HasKey(p => p.Id);
            e.Property(p => p.Name).HasMaxLength(300).IsRequired();
            e.HasOne(p => p.Company).WithMany(c => c.Projects).HasForeignKey(p => p.CompanyId);
        });

        // Subcontractor (no FK to Tenant to simplify)
        modelBuilder.Entity<Subcontractor>(e =>
        {
            e.HasKey(s => s.Id);
            e.Property(s => s.Name).HasMaxLength(200).IsRequired();
        });

        // WorkOrder -> Project, Subcontractor
        modelBuilder.Entity<WorkOrder>(e =>
        {
            e.HasKey(w => w.Id);
            e.Property(w => w.Title).HasMaxLength(300).IsRequired();
            e.HasOne(w => w.Project).WithMany().HasForeignKey(w => w.ProjectId);
            e.HasOne(w => w.Subcontractor).WithMany().HasForeignKey(w => w.SubcontractorId).IsRequired(false);
        });

        // Contract -> Project, Subcontractor
        modelBuilder.Entity<Contract>(e =>
        {
            e.HasKey(c => c.Id);
            e.Property(c => c.ContractNumber).HasMaxLength(100).IsRequired();
            e.HasOne(c => c.Project).WithMany().HasForeignKey(c => c.ProjectId);
            e.HasOne(c => c.Subcontractor).WithMany().HasForeignKey(c => c.SubcontractorId);
        });

        // Payment
        modelBuilder.Entity<Payment>(e =>
        {
            e.HasKey(p => p.Id);
            e.HasOne(p => p.Subcontractor).WithMany().HasForeignKey(p => p.SubcontractorId);
            e.HasOne(p => p.Contract).WithMany().HasForeignKey(p => p.ContractId).IsRequired(false);
        });

        // Notification
        modelBuilder.Entity<Notification>(e => e.HasKey(n => n.Id));

        // LoginAttempt
        modelBuilder.Entity<LoginAttempt>(e => e.HasKey(l => l.Id));

        // Setting
        modelBuilder.Entity<Setting>(e => e.HasKey(s => s.Id));

        // LocalizedString
        modelBuilder.Entity<LocalizedString>(e => e.HasKey(ls => ls.Id));

        // AuditEntry
        modelBuilder.Entity<AuditEntry>(e => e.HasKey(a => a.Id));

        // Document
        modelBuilder.Entity<Document>(e => e.HasKey(d => d.Id));

        // Employee
        modelBuilder.Entity<Employee>(e => e.HasKey(em => em.Id));

        // InventoryItem
        modelBuilder.Entity<InventoryItem>(e => e.HasKey(i => i.Id));

        // Equipment
        modelBuilder.Entity<Equipment>(e => e.HasKey(eq => eq.Id));

        // PurchaseOrder -> Project, InventoryItem
        modelBuilder.Entity<PurchaseOrder>(e =>
        {
            e.HasKey(po => po.Id);
            e.HasOne(po => po.Project).WithMany().HasForeignKey(po => po.ProjectId);
            e.HasMany(po => po.Items).WithOne(i => i.PurchaseOrder).HasForeignKey(i => i.PurchaseOrderId);
        });

        modelBuilder.Entity<PurchaseOrderItem>(e =>
        {
            e.HasKey(poi => poi.Id);
            e.HasOne(poi => poi.InventoryItem).WithMany().HasForeignKey(poi => poi.InventoryItemId);
        });

        // Client
        modelBuilder.Entity<Client>(e => e.HasKey(c => c.Id));
    }
}
