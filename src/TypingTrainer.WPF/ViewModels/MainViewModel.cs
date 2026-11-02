using System.Windows;
using System.Windows.Input;
using TypingTrainer.Domain.Entities;
using TypingTrainer.WPF.Common;

namespace TypingTrainer.WPF.ViewModels;

public class MainViewModel : ViewModelBase
{
    private readonly LoginViewModel _loginViewModel;
    private readonly TypingViewModel _typingViewModel;
    private readonly LeaderboardViewModel _leaderboardViewModel;
    private readonly HistoryViewModel _historyViewModel;
    private readonly AdminViewModel _adminViewModel;

    private ViewModelBase _currentViewModel;
    private User _currentUser = new() { UserId = 0, Username = "Гость" };
    private string _currentLanguage = "ru";
    private string _currentTheme = "dark";

    public MainViewModel(
        LoginViewModel loginViewModel,
        TypingViewModel typingViewModel,
        LeaderboardViewModel leaderboardViewModel,
        HistoryViewModel historyViewModel,
        AdminViewModel adminViewModel)
    {
        _loginViewModel = loginViewModel;
        _typingViewModel = typingViewModel;
        _leaderboardViewModel = leaderboardViewModel;
        _historyViewModel = historyViewModel;
        _adminViewModel = adminViewModel;

        _currentViewModel = _loginViewModel;
        _loginViewModel.LoginSuccessful += OnLoginSuccessful;

        NavigateTrainCommand = new RelayCommand(async () =>
        {
            CurrentViewModel = _typingViewModel;
            await _typingViewModel.InitializeAsync(_currentUser);
        });

        NavigateLeaderboardCommand = new AsyncRelayCommand(async () =>
        {
            CurrentViewModel = _leaderboardViewModel;
            _leaderboardViewModel.CurrentUser = _currentUser;
            await _leaderboardViewModel.LoadLeaderboardAsync();
        });

        NavigateHistoryCommand = new AsyncRelayCommand(async () =>
        {
            CurrentViewModel = _historyViewModel;
            _historyViewModel.CurrentUser = _currentUser;
            await _historyViewModel.LoadHistoryAsync();
        });

        NavigateAdminCommand = new AsyncRelayCommand(async () =>
        {
            CurrentViewModel = _adminViewModel;
            await _adminViewModel.LoadAllDataAsync();
        }, () => IsAdmin);

        LogoutCommand = new RelayCommand(ExecuteLogout);
        SwitchLanguageCommand = new RelayCommand(ExecuteSwitchLanguage);
        ToggleThemeCommand = new RelayCommand(ExecuteToggleTheme);
    }

    public ViewModelBase CurrentViewModel
    {
        get => _currentViewModel;
        set => SetProperty(ref _currentViewModel, value);
    }

    public User CurrentUser
    {
        get => _currentUser;
        set
        {
            if (SetProperty(ref _currentUser, value))
            {
                OnPropertyChanged(nameof(IsAdmin));
                OnPropertyChanged(nameof(IsLoggedIn));
            }
        }
    }

    public bool IsAdmin => CurrentUser.IsAdmin;
    public bool IsLoggedIn => CurrentViewModel != _loginViewModel;

    public string CurrentLanguage
    {
        get => _currentLanguage;
        set => SetProperty(ref _currentLanguage, value);
    }

    public string CurrentTheme
    {
        get => _currentTheme;
        set
        {
            if (SetProperty(ref _currentTheme, value))
            {
                OnPropertyChanged(nameof(ThemeButtonText));
            }
        }
    }

    public string ThemeButtonText => CurrentTheme == "dark" ? "☀️ Светлая" : "🌙 Тёмная";

    public ICommand NavigateTrainCommand { get; }
    public ICommand NavigateLeaderboardCommand { get; }
    public ICommand NavigateHistoryCommand { get; }
    public ICommand NavigateAdminCommand { get; }
    public ICommand LogoutCommand { get; }
    public ICommand SwitchLanguageCommand { get; }
    public ICommand ToggleThemeCommand { get; }

    private async void OnLoginSuccessful(User user)
    {
        CurrentUser = user;
        CurrentViewModel = _typingViewModel;
        OnPropertyChanged(nameof(IsLoggedIn));
        await _typingViewModel.InitializeAsync(user);
    }

    private void ExecuteLogout()
    {
        CurrentUser = new User { UserId = 0, Username = "Гость" };
        CurrentViewModel = _loginViewModel;
        OnPropertyChanged(nameof(IsLoggedIn));
    }

    public void ExecuteSwitchLanguage(object? parameter)
    {
        var lang = parameter?.ToString() ?? (CurrentLanguage == "ru" ? "en" : "ru");
        CurrentLanguage = lang;

        var dictUri = lang == "ru"
            ? new Uri("Resources/Strings.ru.xaml", UriKind.Relative)
            : new Uri("Resources/Strings.en.xaml", UriKind.Relative);

        var newDict = new ResourceDictionary { Source = dictUri };

        var currentDict = Application.Current.Resources.MergedDictionaries
            .FirstOrDefault(d => d.Source != null && d.Source.OriginalString.Contains("Strings."));

        if (currentDict != null)
        {
            Application.Current.Resources.MergedDictionaries.Remove(currentDict);
        }

        Application.Current.Resources.MergedDictionaries.Add(newDict);
    }

    public void ExecuteToggleTheme()
    {
        var newTheme = CurrentTheme == "dark" ? "light" : "dark";
        CurrentTheme = newTheme;

        var themeUri = newTheme == "dark"
            ? new Uri("Resources/Styles.Dark.xaml", UriKind.Relative)
            : new Uri("Resources/Styles.Light.xaml", UriKind.Relative);

        var newThemeDict = new ResourceDictionary { Source = themeUri };

        var currentThemeDict = Application.Current.Resources.MergedDictionaries
            .FirstOrDefault(d => d.Source != null && (d.Source.OriginalString.Contains("Styles.Dark.") || d.Source.OriginalString.Contains("Styles.Light.") || d.Source.OriginalString.EndsWith("Styles.xaml")));

        if (currentThemeDict != null)
        {
            Application.Current.Resources.MergedDictionaries.Remove(currentThemeDict);
        }

        Application.Current.Resources.MergedDictionaries.Add(newThemeDict);
    }
}
