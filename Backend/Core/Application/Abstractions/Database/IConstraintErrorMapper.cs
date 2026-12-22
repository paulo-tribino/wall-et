using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Application.Abstractions.Database;

public interface IConstraintErrorMapper
{
    Error? Map(DbUpdateException exception);
}
