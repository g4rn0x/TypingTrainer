using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using TypingTrainer.DAL.Repositories;
using TypingTrainer.Domain.Entities;
using TypingTrainer.WPF.Common;

namespace TypingTrainer.WPF.ViewModels;

public class ChartMarker
{
    public double X { get; set; }
    public double Y { get; set; }
    public string ValueText { get; set; } = string.Empty;
    public string TestNumberText { get; set; } = string.Empty;
    public string TooltipText { get; set; } = string.Empty;
}

public class ProfileViewModel : ViewModelBase
{
    private readonly ITypingResultRepository _resultRepository;
    private readonly IUserRepository _userRepository;
    private User _currentUser = new() { UserId = 0, Username = "Гость" };
    private bool _isLoading;
    private string? _statusMessage;
    private bool _isViewingSelf = true;

    private List<TypingResult> _allResults = new();
    private string _selectedModeFilter = "Слова";
    private string _selectedDifficultyFilter = "Начинающий";
    private string _selectedLanguageFilter = "ru-RU";

    private int _totalSessionsCount;
    private int _avgNetWpm;
    private int _avgCpm;
    private decimal _avgAccuracy;
    private int _bestNetWpm;
    private decimal _bestAccuracy;
    private string _registrationDate = "—";
    private string _roleDisplayName = "Гость";

    private PointCollection _speedLinePoints = new();
    private PointCollection _speedAreaPoints = new();
    private List<ChartMarker> _speedMarkers = new();

    private PointCollection _accuracyLinePoints = new();
    private PointCollection _accuracyAreaPoints = new();
    private List<ChartMarker> _accuracyMarkers = new();

    private string _speedMaxLabel = "120";
    private string _speedMid2Label = "80";
    private string _speedMid1Label = "40";
    private string _accMaxLabel = "100%";
    private string _accMid2Label = "90%";
    private string _accMid1Label = "80%";
    private string _accMinLabel = "70%";

    private bool _hasTrendData;

    public ProfileViewModel(ITypingResultRepository resultRepository, IUserRepository userRepository)
    {
        _resultRepository = resultRepository;
        _userRepository = userRepository;
        RecentSessions = new ObservableCollection<TypingResult>();
        RefreshCommand = new AsyncRelayCommand(LoadProfileDataAsync);
        DeleteAccountCommand = new AsyncRelayCommand(DeleteAccountAsync, () => CanDeleteAccount);
        GoBackCommand = new RelayCommand(() => GoBackRequested?.Invoke());
    }

    public event Action? AccountDeleted;
    public event Action? GoBackRequested;

    public ObservableCollection<TypingResult> RecentSessions { get; }

    public bool IsViewingSelf
    {
        get => _isViewingSelf;
        set
        {
            if (SetProperty(ref _isViewingSelf, value))
            {
                OnPropertyChanged(nameof(CanGoBack));
                OnPropertyChanged(nameof(ProfileTitle));
                OnPropertyChanged(nameof(CanDeleteAccount));
            }
        }
    }

    public bool CanGoBack => !IsViewingSelf;
    public string ProfileTitle => IsViewingSelf ? "Профиль" : $"Профиль пользователя: {Username}";

    public User CurrentUser
    {
        get => _currentUser;
        set
        {
            if (SetProperty(ref _currentUser, value))
            {
                OnPropertyChanged(nameof(Username));
                OnPropertyChanged(nameof(Email));
                OnPropertyChanged(nameof(ProfileTitle));
                OnPropertyChanged(nameof(CanDeleteAccount));
            }
        }
    }

    public string Username => CurrentUser.Username;
    public string Email => string.IsNullOrWhiteSpace(CurrentUser.Email) ? "Не указан" : CurrentUser.Email;
    public string RoleDisplayName => _roleDisplayName;
    public string RegistrationDate => _registrationDate;
    public bool CanDeleteAccount => IsViewingSelf && CurrentUser != null && CurrentUser.UserId > 0 && !CurrentUser.IsAdmin && !string.Equals(CurrentUser.Username, "admin", StringComparison.OrdinalIgnoreCase);

