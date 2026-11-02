using System.Windows.Input;
using TypingTrainer.BLL.Services;
using TypingTrainer.Domain.Entities;
using TypingTrainer.WPF.Common;

namespace TypingTrainer.WPF.ViewModels;

public class LoginViewModel : ViewModelBase
{
    private readonly IAuthService _authService;
    private string _usernameOrEmail = string.Empty;
    private string _loginPassword = string.Empty;

    private string _registerUsername = string.Empty;
    private string _registerEmail = string.Empty;
    private string _registerPassword = string.Empty;
    private string _registerConfirmPassword = string.Empty;

    private bool _isRegisterMode;
    private string? _errorMessage;
    private bool _isBusy;

    public LoginViewModel(IAuthService authService)
    {
        _authService = authService;

        SubmitCommand = new AsyncRelayCommand(ExecuteSubmitAsync, () => !IsBusy);
        ToggleModeCommand = new RelayCommand(() =>
        {
            IsRegisterMode = !IsRegisterMode;
            ErrorMessage = null;
        });
        GuestLoginCommand = new RelayCommand(ExecuteGuestLogin);
    }

    public event Action<User>? LoginSuccessful;

    public string UsernameOrEmail
    {
        get => _usernameOrEmail;
        set => SetProperty(ref _usernameOrEmail, value);
    }

    public string LoginPassword
    {
        get => _loginPassword;
        set => SetProperty(ref _loginPassword, value);
    }

    public string RegisterUsername
    {
        get => _registerUsername;
        set => SetProperty(ref _registerUsername, value);
    }

    public string RegisterEmail
    {
        get => _registerEmail;
        set => SetProperty(ref _registerEmail, value);
    }

    public string RegisterPassword
    {
        get => _registerPassword;
        set => SetProperty(ref _registerPassword, value);
    }

    public string RegisterConfirmPassword
    {
        get => _registerConfirmPassword;
        set => SetProperty(ref _registerConfirmPassword, value);
    }

    public bool IsRegisterMode
    {
        get => _isRegisterMode;
        set => SetProperty(ref _isRegisterMode, value);
    }

    public string? ErrorMessage
    {
        get => _errorMessage;
        set => SetProperty(ref _errorMessage, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        set => SetProperty(ref _isBusy, value);
    }

    public ICommand SubmitCommand { get; }
    public ICommand ToggleModeCommand { get; }
    public ICommand GuestLoginCommand { get; }

    private async Task ExecuteSubmitAsync()
    {
        ErrorMessage = null;
        IsBusy = true;

        try
        {
            User user;
            if (IsRegisterMode)
            {
                if (string.IsNullOrWhiteSpace(RegisterUsername))
                    throw new Exception("Введите имя пользователя.");

                if (string.IsNullOrWhiteSpace(RegisterEmail))
                    throw new Exception("Введите адрес электронной почты.");

                if (string.IsNullOrWhiteSpace(RegisterPassword))
                    throw new Exception("Введите пароль.");

                if (RegisterPassword != RegisterConfirmPassword)
                    throw new Exception("Введенные пароли не совпадают.");

                user = await _authService.RegisterAsync(RegisterUsername, RegisterEmail, RegisterPassword);
            }
            else
            {
                if (string.IsNullOrWhiteSpace(UsernameOrEmail))
                    throw new Exception("Введите логин или Email.");

                if (string.IsNullOrWhiteSpace(LoginPassword))
                    throw new Exception("Введите пароль.");

                user = await _authService.AuthenticateAsync(UsernameOrEmail, LoginPassword);
            }

            LoginSuccessful?.Invoke(user);
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void ExecuteGuestLogin()
    {
        var guest = _authService.CreateGuestSession();
        LoginSuccessful?.Invoke(guest);
    }
}
