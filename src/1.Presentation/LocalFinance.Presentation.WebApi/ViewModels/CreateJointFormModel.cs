namespace LocalFinance.Presentation.WebApi.ViewModels;

public sealed class CreateJointFormModel
{
    public string Name { get; set; } = string.Empty;

    public Guid Member1Id { get; set; }

    public Guid Member2Id { get; set; }

    public int Share1Percent { get; set; } = 50;

    public int Share2Percent { get; set; } = 50;
}
