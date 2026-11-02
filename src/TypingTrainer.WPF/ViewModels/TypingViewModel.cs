using System.Collections.ObjectModel;
using System.Windows.Input;
using System.Windows.Threading;
using TypingTrainer.BLL.Services;
using TypingTrainer.DAL.Repositories;
using TypingTrainer.Domain.Entities;
using TypingTrainer.Domain.Models;
using TypingTrainer.WPF.Common;

namespace TypingTrainer.WPF.ViewModels;

public class DifficultyItem
{
    public string Code { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public override string ToString() => DisplayName;
}

public class ModeItem
{
    public string Code { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public override string ToString() => DisplayName;
}

public class TypingViewModel : ViewModelBase
{
    private readonly ITypingSessionService _sessionService;
    private readonly IDictionaryRepository _dictionaryRepository;
    private readonly ITypingResultRepository _resultRepository;
    private readonly DispatcherTimer _uiTimer;

    private User _currentUser = new() { UserId = 0, Username = "Гость" };
    private Dictionary? _selectedDictionary;
    private string _selectedLanguage = "ru-RU";
    private ModeItem _selectedMode;
    private DifficultyItem _selectedDifficulty;

    private bool _isCompleted;
    private bool _isSaved;
    private string? _saveStatusMessage;

    private decimal _netWpm;
    private decimal _grossWpm;
    private decimal _cpm;
    private decimal _accuracy = 100;
    private int _errorCount;
    private double _elapsedSeconds;
    private double _consistency = 100;
    private double _progressPercent;

    public TypingViewModel(
        ITypingSessionService sessionService,
        IDictionaryRepository dictionaryRepository,
        ITypingResultRepository resultRepository)
    {
        _sessionService = sessionService;
        _dictionaryRepository = dictionaryRepository;
        _resultRepository = resultRepository;

        Dictionaries = new ObservableCollection<Dictionary>();
        Languages = new List<string> { "ru-RU", "en-US" };

        Modes = new List<ModeItem>
        {
            new() { Code = "Words", DisplayName = "Слова" },
            new() { Code = "Text", DisplayName = "Текст" }
        };
        _selectedMode = Modes[0];

        Difficulties = new List<DifficultyItem>
        {
            new() { Code = "Beginner", DisplayName = "Начинающий" },
            new() { Code = "Intermediate", DisplayName = "Средний" },
            new() { Code = "Advanced", DisplayName = "Эксперт" }
        };
        _selectedDifficulty = Difficulties[0];

        LoadDictionariesCommand = new AsyncRelayCommand(LoadDictionariesAsync);
        RestartCommand = new RelayCommand(RestartSession);
        SaveResultCommand = new AsyncRelayCommand(SaveResultAsync, () => IsCompleted && !IsSaved && _currentUser.UserId > 0);

        _uiTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(100)
        };
        _uiTimer.Tick += OnTimerTick;
    }

    public event Action? TextUpdated;

    public ObservableCollection<Dictionary> Dictionaries { get; }
    public List<string> Languages { get; }
    public List<ModeItem> Modes { get; }
    public List<DifficultyItem> Difficulties { get; }

    public ICommand LoadDictionariesCommand { get; }
    public ICommand RestartCommand { get; }
    public ICommand SaveResultCommand { get; }

    public User CurrentUser
    {
        get => _currentUser;
        set => SetProperty(ref _currentUser, value);
    }

    public string SelectedLanguage
    {
        get => _selectedLanguage;
        set
        {
            if (SetProperty(ref _selectedLanguage, value))
                _ = LoadDictionariesAsync();
        }
    }

    public ModeItem SelectedMode
    {
        get => _selectedMode;
        set
        {
            if (SetProperty(ref _selectedMode, value))
                _ = LoadDictionariesAsync();
        }
    }

    public DifficultyItem SelectedDifficulty
    {
        get => _selectedDifficulty;
        set
        {
            if (SetProperty(ref _selectedDifficulty, value))
                _ = LoadDictionariesAsync();
        }
    }

    public Dictionary? SelectedDictionary
    {
        get => _selectedDictionary;
        set
        {
            if (SetProperty(ref _selectedDictionary, value) && value != null)
            {
                RestartSession();
            }
        }
    }

    public bool IsCompleted
    {
        get => _isCompleted;
        set => SetProperty(ref _isCompleted, value);
    }

    public bool IsSaved
    {
        get => _isSaved;
        set => SetProperty(ref _isSaved, value);
    }

    public string? SaveStatusMessage
    {
        get => _saveStatusMessage;
        set => SetProperty(ref _saveStatusMessage, value);
    }

