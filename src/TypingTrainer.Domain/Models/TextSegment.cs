namespace TypingTrainer.Domain.Models;

public enum SegmentType
{
    Correct,
    Error,
    Active,
    Remaining
}

public record TextSegment(string Text, SegmentType Type);

