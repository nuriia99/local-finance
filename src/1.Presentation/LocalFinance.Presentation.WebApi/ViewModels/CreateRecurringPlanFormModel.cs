using LocalFinance.Domain.Recurring;

namespace LocalFinance.Presentation.WebApi.ViewModels;

public sealed class CreateRecurringPlanFormModel
{
    public Guid LedgerId { get; set; }

    public RecurringPlanKind Kind { get; set; } = RecurringPlanKind.Expense;

    public string Name { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public int DayOfMonth { get; set; } = 1;

    public DateOnly StartDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    public DateOnly NextDueDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    public Guid? FromAccountId { get; set; }

    public Guid? ToAccountId { get; set; }

    public Guid? CategoryId { get; set; }

    public bool IsJointContribution { get; set; }
}
