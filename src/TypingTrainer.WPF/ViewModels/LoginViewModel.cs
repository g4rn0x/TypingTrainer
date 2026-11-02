using System.Windows.Input;
using System.Windows.Threading;
using TypingTrainer.BLL.Services;
using TypingTrainer.DAL.Repositories;
using TypingTrainer.Domain.Entities;
using TypingTrainer.WPF.Common;

namespace TypingTrainer.WPF.ViewModels;

public class LoginViewModel : ViewModelBase
{
    private readonly IAuthService _authService;
    private readonly IEmailSender _emailSender;
    private readonly IUserRepository _userRepository;
    private readonly DispatcherTimer _timer;

    private string _usernameOrEmail = string.Empty;
    private string _loginPassword = string.Empty;

    private string _registerUsername = string.Empty;
    private string _registerEmail = string.Empty;
    private string _registerPassword = string.Empty;
    private string _registerConfirmPassword = string.Empty;

    private string _verificationCode = string.Empty;
    private string _verificationInputCode = string.Empty;
    private int _timerSecondsRemaining = 300;

    private bool _isRegisterMode;
    private bool _isVerificationMode;
    private string? _errorMessage;
    private string? _infoMessage;
    private bool _isBusy;

    public LoginViewModel(IAuthService authService, IEmailSender emailSender, IUserRepository userRepository)
    {
        _authService = authService;
        _emailSender = emailSender;
        _userRepository = userRepository;

        _timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(1)
        };
        _timer.Tick += OnTimerTick;

        LoginCommand = new AsyncRelayCommand(ExecuteLoginAsync, () => !IsBusy);
        GuestLoginCommand = new RelayCommand(ExecuteGuestLogin, () => !IsBusy);
        SwitchToRegisterCommand = new RelayCommand(ExecuteSwitchToRegister);
        SwitchToLoginCommand = new RelayCommand(ExecuteSwitchToLogin);
        StartRegistrationCommand = new AsyncRelayCommand(ExecuteStartRegistrationAsync, () => !IsBusy);
        ConfirmVerificationCommand = new AsyncRelayCommand(ExecuteConfirmVerificationAsync, () => !IsBusy);
        ResendCodeCommand = new RelayCommand(ExecuteResendCode, () => !IsBusy);
        BackToRegisterCommand = new RelayCommand(ExecuteBackToRegister);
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

    public string VerificationCode
    {
        get => _verificationCode;
        private set => SetProperty(ref _verificationCode, value);
    }

    public string VerificationInputCode
    {
        get => _verificationInputCode;
        set => SetProperty(ref _verificationInputCode, value);
    }

    public int TimerSecondsRemaining
    {
        get => _timerSecondsRemaining;
        private set
        {
            if (SetProperty(ref _timerSecondsRemaining, value))
            {
                OnPropertyChanged(nameof(TimerFormatted));
                OnPropertyChanged(nameof(IsTimerExpired));
            }
        }
    }

    public string TimerFormatted
    {
        get
        {
            var m = Math.Max(0, TimerSecondsRemaining) / 60;
            var s = Math.Max(0, TimerSecondsRemaining) % 60;
            return $"{m:00}:{s:00}";
        }
    }

    public bool IsTimerExpired => TimerSecondsRemaining <= 0;

    public bool IsLoginMode => !_isRegisterMode && !_isVerificationMode;
    public bool IsRegisterMode => _isRegisterMode && !_isVerificationMode;
    public bool IsVerificationMode => _isVerificationMode;

    public string? ErrorMessage
    {
        get => _errorMessage;
        set => SetProperty(ref _errorMessage, value);
    }