    public List<string> ModeFilterOptions { get; } = new() { "Слова", "Текст" };
    public List<string> DifficultyFilterOptions { get; } = new() { "Начинающий", "Средний", "Профессионал" };
    public List<string> LanguageFilterOptions { get; } = new() { "ru-RU", "en-US" };

    public string SelectedModeFilter
    {
        get => _selectedModeFilter;
        set
        {
            if (SetProperty(ref _selectedModeFilter, value))
            {
                ApplyFilterAndBuildCharts();
            }
        }
    }

    public string SelectedDifficultyFilter
    {
        get => _selectedDifficultyFilter;
        set
        {
            if (SetProperty(ref _selectedDifficultyFilter, value))
            {
                ApplyFilterAndBuildCharts();
            }
        }
    }

    public string SelectedLanguageFilter
    {
        get => _selectedLanguageFilter;
        set
        {
            if (SetProperty(ref _selectedLanguageFilter, value))
            {
                ApplyFilterAndBuildCharts();
            }
        }
    }

    public int TotalSessionsCount { get => _totalSessionsCount; private set => SetProperty(ref _totalSessionsCount, value); }
    public int AvgNetWpm { get => _avgNetWpm; private set => SetProperty(ref _avgNetWpm, value); }
    public int AvgCpm { get => _avgCpm; private set => SetProperty(ref _avgCpm, value); }
    public decimal AvgAccuracy { get => _avgAccuracy; private set => SetProperty(ref _avgAccuracy, value); }
    public int BestNetWpm { get => _bestNetWpm; private set => SetProperty(ref _bestNetWpm, value); }
    public decimal BestAccuracy { get => _bestAccuracy; private set => SetProperty(ref _bestAccuracy, value); }

    public PointCollection SpeedLinePoints { get => _speedLinePoints; private set => SetProperty(ref _speedLinePoints, value); }
    public PointCollection SpeedAreaPoints { get => _speedAreaPoints; private set => SetProperty(ref _speedAreaPoints, value); }
    public List<ChartMarker> SpeedMarkers { get => _speedMarkers; private set => SetProperty(ref _speedMarkers, value); }

    public PointCollection AccuracyLinePoints { get => _accuracyLinePoints; private set => SetProperty(ref _accuracyLinePoints, value); }
    public PointCollection AccuracyAreaPoints { get => _accuracyAreaPoints; private set => SetProperty(ref _accuracyAreaPoints, value); }
    public List<ChartMarker> AccuracyMarkers { get => _accuracyMarkers; private set => SetProperty(ref _accuracyMarkers, value); }

    public string SpeedMaxLabel { get => _speedMaxLabel; private set => SetProperty(ref _speedMaxLabel, value); }
    public string SpeedMid2Label { get => _speedMid2Label; private set => SetProperty(ref _speedMid2Label, value); }
    public string SpeedMid1Label { get => _speedMid1Label; private set => SetProperty(ref _speedMid1Label, value); }

    public string AccMaxLabel { get => _accMaxLabel; private set => SetProperty(ref _accMaxLabel, value); }
    public string AccMid2Label { get => _accMid2Label; private set => SetProperty(ref _accMid2Label, value); }
    public string AccMid1Label { get => _accMid1Label; private set => SetProperty(ref _accMid1Label, value); }
    public string AccMinLabel { get => _accMinLabel; private set => SetProperty(ref _accMinLabel, value); }

    public bool HasTrendData { get => _hasTrendData; private set => SetProperty(ref _hasTrendData, value); }

    public bool IsLoading
    {
        get => _isLoading;
        set => SetProperty(ref _isLoading, value);
    }

    public string? StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    public ICommand RefreshCommand { get; }
    public ICommand DeleteAccountCommand { get; }
    public ICommand GoBackCommand { get; }

    public async Task LoadUserProfileAsync(User user, bool isViewingSelf)
    {
        CurrentUser = user;
        IsViewingSelf = isViewingSelf;
        await LoadProfileDataAsync();
    }

