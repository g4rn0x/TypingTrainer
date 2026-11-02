namespace TypingTrainer.Domain.Models;

public class KeystrokeEvent
{
    public int CharIndex { get; set; }
    public char ExpectedChar { get; set; }
    public char ActualChar { get; set; }
    public bool IsCorrect => ExpectedChar == ActualChar;
    public int DwellTimeMs { get; set; }
    public int FlightTimeMs { get; set; }
    public int KeyCode { get; set; }
    public int TimestampOffsetMs { get; set; }
}