    public string? InfoMessage
    {
        get => _infoMessage;
        set => SetProperty(ref _infoMessage, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        set => SetProperty(ref _isBusy, value);
    }

    public ICommand LoginCommand { get; }
    public ICommand GuestLoginCommand { get; }
    public ICommand SwitchToRegisterCommand { get; }
    public ICommand SwitchToLoginCommand { get; }
    public ICommand StartRegistrationCommand { get; }
    public ICommand ConfirmVerificationCommand { get; }
    public ICommand ResendCodeCommand { get; }
    public ICommand BackToRegisterCommand { get; }

    public void ResetToLogin()
    {
        _timer.Stop();
        _isRegisterMode = false;
        _isVerificationMode = false;
        ErrorMessage = null;
        InfoMessage = null;
        VerificationInputCode = string.Empty;
        RegisterPassword = string.Empty;
        RegisterConfirmPassword = string.Empty;
        NotifyModes();
    }

    private void NotifyModes()
    {
        OnPropertyChanged(nameof(IsLoginMode));
        OnPropertyChanged(nameof(IsRegisterMode));
        OnPropertyChanged(nameof(IsVerificationMode));
    }

    private void ExecuteSwitchToRegister()
    {
        _timer.Stop();
        _isRegisterMode = true;
        _isVerificationMode = false;
        ErrorMessage = null;
        InfoMessage = null;
        NotifyModes();
    }

    private void ExecuteSwitchToLogin()
    {
        ResetToLogin();
    }

    private void ExecuteBackToRegister()
    {
        _timer.Stop();
        _isRegisterMode = true;
        _isVerificationMode = false;
        ErrorMessage = null;
        InfoMessage = null;
        NotifyModes();
    }

    private async Task ExecuteLoginAsync()
    {
        ErrorMessage = null;
        InfoMessage = null;
        IsBusy = true;

        try
        {
            if (string.IsNullOrWhiteSpace(UsernameOrEmail))
                throw new Exception("Введите логин или Email.");

            if (string.IsNullOrWhiteSpace(LoginPassword))
                throw new Exception("Введите пароль.");

            var user = await _authService.AuthenticateAsync(UsernameOrEmail, LoginPassword);
            LoginPassword = string.Empty;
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
        ErrorMessage = null;
        InfoMessage = null;
        var guest = _authService.CreateGuestSession();
        LoginSuccessful?.Invoke(guest);
    }

    private async Task ExecuteStartRegistrationAsync()
    {
        ErrorMessage = null;
        InfoMessage = null;

        var username = RegisterUsername?.Trim() ?? string.Empty;
        var email = RegisterEmail?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(username) || username.Length < 3)
        {
            ErrorMessage = "Имя пользователя должно содержать не менее 3 символов.";
            return;
        }

        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@') || !email.Contains('.'))
        {
            ErrorMessage = "Введите корректный адрес электронной почты (например, name@example.com).";
            return;
        }

        if (string.IsNullOrWhiteSpace(RegisterPassword) || RegisterPassword.Length < 6)
        {
            ErrorMessage = "Пароль должен содержать не менее 6 символов.";
            return;
        }

        if (RegisterPassword != RegisterConfirmPassword)
        {
            ErrorMessage = "Введенные пароли не совпадают.";
            return;
        }

        IsBusy = true;
        try
        {
            var existingEmail = await _userRepository.GetByEmailAsync(email);
            if (existingEmail != null)
            {
                ErrorMessage = "Пользователь с такой электронной почтой уже зарегистрирован.";
                return;
            }

            var existingUsername = await _userRepository.GetByUsernameAsync(username);
            if (existingUsername != null)
            {
                ErrorMessage = "Пользователь с таким именем пользователя уже зарегистрирован.";
                return;
            }

            VerificationCode = Random.Shared.Next(100000, 999999).ToString();
            VerificationInputCode = string.Empty;
            TimerSecondsRemaining = 300;

            _isRegisterMode = false;
            _isVerificationMode = true;
            NotifyModes();

            _timer.Start();

            var code = VerificationCode;

            _ = Task.Run(async () =>
            {
                try
                {
                    var sent = await _emailSender.SendVerificationCodeAsync(email, username, code);
                    if (sent)
                    {
                        InfoMessage = $"Письмо с проверочным кодом отправлено на {email}";
                    }
                    else
                    {
                        ErrorMessage = $"Не удалось отправить email на {email}. Резервный код: {code}";
                    }
                }
                catch (Exception ex)
                {
                    ErrorMessage = $"Ошибка отправки: {ex.Message}. Резервный код: {code}";
                }
            });
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Ошибка проверки данных: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void ExecuteResendCode()
    {
        VerificationCode = Random.Shared.Next(100000, 999999).ToString();
        VerificationInputCode = string.Empty;
        TimerSecondsRemaining = 300;
        ErrorMessage = null;
        _timer.Start();

        var email = RegisterEmail;
        var username = RegisterUsername;
        var code = VerificationCode;

        _ = Task.Run(async () =>
        {
            try
            {
                var sent = await _emailSender.SendVerificationCodeAsync(email, username, code);
                if (sent)
                {
                    InfoMessage = $"Новое письмо отправлено на {email}";
                }
                else
                {
                    ErrorMessage = $"Не удалось отправить email на {email}. Резервный код: {code}";
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Ошибка отправки: {ex.Message}. Резервный код: {code}";
            }
        });
    }

    private async Task ExecuteConfirmVerificationAsync()
    {
        ErrorMessage = null;
        InfoMessage = null;

        if (IsTimerExpired)
        {
            ErrorMessage = "Срок действия кода истек (5 минут). Нажмите «Отправить код повторно».";
            return;
        }

        if (string.IsNullOrWhiteSpace(VerificationInputCode) || VerificationInputCode.Trim() != VerificationCode)
        {
            ErrorMessage = "Неверный код подтверждения. Пожалуйста, проверьте введённые цифры.";
            return;
        }

        IsBusy = true;
        try
        {
            var user = await _authService.RegisterAsync(RegisterUsername, RegisterEmail, RegisterPassword);
            ResetToLogin();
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

    private void OnTimerTick(object? sender, EventArgs e)
    {
        if (TimerSecondsRemaining > 0)
        {
            TimerSecondsRemaining--;
        }
        else
        {
            _timer.Stop();
            ErrorMessage = "Срок действия кода подтверждения истек (5 минут). Запросите новый код.";
        }
    }
}
