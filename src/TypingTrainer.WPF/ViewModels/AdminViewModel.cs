using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using Microsoft.Win32;
using TypingTrainer.BLL.Services;
using TypingTrainer.DAL.Repositories;
using TypingTrainer.Domain.Entities;
using TypingTrainer.WPF.Common;

namespace TypingTrainer.WPF.ViewModels;

public class AdminViewModel : ViewModelBase
{
    private readonly IUserRepository _userRepository;
    private readonly IDictionaryRepository _dictionaryRepository;
    private readonly IExportImportService _exportImportService;

    private bool _isLoading;
    private string? _statusMessage;

    private string _newTitle = string.Empty;
    private string _newContent = string.Empty;
    private string _newLanguage = "ru-RU";
    private string _newDifficulty = "Beginner";
    private string _newCategory = "Words";

    public AdminViewModel(
        IUserRepository userRepository,
        IDictionaryRepository dictionaryRepository,
        IExportImportService exportImportService)
    {
        _userRepository = userRepository;
        _dictionaryRepository = dictionaryRepository;
        _exportImportService = exportImportService;

        Users = new ObservableCollection<User>();
        Dictionaries = new ObservableCollection<Dictionary>();

        RefreshCommand = new AsyncRelayCommand(LoadAllDataAsync);
        ToggleUserStatusCommand = new AsyncRelayCommand(ToggleUserStatusAsync);
        ToggleAdminRoleCommand = new AsyncRelayCommand(ToggleAdminRoleAsync);
        DeleteUserCommand = new AsyncRelayCommand(DeleteUserAsync);
        ViewProfileCommand = new RelayCommand(ExecuteViewProfile);
        AddDictionaryCommand = new AsyncRelayCommand(AddDictionaryAsync);
        ExportJsonCommand = new AsyncRelayCommand(ExportJsonAsync);
        ImportJsonCommand = new AsyncRelayCommand(ImportJsonAsync);
    }

    public event Action<User>? ViewUserProfileRequested;

    public ObservableCollection<User> Users { get; }
    public ObservableCollection<Dictionary> Dictionaries { get; }

    public bool IsLoading { get => _isLoading; set => SetProperty(ref _isLoading, value); }
    public string? StatusMessage { get => _statusMessage; set => SetProperty(ref _statusMessage, value); }

    public string NewTitle { get => _newTitle; set => SetProperty(ref _newTitle, value); }
    public string NewContent { get => _newContent; set => SetProperty(ref _newContent, value); }
    public string NewLanguage { get => _newLanguage; set => SetProperty(ref _newLanguage, value); }
    public string NewDifficulty { get => _newDifficulty; set => SetProperty(ref _newDifficulty, value); }
    public string NewCategory { get => _newCategory; set => SetProperty(ref _newCategory, value); }

    public ICommand RefreshCommand { get; }
    public ICommand ToggleUserStatusCommand { get; }
    public ICommand ToggleAdminRoleCommand { get; }
    public ICommand DeleteUserCommand { get; }
    public ICommand ViewProfileCommand { get; }
    public ICommand AddDictionaryCommand { get; }
    public ICommand ExportJsonCommand { get; }
    public ICommand ImportJsonCommand { get; }

