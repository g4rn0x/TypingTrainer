using System.Collections.ObjectModel;
using System.Windows;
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
    private int _loadSequence;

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
            new() { Code = "Advanced", DisplayName = "Профессионал" }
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
            {
                OnPropertyChanged(nameof(IsRussianLanguage));
                OnPropertyChanged(nameof(IsEnglishLanguage));
                _ = LoadDictionariesAsync();
            }
        }
    }

    public ModeItem SelectedMode
    {
        get => _selectedMode;
        set
        {
            if (SetProperty(ref _selectedMode, value))
            {
                OnPropertyChanged(nameof(IsWordsMode));
                OnPropertyChanged(nameof(IsTextMode));
                _ = LoadDictionariesAsync();
            }
        }
    }

    public DifficultyItem SelectedDifficulty
    {
        get => _selectedDifficulty;
        set
        {
            if (SetProperty(ref _selectedDifficulty, value))
            {
                OnPropertyChanged(nameof(IsBeginnerDifficulty));
                OnPropertyChanged(nameof(IsIntermediateDifficulty));
                OnPropertyChanged(nameof(IsAdvancedDifficulty));
                _ = LoadDictionariesAsync();
            }
        }
    }

    public bool IsWordsMode
    {
        get => SelectedMode?.Code == "Words";
        set
        {
            if (value)
            {
                SelectedMode = Modes.FirstOrDefault(m => m.Code == "Words") ?? Modes[0];
            }
        }
    }

    public bool IsTextMode
    {
        get => SelectedMode?.Code == "Text";
        set
        {
            if (value)
            {
                SelectedMode = Modes.FirstOrDefault(m => m.Code == "Text") ?? Modes[1];
            }
        }
    }

    public bool IsRussianLanguage
    {
        get => SelectedLanguage == "ru-RU";
        set
        {
            if (value)
            {
                SelectedLanguage = "ru-RU";
            }
        }
    }

    public bool IsEnglishLanguage
    {
        get => SelectedLanguage == "en-US";
        set
        {
            if (value)
            {
                SelectedLanguage = "en-US";
            }
        }
    }

    public bool IsBeginnerDifficulty
    {
        get => SelectedDifficulty?.Code == "Beginner";
        set
        {
            if (value)
            {
                SelectedDifficulty = Difficulties.FirstOrDefault(d => d.Code == "Beginner") ?? Difficulties[0];
            }
        }
    }

    public bool IsIntermediateDifficulty
    {
        get => SelectedDifficulty?.Code == "Intermediate";
        set
        {
            if (value)
            {
                SelectedDifficulty = Difficulties.FirstOrDefault(d => d.Code == "Intermediate") ?? Difficulties[1];
            }
        }
    }

    public bool IsAdvancedDifficulty
    {
        get => SelectedDifficulty?.Code == "Advanced";
        set
        {
            if (value)
            {
                SelectedDifficulty = Difficulties.FirstOrDefault(d => d.Code == "Advanced") ?? Difficulties[2];
            }
        }
    }

    public Dictionary? SelectedDictionary
    {
        get => _selectedDictionary;
        set
        {
            _selectedDictionary = value;
            OnPropertyChanged();
            if (value != null)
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
        var currentSeq = Interlocked.Increment(ref _loadSequence);

        var list = await _dictionaryRepository.GetActiveDictionariesAsync(
            SelectedLanguage,
            SelectedDifficulty?.Code,
            SelectedMode?.Code
        );

        if (currentSeq != _loadSequence) return;

        void ApplyDictionaries()
        {
            Dictionaries.Clear();
            foreach (var dict in list)
            {
                Dictionaries.Add(dict);
            }

            if (Dictionaries.Count > 0)
            {
                SelectedDictionary = Dictionaries[0];
            }
            else
            {
                SelectedDictionary = CreateFallbackDictionary();
            }
        }

        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher != null && !dispatcher.CheckAccess())
        {
            dispatcher.Invoke(ApplyDictionaries);
        }
        else
        {
            ApplyDictionaries();
        }
    }

    private Dictionary CreateFallbackDictionary()
    {
        var isEn = SelectedLanguage == "en-US";
        var isWords = SelectedMode?.Code == "Words";

        string content;
        if (isEn)
        {
            content = isWords
                ? "time year people way day man thing woman life child world school state family student group country problem hand part place case week company system program question work government number night point home water room mother area money story fact month lot right study book eye job word business issue side kind head house service friend father power hour game line member law car city"
                : "The quick brown fox jumps over the lazy dog. Relational database management systems and precision keystroke telemetry ensure optimal software performance and biometric analysis across modern application architectures.";
        }
        else
        {
            content = isWords
                ? "время год человек путь день жизнь рука дело место конец лицо друг глаз дом слово работа голос место число случай сторона вид глава город вопрос сила стол ночь вода имя мама страна земля поле комната решение закон книга час образ форма ветер земля звук вечер часть тело"
                : "Реляционные базы данных и нормализация отношений обеспечивают целостность данных в корпоративных информационных системах. Высокая скорость и ритмичность слепой машинописи повышают продуктивность инженера при разработке программного обеспечения.";
        }

        return new Dictionary
        {
            DictionaryId = -1,
            Title = isWords ? (isEn ? "Word Training" : "Тренировка слов") : (isEn ? "Text Training" : "Тренировка текста"),
            TextContent = content,
            LanguageCode = SelectedLanguage,
            DifficultyLevel = SelectedDifficulty?.Code ?? "Beginner",
            Category = SelectedMode?.Code ?? "Words",
            SymbolCount = content.Length,
            IsActive = true
        };
    }

    public void RestartSession()
    {
        if (SelectedDictionary == null) return;

        void DoRestart()
        {
            _uiTimer.Stop();
            _sessionService.InitializeSession(SelectedDictionary);

            IsCompleted = false;
            IsSaved = false;
            SaveStatusMessage = null;

            UpdateMetricsDisplay(_sessionService.GetCurrentMetrics());
            TextUpdated?.Invoke();
        }

        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher != null && !dispatcher.CheckAccess())
        {
            dispatcher.Invoke(DoRestart);
        }
        else
        {
            DoRestart();
        }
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
            if (_currentUser.UserId > 0)
            {
                _ = SaveResultAsync();
            }
            else
            {
                SaveStatusMessage = "Гостевой сеанс: войдите в аккаунт для сохранения в статистике.";
            }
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
            SaveStatusMessage = "✓ Результат успешно зафиксирован в базе данных!";
        }
        catch (Exception ex)
        {
            SaveStatusMessage = $"Ошибка сохранения: {ex.Message}";
        }
    }
}
