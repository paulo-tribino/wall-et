using SharedKernel;

namespace Domain.Errors.Goals;

public static class GoalMovementErrors
{
    public static readonly Error InvalidType = new(
        "GoalMovement.InvalidType",
        "The goal movement type is invalid.");
}
