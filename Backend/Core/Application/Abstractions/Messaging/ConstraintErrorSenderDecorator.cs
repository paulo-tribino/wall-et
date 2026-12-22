using Application.Abstractions.Database;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Application.Abstractions.Messaging;

internal sealed class ConstraintErrorSenderDecorator : ISender
{
    private readonly ISender _sender;
    private readonly IEnumerable<IConstraintErrorMapper> _mappers;

    public ConstraintErrorSenderDecorator(ISender sender, IEnumerable<IConstraintErrorMapper> mappers)
    {
        _sender = sender;
        _mappers = mappers;
    }

    public Task<Result<TResponse>> SendAsync<TResponse>(IQuery<TResponse> query, CancellationToken cancellationToken)
    {
        return _sender.SendAsync(query, cancellationToken);
    }

    public async Task<Result<TResponse>> SendAsync<TResponse>(ICommand<TResponse> command, CancellationToken cancellationToken)
    {
        try
        {
            return await _sender.SendAsync(command, cancellationToken);
        }
        catch (DbUpdateException exception)
        {
            var error = Map(exception);
            if (error is null)
            {
                throw;
            }

            return Result.Failure<TResponse>(error);
        }
    }

    public async Task<Result> SendAsync(ICommand command, CancellationToken cancellationToken)
    {
        try
        {
            return await _sender.SendAsync(command, cancellationToken);
        }
        catch (DbUpdateException exception)
        {
            var error = Map(exception);
            if (error is null)
            {
                throw;
            }

            return Result.Failure(error);
        }
    }

    private Error? Map(DbUpdateException exception)
    {
        return _mappers.Select(mapper => mapper.Map(exception)).FirstOrDefault(error => error is not null);
    }
}
