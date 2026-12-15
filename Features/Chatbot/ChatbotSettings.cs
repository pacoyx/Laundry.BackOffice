public class ChatbotSettings
{
    // Switch maestro: aunque haya Provider/ApiKey configurados, si esto es false el bot
    // queda apagado (DisabledLlmClient se registra en su lugar).
    public bool Enabled { get; set; }

    public string Provider { get; set; } = string.Empty;

    public string ApiKey { get; set; } = string.Empty;

    public string Model { get; set; } = "claude-haiku-5-5";

    public int MaxTokens { get; set; } = 2048;

    // Nivel de razonamiento del modelo (low/medium/high). "low" basta para preguntas
    // frecuentes y consultas simples, y es el que menos tokens gasta.
    public string Effort { get; set; } = "low";
}
