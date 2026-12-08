using System.Data;

using EnterpriseTaskManagement.Application.Common.Interfaces;
using EnterpriseTaskManagement.Domain.Common;
using EnterpriseTaskManagement.Domain.Entities.Departments;
using EnterpriseTaskManagement.Domain.Entities.Projects;
using EnterpriseTaskManagement.Domain.Entities.Tasks;
using EnterpriseTaskManagement.Domain.Entities.Users;
using EnterpriseTaskManagement.Domain.Events;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace EnterpriseTaskManagement.Infrastructure.Persistence;

/// <summary>
/// EF Core unit of work for the canonical aggregates. Mapping lives in
/// <c>Persistence/Configurations</c>; the Domain has no EF references.
/// </summary>
public sealed class ApplicationDbContext : DbContext, IUnitOfWork
{
    private readonly ICurrentUser? _currentUser;
    private readonly IDomainEventDispatcher? _domainEventDispatcher;

    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options,
        ICurrentUser? currentUser = null,
        IDomainEventDispatcher? domainEventDispatcher = null)
        : base(options)
    {
        _currentUser = currentUser;
        _domainEventDispatcher = domainEventDispatcher;
    }

    public DbSet<User> Users => Set<User>();

    public DbSet<Department> Departments => Set<Department>();

    public DbSet<Project> Projects => Set<Project>();

    public DbSet<TaskItem> Tasks => Set<TaskItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }

    /// <summary>
    /// Stamps audit values before writing and turns a hard delete into a soft
    /// delete. New rows get a non-null created-by value because the live schema
    /// requires it. After a successful commit the aggregates' domain events are
    /// drained and published — never dispatched from a failed save.
    /// </summary>
    public override int SaveChanges()
    {
        StampAuditValues(DateTimeOffset.UtcNow);
        int affectedRows = base.SaveChanges();
        DrainDomainEvents();
        return affectedRows;
    }

    /// <inheritdoc />
    public override async Task<int> SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        StampAuditValues(DateTimeOffset.UtcNow);
        int affectedRows = await base.SaveChangesAsync(cancellationToken);
        await DrainDomainEventsAsync(cancellationToken);
        return affectedRows;
    }

    /// <inheritdoc />
    public async Task<IUnitOfWorkTransaction> BeginTransactionAsync(
        CancellationToken cancellationToken = default)
    {
        // The guarded "active administrator" count uses explicit UPDLOCK +
        // HOLDLOCK hints, which keep their range/update locks until the
        // transaction ends. Read committed therefore gives us the serialization
        // we need without holding shared locks on every row a use case reads,
        // which would otherwise allow same-row concurrent requests to deadlock.
        IDbContextTransaction transaction = await Database.BeginTransactionAsync(
            IsolationLevel.ReadCommitted,
            cancellationToken);

        return new UnitOfWorkTransaction(transaction);
    }

    private sealed class UnitOfWorkTransaction : IUnitOfWorkTransaction
    {
        private readonly IDbContextTransaction _transaction;
        private bool _committed;

        public UnitOfWorkTransaction(IDbContextTransaction transaction) =>
            _transaction = transaction;

        public async Task CommitAsync(CancellationToken cancellationToken = default)
        {
            await _transaction.CommitAsync(cancellationToken);
            _committed = true;
        }

        public async ValueTask DisposeAsync()
        {
            if (!_committed)
            {
                await _transaction.RollbackAsync();
            }

            await _transaction.DisposeAsync();
        }
    }

    /// <summary>
    /// Applies the audit rules to every tracked auditable entry. Exposed to the
    /// test assembly so the rules can be verified without opening a database
    /// connection.
    /// </summary>
    internal void StampAuditValues(DateTimeOffset nowUtc)
    {
        foreach (var entry in ChangeTracker.Entries())
        {
            if (entry.Entity is not IAuditableEntity auditable)
            {
                continue;
            }

            switch (entry.State)
            {
                case EntityState.Added:
                    auditable.MarkCreated(nowUtc, ResolveAuditUser());
                    break;
                case EntityState.Modified:
                    auditable.MarkModified(nowUtc, ResolveAuditUser());
                    break;
                case EntityState.Deleted:
                    entry.State = EntityState.Modified;
                    auditable.MarkDeleted(nowUtc, ResolveAuditUser());
                    break;
            }
        }
    }

    /// <summary>
    /// Collects the domain events raised by every tracked aggregate root and
    /// hands them to the dispatcher in one batch. Events raised but left
    /// undrained (no dispatcher registered, e.g. in tests) are simply cleared so
    /// the aggregates never carry stale events into the next unit of work.
    /// </summary>
    internal IReadOnlyCollection<IDomainEvent> DrainAggregates()
    {
        var events = new List<IDomainEvent>();

        foreach (var entry in ChangeTracker.Entries())
        {
            IDomainEvent[] drained = entry.Entity switch
            {
                Domain.Common.AggregateRoot<Guid> root => root.DrainDomainEvents(),
                Domain.Common.AggregateRoot<long> root => root.DrainDomainEvents(),
                _ => [],
            };

            events.AddRange(drained);
        }

        return events;
    }

    private void DrainDomainEvents()
    {
        IReadOnlyCollection<IDomainEvent> events = DrainAggregates();

        if (_domainEventDispatcher is { } dispatcher)
        {
            dispatcher.DispatchAsync(events, default).GetAwaiter().GetResult();
        }
    }

    private async Task DrainDomainEventsAsync(CancellationToken cancellationToken)
    {
        IReadOnlyCollection<IDomainEvent> events = DrainAggregates();

        if (_domainEventDispatcher is { } dispatcher)
        {
            await dispatcher.DispatchAsync(events, cancellationToken);
        }
    }

    /// <summary>
    /// Prefers the authenticated caller's display name, then the stable public
    /// identifier. Only background work with no request context is attributed
    /// to <c>system</c>.
    /// </summary>
    private string ResolveAuditUser()
    {
        if (!string.IsNullOrWhiteSpace(_currentUser?.Name))
        {
            return _currentUser.Name;
        }

        if (_currentUser?.PublicId is { } publicId)
        {
            return publicId.ToString("N");
        }

        return "system";
    }
}
