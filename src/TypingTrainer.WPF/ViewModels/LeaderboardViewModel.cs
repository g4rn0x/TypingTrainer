using System.Collections.ObjectModel;
using System.Windows.Input;
using Microsoft.Win32;
using TypingTrainer.BLL.Services;
using TypingTrainer.DAL.Repositories;
using TypingTrainer.Domain.Entities;
using TypingTrainer.Domain.Models;
using TypingTrainer.WPF.Common;

namespace TypingTrainer.WPF.ViewModels;

public class LeaderboardViewModel : ViewModelBase
{
    private readonly ITypingResultRepository _resultRepository;
    private readonly IExcelReportService _excelReportService;
    private User _currentUser = new() { UserId = 0, Username = "Гость" };
    private bool _isLoading;
    private string? _statusMessage;

    private List<UserLeaderboardEntry> _allEntries = new();
    private string _selectedModeFilter = "Слова";
    private string _selectedDifficultyFilter = "Начинающий";
    private string _selectedLanguageFilter = "ru-RU";

    public LeaderboardViewModel(
        ITypingResultRepository resultRepository,
        IExcelReportService excelReportService)
    {
        _resultRepository = resultRepository;
        _excelReportService = excelReportService;

        LeaderboardEntries = new ObservableCollection<UserLeaderboardEntry>();
        RefreshCommand = new AsyncRelayCommand(LoadLeaderboardAsync);
        ExportExcelCommand = new AsyncRelayCommand(ExportToExcelAsync, () => LeaderboardEntries.Count > 0);
        ViewProfileCommand = new RelayCommand(ExecuteViewProfile);
    }

    public event Action<int>? ViewUserProfileRequested;

    public ObservableCollection<UserLeaderboardEntry> LeaderboardEntries { get; }

    public User CurrentUser
    {
        get => _currentUser;
        set
        {
            if (SetProperty(ref _currentUser, value))
            {
                OnPropertyChanged(nameof(CurrentProfileTitle));
            }
        }
    }

    public string CurrentProfileTitle => $"Текущий профиль: {CurrentUser.Username}";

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
                ApplyFilters();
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
                ApplyFilters();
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
                ApplyFilters();
            }
        }
    }

    public bool HasEntries => LeaderboardEntries.Count > 0;

    public ICommand RefreshCommand { get; }
    public ICommand ExportExcelCommand { get; }
    public ICommand ViewProfileCommand { get; }

    private void ExecuteViewProfile(object? param)
    {
        if (param is UserLeaderboardEntry entry)
        {
            ViewUserProfileRequested?.Invoke(entry.UserId);
        }
        else if (param is int userId)
        {
            ViewUserProfileRequested?.Invoke(userId);
        }
    }

    public async Task LoadLeaderboardAsync()
    {
        IsLoading = true;
        StatusMessage = null;

        try
        {
            _allEntries = await _resultRepository.GetLeaderboardAsync();
            ApplyFilters();

            if (CurrentUser.UserId == 0)
            {
                StatusMessage = $"Вы просматриваете глобальную таблицу лидеров под гостевым профилем {CurrentUser.Username}.";
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Ошибка загрузки лидерборда: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    private void ApplyFilters()
    {
        var filtered = _allEntries.AsEnumerable();

        var targetCategory = SelectedModeFilter == "Текст" ? "Text" : "Words";
        filtered = filtered.Where(e => string.Equals(e.Category, targetCategory, StringComparison.OrdinalIgnoreCase));

        var targetDiff = SelectedDifficultyFilter switch
        {
            "Начинающий" => "Beginner",
            "Средний" => "Intermediate",
            "Профессионал" => "Advanced",
            _ => SelectedDifficultyFilter
        };
        filtered = filtered.Where(e => string.Equals(e.DifficultyLevel, targetDiff, StringComparison.OrdinalIgnoreCase));

        filtered = filtered.Where(e => string.Equals(e.LanguageCode, SelectedLanguageFilter, StringComparison.OrdinalIgnoreCase));

        LeaderboardEntries.Clear();
        int rank = 1;
        foreach (var entry in filtered.OrderByDescending(e => e.BestNetWpm).ThenByDescending(e => e.BestAccuracy))
        {
            entry.Rank = rank++;
            LeaderboardEntries.Add(entry);
        }

        OnPropertyChanged(nameof(HasEntries));
    }

    private async Task ExportToExcelAsync()
    {
        var sfd = new SaveFileDialog
        {
            Filter = "Excel Таблица (*.xlsx)|*.xlsx",
            FileName = $"Лидерборд_Тренажер_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx"
        };

        if (sfd.ShowDialog() == true)
        {
            try
            {
                IsLoading = true;
                await _excelReportService.ExportLeaderboardToExcelAsync(LeaderboardEntries, sfd.FileName);
                StatusMessage = $"Отчёт успешно экспортирован в файл: {sfd.FileName}";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Ошибка экспорта Excel: {ex.Message}";
            }
            finally
            {
                IsLoading = false;
            }
        }
    }
}
