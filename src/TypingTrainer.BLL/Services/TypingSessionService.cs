using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using TypingTrainer.Domain.Entities;
using TypingTrainer.Domain.Enums;
using TypingTrainer.Domain.Models;

namespace TypingTrainer.BLL.Services;

public class TypingSessionService : ITypingSessionService
{
    private readonly IMetricsCalculator _metricsCalculator;
    private readonly Stopwatch _stopwatch = new();
    private readonly ConcurrentQueue<KeystrokeTelemetry> _telemetryQueue = new();
    private readonly List<double> _speedSamples = new();

    private long _lastKeystrokeTimestampMs;
    private string _targetText = string.Empty;
    private CharState[] _charStates = Array.Empty<CharState>();
    private int _charIndex;
    private int _totalKeystrokes;
    private int _correctedErrorsCount;

    public TypingSessionService(IMetricsCalculator metricsCalculator)
    {
        _metricsCalculator = metricsCalculator;
    }

    public Dictionary? CurrentDictionary { get; private set; }
    public SessionState State { get; private set; } = SessionState.NotStarted;
    public int CurrentCharIndex => _charIndex;
    public int TotalSymbols => _targetText.Length;
    public int CorrectCharsCount => _charStates.Take(_charIndex).Count(s => s == CharState.Correct);
    public int ErrorCount => _charStates.Take(_charIndex).Count(s => s == CharState.Error);
    public int CorrectedErrorsCount => _correctedErrorsCount;
    public double ElapsedSeconds => _stopwatch.Elapsed.TotalSeconds;

    public void InitializeSession(Dictionary dictionary)
    {
        CurrentDictionary = dictionary;

        if (string.Equals(dictionary.Category, "Words", StringComparison.OrdinalIgnoreCase))
        {
            _targetText = GenerateRandomWordSequence(dictionary.TextContent, 30);
        }
        else
        {
            _targetText = NormalizeVerbatimText(dictionary.TextContent);
        }

        _charStates = new CharState[_targetText.Length];
        Reset();
    }

    private static string NormalizeVerbatimText(string? rawText)
    {
        if (string.IsNullOrWhiteSpace(rawText)) return string.Empty;
        return Regex.Replace(rawText.Trim(), @"[\r\n]+", " ");
    }

    private static string GenerateRandomWordSequence(string poolText, int count)
    {
        if (string.IsNullOrWhiteSpace(poolText)) return string.Empty;

        var pool = poolText.Split(new[] { ' ', '\r', '\n', '\t' }, StringSplitOptions.RemoveEmptyEntries);
        if (pool.Length == 0) return string.Empty;

        var selected = new List<string>(count);
        for (int i = 0; i < count; i++)
        {
            var idx = Random.Shared.Next(0, pool.Length);
            selected.Add(pool[idx]);
        }

        return string.Join(" ", selected);
    }

    public void StartSession()
    {
        if (State == SessionState.Running) return;
        _stopwatch.Restart();
        _lastKeystrokeTimestampMs = 0;
        State = SessionState.Running;
    }

    public (bool isCorrect, bool isSessionCompleted, TypingMetricsSnapshot metrics) ProcessCharInput(char typedChar, int keyCode, int dwellMs = 50)
    {
        if (State == SessionState.Finished || _charIndex >= _targetText.Length)
        {
            return (false, true, GetCurrentMetrics());
        }

        if (State == SessionState.NotStarted)
        {
            StartSession();
        }

        var currentOffsetMs = (int)_stopwatch.ElapsedMilliseconds;
        var flightTime = _lastKeystrokeTimestampMs == 0 ? 0 : (int)(currentOffsetMs - _lastKeystrokeTimestampMs);
        _lastKeystrokeTimestampMs = currentOffsetMs;

        var expectedChar = _targetText[_charIndex];
        var isCorrect = expectedChar == typedChar;

        _charStates[_charIndex] = isCorrect ? CharState.Correct : CharState.Error;
        _totalKeystrokes++;

        var telemetry = new KeystrokeTelemetry
        {
            CharIndex = _charIndex,
            ExpectedChar = expectedChar.ToString(),
            ActualChar = typedChar.ToString(),
            IsCorrect = isCorrect,
            DwellTimeMs = Math.Max(10, dwellMs),
            FlightTimeMs = Math.Max(0, flightTime),
            KeyCode = keyCode,
            TimestampOffsetMs = currentOffsetMs
        };
        _telemetryQueue.Enqueue(telemetry);

        _charIndex++;

        var elapsedSec = _stopwatch.Elapsed.TotalSeconds;
        if (elapsedSec > 0.5)
        {
            var instantNetWpm = (double)Math.Max(0m, (decimal)((CorrectCharsCount / 5.0) / (elapsedSec / 60.0)));
            _speedSamples.Add(instantNetWpm);
        }

        var completed = _charIndex >= _targetText.Length;
        if (completed)
        {
            _stopwatch.Stop();
            State = SessionState.Finished;
        }

        var snapshot = GetCurrentMetrics();
        return (isCorrect, completed, snapshot);
    }

