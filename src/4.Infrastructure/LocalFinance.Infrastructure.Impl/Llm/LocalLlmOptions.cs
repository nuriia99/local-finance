namespace LocalFinance.Infrastructure.Impl.Llm;

public sealed class LocalLlmOptions
{
    public string Endpoint { get; set; } = "http://localhost:11434/v1/chat/completions";

    public string Model { get; set; } = string.Empty;
}