    public decimal NetWpm { get => _netWpm; set => SetProperty(ref _netWpm, value); }
    public decimal GrossWpm { get => _grossWpm; set => SetProperty(ref _grossWpm, value); }
    public decimal Cpm { get => _cpm; set => SetProperty(ref _cpm, value); }
    public decimal Accuracy { get => _accuracy; set => SetProperty(ref _accuracy, value); }
    public int ErrorCount { get => _errorCount; set => SetProperty(ref _errorCount, value); }
    public double ElapsedSeconds { get => _elapsedSeconds; set => SetProperty(ref _elapsedSeconds, value); }
    public double Consistency { get => _consistency; set => SetProperty(ref _consistency, value); }
    public double ProgressPercent { get => _progressPercent; set => SetProperty(ref _progressPercent, value); }

    public List<TextSegment> GetSegments() => _sessionService.GetTextSegments();

    public async Task InitializeAsync(User user)
    {
        CurrentUser = user;
        await LoadDictionariesAsync();
    }

    public async Task LoadDictionariesAsync()
    {
        var list = await _dictionaryRepository.GetActiveDictionariesAsync(
            SelectedLanguage,
            SelectedDifficulty?.Code,
            SelectedMode?.Code
        );

        Dictionaries.Clear();
        foreach (var dict in list)
        {
            Dictionaries.Add(dict);
        }

        if (Dictionaries.Count > 0)
        {
            SelectedDictionary = Dictionaries[0];
        }
    }

    public void RestartSession()
    {
        if (SelectedDictionary == null) return;

        _uiTimer.Stop();
        _sessionService.InitializeSession(SelectedDictionary);

        IsCompleted = false;
        IsSaved = false;
        SaveStatusMessage = null;

        UpdateMetricsDisplay(_sessionService.GetCurrentMetrics());
        TextUpdated?.Invoke();
    }

    public void HandleCharacterInput(char c, int keyCode)
    {
        if (IsCompleted || SelectedDictionary == null) return;

        if (!_uiTimer.IsEnabled)
            _uiTimer.Start();

        var (_, completed, metrics) = _sessionService.ProcessCharInput(c, keyCode);
        UpdateMetricsDisplay(metrics);
        TextUpdated?.Invoke();

        if (completed)
        {
            _uiTimer.Stop();
            IsCompleted = true;
            CommandManager.InvalidateRequerySuggested();
        }
    }

    public void HandleBackspace()
    {
        if (IsCompleted) return;
        if (_sessionService.HandleBackspace())
        {
            TextUpdated?.Invoke();
            UpdateMetricsDisplay(_sessionService.GetCurrentMetrics());
        }
    }

    public void HandleCtrlBackspace()
    {
        if (IsCompleted) return;
        if (_sessionService.HandleCtrlBackspace())
        {
            TextUpdated?.Invoke();
            UpdateMetricsDisplay(_sessionService.GetCurrentMetrics());
        }
    }

    private void OnTimerTick(object? sender, EventArgs e)
    {
        if (!IsCompleted)
        {
            UpdateMetricsDisplay(_sessionService.GetCurrentMetrics());
        }
    }

    private void UpdateMetricsDisplay(TypingMetricsSnapshot snapshot)
    {
        NetWpm = snapshot.NetWpm;
        GrossWpm = snapshot.GrossWpm;
        Cpm = snapshot.Cpm;
        Accuracy = snapshot.Accuracy;
        ErrorCount = snapshot.ErrorCount;
        ElapsedSeconds = snapshot.ElapsedSeconds;
        Consistency = snapshot.Consistency;
        ProgressPercent = snapshot.ProgressPercent;
    }

    private async Task SaveResultAsync()
    {
        if (SelectedDictionary == null || _currentUser.UserId == 0) return;

        try
        {
            var result = new TypingResult
            {
                UserId = _currentUser.UserId,
                DictionaryId = SelectedDictionary.DictionaryId,
                GrossWpm = GrossWpm,
                NetWpm = NetWpm,
                Cpm = Cpm,
                Accuracy = Accuracy,
                ErrorCount = ErrorCount,
                DurationSeconds = (decimal)Math.Max(0.5, ElapsedSeconds),
                CreatedAt = DateTime.UtcNow
            };

            var newResultId = await _resultRepository.SaveSessionResultAsync(result);

            var telemetry = _sessionService.ExtractTelemetry();
            if (telemetry.Count > 0)
            {
                await _resultRepository.SaveKeystrokeTelemetryBulkAsync(newResultId, telemetry);
            }

            IsSaved = true;
            SaveStatusMessage = "Результат и посимвольная телеметрия успешно зафиксированы в БД!";
        }
        catch (Exception ex)
        {
            SaveStatusMessage = $"Ошибка сохранения: {ex.Message}";
        }
    }
}
