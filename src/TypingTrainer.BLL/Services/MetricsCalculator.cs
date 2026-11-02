using TypingTrainer.Domain.Models;

namespace TypingTrainer.BLL.Services;

public interface IMetricsCalculator
{
    TypingMetricsSnapshot Calculate(int correctCount, int correctedErrorsCount, int uncorrectedErrorsCount, double elapsedSeconds, IReadOnlyList<double>? speedHistory = null);
}

public class MetricsCalculator : IMetricsCalculator
{
    private const double StandardCharsPerWord = 5.0;

    public TypingMetricsSnapshot Calculate(int correctCount, int correctedErrorsCount, int uncorrectedErrorsCount, double elapsedSeconds, IReadOnlyList<double>? speedHistory = null)
    {
        var totalTyped = correctCount + uncorrectedErrorsCount;

        if (elapsedSeconds <= 0.3 || (correctCount == 0 && correctedErrorsCount == 0 && uncorrectedErrorsCount == 0))
        {
            return new TypingMetricsSnapshot
            {
                GrossWpm = 0,
                NetWpm = 0,
                Cpm = 0,
                Accuracy = (correctedErrorsCount > 0 || uncorrectedErrorsCount > 0) ? 0 : 100,
                ErrorCount = uncorrectedErrorsCount + correctedErrorsCount,
                CorrectCount = correctCount,
                TotalTyped = totalTyped,
                ElapsedSeconds = Math.Max(0, elapsedSeconds),
                Consistency = 100
            };
        }

        var minutes = elapsedSeconds / 60.0;

        var grossWpm = (decimal)((totalTyped / StandardCharsPerWord) / minutes);
        var netWpm = (decimal)((correctCount / StandardCharsPerWord) / minutes);
        var cpm = (decimal)(correctCount / minutes);

        var penaltyUnits = (1.0 * correctedErrorsCount) + (3.0 * uncorrectedErrorsCount);
        var effectiveDenominator = correctCount + penaltyUnits;

        var accuracy = effectiveDenominator > 0
            ? Math.Clamp((decimal)((double)correctCount / effectiveDenominator * 100.0), 0m, 100m)
            : 0m;

        var consistency = CalculateConsistency(speedHistory);

        return new TypingMetricsSnapshot
        {
            GrossWpm = Math.Round(grossWpm, 2),
            NetWpm = Math.Round(netWpm, 2),
            Cpm = Math.Round(cpm, 2),
            Accuracy = Math.Round(accuracy, 2),
            ErrorCount = uncorrectedErrorsCount + correctedErrorsCount,
            CorrectCount = correctCount,
            TotalTyped = totalTyped,
            ElapsedSeconds = Math.Round(elapsedSeconds, 2),
            Consistency = Math.Round(consistency, 2)
        };
    }

    private static double CalculateConsistency(IReadOnlyList<double>? speedHistory)
    {
        if (speedHistory == null || speedHistory.Count < 3)
            return 100.0;

        var avg = speedHistory.Average();
        if (avg <= 0.01) return 100.0;

        var sumSquares = speedHistory.Sum(s => Math.Pow(s - avg, 2));
        var stdDev = Math.Sqrt(sumSquares / speedHistory.Count);

        var cv = stdDev / avg;
        var consistency = (1.0 - cv) * 100.0;
        return Math.Clamp(consistency, 0.0, 100.0);
    }
}
