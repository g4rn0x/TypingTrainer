namespace TypingTrainer.Domain.Models;

public class TypingMetricsSnapshot
{
    public decimal GrossWpm { get; set; }
    public decimal NetWpm { get; set; }
    public decimal Cpm { get; set; }
    public decimal Accuracy { get; set; }
    public int ErrorCount { get; set; }
    public int CorrectCount { get; set; }
    public int TotalTyped { get; set; }
    public double ElapsedSeconds { get; set; }
    public double Consistency { get; set; }
    public double ProgressPercent { get; set; }
}

