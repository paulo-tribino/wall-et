using Application.Abstractions.Database;
using Microsoft.EntityFrameworkCore.Storage;

namespace Persistence;

internal sealed partial class UnitOfWork
{
    private sealed class LockedTransaction : IUnitOfWorkTransaction
    {
        private readonly UnitOfWork _unitOfWork;
        private IDbContextTransaction? _transaction;
        private bool _committed;

        public LockedTransaction(UnitOfWork unitOfWork, IDbContextTransaction transaction)
        {
            _unitOfWork = unitOfWork;
            _transaction = transaction;
        }

        public async Task CommitAsync(CancellationToken cancellationToken)
        {
            if (_committed)
            {
                return;
            }

            var transaction = _transaction ?? throw new ObjectDisposedException(nameof(LockedTransaction));

            await _unitOfWork.CommitTransactionAsync(transaction, cancellationToken);

            _committed = true;

            Interlocked.Exchange(ref _transaction, null);

            await transaction.DisposeAsync();
        }

        public async ValueTask DisposeAsync()
        {
            var transaction = Interlocked.Exchange(ref _transaction, null);
            if (transaction is null || _committed)
            {
                return;
            }

            await _unitOfWork.RollbackTransactionAsync(transaction);
        }
    }
}
