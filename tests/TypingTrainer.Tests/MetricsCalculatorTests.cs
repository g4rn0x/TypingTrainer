using TypingTrainer.BLL.Services;

namespace TypingTrainer.Tests;

[TestClass]
public class MetricsCalculatorTests
{
    private readonly MetricsCalculator _calculator = new();

    [TestMethod]
    public void Calculate_ZeroTimeOrInput_ReturnsZeroMetricsAndHundredAccuracy()
    {
        var result = _calculator.Calculate(0, 0, 0, 0.0);

        Assert.AreEqual(0m, result.NetWpm);
        Assert.AreEqual(0m, result.GrossWpm);
        Assert.AreEqual(0m, result.Cpm);
        Assert.AreEqual(100m, result.Accuracy);
        Assert.AreEqual(0, result.ErrorCount);
        Assert.AreEqual(100.0, result.Consistency);
    }

    [TestMethod]
    public void Calculate_PerfectTyping_ComputesAccurateWpmAndAccuracy()
    {
        // 50 characters in 12 seconds = 10 words in 0.2 minutes = 50 WPM
        var result = _calculator.Calculate(correctCount: 50, correctedErrorsCount: 0, uncorrectedErrorsCount: 0, elapsedSeconds: 12.0);

        Assert.AreEqual(50m, result.NetWpm);
        Assert.AreEqual(50m, result.GrossWpm);
        Assert.AreEqual(250m, result.Cpm);
        Assert.AreEqual(100m, result.Accuracy);
        Assert.AreEqual(0, result.ErrorCount);
    }

    [TestMethod]
    public void Calculate_WithErrors_AppliesPenaltyAccurately()
    {
        // 40 correct, 2 corrected errors, 1 uncorrected error in 15 seconds
        var result = _calculator.Calculate(correctCount: 40, correctedErrorsCount: 2, uncorrectedErrorsCount: 1, elapsedSeconds: 15.0);

        Assert.AreEqual(3, result.ErrorCount);
        Assert.IsTrue(result.Accuracy < 100m);
        Assert.IsTrue(result.NetWpm > 0m);
    }

    [TestMethod]
    public void Calculate_Consistency_CalculatesCoefficientOfVariation()
    {
        // Stable speed produces high consistency
        var stableHistory = new List<double> { 60.0, 61.0, 59.5, 60.5, 60.0 };
        var resultStable = _calculator.Calculate(50, 0, 0, 10.0, stableHistory);

        // Volatile speed produces lower consistency
        var volatileHistory = new List<double> { 20.0, 95.0, 10.0, 120.0, 30.0 };
        var resultVolatile = _calculator.Calculate(50, 0, 0, 10.0, volatileHistory);

        Assert.IsTrue(resultStable.Consistency > 90.0);
        Assert.IsTrue(resultVolatile.Consistency < resultStable.Consistency);
    }
}
