using System.Windows;
using System.Windows.Input;
using TypingTrainer.DAL.Repositories;
using TypingTrainer.Domain.Entities;
using TypingTrainer.WPF.Common;

namespace TypingTrainer.WPF.ViewModels;

public class MainViewModel : ViewModelBase
{
    private readonly LoginViewModel _loginViewModel;
    private readonly TypingViewModel _typingViewModel;
    private readonly LeaderboardViewModel _leaderboardViewModel;
    private readonly HistoryViewModel _historyViewModel;
    private readonly ProfileViewModel _profileViewModel;
    private readonly AdminViewModel _adminViewModel;
    private readonly IUserRepository _userRepository;

    private ViewModelBase _currentViewModel;
    private ViewModelBase? _previousViewModelBeforeProfile;
    private User _currentUser = new() { UserId = 0, Username = "Гость" };
    private string _currentLanguage = "ru";
    private string _currentTheme = "dark";

    public MainViewModel(
        LoginViewModel loginViewModel,
        TypingViewModel typingViewModel,
        LeaderboardViewModel leaderboardViewModel,
        HistoryViewModel historyViewModel,
        ProfileViewModel profileViewModel,
        AdminViewModel adminViewModel,
        IUserRepository userRepository)
    {
        _loginViewModel = loginViewModel;
        _typingViewModel = typingViewModel;
        _leaderboardViewModel = leaderboardViewModel;
        _historyViewModel = historyViewModel;
        _profileViewModel = profileViewModel;
        _adminViewModel = adminViewModel;
        _userRepository = userRepository;

        _currentViewModel = _loginViewModel;
        _loginViewModel.LoginSuccessful += OnLoginSuccessful;
        _profileViewModel.AccountDeleted += OnAccountDeleted;
        _profileViewModel.GoBackRequested += OnProfileGoBack;
        _adminViewModel.ViewUserProfileRequested += OnViewUserProfileFromAdmin;
        _leaderboardViewModel.ViewUserProfileRequested += OnViewUserProfileFromLeaderboard;

        NavigateHomeOrTitleCommand = new RelayCommand(async () =>
        {
            if (IsLoggedIn)
            {
                CurrentViewModel = _typingViewModel;
                await _typingViewModel.InitializeAsync(_currentUser);
            }
            else
            {
                _loginViewModel.ResetToLogin();
                CurrentViewModel = _loginViewModel;
            }
        });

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

        NavigateProfileCommand = new AsyncRelayCommand(async () =>
        {
            _previousViewModelBeforeProfile = null;
            CurrentViewModel = _profileViewModel;
            await _profileViewModel.LoadUserProfileAsync(_currentUser, isViewingSelf: true);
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

    public string ThemeButtonText => CurrentTheme == "dark" ? "Светлая тема" : "Тёмная тема";

    public ICommand NavigateHomeOrTitleCommand { get; }
    public ICommand NavigateTrainCommand { get; }
    public ICommand NavigateLeaderboardCommand { get; }
    public ICommand NavigateProfileCommand { get; }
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

    private void OnAccountDeleted()
    {
        ExecuteLogout();
        _loginViewModel.InfoMessage = "Ваш аккаунт был успешно удален.";
    }

    private async void OnViewUserProfileFromAdmin(User targetUser)
    {
        _previousViewModelBeforeProfile = _adminViewModel;
        CurrentViewModel = _profileViewModel;
        await _profileViewModel.LoadUserProfileAsync(targetUser, isViewingSelf: targetUser.UserId == CurrentUser.UserId);
    }

    private async void OnViewUserProfileFromLeaderboard(int userId)
    {
        _previousViewModelBeforeProfile = _leaderboardViewModel;
        try
        {
            var targetUser = await _userRepository.GetByIdAsync(userId);
            if (targetUser != null)
            {
                CurrentViewModel = _profileViewModel;
                await _profileViewModel.LoadUserProfileAsync(targetUser, isViewingSelf: targetUser.UserId == CurrentUser.UserId);
            }
        }
        catch (Exception ex)
        {
            _leaderboardViewModel.StatusMessage = $"Ошибка загрузки профиля: {ex.Message}";
        }
    }

    private void OnProfileGoBack()
    {
        CurrentViewModel = _previousViewModelBeforeProfile ?? _leaderboardViewModel;
    }

    private void ExecuteLogout()
    {
        _previousViewModelBeforeProfile = null;
        _loginViewModel.ResetToLogin();
        CurrentUser = new User { UserId = 0, Username = "Гость" };
        CurrentViewModel = _loginViewModel;
        OnPropertyChanged(nameof(IsLoggedIn));
    }

    public void ExecuteSwitchLanguage(object? parameter)
    {
        try
        {
            var lang = parameter?.ToString() ?? (CurrentLanguage == "ru" ? "en" : "ru");
            CurrentLanguage = lang;

            var uriStr = lang == "ru"
                ? "pack://application:,,,/TypingTrainer.WPF;component/Resources/Strings.ru.xaml"
                : "pack://application:,,,/TypingTrainer.WPF;component/Resources/Strings.en.xaml";

            var newDict = new ResourceDictionary { Source = new Uri(uriStr, UriKind.RelativeOrAbsolute) };

            var currentDict = Application.Current?.Resources.MergedDictionaries
                .FirstOrDefault(d => d.Source != null && d.Source.OriginalString.Contains("Strings."));

            if (currentDict != null && Application.Current != null)
            {
                Application.Current.Resources.MergedDictionaries.Remove(currentDict);
            }

            Application.Current?.Resources.MergedDictionaries.Add(newDict);
        }
        catch
        {
        }
    }

    public void ExecuteToggleTheme()
    {
        try
        {
            var newTheme = CurrentTheme == "dark" ? "light" : "dark";
            CurrentTheme = newTheme;

            var uriStr = newTheme == "dark"
                ? "pack://application:,,,/TypingTrainer.WPF;component/Resources/Styles.Dark.xaml"
                : "pack://application:,,,/TypingTrainer.WPF;component/Resources/Styles.Light.xaml";

            var newThemeDict = new ResourceDictionary { Source = new Uri(uriStr, UriKind.RelativeOrAbsolute) };

            var currentThemeDict = Application.Current?.Resources.MergedDictionaries
                .FirstOrDefault(d => d.Source != null && (d.Source.OriginalString.Contains("Styles.Dark") || d.Source.OriginalString.Contains("Styles.Light") || d.Source.OriginalString.EndsWith("Styles.xaml")));

            if (currentThemeDict != null && Application.Current != null)
            {
                Application.Current.Resources.MergedDictionaries.Remove(currentThemeDict);
            }

            Application.Current?.Resources.MergedDictionaries.Add(newThemeDict);
        }
        catch
        {
        }
    }
}