    public async Task LoadAllDataAsync()
    {
        IsLoading = true;
        StatusMessage = null;

        try
        {
            var users = await _userRepository.GetAllUsersAsync();
            Users.Clear();
            foreach (var u in users) Users.Add(u);

            var dicts = await _dictionaryRepository.GetAllDictionariesAdminAsync();
            Dictionaries.Clear();
            foreach (var d in dicts) Dictionaries.Add(d);
        }
        catch (Exception ex)
        {
            StatusMessage = $"Ошибка при загрузке данных: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task ToggleUserStatusAsync(object? param)
    {
        if (param is not User user) return;

        if (string.Equals(user.Username, "admin", StringComparison.OrdinalIgnoreCase))
        {
            MessageBox.Show("Нельзя заблокировать главного системного администратора.", "Ограничение", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        try
        {
            var newStatus = !user.IsActive;
            await _userRepository.SetUserActiveStatusAsync(user.UserId, newStatus);
            user.IsActive = newStatus;
            await LoadAllDataAsync();
            var actionText = newStatus ? "разблокирован" : "заблокирован";
            StatusMessage = $"Пользователь «{user.Username}» успешно {actionText}.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Ошибка смены статуса: {ex.Message}";
        }
    }

    private async Task ToggleAdminRoleAsync(object? param)
    {
        if (param is not User user) return;

        if (string.Equals(user.Username, "admin", StringComparison.OrdinalIgnoreCase))
        {
            MessageBox.Show("Нельзя снять права у главного системного администратора.", "Ограничение", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        try
        {
            await _userRepository.ToggleUserAdminRoleAsync(user.UserId);
            await LoadAllDataAsync();
            StatusMessage = $"Права администратора для пользователя «{user.Username}» успешно изменены.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Ошибка смены роли: {ex.Message}";
        }
    }

    private void ExecuteViewProfile(object? param)
    {
        if (param is User user)
        {
            ViewUserProfileRequested?.Invoke(user);
        }
    }

    private async Task DeleteUserAsync(object? param)
    {
        if (param is not User user) return;

        if (string.Equals(user.Username, "admin", StringComparison.OrdinalIgnoreCase))
        {
            MessageBox.Show("Нельзя удалить главную системную учётную запись администратора.", "Ограничение", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var confirm = MessageBox.Show(
            $"Вы действительно хотите удалить пользователя «{user.Username}» ({user.Email})?\nВсе связанные результаты тестов и телеметрия будут безвозвратно удалены.",
            "Подтверждение удаления",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (confirm != MessageBoxResult.Yes) return;

        try
        {
            await _userRepository.DeleteUserAsync(user.UserId);
            await LoadAllDataAsync();
            StatusMessage = $"Пользователь «{user.Username}» успешно удален.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Ошибка удаления пользователя: {ex.Message}";
        }
    }

    private async Task AddDictionaryAsync()
    {
        if (string.IsNullOrWhiteSpace(NewTitle) || string.IsNullOrWhiteSpace(NewContent))
        {
            StatusMessage = "Укажите название и текст словаря.";
            return;
        }

        try
        {
            var dict = new Dictionary
            {
                Title = NewTitle.Trim(),
                TextContent = NewContent.Trim(),
                LanguageCode = NewLanguage,
                DifficultyLevel = NewDifficulty,
                Category = NewCategory,
                SymbolCount = NewContent.Trim().Length,
                IsActive = true
            };

            await _dictionaryRepository.AddDictionaryAsync(dict);
            NewTitle = string.Empty;
            NewContent = string.Empty;
            await LoadAllDataAsync();
            StatusMessage = "Новый словарь успешно сохранён в базу данных!";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Ошибка добавления словаря: {ex.Message}";
        }
    }

    private async Task ExportJsonAsync()
    {
        var sfd = new SaveFileDialog
        {
            Filter = "JSON Файлы (*.json)|*.json",
            FileName = $"Словари_Экспорт_{DateTime.Now:yyyyMMdd_HHmmss}.json"
        };

        if (sfd.ShowDialog() == true)
        {
            try
            {
                await _exportImportService.ExportDictionariesToJsonAsync(Dictionaries, sfd.FileName);
                StatusMessage = $"Словари успешно экспортированы в {sfd.FileName}";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Ошибка экспорта: {ex.Message}";
            }
        }
    }

    private async Task ImportJsonAsync()
    {
        var ofd = new OpenFileDialog
        {
            Filter = "JSON Файлы (*.json)|*.json"
        };

        if (ofd.ShowDialog() == true)
        {
            try
            {
                var imported = await _exportImportService.ImportDictionariesFromJsonAsync(ofd.FileName);
                int count = 0;
                foreach (var dict in imported)
                {
                    await _dictionaryRepository.AddDictionaryAsync(dict);
                    count++;
                }

                await LoadAllDataAsync();
                StatusMessage = $"Успешно импортировано {count} словарей из JSON!";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Ошибка импорта: {ex.Message}";
            }
        }
    }
}
