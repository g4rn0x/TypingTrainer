namespace TypingTrainer.Domain.Models;

public record SlidingWindowPoint(
    double SecondOffset,
    double Wpm,
    double Accuracy
);