    public bool HandleBackspace()
    {
        if (_charIndex <= 0 || State != SessionState.Running)
            return false;

        _charIndex--;
        if (_charStates[_charIndex] == CharState.Error)
        {
            _correctedErrorsCount++;
        }
        _charStates[_charIndex] = CharState.Untyped;
        _totalKeystrokes++;
        return true;
    }

    public bool HandleCtrlBackspace()
    {
        if (_charIndex <= 0 || State != SessionState.Running)
            return false;

        while (_charIndex > 0 && _targetText[_charIndex - 1] == ' ')
        {
            _charIndex--;
            if (_charStates[_charIndex] == CharState.Error)
            {
                _correctedErrorsCount++;
            }
            _charStates[_charIndex] = CharState.Untyped;
        }

        while (_charIndex > 0 && _targetText[_charIndex - 1] != ' ')
        {
            _charIndex--;
            if (_charStates[_charIndex] == CharState.Error)
            {
                _correctedErrorsCount++;
            }
            _charStates[_charIndex] = CharState.Untyped;
        }

        _totalKeystrokes++;
        return true;
    }

    public TypingMetricsSnapshot GetCurrentMetrics()
    {
        var elapsed = _stopwatch.Elapsed.TotalSeconds;
        var uncorrectedErrors = _charStates.Take(_charIndex).Count(s => s == CharState.Error);
        var snapshot = _metricsCalculator.Calculate(CorrectCharsCount, _correctedErrorsCount, uncorrectedErrors, elapsed, _speedSamples);

        snapshot.ProgressPercent = TotalSymbols > 0
            ? Math.Round((double)_charIndex / TotalSymbols * 100.0, 1)
            : 0;

        return snapshot;
    }

    public List<TextSegment> GetTextSegments()
    {
        var segments = new List<TextSegment>();
        if (string.IsNullOrEmpty(_targetText)) return segments;

        int i = 0;
        while (i < _charIndex)
        {
            var currentStatus = _charStates[i];
            var type = currentStatus == CharState.Correct ? SegmentType.Correct : SegmentType.Error;
            var sb = new StringBuilder();

            while (i < _charIndex && _charStates[i] == currentStatus)
            {
                sb.Append(_targetText[i]);
                i++;
            }
            segments.Add(new TextSegment(sb.ToString(), type));
        }

        if (_charIndex < _targetText.Length)
        {
            segments.Add(new TextSegment(_targetText[_charIndex].ToString(), SegmentType.Active));

            if (_charIndex + 1 < _targetText.Length)
            {
                segments.Add(new TextSegment(_targetText[(_charIndex + 1)..], SegmentType.Remaining));
            }
        }

        return segments;
    }

    public List<KeystrokeTelemetry> ExtractTelemetry()
    {
        return _telemetryQueue.ToList();
    }

    public void Reset()
    {
        _stopwatch.Reset();
        _telemetryQueue.Clear();
        _speedSamples.Clear();
        _charIndex = 0;
        _totalKeystrokes = 0;
        _correctedErrorsCount = 0;
        _lastKeystrokeTimestampMs = 0;
        if (_charStates.Length != _targetText.Length)
        {
            _charStates = new CharState[_targetText.Length];
        }
        Array.Clear(_charStates, 0, _charStates.Length);
        State = SessionState.NotStarted;
    }
}
