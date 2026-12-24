using Domain.Enums;

namespace Domain.Extensions;

internal static class MovementTypeExtensions
{
    internal static MovementType Invert(this MovementType type)
    {
        if (type == MovementType.Inflow)
        {
            return MovementType.Outflow;
        }

        return MovementType.Inflow;
    }
}
