using Application.Abstractions.Database;
using Domain.Errors.Users;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Persistence.Constants;
using SharedKernel;

namespace Persistence.ConstraintErrorMappers;

internal sealed class UniqueConstraintErrorMapper : IConstraintErrorMapper
{
    public Error? Map(DbUpdateException exception)
    {
        if (exception.InnerException is not PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } postgresException)
        {
            return null;
        }

        return postgresException.ConstraintName switch
        {
            UserIndexes.Username => UserErrors.UsernameAlreadyInUse,
            UserIndexes.Email => UserErrors.EmailAlreadyInUse,
            _ => null
        };
    }
}
