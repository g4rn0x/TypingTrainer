namespace TypingTrainer.Domain.Entities;

public class KeystrokeTelemetry
{
    public long TelemetryId { get; set; }
    public long ResultId { get; set; }
    public int CharIndex { get; set; }
    public string ExpectedChar { get; set; } = string.Empty;
    public string ActualChar { get; set; } = string.Empty;
    public bool IsCorrect { get; set; }
    public int DwellTimeMs { get; set; }
    public int FlightTimeMs { get; set; }
    public int KeyCode { get; set; }
    public int TimestampOffsetMs { get; set; }
}

