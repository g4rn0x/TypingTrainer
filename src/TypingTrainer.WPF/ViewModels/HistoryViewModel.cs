using System.Collections.ObjectModel;
using System.Windows.Input;
using TypingTrainer.DAL.Repositories;
using TypingTrainer.Domain.Entities;
using TypingTrainer.WPF.Common;

namespace TypingTrainer.WPF.ViewModels;

public class HistoryViewModel : ViewModelBase
{
    private readonly ITypingResultRepository _resultRepository;
    private User _currentUser = new() { UserId = 0, Username = "Гость" };
    private bool _isLoading;
    private string? _statusMessage;

    public HistoryViewModel(ITypingResultRepository resultRepository)
    {
        _resultRepository = resultRepository;
        HistoryEntries = new ObservableCollection<TypingResult>();
        RefreshCommand = new AsyncRelayCommand(LoadHistoryAsync);
    }

    public ObservableCollection<TypingResult> HistoryEntries { get; }

    public User CurrentUser
    {
        get => _currentUser;
        set
        {
            if (SetProperty(ref _currentUser, value))
            {
                _ = LoadHistoryAsync();
            }
        }
    }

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

    public async Task LoadHistoryAsync()
    {
        if (CurrentUser.UserId <= 0)
        {
            HistoryEntries.Clear();
            StatusMessage = "Для просмотра истории тренировок войдите под зарегистрированной учётной записью.";
            return;
        }

        IsLoading = true;
        StatusMessage = null;

        try
        {
            var results = await _resultRepository.GetUserHistoryAsync(CurrentUser.UserId, 50);
            HistoryEntries.Clear();
            foreach (var r in results)
            {
                HistoryEntries.Add(r);
            }

            if (HistoryEntries.Count == 0)
            {
                StatusMessage = "У вас пока нет сохраненных заездов. Пройдите тренировку!";
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Ошибка при загрузке истории: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }
}

