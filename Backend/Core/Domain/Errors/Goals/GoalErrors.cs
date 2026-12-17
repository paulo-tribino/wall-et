using SharedKernel;

namespace Domain.Errors.Goals;

public static class GoalErrors
{
    public static readonly Error InvalidName = new(
        "Goal.InvalidName",
        "The goal name exceeds the maximum length or is missing.");

    public static readonly Error InvalidDescription = new(
        "Goal.InvalidDescription",
        "The goal description exceeds the maximum length.");

    public static readonly Error InvalidTargetAmount = new(
        "Goal.InvalidTargetAmount",
        "The goal target amount must be positive.");
}
