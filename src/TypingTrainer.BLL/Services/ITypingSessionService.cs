using TypingTrainer.Domain.Entities;
using TypingTrainer.Domain.Enums;
using TypingTrainer.Domain.Models;

namespace TypingTrainer.BLL.Services;

public interface ITypingSessionService
{
    Dictionary? CurrentDictionary { get; }
    SessionState State { get; }
    int CurrentCharIndex { get; }
    int TotalSymbols { get; }
    int CorrectCharsCount { get; }
    int ErrorCount { get; }
    double ElapsedSeconds { get; }

    void InitializeSession(Dictionary dictionary);
    void StartSession();
    (bool isCorrect, bool isSessionCompleted, TypingMetricsSnapshot metrics) ProcessCharInput(char typedChar, int keyCode, int dwellMs = 50);
    bool HandleBackspace();
    bool HandleCtrlBackspace();
    TypingMetricsSnapshot GetCurrentMetrics();
    List<TextSegment> GetTextSegments();
    List<KeystrokeTelemetry> ExtractTelemetry();
    void Reset();
}
