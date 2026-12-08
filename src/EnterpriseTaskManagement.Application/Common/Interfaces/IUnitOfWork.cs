namespace EnterpriseTaskManagement.Application.Common.Interfaces;

/// <summary>
/// Commits a set of aggregate changes as one transaction. Implemented by the
/// Infrastructure DbContext; the Application layer only knows this contract.
/// </summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Starts a transaction that serializes the guarded reads made inside it.
    /// Use cases that must not race (for example removing the last active
    /// administrator) read through a locking query inside this scope and commit
    /// before the transaction is disposed.
    /// </summary>
    Task<IUnitOfWorkTransaction> BeginTransactionAsync(
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Handle for a unit-of-work transaction. Disposing without committing rolls the
/// transaction back, so a rejected use case never leaves partial changes.
/// </summary>
public interface IUnitOfWorkTransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken cancellationToken = default);
}
