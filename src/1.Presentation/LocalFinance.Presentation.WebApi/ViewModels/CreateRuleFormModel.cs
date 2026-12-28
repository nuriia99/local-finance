namespace LocalFinance.Presentation.WebApi.ViewModels;

public sealed class CreateRuleFormModel
{
    public Guid LedgerId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string MatchPattern { get; set; } = string.Empty;

    public Guid CategoryId { get; set; }

    public int Priority { get; set; }
}
