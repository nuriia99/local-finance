namespace LocalFinance.Presentation.WebApi.ViewModels;

public sealed class ChangeSharesFormModel
{
    public Guid LedgerId { get; set; }

    public Guid Member1Id { get; set; }

    public Guid Member2Id { get; set; }

    public int Share1Percent { get; set; }

    public int Share2Percent { get; set; }

    public DateOnly EffectiveDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
}
