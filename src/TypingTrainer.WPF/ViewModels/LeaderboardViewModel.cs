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

    public LeaderboardViewModel(
        ITypingResultRepository resultRepository,
        IExcelReportService excelReportService)
    {
        _resultRepository = resultRepository;
        _excelReportService = excelReportService;

        LeaderboardEntries = new ObservableCollection<UserLeaderboardEntry>();
        RefreshCommand = new AsyncRelayCommand(LoadLeaderboardAsync);
        ExportExcelCommand = new AsyncRelayCommand(ExportToExcelAsync, () => LeaderboardEntries.Count > 0);
    }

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

    public ICommand RefreshCommand { get; }
    public ICommand ExportExcelCommand { get; }

    public async Task LoadLeaderboardAsync()
    {
        IsLoading = true;
        StatusMessage = null;

        try
        {
            var entries = await _resultRepository.GetLeaderboardAsync();
            LeaderboardEntries.Clear();
            foreach (var entry in entries)
            {
                LeaderboardEntries.Add(entry);
            }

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