    public async Task LoadProfileDataAsync()
    {
        if (CurrentUser.UserId <= 0)
        {
            _allResults.Clear();
            RecentSessions.Clear();
            HasTrendData = false;
            TotalSessionsCount = 0;
            AvgNetWpm = 0;
            AvgCpm = 0;
            AvgAccuracy = 0;
            BestNetWpm = 0;
            BestAccuracy = 0;
            _roleDisplayName = "Гость";
            _registrationDate = "Текущий сеанс";
            OnPropertyChanged(nameof(RoleDisplayName));
            OnPropertyChanged(nameof(RegistrationDate));
            StatusMessage = "Вы вошли как гость. Зарегистрируйтесь, чтобы сохранять личную историю и отслеживать динамику.";
            return;
        }

        IsLoading = true;
        StatusMessage = null;

        try
        {
            _roleDisplayName = CurrentUser.IsAdmin ? "Администратор" : "Пользователь";
            _registrationDate = CurrentUser.CreatedAt.ToLocalTime().ToString("dd.MM.yyyy HH:mm");
            OnPropertyChanged(nameof(RoleDisplayName));
            OnPropertyChanged(nameof(RegistrationDate));

            _allResults = await _resultRepository.GetUserHistoryAsync(CurrentUser.UserId, 100);
            ApplyFilterAndBuildCharts();
        }
        catch (Exception ex)
        {
            StatusMessage = $"Ошибка загрузки профиля: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    private void ApplyFilterAndBuildCharts()
    {
        RecentSessions.Clear();

        if (_allResults.Count == 0)
        {
            TotalSessionsCount = 0;
            AvgNetWpm = 0;
            AvgCpm = 0;
            AvgAccuracy = 0;
            BestNetWpm = 0;
            BestAccuracy = 0;
            HasTrendData = false;
            StatusMessage = "У пользователя пока нет сохраненных результатов.";
            return;
        }

        var filtered = _allResults.Where(r =>
            string.Equals(r.ModeDisplayName, SelectedModeFilter, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(r.DifficultyDisplayName, SelectedDifficultyFilter, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(r.LanguageCode, SelectedLanguageFilter, StringComparison.OrdinalIgnoreCase)
        ).ToList();

        foreach (var r in filtered)
        {
            RecentSessions.Add(r);
        }

        if (filtered.Count > 0)
        {
            TotalSessionsCount = filtered.Count;
            AvgNetWpm = (int)Math.Round(filtered.Average(r => (double)r.NetWpm));
            AvgCpm = (int)Math.Round(filtered.Average(r => (double)r.Cpm));
            AvgAccuracy = Math.Round(filtered.Average(r => r.Accuracy), 2);
            BestNetWpm = (int)Math.Round(filtered.Max(r => (double)r.NetWpm));
            BestAccuracy = Math.Round(filtered.Max(r => r.Accuracy), 2);
            StatusMessage = null;
            BuildCharts(filtered);
        }
        else
        {
            TotalSessionsCount = 0;
            AvgNetWpm = 0;
            AvgCpm = 0;
            AvgAccuracy = 0;
            BestNetWpm = 0;
            BestAccuracy = 0;
            HasTrendData = false;
            StatusMessage = "Нет результатов для выбранного режима и уровня сложности.";
        }
    }

    private async Task DeleteAccountAsync()
    {
        if (CurrentUser.UserId <= 0) return;

        if (CurrentUser.IsAdmin || string.Equals(CurrentUser.Username, "admin", StringComparison.OrdinalIgnoreCase))
        {
            MessageBox.Show("Удаление учетной записи администратора запрещено правилами безопасности системы.", "Отказ в доступе", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var confirm = MessageBox.Show(
            "Вы уверены, что хотите удалить свой аккаунт?\nВсе результаты ваших тестов, статистика и настройки будут безвозвратно удалены.",
            "Удаление аккаунта",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (confirm != MessageBoxResult.Yes) return;

        try
        {
            await _userRepository.DeleteUserAsync(CurrentUser.UserId);
            AccountDeleted?.Invoke();
        }
        catch (Exception ex)
        {
            StatusMessage = $"Ошибка удаления аккаунта: {ex.Message}";
        }
    }

    private void BuildCharts(List<TypingResult> rawResults)
    {
        var trendItems = rawResults.OrderBy(r => r.CreatedAt).TakeLast(15).ToList();
        if (trendItems.Count < 2)
        {
            HasTrendData = false;
            return;
        }

        const double chartWidth = 920;
        const double chartHeight = 280;
        const double padLeft = 55;
        const double padRight = 35;
        const double padTop = 25;
        const double padBottom = 45;

        var plotWidth = chartWidth - padLeft - padRight;
        var plotHeight = chartHeight - padTop - padBottom;
        var bottomY = chartHeight - padBottom;

        int n = trendItems.Count;

        var speeds = trendItems.Select(t => (double)t.NetWpm).ToList();
        var maxSpeed = Math.Max(40.0, Math.Ceiling(speeds.Max() * 1.15 / 10.0) * 10.0);
        const double minSpeed = 0.0;

        SpeedMaxLabel = $"{(int)maxSpeed}";
        SpeedMid2Label = $"{(int)Math.Round(minSpeed + (maxSpeed - minSpeed) * 2.0 / 3.0)}";
        SpeedMid1Label = $"{(int)Math.Round(minSpeed + (maxSpeed - minSpeed) * 1.0 / 3.0)}";

        var sPoints = new PointCollection();
        var sArea = new PointCollection();
        var sMarkers = new List<ChartMarker>();

        for (int i = 0; i < n; i++)
        {
            var x = padLeft + (i * plotWidth / (n - 1));
            var normY = (speeds[i] - minSpeed) / (maxSpeed - minSpeed);
            var y = bottomY - (normY * plotHeight);

            var pt = new Point(x, y);
            sPoints.Add(pt);

            sMarkers.Add(new ChartMarker
            {
                X = x,
                Y = y,
                ValueText = $"{(int)Math.Round(speeds[i])}",
                TestNumberText = $"#{i + 1}",
                TooltipText = $"Тест #{i + 1}: {(int)Math.Round(speeds[i])} WPM\n{trendItems[i].ModeDisplayName} | {trendItems[i].DifficultyDisplayName} ({trendItems[i].LanguageCode})\n{trendItems[i].CreatedAt.ToLocalTime():dd.MM HH:mm}"
            });
        }

        sArea.Add(new Point(padLeft, bottomY));
        foreach (var pt in sPoints)
        {
            sArea.Add(pt);
        }
        sArea.Add(new Point(padLeft + plotWidth, bottomY));

        SpeedLinePoints = sPoints;
        SpeedAreaPoints = sArea;
        SpeedMarkers = sMarkers;

        var accs = trendItems.Select(t => (double)t.Accuracy).ToList();
        var minAcc = Math.Max(0.0, Math.Floor(Math.Min(80.0, accs.Min() - 5.0) / 5.0) * 5.0);
        const double maxAcc = 100.0;

        AccMaxLabel = "100%";
        AccMid2Label = $"{(int)Math.Round(minAcc + (maxAcc - minAcc) * 2.0 / 3.0)}%";
        AccMid1Label = $"{(int)Math.Round(minAcc + (maxAcc - minAcc) * 1.0 / 3.0)}%";
        AccMinLabel = $"{(int)minAcc}%";

        var aPoints = new PointCollection();
        var aArea = new PointCollection();
        var aMarkers = new List<ChartMarker>();

        for (int i = 0; i < n; i++)
        {
            var x = padLeft + (i * plotWidth / (n - 1));
            var normY = (accs[i] - minAcc) / (maxAcc - minAcc);
            var y = bottomY - (normY * plotHeight);

            var pt = new Point(x, y);
            aPoints.Add(pt);

            aMarkers.Add(new ChartMarker
            {
                X = x,
                Y = y,
                ValueText = $"{accs[i]:0.0}%",
                TestNumberText = $"#{i + 1}",
                TooltipText = $"Тест #{i + 1}: {accs[i]:0.00}%\n{trendItems[i].ModeDisplayName} | {trendItems[i].DifficultyDisplayName} ({trendItems[i].LanguageCode})\n{trendItems[i].CreatedAt.ToLocalTime():dd.MM HH:mm}"
            });
        }

        aArea.Add(new Point(padLeft, bottomY));
        foreach (var pt in aPoints)
        {
            aArea.Add(pt);
        }
        aArea.Add(new Point(padLeft + plotWidth, bottomY));

        AccuracyLinePoints = aPoints;
        AccuracyAreaPoints = aArea;
        AccuracyMarkers = aMarkers;

        HasTrendData = true;
    }
}
