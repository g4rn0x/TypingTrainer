const API_BASE = "";

function unwrap(obj) {
    if (obj && typeof obj === "object" && "data" in obj && obj.data !== undefined && "success" in obj) {
        return obj.data;
    }
    return obj;
}

async function apiFetch(url, options = {}) {
    const res = await fetch(url, options);
    if (res.status === 429) {
        triggerDiscordShake();
        let errorMsg = null;
        try {
            const clone = res.clone();
            const data = await clone.json();
            if (data && data.message) errorMsg = data.message;
        } catch { }
        const t = I18N[state.uiLang || "ru"] || I18N.ru;
        showToast(errorMsg || t.spamWarning || "Поубавь свой пыл! Сервер не успевает за твоими пальцами.", "info");
    }
    return res;
}

const state = {
    currentUser: { userId: 0, username: "Гость", roleDisplayName: "Гость", isAdmin: false },
    loadedProfileUser: null,
    theme: localStorage.getItem("tt_theme") || "dark",
    uiLang: localStorage.getItem("tt_ui_lang") || "ru",
    currentView: "typing",
    viewingOtherUser: null,

    selectedMode: "Words",
    selectedLang: "ru-RU",
    selectedDiff: "Beginner",

    currentDictionary: null,
    targetText: "",
    currentIndex: 0,
    charStatuses: [],
    startTime: null,
    endTime: null,
    timerInterval: null,
    isCompleted: false,
    errorCount: 0,
    sessionErrors: [],
    substitutionsCount: 0,
    insertionsCount: 0,
    deletionsCount: 0,
    lastSaveStatusType: null,
    speedHistory: [],
    telemetry: [],
    typedHistory: [],
    currentTypedChars: [],
    activeKeyDowns: {},
    lastKeyUpTime: null,

    regTimerInterval: null,
    regTimerSeconds: 300,
    regPendingData: null,

    dictionariesDirty: false,
    editingDictId: null,
    activeDictModalItem: null,
    activeDictModalMode: "view",
    emptyDictMessage: null
};

const I18N = {
    ru: {
        navTyping: "Тренировка",
        navLeaderboard: "Таблица лидеров",
        navAdmin: "Панель админа",
        modeWords: "Слова",
        modeText: "Текст",
        diffBeginner: "Начинающий",
        diffIntermediate: "Средний",
        diffAdvanced: "Профессионал",
        restart: "Сброс",
        metricNetWpm: "WPM (Чистая)",
        metricCpm: "CPM (Знаков/мин)",
        metricAccuracy: "Точность",
        metricErrors: "Опечатки",
        metricTime: "Время (сек)",
        metricConsistency: "Ритм (Consistency)",
        leadTitle: "Таблица лидеров",
        filterMode: "Режим:",
        filterDiff: "Сложность:",
        filterLang: "Язык:",
        exportExcel: "Экспорт в Excel",
        colRank: "Место",
        colUser: "Пользователь",
        colMode: "Режим",
        colDiff: "Сложность",
        colLang: "Язык",
        colWpm: "WPM (Чистая)",
        colCpm: "CPM",
        colAccuracy: "Точность",
        colTests: "Тестов",
        colDate: "Дата и время",
        colErrors: "Ошибок",
        colTime: "Время (с)",
        guestRole: "Гость",
        userRole: "Пользователь",
        adminRole: "Админ",
        loginBtn: "Войти",
        logoutBtn: "Выйти",
        guestLoginBtn: "Войти как Гость",
        requestCodeBtn: "Получить код подтверждения",
        completeRegBtn: "Завершить регистрацию",
        changeDataBtn: "Изменить данные",
        authTabLogin: "Вход",
        authTabRegister: "Регистрация",
        profAvgSpeed: "Ср. скорость",
        profAvgAcc: "Ср. точность",
        profTests: "Пройдено тестов",
        profDeleteAccount: "Удалить аккаунт",
        profChartsTitle: "Графики",
        profChartSpeed: "Скорость (WPM)",
        profChartAcc: "Точность (%)",
        profHistoryTitle: "История тестов",
        backBtn: "Назад",
        adminTitle: "Панель администратора",
        adminUsersTab: "Пользователи",
        adminUserSearchPlaceholder: "Поиск пользователя по логину...",
        adminUsersFound: "Найдено: <strong style='color:var(--accent);'>{0}</strong> из {1}",
        adminUsersTotal: "Всего пользователей: <strong style='color:var(--accent);'>{0}</strong>",
        adminUsersNotFound: "Пользователи по запросу «{0}» не найдены.",
        adminUsersEmpty: "Список пользователей пуст.",
        adminDictTab: "Каталог словарей",
        adminJsonExport: "Экспорт в JSON",
        adminJsonImport: "Импорт из JSON",
        adminAddDictTitle: "Добавить новый словарь",
        adminAddDictBtn: "Добавить словарь",
        adminExistingDicts: "Существующие словари",
        dictTitlePlaceholder: "Название словаря",
        dictContentPlaceholder: "Содержимое словаря (текст или список слов через пробел)",
        colId: "ID",
        colUsername: "Логин",
        colEmail: "Email",
        colRole: "Роль",
        colStatus: "Статус",
        colRegDate: "Регистрация",
        colActions: "Действия",
        colTitle: "Название",
        colCategory: "Категория",
        colSymbols: "Символов",
        actionProfile: "Профиль",
        actionAdmin: "Админ",
        actionBlock: "Блок",
        actionUnblock: "Разблок",
        actionDelete: "Удалить",
        actionView: "Просмотр",
        actionEdit: "Изменить",
        dictViewTitle: "Просмотр словаря",
        dictEditTitle: "Редактирование словаря",
        labelDictViewContent: "Содержимое словаря:",
        labelEditDictTitle: "Название словаря:",
        labelEditDictCategory: "Категория:",
        labelEditDictLang: "Язык:",
        labelEditDictDiff: "Сложность:",
        labelEditDictContent: "Содержимое словаря (текст или слова через пробел / перенос строки):",
        btnClose: "Закрыть",
        btnSave: "Сохранить",
        dictUpdatedSuccess: "Словарь успешно обновлен!",
        dictDeletedSuccess: "Словарь успешно удален.",
        dictDeleteError: "Ошибка удаления словаря.",
        confirmDeleteDict: "Удалить словарь «{0}» и все связанные с ним результаты тестов?",
        dictStatsFormat: "Символов: {0} | Слов: {1}",
        dictTitleTooLong: "Название словаря не должно превышать 100 символов.",
        dictWordsCountLabel: "Слов:",
        statusActive: "Активен",
        statusBlocked: "Заблокирован",
        testCompleteTitle: "Тест завершен",
        modalNetWpmLabel: "Чистая скорость:",
        modalAccuracyLabel: "Точность:",
        modalConsistencyLabel: "Стабильность ритма:",
        tryAgainBtn: "Пройти снова",
        guestSaveNotice: "Гостевой сеанс: результат не сохранен в профиль.",
        resultSavedSuccess: "Результат успешно сохранен в базе данных.",
        resultSaveError: "Ошибка сохранения в БД.",
        levenshteinTitle: "Анализ расстояния Левенштейна",
        operationsCount: "операций",
        similarity: "Сходство",
        substitutions: "Замен",
        insertions: "Вставок",
        deletions: "Удалений",
        chartNoData: "Недостаточно данных для графика",
        profNoHistory: "Нет результатов для выбранного режима.",
        leaderboardNoData: "Нет данных для выбранных фильтров.",
        leaderboardLoading: "Загрузка...",
        adminDeleteForbidden: "Удаление учетной записи администратора запрещено правилами безопасности системы.",
        confirmDeleteSelf: "Вы уверены, что хотите безвозвратно удалить свой аккаунт и всю статистику?",
        accountDeletedSuccess: "Аккаунт успешно удален.",
        accountDeleteError: "Ошибка удаления аккаунта.",
        networkError: "Сетевая ошибка при выполнении операции.",
        profileLoadError: "Ошибка загрузки данных профиля.",
        dictFillFields: "Заполните название и текст словаря.",
        dictAddedSuccess: "Словарь успешно добавлен!",
        dictSaveError: "Ошибка сохранения словаря.",
        dictImportSuccess: "Успешно импортировано словарей: {0}!",
        dictImportError: "Ошибка импорта словарей из JSON.",
        dictStatusUpdated: "Статус словаря успешно обновлен.",
        adminRightsError: "Ошибка изменения прав администратора.",
        statusChangeError: "Ошибка изменения статуса блокировки.",
        confirmDeleteUser: "Удалить пользователя «{0}» и все его тесты?",
        userDeleteError: "Ошибка удаления пользователя.",
        adminLoadError: "Ошибка загрузки данных админ-панели.",
        regSuccess: "Регистрация успешно завершена! Добро пожаловать.",
        dictNotFound: "Текст не найден для выбранного режима.",
        dictConnError: "Ошибка соединения с сервером.",
        spamWarning: "Поубавь свой пыл! Сервер не успевает за твоими пальцами.",
        nextTestBtnText: "Следующий тест",
        nextTestBtnTitle: "Начать следующий тест (Tab)",
        resChartTitle: "Скорость в течение теста (WPM)",
        resWpmStatLabel: "WPM (ЧИСТАЯ)",
        resAccStatLabel: "ТОЧНОСТЬ",
        resRhythmStatLabel: "РИТМИЧНОСТЬ",
        resCpmStatLabel: "CPM",
        resTimeStatLabel: "ВРЕМЯ",
        resErrorsStatLabel: "ОШИБКИ",
        resSubsLabel: "ЗАМЕНЫ",
        resInsLabel: "ВСТАВКИ",
        resDelsLabel: "УДАЛЕНИЯ",
        chartErrorTooltip: "Ошибка",
        authRequiredFields: "Заполните все обязательные поля.",
        authMinPass: "Пароль должен содержать минимум 6 символов.",
        authPassMismatch: "Введенные пароли не совпадают.",
        authEnterCode: "Введите 6-значный проверочный код.",
        regCodeExpired: "Срок действия кода истек. Нажмите «Изменить данные» и запросите новый код.",
        authFillLoginPass: "Заполните логин и пароль.",
        authLoginLabel: "Логин или Email:",
        authLoginPlaceholder: "Логин или почта",
        authPassLabel: "Пароль:",
        authPassPlaceholder: "Пароль",
        regUsernameLabel: "Имя пользователя (логин):",
        regUsernamePlaceholder: "Логин",
        regEmailLabel: "Электронная почта (Email):",
        regEmailPlaceholder: "mail@example.com",
        regPassLabel: "Пароль:",
        regPassPlaceholder: "Минимум 6 символов",
        regConfirmPassLabel: "Повторите пароль:",
        regConfirmPassPlaceholder: "Повторите пароль",
        codeSentTo: "Код отправлен на {0}. Действителен 5 минут.",
        codeFromEmailLabel: "Код из письма:",
        remainingTimePrefix: "Осталось:",
        emailLabel: "Почта:",
        regDateLabel: "Дата регистрации:",
        emailNotSpecified: "не указана",
        confirmTitle: "Подтверждение",
        confirmOkBtn: "Подтвердить",
        btnCancel: "Отмена"
    },
    en: {
        navTyping: "Practice",
        navLeaderboard: "Leaderboard",
        navAdmin: "Admin Panel",
        modeWords: "Words",
        modeText: "Text",
        diffBeginner: "Beginner",
        diffIntermediate: "Intermediate",
        diffAdvanced: "Advanced",
        restart: "Restart",
        metricNetWpm: "Net WPM",
        metricCpm: "CPM",
        metricAccuracy: "Accuracy",
        metricErrors: "Errors",
        metricTime: "Time (s)",
        metricConsistency: "Consistency",
        leadTitle: "Leaderboard",
        filterMode: "Mode:",
        filterDiff: "Difficulty:",
        filterLang: "Language:",
        exportExcel: "Export to Excel",
        colRank: "Rank",
        colUser: "User",
        colMode: "Mode",
        colDiff: "Difficulty",
        colLang: "Language",
        colWpm: "Net WPM",
        colCpm: "CPM",
        colAccuracy: "Accuracy",
        colTests: "Tests",
        colDate: "Date & Time",
        colErrors: "Errors",
        colTime: "Time (s)",
        guestRole: "Guest",
        userRole: "User",
        adminRole: "Admin",
        loginBtn: "Log In",
        logoutBtn: "Log Out",
        guestLoginBtn: "Continue as Guest",
        requestCodeBtn: "Get Verification Code",
        completeRegBtn: "Complete Registration",
        changeDataBtn: "Change Details",
        authTabLogin: "Sign In",
        authTabRegister: "Sign Up",
        profAvgSpeed: "Avg Speed",
        profAvgAcc: "Avg Accuracy",
        profTests: "Tests Completed",
        profDeleteAccount: "Delete Account",
        profChartsTitle: "Charts",
        profChartSpeed: "Speed (WPM)",
        profChartAcc: "Accuracy (%)",
        profHistoryTitle: "Test History",
        backBtn: "Back",
        adminTitle: "Admin Panel",
        adminUsersTab: "Users",
        adminUserSearchPlaceholder: "Search users by username...",
        adminUsersFound: "Found: <strong style='color:var(--accent);'>{0}</strong> of {1}",
        adminUsersTotal: "Total users: <strong style='color:var(--accent);'>{0}</strong>",
        adminUsersNotFound: "No users matching \"{0}\".",
        adminUsersEmpty: "User list is empty.",
        adminDictTab: "Dictionaries",
        adminJsonExport: "Export to JSON",
        adminJsonImport: "Import from JSON",
        adminAddDictTitle: "Add New Dictionary",
        adminAddDictBtn: "Add Dictionary",
        adminExistingDicts: "Existing Dictionaries",
        dictTitlePlaceholder: "Dictionary title",
        dictContentPlaceholder: "Dictionary text (words or passage separated by space)",
        colId: "ID",
        colUsername: "Username",
        colEmail: "Email",
        colRole: "Role",
        colStatus: "Status",
        colRegDate: "Registration",
        colActions: "Actions",
        colTitle: "Title",
        colCategory: "Category",
        colSymbols: "Symbols",
        actionProfile: "Profile",
        actionAdmin: "Admin",
        actionBlock: "Block",
        actionUnblock: "Unblock",
        actionDelete: "Delete",
        actionView: "View",
        actionEdit: "Edit",
        dictViewTitle: "View Dictionary",
        dictEditTitle: "Edit Dictionary",
        labelDictViewContent: "Dictionary Content:",
        labelEditDictTitle: "Dictionary Title:",
        labelEditDictCategory: "Category:",
        labelEditDictLang: "Language:",
        labelEditDictDiff: "Difficulty:",
        labelEditDictContent: "Dictionary content (text or words separated by space / newline):",
        btnClose: "Close",
        btnSave: "Save",
        dictUpdatedSuccess: "Dictionary updated successfully!",
        dictDeletedSuccess: "Dictionary deleted successfully.",
        dictDeleteError: "Error deleting dictionary.",
        confirmDeleteDict: "Delete dictionary \"{0}\" and all related test results?",
        dictStatsFormat: "Symbols: {0} | Words: {1}",
        dictTitleTooLong: "Dictionary title must not exceed 100 characters.",
        dictWordsCountLabel: "Words:",
        statusActive: "Active",
        statusBlocked: "Blocked",
        testCompleteTitle: "Test Completed",
        modalNetWpmLabel: "Net Speed:",
        modalAccuracyLabel: "Accuracy:",
        modalConsistencyLabel: "Consistency:",
        tryAgainBtn: "Try Again",
        guestSaveNotice: "Guest session: result not saved to profile.",
        resultSavedSuccess: "Result successfully saved to database.",
        resultSaveError: "Error saving result to database.",
        levenshteinTitle: "Levenshtein Distance Analysis",
        operationsCount: "operations",
        similarity: "Similarity",
        substitutions: "Substitutions",
        insertions: "Insertions",
        deletions: "Deletions",
        chartNoData: "Insufficient data for chart",
        profNoHistory: "No results for selected mode.",
        leaderboardNoData: "No data for selected filters.",
        leaderboardLoading: "Loading...",
        adminDeleteForbidden: "Deletion of administrator account is forbidden by system security policy.",
        confirmDeleteSelf: "Are you sure you want to permanently delete your account and all statistics?",
        accountDeletedSuccess: "Account successfully deleted.",
        accountDeleteError: "Failed to delete account.",
        networkError: "Network error occurred.",
        profileLoadError: "Error loading profile data.",
        dictFillFields: "Please fill in dictionary title and text content.",
        dictAddedSuccess: "Dictionary added successfully!",
        dictSaveError: "Error saving dictionary.",
        dictImportSuccess: "Successfully imported dictionaries: {0}!",
        dictImportError: "Error importing dictionaries from JSON.",
        dictStatusUpdated: "Dictionary status updated successfully.",
        adminRightsError: "Error updating administrator privileges.",
        statusChangeError: "Error updating account status.",
        confirmDeleteUser: "Delete user \"{0}\" and all related tests?",
        userDeleteError: "Error deleting user.",
        adminLoadError: "Error loading admin panel data.",
        regSuccess: "Registration completed successfully! Welcome.",
        dictNotFound: "No text found for selected mode.",
        dictConnError: "Connection error with server.",
        spamWarning: "Slow down! The server can't keep up with your fingers.",
        nextTestBtnText: "Next Test",
        nextTestBtnTitle: "Start next test (Tab)",
        resChartTitle: "Speed during test (WPM)",
        resWpmStatLabel: "NET WPM",
        resAccStatLabel: "ACCURACY",
        resRhythmStatLabel: "CONSISTENCY",
        resCpmStatLabel: "CPM",
        resTimeStatLabel: "TIME",
        resErrorsStatLabel: "ERRORS",
        resSubsLabel: "SUBSTITUTIONS",
        resInsLabel: "INSERTIONS",
        resDelsLabel: "DELETIONS",
        chartErrorTooltip: "Error",
        authRequiredFields: "Please fill in all required fields.",
        authMinPass: "Password must be at least 6 characters.",
        authPassMismatch: "Passwords do not match.",
        authEnterCode: "Please enter the 6-digit verification code.",
        regCodeExpired: "Verification code expired. Click Change Details and request a new code.",
        authFillLoginPass: "Please enter username and password.",
        authLoginLabel: "Username or Email:",
        authLoginPlaceholder: "Enter username or email",
        authPassLabel: "Password:",
        authPassPlaceholder: "Enter password",
        regUsernameLabel: "Username:",
        regUsernamePlaceholder: "Username",
        regEmailLabel: "Email (for code):",
        regEmailPlaceholder: "mail@example.com",
        regPassLabel: "Password:",
        regPassPlaceholder: "At least 6 characters",
        regConfirmPassLabel: "Confirm Password:",
        regConfirmPassPlaceholder: "Confirm password",
        codeSentTo: "Verification code sent to {0}. Valid for 5 minutes.",
        codeFromEmailLabel: "Code from email:",
        remainingTimePrefix: "Remaining:",
        emailLabel: "Email:",
        regDateLabel: "Registration Date:",
        emailNotSpecified: "not specified",
        confirmTitle: "Confirmation",
        confirmOkBtn: "Confirm",
        btnCancel: "Cancel"
    }
};

function formatLanguageCode(code) {
    if (code === "ru-RU") return "RU";
    if (code === "en-US") return "EN";
    return code || "";
}

function showToast(message, type = "info") {
    let toast = document.getElementById("toastNotification");
    if (!toast) {
        toast = document.createElement("div");
        toast.id = "toastNotification";
        toast.className = "toast-notification";
        document.body.appendChild(toast);
    }
    toast.textContent = message;
    toast.className = `toast-notification ${type} active`;
    clearTimeout(toast._timeout);
    toast._timeout = setTimeout(() => {
        toast.classList.remove("active");
    }, 3500);
}

function showConfirm(message, confirmText = null, cancelText = null) {
    return new Promise((resolve) => {
        const modal = document.getElementById("confirmModal");
        if (!modal) {
            resolve(false);
            return;
        }
        const msgEl = document.getElementById("confirmModalText");
        const okBtn = document.getElementById("confirmOkBtn");
        const cancelBtn = document.getElementById("confirmCancelBtn");
        const titleEl = document.getElementById("confirmModalTitle");
        const t = I18N[state.uiLang || "ru"] || I18N.ru;

        if (titleEl) titleEl.textContent = t.confirmTitle;
        if (msgEl) msgEl.textContent = message;
        if (okBtn) okBtn.textContent = confirmText || t.confirmOkBtn;
        if (cancelBtn) cancelBtn.textContent = cancelText || t.btnCancel;

        const cleanup = () => {
            modal.classList.remove("active");
            okBtn.removeEventListener("click", onOk);
            cancelBtn.removeEventListener("click", onCancel);
        };
        const onOk = () => {
            cleanup();
            resolve(true);
        };
        const onCancel = () => {
            cleanup();
            resolve(false);
        };

        okBtn.addEventListener("click", onOk);
        cancelBtn.addEventListener("click", onCancel);
        modal.classList.add("active");
    });
}

document.addEventListener("DOMContentLoaded", () => {
    initTheme();
    initUiLanguage();
    initNavigation();
    initPillControls();
    initTypingEngine();
    initLeaderboardControls();
    initProfileControls();
    initAdminControls();
    initAuthModal();

    const savedUser = localStorage.getItem("tt_user");
    if (savedUser) {
        try {
            state.currentUser = JSON.parse(savedUser);
            updateUserBadge();
        } catch {
            localStorage.removeItem("tt_user");
        }
    }

    loadDictionaryAndRestart();
});

function initTheme() {
    document.documentElement.setAttribute("data-theme", state.theme);
    updateThemeIcon();
    const themeBtn = document.getElementById("themeToggleBtn");
    themeBtn?.addEventListener("click", () => {
        state.theme = state.theme === "dark" ? "light" : "dark";
        document.documentElement.setAttribute("data-theme", state.theme);
        localStorage.setItem("tt_theme", state.theme);
        updateThemeIcon();
        if (state.currentView === "profile") {
            filterAndRenderProfile();
        } else if (state.currentView === "typing" && state.isCompleted) {
            drawSessionSpeedChart(state.speedHistory, state.sessionErrors);
        }
    });
}

function updateThemeIcon() {
    const sun = document.getElementById("themeIconSun");
    const moon = document.getElementById("themeIconMoon");
    if (!sun || !moon) return;
    if (state.theme === "dark") {
        sun.style.display = "block";
        moon.style.display = "none";
    } else {
        sun.style.display = "none";
        moon.style.display = "block";
    }
}

function initUiLanguage() {
    state.uiLang = localStorage.getItem("tt_ui_lang") || "ru";
    applyUiLanguage(state.uiLang);

    document.getElementById("uiLangRuBtn")?.addEventListener("click", () => {
        applyUiLanguage("ru");
    });
    document.getElementById("uiLangEnBtn")?.addEventListener("click", () => {
        applyUiLanguage("en");
    });
}

function renderSaveStatus(lang) {
    const statusEl = document.getElementById("resSaveStatus");
    if (!statusEl) return;
    const t = I18N[lang || state.uiLang || "ru"] || I18N.ru;
    if (state.lastSaveStatusType === "guest") {
        statusEl.textContent = t.guestSaveNotice;
    } else if (state.lastSaveStatusType === "success") {
        statusEl.textContent = t.resultSavedSuccess;
    } else if (state.lastSaveStatusType === "error") {
        statusEl.textContent = t.resultSaveError;
    } else if (state.lastSaveStatusType === "network") {
        statusEl.textContent = t.networkError;
    } else if (state.lastSaveStatusType === "pending") {
        statusEl.textContent = "...";
    }
}

function applyUiLanguage(lang) {
    state.uiLang = lang;
    localStorage.setItem("tt_ui_lang", lang);

    document.getElementById("uiLangRuBtn")?.classList.toggle("active", lang === "ru");
    document.getElementById("uiLangEnBtn")?.classList.toggle("active", lang === "en");

    const t = I18N[lang] || I18N.ru;

    const navTyping = document.getElementById("navTypingBtn");
    if (navTyping) navTyping.textContent = t.navTyping;

    const navLeaderboard = document.getElementById("navLeaderboardBtn");
    if (navLeaderboard) navLeaderboard.textContent = t.navLeaderboard;

    const navAdmin = document.getElementById("navAdminBtn");
    if (navAdmin) navAdmin.textContent = t.navAdmin;

    document.querySelectorAll('.pill[data-group="mode"]').forEach(p => {
        const val = p.getAttribute("data-value");
        if (val === "Words") p.textContent = t.modeWords;
        else if (val === "Text") p.textContent = t.modeText;
    });

    document.querySelectorAll('.pill[data-group="diff"]').forEach(p => {
        const val = p.getAttribute("data-value");
        if (val === "Beginner") p.textContent = t.diffBeginner;
        else if (val === "Intermediate") p.textContent = t.diffIntermediate;
        else if (val === "Advanced") p.textContent = t.diffAdvanced;
    });

    const restartBtn = document.getElementById("restartBtn");
    if (restartBtn) restartBtn.textContent = t.restart;

    const metricLabels = document.querySelectorAll("#typingView .metrics-grid .metric-card .metric-label");
    if (metricLabels.length >= 5) {
        metricLabels[0].textContent = t.metricNetWpm;
        metricLabels[1].textContent = t.metricCpm;
        metricLabels[2].textContent = t.metricAccuracy;
        metricLabels[3].textContent = t.metricErrors;
        metricLabels[4].textContent = t.metricTime;
    }

    const resChartTitleEl = document.getElementById("resChartTitle");
    if (resChartTitleEl) resChartTitleEl.textContent = t.resChartTitle;
    const nextTestBtnTextEl = document.getElementById("nextTestBtnText");
    if (nextTestBtnTextEl) nextTestBtnTextEl.textContent = t.nextTestBtnText;
    const nextTestBtn = document.getElementById("nextTestBtn");
    if (nextTestBtn) nextTestBtn.title = t.nextTestBtnTitle;
    const resWpmLabelEl = document.getElementById("resWpmLabel");
    if (resWpmLabelEl) resWpmLabelEl.textContent = t.resWpmStatLabel;
    const resAccLabelEl = document.getElementById("resAccLabel");
    if (resAccLabelEl) resAccLabelEl.textContent = t.resAccStatLabel;
    const resRhythmLabelEl = document.getElementById("resRhythmLabel");
    if (resRhythmLabelEl) resRhythmLabelEl.textContent = t.resRhythmStatLabel;
    const resCpmLabelEl = document.getElementById("resCpmLabel");
    if (resCpmLabelEl) resCpmLabelEl.textContent = t.resCpmStatLabel;
    const resTimeLabelEl = document.getElementById("resTimeLabel");
    if (resTimeLabelEl) resTimeLabelEl.textContent = t.resTimeStatLabel;
    const resErrorsLabelEl = document.getElementById("resErrorsLabel");
    if (resErrorsLabelEl) resErrorsLabelEl.textContent = t.resErrorsStatLabel;

    renderSaveStatus(lang);
    if (state.isCompleted) {
        drawSessionSpeedChart(state.speedHistory, state.sessionErrors);
    }

    const leadH2 = document.querySelector("#leaderboardView .view-header h2");
    if (leadH2) leadH2.textContent = t.leadTitle;

    const leadFilterSpans = document.querySelectorAll("#leaderboardView .header-filters .filter-item span");
    if (leadFilterSpans.length >= 3) {
        leadFilterSpans[0].textContent = t.filterMode;
        leadFilterSpans[1].textContent = t.filterDiff;
        leadFilterSpans[2].textContent = t.filterLang;
    }

    const exportBtn = document.getElementById("exportExcelBtn");
    if (exportBtn) exportBtn.textContent = t.exportExcel;

    const leadHeaders = document.querySelectorAll("#leaderboardView .data-table th");
    if (leadHeaders.length >= 9) {
        leadHeaders[0].textContent = t.colRank;
        leadHeaders[1].textContent = t.colUser;
        leadHeaders[2].textContent = t.colMode;
        leadHeaders[3].textContent = t.colDiff;
        leadHeaders[4].textContent = t.colLang;
        leadHeaders[5].textContent = t.colWpm;
        leadHeaders[6].textContent = t.colCpm;
        leadHeaders[7].textContent = t.colAccuracy;
        leadHeaders[8].textContent = t.colTests;
    }

    const profBackBtn = document.getElementById("profileBackBtn");
    if (profBackBtn) profBackBtn.textContent = t.backBtn;

    const delAccountBtn = document.getElementById("deleteAccountBtn");
    if (delAccountBtn) delAccountBtn.textContent = t.profDeleteAccount;

    const profFilterSpans = document.querySelectorAll("#profileView .filter-bar .filter-item span");
    if (profFilterSpans.length >= 3) {
        profFilterSpans[0].textContent = t.filterMode;
        profFilterSpans[1].textContent = t.filterDiff;
        profFilterSpans[2].textContent = t.filterLang;
    }

    const profMetricLabels = document.querySelectorAll("#profileView .profile-top-grid .metric-card .metric-label");
    if (profMetricLabels.length >= 3) {
        profMetricLabels[0].textContent = t.profAvgSpeed;
        profMetricLabels[1].textContent = t.profAvgAcc;
        profMetricLabels[2].textContent = t.profTests;
    }

    const profChartsTitle = document.getElementById("profChartsTitle");
    if (profChartsTitle) profChartsTitle.textContent = t.profChartsTitle;

    const profSpeedChartTitle = document.getElementById("profSpeedChartTitle");
    if (profSpeedChartTitle) profSpeedChartTitle.textContent = t.profChartSpeed;

    const profAccChartTitle = document.getElementById("profAccChartTitle");
    if (profAccChartTitle) profAccChartTitle.textContent = t.profChartAcc;

    const profHistTitle = document.getElementById("profHistTitle");
    if (profHistTitle) profHistTitle.textContent = t.profHistoryTitle;

    const profHistHeaders = document.querySelectorAll("#profileHistoryTable th");
    if (profHistHeaders.length >= 9) {
        profHistHeaders[0].textContent = t.colDate;
        profHistHeaders[1].textContent = t.colMode;
        profHistHeaders[2].textContent = t.colDiff;
        profHistHeaders[3].textContent = t.colLang;
        profHistHeaders[4].textContent = t.colWpm;
        profHistHeaders[5].textContent = t.colCpm;
        profHistHeaders[6].textContent = t.colAccuracy;
        profHistHeaders[7].textContent = t.colErrors;
        profHistHeaders[8].textContent = t.colTime;
    }

    renderProfileUserCard();

    const adminH2 = document.querySelector("#adminView .view-header h2");
    if (adminH2) adminH2.textContent = t.adminTitle;

    const adminTabUsers = document.querySelector('.admin-tab-btn[data-tab="users"]');
    if (adminTabUsers) adminTabUsers.textContent = t.adminUsersTab;

    const userSearchInput = document.getElementById("adminUserSearchInput");
    if (userSearchInput) userSearchInput.placeholder = t.adminUserSearchPlaceholder;

    const adminTabDicts = document.querySelector('.admin-tab-btn[data-tab="dictionaries"]');
    if (adminTabDicts) adminTabDicts.textContent = t.adminDictTab;

    const exportJsonBtn = document.getElementById("exportJsonBtn");
    if (exportJsonBtn) exportJsonBtn.textContent = t.adminJsonExport;

    const importJsonBtn = document.getElementById("importJsonBtn");
    if (importJsonBtn) importJsonBtn.textContent = t.adminJsonImport;

    const addDictH3 = document.getElementById("addDictFormTitle");
    if (addDictH3) addDictH3.textContent = t.adminAddDictTitle;

    const newDictTitleInput = document.getElementById("newDictTitle");
    if (newDictTitleInput) newDictTitleInput.placeholder = t.dictTitlePlaceholder;

    const newDictContentInput = document.getElementById("newDictContent");
    if (newDictContentInput) newDictContentInput.placeholder = t.dictContentPlaceholder;

    const addDictBtn = document.getElementById("addDictBtn");
    if (addDictBtn) addDictBtn.textContent = t.adminAddDictBtn;

    const dictTableH3 = document.getElementById("adminDictsTitle");
    if (dictTableH3) dictTableH3.textContent = t.adminExistingDicts;

    const adminUsersHeaders = document.querySelectorAll("#adminUsersTable th");
    if (adminUsersHeaders.length >= 7) {
        adminUsersHeaders[0].textContent = t.colId;
        adminUsersHeaders[1].textContent = t.colUsername;
        adminUsersHeaders[2].textContent = t.colEmail;
        adminUsersHeaders[3].textContent = t.colRole;
        adminUsersHeaders[4].textContent = t.colStatus;
        adminUsersHeaders[5].textContent = t.colRegDate;
        adminUsersHeaders[6].textContent = t.colActions;
    }

    const adminDictHeaders = document.querySelectorAll("#adminDictsTable th");
    if (adminDictHeaders.length >= 7) {
        adminDictHeaders[0].textContent = t.colId;
        adminDictHeaders[1].textContent = t.colTitle;
        adminDictHeaders[2].textContent = t.colCategory;
        adminDictHeaders[3].textContent = t.colLang;
        adminDictHeaders[4].textContent = t.colDiff;
        adminDictHeaders[5].textContent = t.colSymbols;
        adminDictHeaders[6].textContent = t.colStatus;
        if (adminDictHeaders.length >= 8) {
            adminDictHeaders[7].textContent = t.colActions;
        }
    }

    const modeOptions = document.querySelectorAll("#leadFilterMode option, #profFilterMode option, #newDictCategory option, #editDictCategory option");
    modeOptions.forEach(opt => {
        if (opt.value === "Words") opt.textContent = t.modeWords;
        if (opt.value === "Text") opt.textContent = t.modeText;
    });

    const diffOptions = document.querySelectorAll("#leadFilterDiff option, #profFilterDiff option, #newDictDiff option, #editDictDiff option");
    diffOptions.forEach(opt => {
        if (opt.value === "Beginner") opt.textContent = t.diffBeginner;
        if (opt.value === "Intermediate") opt.textContent = t.diffIntermediate;
        if (opt.value === "Advanced") opt.textContent = t.diffAdvanced;
    });

    applyDictModalLanguage(t);
    if (state.emptyDictMessage && !state.currentDictionary) {
        state.emptyDictMessage = t.dictNotFound;
        renderTypingArea();
    }

    const testCompleteTitle = document.getElementById("modalTestCompleteTitle");
    if (testCompleteTitle) testCompleteTitle.textContent = t.testCompleteTitle;

    const modalNetWpmLabel = document.getElementById("modalNetWpmLabel");
    if (modalNetWpmLabel) modalNetWpmLabel.textContent = t.modalNetWpmLabel;

    const modalAccuracyLabel = document.getElementById("modalAccuracyLabel");
    if (modalAccuracyLabel) modalAccuracyLabel.textContent = t.modalAccuracyLabel;

    const modalConsistencyLabel = document.getElementById("modalConsistencyLabel");
    if (modalConsistencyLabel) modalConsistencyLabel.textContent = t.modalConsistencyLabel;

    const modalCloseBtn = document.getElementById("modalCloseBtn");
    if (modalCloseBtn) modalCloseBtn.textContent = t.tryAgainBtn;

    const tabLoginBtn = document.getElementById("tabLoginBtn");
    if (tabLoginBtn) tabLoginBtn.textContent = t.authTabLogin;

    const tabRegBtn = document.getElementById("tabRegisterBtn");
    if (tabRegBtn) tabRegBtn.textContent = t.authTabRegister;

    const labelLoginOrEmail = document.getElementById("labelLoginOrEmail");
    if (labelLoginOrEmail) labelLoginOrEmail.textContent = t.authLoginLabel;

    const loginInput = document.getElementById("loginInput");
    if (loginInput) loginInput.placeholder = t.authLoginPlaceholder;

    const labelLoginPassword = document.getElementById("labelLoginPassword");
    if (labelLoginPassword) labelLoginPassword.textContent = t.authPassLabel;

    const loginPasswordInput = document.getElementById("loginPasswordInput");
    if (loginPasswordInput) loginPasswordInput.placeholder = t.authPassPlaceholder;

    const submitLoginBtn = document.getElementById("submitLoginBtn");
    if (submitLoginBtn) submitLoginBtn.textContent = t.loginBtn;

    const guestLoginBtn = document.getElementById("guestLoginBtn");
    if (guestLoginBtn) guestLoginBtn.textContent = t.guestLoginBtn;

    const labelRegUsername = document.getElementById("labelRegUsername");
    if (labelRegUsername) labelRegUsername.textContent = t.regUsernameLabel;

    const regUsernameInput = document.getElementById("regUsernameInput");
    if (regUsernameInput) regUsernameInput.placeholder = t.regUsernamePlaceholder;

    const labelRegEmail = document.getElementById("labelRegEmail");
    if (labelRegEmail) labelRegEmail.textContent = t.regEmailLabel;

    const regEmailInput = document.getElementById("regEmailInput");
    if (regEmailInput) regEmailInput.placeholder = t.regEmailPlaceholder;

    const labelRegPassword = document.getElementById("labelRegPassword");
    if (labelRegPassword) labelRegPassword.textContent = t.regPassLabel;

    const regPasswordInput = document.getElementById("regPasswordInput");
    if (regPasswordInput) regPasswordInput.placeholder = t.regPassPlaceholder;

    const labelRegPasswordConfirm = document.getElementById("labelRegPasswordConfirm");
    if (labelRegPasswordConfirm) labelRegPasswordConfirm.textContent = t.regConfirmPassLabel;

    const regPasswordConfirmInput = document.getElementById("regPasswordConfirmInput");
    if (regPasswordConfirmInput) regPasswordConfirmInput.placeholder = t.regConfirmPassPlaceholder;

    const reqEmailCodeBtn = document.getElementById("requestEmailCodeBtn");
    if (reqEmailCodeBtn) reqEmailCodeBtn.textContent = t.requestCodeBtn;

    const labelVerificationCode = document.getElementById("labelVerificationCode");
    if (labelVerificationCode) labelVerificationCode.textContent = t.codeFromEmailLabel;

    const timerCountdownPrefix = document.getElementById("timerCountdownPrefix");
    if (timerCountdownPrefix) timerCountdownPrefix.textContent = t.remainingTimePrefix;

    const confirmRegCodeBtn = document.getElementById("confirmRegCodeBtn");
    if (confirmRegCodeBtn) confirmRegCodeBtn.textContent = t.completeRegBtn;

    const backToRegBtn = document.getElementById("backToRegInputsBtn");
    if (backToRegBtn) backToRegBtn.textContent = t.changeDataBtn;

    updateUserBadge();

    if (state.currentView === "leaderboard") loadLeaderboard();
    if (state.currentView === "profile") filterAndRenderProfile();
    if (state.currentView === "admin") loadAdminData();
}

function initNavigation() {
    const navButtons = document.querySelectorAll(".nav-link");
    navButtons.forEach(btn => {
        btn.addEventListener("click", () => {
            const targetView = btn.getAttribute("data-view");
            switchView(targetView);
        });
    });

    document.getElementById("logoBtn")?.addEventListener("click", () => {
        switchView("typing");
    });

    document.getElementById("userBadge")?.addEventListener("click", () => {
        if (state.currentUser && state.currentUser.userId > 0) {
            switchView("profile");
        } else {
            const modal = document.getElementById("authModal");
            if (modal) modal.classList.add("active");
        }
    });
}

function switchView(viewName) {
    if (viewName !== "typing" && state.startTime && !state.isCompleted) {
        resetSession();
    }

    state.currentView = viewName;
    document.querySelectorAll(".view-section").forEach(sec => sec.classList.remove("active"));
    document.querySelectorAll(".nav-link").forEach(link => {
        link.classList.toggle("active", link.getAttribute("data-view") === viewName);
    });

    const targetSection = document.getElementById(viewName + "View");
    if (targetSection) targetSection.classList.add("active");

    if (viewName === "typing") {
        if (state.dictionariesDirty) {
            state.dictionariesDirty = false;
            loadDictionaryAndRestart(true);
            return;
        }
        if (!state.isCompleted) {
            document.getElementById("typingArea")?.focus();
        }
    } else if (viewName === "leaderboard") {
        loadLeaderboard();
    } else if (viewName === "profile") {
        state.viewingOtherUser = null;
        loadUserProfile(state.currentUser.userId);
    } else if (viewName === "admin") {
        loadAdminData();
    }
}

function updateUserBadge() {
    const userBadge = document.getElementById("userBadge");
    const badgeName = document.getElementById("userBadgeName");
    const authBtn = document.getElementById("authActionBtn");
    const adminLink = document.querySelector(".nav-link.admin-only");
    const t = I18N[state.uiLang || "ru"] || I18N.ru;

    if (state.currentUser && state.currentUser.userId > 0) {
        if (userBadge) userBadge.style.display = "flex";
        if (badgeName) badgeName.textContent = state.currentUser.username;
        if (authBtn) authBtn.textContent = t.logoutBtn;
        if (adminLink) adminLink.style.display = state.currentUser.isAdmin ? "inline-block" : "none";
    } else {
        if (userBadge) userBadge.style.display = "none";
        if (authBtn) authBtn.textContent = t.loginBtn;
        if (adminLink) adminLink.style.display = "none";
    }
}

function initPillControls() {
    document.querySelectorAll(".pill").forEach(pill => {
        pill.addEventListener("click", () => {
            const group = pill.getAttribute("data-group");
            const val = pill.getAttribute("data-value");

            document.querySelectorAll(`.pill[data-group="${group}"]`).forEach(p => p.classList.remove("active"));
            pill.classList.add("active");

            if (group === "mode") state.selectedMode = val;
            if (group === "lang") state.selectedLang = val;
            if (group === "diff") state.selectedDiff = val;

            loadDictionaryAndRestart();
        });
    });

    document.getElementById("restartBtn")?.addEventListener("click", () => {
        loadDictionaryAndRestart();
    });
}

let lastRestartClickTime = 0;
let spamClickCount = 0;
let spamCooldownUntil = 0;
const dictionaryCache = {};

function clearDictionaryCache() {
    for (const key in dictionaryCache) {
        delete dictionaryCache[key];
    }
}

function pickDictionaryFromPool(dictList) {
    if (!dictList || dictList.length === 0) return null;
    if (dictList.length === 1) return dictList[0];
    return dictList[Math.floor(Math.random() * dictList.length)];
}

function triggerDiscordShake(targetEl) {
    const el = targetEl || document.getElementById("typingView");
    if (!el) return;
    el.classList.remove("shake-discord");
    void el.offsetWidth;
    el.classList.add("shake-discord");
    setTimeout(() => {
        el.classList.remove("shake-discord");
    }, 450);
}

async function loadDictionaryAndRestart(forceFetch = false) {
    const t = I18N[state.uiLang || "ru"] || I18N.ru;
    const now = Date.now();

    if (now < spamCooldownUntil) {
        triggerDiscordShake();
        showToast(t.spamWarning || "Поубавь свой пыл! Сервер не успевает за твоими пальцами.", "info");
        return;
    }

    if (now - lastRestartClickTime < 320) {
        spamClickCount++;
        if (spamClickCount >= 2) {
            spamCooldownUntil = now + 1200;
            triggerDiscordShake();
            showToast(t.spamWarning || "Поубавь свой пыл! Сервер не успевает за твоими пальцами.", "info");
            return;
        }
    } else {
        spamClickCount = 0;
    }
    lastRestartClickTime = now;

    const cacheKey = `${state.selectedLang}_${state.selectedDiff}_${state.selectedMode}`;

    if (!forceFetch && dictionaryCache[cacheKey] && dictionaryCache[cacheKey].length > 0) {
        const chosen = pickDictionaryFromPool(dictionaryCache[cacheKey]);
        state.currentDictionary = chosen;
        generateSessionText(state.currentDictionary);
        return;
    }

    try {
        const url = `${API_BASE}/api/dictionaries?language=${encodeURIComponent(state.selectedLang)}&difficulty=${encodeURIComponent(state.selectedDiff)}&category=${encodeURIComponent(state.selectedMode)}`;
        const res = await apiFetch(url);

        if (res.status === 429) {
            return;
        }

        const dicts = unwrap(await res.json());

        if (dicts && dicts.length > 0) {
            const list = Array.isArray(dicts) ? dicts : [dicts];
            dictionaryCache[cacheKey] = list;
            const chosen = pickDictionaryFromPool(list);
            state.emptyDictMessage = null;
            state.currentDictionary = chosen;
            generateSessionText(chosen);
        } else {
            state.currentDictionary = null;
            state.targetText = "";
            state.emptyDictMessage = t.dictNotFound;
            resetSession();
        }
    } catch {
        state.currentDictionary = null;
        state.targetText = "";
        state.emptyDictMessage = t.dictConnError;
        resetSession();
    }
}

function generateSessionText(dict) {
    state.emptyDictMessage = null;
    if (dict.category === "Words") {
        const rawWords = (dict.textContent || "").split(/\s+/).filter(w => w.length > 0);
        if (rawWords.length === 0) {
            state.targetText = "";
        } else {
            const poolSize = 30;
            const selected = [];
            for (let i = 0; i < poolSize; i++) {
                const rnd = rawWords[Math.floor(Math.random() * rawWords.length)];
                selected.push(rnd);
            }
            state.targetText = selected.join(" ");
        }
    } else {
        state.targetText = (dict.textContent || "").trim().replace(/\r?\n+/g, " ");
    }

    resetSession();
}

function resetSession() {
    clearInterval(state.timerInterval);
    state.currentIndex = 0;
    state.charStatuses = new Array(state.targetText.length).fill("pending");
    state.startTime = null;
    state.endTime = null;
    state.isCompleted = false;
    state.errorCount = 0;
    state.sessionErrors = [];
    state.substitutionsCount = 0;
    state.insertionsCount = 0;
    state.deletionsCount = 0;
    state.lastSaveStatusType = null;
    state.speedHistory = [];
    state.telemetry = [];
    state.typedHistory = [];
    state.currentTypedChars = [];
    state.activeKeyDowns = {};
    state.lastKeyUpTime = null;

    const resultsCard = document.getElementById("resultsCard");
    if (resultsCard) resultsCard.style.display = "none";

    const controlCard = document.querySelector(".control-card");
    if (controlCard) controlCard.style.display = "flex";

    const typingContainer = document.querySelector(".typing-container");
    if (typingContainer) typingContainer.style.display = "flex";

    const metricsGrid = document.querySelector(".metrics-grid");
    if (metricsGrid) metricsGrid.style.display = "grid";

    document.getElementById("metricNetWpm").textContent = "0";
    document.getElementById("metricCpm").textContent = "0";
    document.getElementById("metricAccuracy").textContent = "100%";
    document.getElementById("metricErrors").textContent = "0";
    document.getElementById("metricTime").textContent = "0.0";
    document.getElementById("typingProgressBar").style.width = "0%";

    renderTypingArea();

    const area = document.getElementById("typingArea");
    area?.focus();
}

function renderTypingArea() {
    const container = document.getElementById("wordsContainer");
    if (!container) return;
    container.innerHTML = "";

    const text = state.targetText || "";
    if (!text) {
        if (state.emptyDictMessage) {
            const msgSpan = document.createElement("span");
            msgSpan.className = "empty-dict-msg";
            msgSpan.textContent = state.emptyDictMessage;
            container.appendChild(msgSpan);
        }
        return;
    }

    const words = text.split(" ");
    let charOffset = 0;

    words.forEach((word, wIdx) => {
        const wordSpan = document.createElement("span");
        wordSpan.className = "word";

        for (let i = 0; i < word.length; i++) {
            const cIdx = charOffset + i;
            const charSpan = document.createElement("span");
            charSpan.className = "char";
            charSpan.textContent = word[i];
            charSpan.id = "ch-" + cIdx;

            const st = state.charStatuses[cIdx];
            if (st === "correct") charSpan.classList.add("correct");
            else if (st === "incorrect") charSpan.classList.add("incorrect");
            if (cIdx === state.currentIndex && !state.isCompleted) charSpan.classList.add("current");

            wordSpan.appendChild(charSpan);
        }

        charOffset += word.length;

        if (wIdx < words.length - 1) {
            const spaceIdx = charOffset;
            const spaceSpan = document.createElement("span");
            spaceSpan.className = "char char-space";
            spaceSpan.innerHTML = "&nbsp;";
            spaceSpan.id = "ch-" + spaceIdx;

            const st = state.charStatuses[spaceIdx];
            if (st === "correct") spaceSpan.classList.add("correct");
            else if (st === "incorrect") spaceSpan.classList.add("incorrect");
            if (spaceIdx === state.currentIndex && !state.isCompleted) spaceSpan.classList.add("current");

            wordSpan.appendChild(spaceSpan);
            charOffset += 1;
        }

        container.appendChild(wordSpan);
    });

    const activeEl = document.getElementById("ch-" + state.currentIndex);
    if (activeEl) {
        activeEl.scrollIntoView({ block: "nearest", inline: "nearest" });
    }
}

function initTypingEngine() {
    const area = document.getElementById("typingArea");

    area?.addEventListener("click", () => area.focus());

    window.addEventListener("keydown", (e) => {
        if (state.currentView !== "typing") return;

        const activeTag = document.activeElement ? document.activeElement.tagName : "";
        if (activeTag === "INPUT" || activeTag === "TEXTAREA" || activeTag === "SELECT") return;

        if (document.querySelector(".modal-overlay.active")) return;

        if (e.key === "Tab") {
            e.preventDefault();
            loadDictionaryAndRestart();
            return;
        }

        if (!state.currentDictionary || state.isCompleted || !state.targetText) return;

        const now = Date.now();
        if (!state.activeKeyDowns[e.code]) {
            state.activeKeyDowns[e.code] = now;
        }

        if (e.key === "Backspace" && e.ctrlKey) {
            e.preventDefault();
            handleCtrlBackspace();
            return;
        }

        if (e.key === "Backspace") {
            e.preventDefault();
            handleBackspace();
            return;
        }

        if (e.key.length === 1 && !e.ctrlKey && !e.altKey && !e.metaKey) {
            e.preventDefault();
            handleCharacterInput(e.key, e);
        }
    });

    window.addEventListener("keyup", (e) => {
        if (state.currentView !== "typing") return;
        const now = Date.now();
        state.lastKeyUpTime = now;
        if (state.activeKeyDowns[e.code]) {
            const dwell = Math.max(15, Math.min(1500, now - state.activeKeyDowns[e.code]));
            delete state.activeKeyDowns[e.code];

            if (state.telemetry.length > 0) {
                const last = state.telemetry[state.telemetry.length - 1];
                const code = e.keyCode || e.which || 0;
                if ((last.keyCode === code || last.keyCode === 0) && last.dwellTimeMs === 65) {
                    last.dwellTimeMs = dwell;
                }
            }
        }
    });

    document.getElementById("nextTestBtn")?.addEventListener("click", () => {
        loadDictionaryAndRestart();
    });
}

function handleCharacterInput(char, e) {
    const now = Date.now();
    if (!state.startTime) {
        state.startTime = now;
        state.timerInterval = setInterval(updateLiveMetrics, 100);
    }

    const expected = state.targetText[state.currentIndex];
    const isCorrect = (char === expected);

    state.currentTypedChars[state.currentIndex] = char;
    state.typedHistory.push(char);

    const flightTimeMs = state.lastKeyUpTime ? Math.max(0, Math.min(3000, now - state.lastKeyUpTime)) : 0;
    const keyCode = e ? (e.keyCode || e.which || char.charCodeAt(0)) : char.charCodeAt(0);

    state.telemetry.push({
        charIndex: state.currentIndex,
        expectedChar: expected,
        actualChar: char,
        isCorrect: isCorrect,
        dwellTimeMs: 65,
        flightTimeMs: flightTimeMs,
        keyCode: keyCode,
        timestampOffsetMs: now - state.startTime
    });

    if (isCorrect) {
        state.charStatuses[state.currentIndex] = "correct";
    } else {
        state.charStatuses[state.currentIndex] = "incorrect";
        state.errorCount++;
        state.sessionErrors.push({
            timeOffsetMs: now - state.startTime,
            charIndex: state.currentIndex,
            expected: expected,
            actual: char
        });
    }

    state.currentIndex++;
    updateCharDisplay(state.currentIndex - 1);
    updateCharDisplay(state.currentIndex);

    const progress = (state.currentIndex / state.targetText.length) * 100;
    document.getElementById("typingProgressBar").style.width = progress + "%";

    updateLiveMetrics();

    if (state.currentIndex >= state.targetText.length) {
        finishSession();
    }
}

function handleBackspace() {
    if (state.currentIndex <= 0) return;

    state.currentIndex--;
    state.charStatuses[state.currentIndex] = "pending";
    state.currentTypedChars.length = state.currentIndex;
    updateCharDisplay(state.currentIndex);
    updateCharDisplay(state.currentIndex + 1);

    const progress = (state.currentIndex / state.targetText.length) * 100;
    document.getElementById("typingProgressBar").style.width = progress + "%";
    updateLiveMetrics();
}

function handleCtrlBackspace() {
    if (state.currentIndex <= 0) return;

    let target = state.currentIndex;
    while (target > 0 && state.targetText[target] === " ") {
        target--;
    }
    while (target > 0 && state.targetText[target - 1] !== " ") {
        target--;
    }

    for (let i = target; i < state.currentIndex; i++) {
        state.charStatuses[i] = "pending";
        updateCharDisplay(i);
    }

    const prevIndex = state.currentIndex;
    state.currentIndex = target;
    state.currentTypedChars.length = state.currentIndex;
    updateCharDisplay(prevIndex);
    updateCharDisplay(state.currentIndex);

    const progress = (state.currentIndex / state.targetText.length) * 100;
    document.getElementById("typingProgressBar").style.width = progress + "%";
    updateLiveMetrics();
}

function updateCharDisplay(idx) {
    const el = document.getElementById("ch-" + idx);
    if (!el) return;

    el.classList.remove("correct", "incorrect", "current");
    const st = state.charStatuses[idx];
    if (st === "correct") el.classList.add("correct");
    if (st === "incorrect") el.classList.add("incorrect");
    if (idx === state.currentIndex && !state.isCompleted) {
        el.classList.add("current");
        el.scrollIntoView({ block: "nearest", inline: "nearest", behavior: "smooth" });
    }
}

function updateLiveMetrics() {
    if (!state.startTime) {
        return {
            netWpm: 0,
            grossWpm: 0,
            cpm: 0,
            accuracy: 100,
            elapsedSec: 0,
            totalErrorsCommitted: 0,
            unfixedErrors: 0,
            fixedErrors: 0
        };
    }

    const now = state.endTime || Date.now();
    const elapsedSec = Math.max(0.1, (now - state.startTime) / 1000);
    const elapsedMin = elapsedSec / 60;

    let unfixedErrors = 0;
    let correctCount = 0;
    for (let i = 0; i < state.currentIndex; i++) {
        if (state.charStatuses[i] === "correct") correctCount++;
        else if (state.charStatuses[i] === "incorrect") unfixedErrors++;
    }

    const totalErrorsCommitted = (state.sessionErrors && state.sessionErrors.length > 0) ? state.sessionErrors.length : state.errorCount;
    const fixedErrors = Math.max(0, totalErrorsCommitted - unfixedErrors);

    // Weighted penalty: unfixed errors carry double weight (2.0) compared to fixed errors (1.0).
    // Even if all errors are erased and corrected, accuracy penalizes the fixed errors so it does not falsely return to 100%.
    const totalEffectiveInputs = state.currentIndex + fixedErrors;
    let accuracy = 100;
    if (totalEffectiveInputs > 0) {
        const errorPenalty = (fixedErrors * 1.0) + (unfixedErrors * 2.0);
        accuracy = Math.max(0, Math.min(100, ((totalEffectiveInputs - errorPenalty) / totalEffectiveInputs) * 100));
    }

    const grossWpm = (state.currentIndex / 5) / elapsedMin;
    const netWpm = Math.max(0, grossWpm * (accuracy / 100));
    const cpm = (state.currentIndex / elapsedMin);

    document.getElementById("metricNetWpm").textContent = Math.round(netWpm);
    document.getElementById("metricCpm").textContent = Math.round(cpm);
    document.getElementById("metricAccuracy").textContent = accuracy.toFixed(1) + "%";
    document.getElementById("metricErrors").textContent = totalErrorsCommitted;
    document.getElementById("metricTime").textContent = elapsedSec.toFixed(1);

    state.speedHistory.push(netWpm);

    return { netWpm, grossWpm, cpm, accuracy, elapsedSec, totalErrorsCommitted, unfixedErrors, fixedErrors };
}

async function finishSession() {
    clearInterval(state.timerInterval);
    state.endTime = Date.now();
    state.isCompleted = true;

    const metrics = updateLiveMetrics();
    const consistency = computeConsistency(state.speedHistory);
    const t = I18N[state.uiLang || "ru"] || I18N.ru;

    const controlCard = document.querySelector(".control-card");
    if (controlCard) controlCard.style.display = "none";

    const typingContainer = document.querySelector(".typing-container");
    if (typingContainer) typingContainer.style.display = "none";
    const metricsGrid = document.querySelector(".metrics-grid");
    if (metricsGrid) metricsGrid.style.display = "none";

    const resultsCard = document.getElementById("resultsCard");
    if (resultsCard) resultsCard.style.display = "flex";

    const resHeroWpm = document.getElementById("resHeroWpm");
    if (resHeroWpm) resHeroWpm.textContent = Math.round(metrics.netWpm);

    const resHeroAcc = document.getElementById("resHeroAcc");
    if (resHeroAcc) resHeroAcc.textContent = metrics.accuracy.toFixed(1) + "%";

    const resHeroConsistency = document.getElementById("resHeroConsistency");
    if (resHeroConsistency) resHeroConsistency.textContent = consistency.toFixed(1) + "%";

    const resHeroCpm = document.getElementById("resHeroCpm");
    if (resHeroCpm) resHeroCpm.textContent = Math.round(metrics.cpm);

    const resHeroTime = document.getElementById("resHeroTime");
    if (resHeroTime) resHeroTime.textContent = metrics.elapsedSec.toFixed(1) + "s";

    const resHeroErrors = document.getElementById("resHeroErrors");
    if (resHeroErrors) resHeroErrors.textContent = metrics.totalErrorsCommitted;

    drawSessionSpeedChart(state.speedHistory, state.sessionErrors);

    if (state.currentUser.userId > 0 && state.currentDictionary) {
        state.lastSaveStatusType = "pending";
        renderSaveStatus();
        try {
            const body = {
                userId: state.currentUser.userId,
                dictionaryId: state.currentDictionary.dictionaryId,
                grossWpm: metrics.grossWpm,
                netWpm: metrics.netWpm,
                cpm: metrics.cpm,
                accuracy: metrics.accuracy,
                errorCount: metrics.totalErrorsCommitted,
                durationSeconds: metrics.elapsedSec
            };
            const res = await apiFetch(`${API_BASE}/api/sessions`, {
                method: "POST",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify(body)
            });
            if (res.ok) {
                const sessionJson = await res.json();
                const sessionData = unwrap(sessionJson);
                state.lastSaveStatusType = "success";
                renderSaveStatus();

                const resultId = sessionData?.resultId || sessionData?.ResultId;
                if (resultId && state.telemetry.length > 0) {
                    apiFetch(`${API_BASE}/api/sessions/telemetry`, {
                        method: "POST",
                        headers: { "Content-Type": "application/json" },
                        body: JSON.stringify({
                            resultId: resultId,
                            telemetry: state.telemetry
                        })
                    }).catch(() => { });
                }
            } else {
                state.lastSaveStatusType = "error";
                renderSaveStatus();
            }
        } catch {
            state.lastSaveStatusType = "network";
            renderSaveStatus();
        }
    } else {
        state.lastSaveStatusType = "guest";
        renderSaveStatus();
    }
}

function drawSessionSpeedChart(history, errors) {
    const svg = document.getElementById("sessionSpeedChartSvg");
    if (!svg) return;
    svg.innerHTML = "";

    const rawPoints = (history && history.length > 0)
        ? history.map(v => (Number.isFinite(v) ? v : 0))
        : [0, 0];
    if (rawPoints.length === 1) rawPoints.push(rawPoints[0]);

    let points = rawPoints;
    if (rawPoints.length > 80) {
        const step = rawPoints.length / 60;
        points = [];
        for (let i = 0; i < 60; i++) {
            points.push(rawPoints[Math.floor(i * step)]);
        }
        points.push(rawPoints[rawPoints.length - 1]);
    }

    const width = 850;
    const height = 250;
    const padLeft = 48;
    const padRight = 24;
    const padTop = 22;
    const padBottom = 28;
    const chartW = width - padLeft - padRight;
    const chartH = height - padTop - padBottom;

    const maxValRaw = Math.max(...points, 20);
    const maxVal = Math.ceil(maxValRaw / 20) * 20;
    const quarterVal = Math.round(maxVal * 0.25);
    const midVal = Math.round(maxVal * 0.5);
    const threeQuarterVal = Math.round(maxVal * 0.75);

    const defs = document.createElementNS("http://www.w3.org/2000/svg", "defs");
    defs.innerHTML = `
        <linearGradient id="sessionSpeedGrad" x1="0" y1="0" x2="0" y2="1">
            <stop offset="0%" stop-color="var(--chart-speed)" stop-opacity="var(--chart-area-opacity)" />
            <stop offset="100%" stop-color="var(--chart-speed)" stop-opacity="0.0" />
        </linearGradient>
    `;
    svg.appendChild(defs);

    const gridLevels = [
        { val: maxVal, y: padTop },
        { val: threeQuarterVal, y: padTop + chartH * 0.25 },
        { val: midVal, y: padTop + chartH * 0.5 },
        { val: quarterVal, y: padTop + chartH * 0.75 },
        { val: 0, y: padTop + chartH }
    ];

    gridLevels.forEach(g => {
        const line = document.createElementNS("http://www.w3.org/2000/svg", "line");
        line.setAttribute("x1", padLeft);
        line.setAttribute("y1", g.y.toFixed(1));
        line.setAttribute("x2", (width - padRight).toFixed(1));
        line.setAttribute("y2", g.y.toFixed(1));
        line.setAttribute("stroke", g.val === 0 ? "var(--chart-axis)" : "var(--chart-grid)");
        if (g.val !== 0) {
            line.setAttribute("stroke-dasharray", "4,4");
        }
        line.setAttribute("stroke-width", "1");
        svg.appendChild(line);

        const text = document.createElementNS("http://www.w3.org/2000/svg", "text");
        text.setAttribute("x", (padLeft - 10).toFixed(1));
        text.setAttribute("y", (g.y + 4).toFixed(1));
        text.setAttribute("text-anchor", "end");
        text.setAttribute("fill", "var(--chart-label)");
        text.setAttribute("font-size", "11");
        text.setAttribute("font-weight", "600");
        text.setAttribute("font-family", "inherit");
        text.textContent = g.val;
        svg.appendChild(text);
    });

    const coords = points.map((rawVal, idx) => {
        const val = Number.isFinite(rawVal) ? rawVal : 0;
        const x = padLeft + (idx / (points.length - 1)) * chartW;
        const normY = Math.max(0, Math.min(1, val / maxVal));
        const y = padTop + chartH - (normY * chartH);
        return { x, y, val };
    });

    const linePathD = coords.reduce((acc, pt, i) => `${acc} ${i === 0 ? "M" : "L"} ${pt.x.toFixed(1)} ${pt.y.toFixed(1)}`, "");
    const areaPathD = `${linePathD} L ${(padLeft + chartW).toFixed(1)} ${(padTop + chartH).toFixed(1)} L ${padLeft.toFixed(1)} ${(padTop + chartH).toFixed(1)} Z`;

    const areaEl = document.createElementNS("http://www.w3.org/2000/svg", "path");
    areaEl.setAttribute("d", areaPathD);
    areaEl.setAttribute("fill", "url(#sessionSpeedGrad)");
    svg.appendChild(areaEl);

    const lineEl = document.createElementNS("http://www.w3.org/2000/svg", "path");
    lineEl.setAttribute("d", linePathD);
    lineEl.setAttribute("fill", "none");
    lineEl.setAttribute("stroke", "var(--chart-speed)");
    lineEl.setAttribute("stroke-width", "2.8");
    lineEl.setAttribute("stroke-linecap", "round");
    lineEl.setAttribute("stroke-linejoin", "round");
    svg.appendChild(lineEl);

    if (coords.length > 0) {
        const last = coords[coords.length - 1];
        const dot = document.createElementNS("http://www.w3.org/2000/svg", "circle");
        dot.setAttribute("cx", last.x.toFixed(1));
        dot.setAttribute("cy", last.y.toFixed(1));
        dot.setAttribute("r", "4.5");
        dot.setAttribute("fill", "var(--chart-speed)");
        dot.setAttribute("stroke", "var(--chart-dot-stroke)");
        dot.setAttribute("stroke-width", "2");
        svg.appendChild(dot);
    }

    const errList = errors || state.sessionErrors || [];
    if (errList.length > 0 && state.startTime && state.endTime) {
        const totalDurationMs = Math.max(1, state.endTime - state.startTime);
        errList.forEach(err => {
            const frac = Math.max(0, Math.min(1, err.timeOffsetMs / totalDurationMs));
            const x = padLeft + frac * chartW;
            const ptIdx = Math.round(frac * (points.length - 1));
            const spd = points[ptIdx] || 0;
            const normY = Math.max(0, Math.min(1, spd / maxVal));
            const y = padTop + chartH - (normY * chartH);

            const errGroup = document.createElementNS("http://www.w3.org/2000/svg", "g");
            errGroup.setAttribute("class", "chart-error-marker");

            const halo = document.createElementNS("http://www.w3.org/2000/svg", "circle");
            halo.setAttribute("class", "marker-halo");
            halo.setAttribute("cx", x.toFixed(1));
            halo.setAttribute("cy", y.toFixed(1));
            halo.setAttribute("r", "6.5");
            halo.setAttribute("fill", "var(--chart-error-halo)");
            errGroup.appendChild(halo);

            const dot = document.createElementNS("http://www.w3.org/2000/svg", "circle");
            dot.setAttribute("class", "marker-dot");
            dot.setAttribute("cx", x.toFixed(1));
            dot.setAttribute("cy", y.toFixed(1));
            dot.setAttribute("r", "3.8");
            dot.setAttribute("fill", "var(--error)");
            dot.setAttribute("stroke", "var(--chart-dot-stroke)");
            dot.setAttribute("stroke-width", "1.8");

            const title = document.createElementNS("http://www.w3.org/2000/svg", "title");
            const errLabel = (state.uiLang === "en") ? "Error" : "Ошибка";
            title.textContent = `${errLabel}: '${err.expected}' → '${err.actual}' (${Math.round(spd)} WPM)`;
            errGroup.appendChild(dot);
            errGroup.appendChild(title);

            svg.appendChild(errGroup);
        });
    }
}

function computeConsistency(history) {
    if (history.length < 2) return 100;
    const avg = history.reduce((a, b) => a + b, 0) / history.length;
    if (avg <= 0) return 100;
    const variance = history.reduce((sum, val) => sum + Math.pow(val - avg, 2), 0) / history.length;
    const stdDev = Math.sqrt(variance);
    const cov = (stdDev / avg) * 100;
    return Math.max(0, Math.min(100, 100 - cov));
}

function initLeaderboardControls() {
    const fMode = document.getElementById("leadFilterMode");
    const fDiff = document.getElementById("leadFilterDiff");
    const fLang = document.getElementById("leadFilterLang");

    [fMode, fDiff, fLang].forEach(el => {
        el?.addEventListener("change", () => loadLeaderboard());
    });

    document.getElementById("exportExcelBtn")?.addEventListener("click", () => {
        const mode = document.getElementById("leadFilterMode")?.value || "";
        const diff = document.getElementById("leadFilterDiff")?.value || "";
        const lang = document.getElementById("leadFilterLang")?.value || "";
        const params = new URLSearchParams();
        if (mode) params.append("category", mode);
        if (diff) params.append("difficulty", diff);
        if (lang) params.append("language", lang);
        window.location.href = `${API_BASE}/api/reports/leaderboard.xlsx?${params.toString()}`;
    });
}

async function loadLeaderboard() {
    const mode = document.getElementById("leadFilterMode")?.value || "";
    const diff = document.getElementById("leadFilterDiff")?.value || "";
    const lang = document.getElementById("leadFilterLang")?.value || "";
    const t = I18N[state.uiLang || "ru"] || I18N.ru;

    const tbody = document.getElementById("leaderboardBody");
    if (!tbody) return;
    tbody.innerHTML = `<tr><td colspan="9" style="text-align:center; padding:20px;">${t.leaderboardLoading}</td></tr>`;

    try {
        const url = `${API_BASE}/api/leaderboard?category=${encodeURIComponent(mode)}&difficulty=${encodeURIComponent(diff)}&language=${encodeURIComponent(lang)}`;
        const res = await apiFetch(url);
        const list = unwrap(await res.json());

        tbody.innerHTML = "";
        if (!list || list.length === 0) {
            tbody.innerHTML = `<tr><td colspan="9" style="text-align:center; padding:20px; color:var(--text-muted);">${t.leaderboardNoData}</td></tr>`;
            return;
        }

        list.forEach((entry, idx) => {
            const rank = idx + 1;
            const rankClass = rank === 1 ? "rank-1" : (rank === 2 ? "rank-2" : (rank === 3 ? "rank-3" : "rank-other"));
            const tr = document.createElement("tr");

            const modeText = entry.category === "Words" ? t.modeWords : (entry.category === "Text" ? t.modeText : entry.category);
            const diffText = entry.difficultyLevel === "Beginner" ? t.diffBeginner : (entry.difficultyLevel === "Intermediate" ? t.diffIntermediate : (entry.difficultyLevel === "Advanced" ? t.diffAdvanced : entry.difficultyLevel));

            tr.innerHTML = `
                <td><span class="rank-badge ${rankClass}">#${rank}</span></td>
                <td><a class="user-link" data-userid="${entry.userId}">${escapeHtml(entry.username)}</a></td>
                <td>${escapeHtml(modeText || "")}</td>
                <td>${escapeHtml(diffText || "")}</td>
                <td>${escapeHtml(formatLanguageCode(entry.languageCode))}</td>
                <td><strong style="color:var(--accent);">${entry.bestNetWpm.toFixed(1)}</strong></td>
                <td>${Math.round(entry.bestCpm)}</td>
                <td style="color:var(--success); font-weight:600;">${entry.bestAccuracy.toFixed(2)}%</td>
                <td>${entry.totalSessionsCompleted}</td>
            `;

            tr.querySelector(".user-link").addEventListener("click", () => {
                loadUserProfile(entry.userId, entry.username);
            });

            tbody.appendChild(tr);
        });
    } catch {
        tbody.innerHTML = `<tr><td colspan="9" style="text-align:center; padding:20px; color:var(--error);">${t.networkError}</td></tr>`;
    }
}

function initProfileControls() {
    const fMode = document.getElementById("profFilterMode");
    const fDiff = document.getElementById("profFilterDiff");
    const fLang = document.getElementById("profFilterLang");

    [fMode, fDiff, fLang].forEach(el => {
        el?.addEventListener("change", () => filterAndRenderProfile());
    });

    document.getElementById("profileBackBtn")?.addEventListener("click", () => {
        switchView("leaderboard");
    });

    document.getElementById("deleteAccountBtn")?.addEventListener("click", async () => {
        const t = I18N[state.uiLang || "ru"] || I18N.ru;
        if (state.currentUser.isAdmin || state.currentUser.username === "admin") {
            showToast(t.adminDeleteForbidden, "error");
            return;
        }
        const confirmed = await showConfirm(t.confirmDeleteSelf, t.actionDelete, t.btnCancel);
        if (!confirmed) return;
        try {
            const res = await apiFetch(`${API_BASE}/api/users/${state.currentUser.userId}`, { method: "DELETE" });
            if (res.ok) {
                showToast(t.accountDeletedSuccess, "success");
                logout();
            } else {
                showToast(t.accountDeleteError, "error");
            }
        } catch {
            showToast(t.networkError, "error");
        }
    });
}

let profileHistoryRaw = [];

async function loadUserProfile(userId, knownUsername) {
    state.currentView = "profile";
    document.querySelectorAll(".view-section").forEach(sec => sec.classList.remove("active"));
    const pView = document.getElementById("profileView");
    if (pView) pView.classList.add("active");
    document.querySelectorAll(".nav-link").forEach(link => link.classList.remove("active"));

    const uid = parseInt(userId, 10);
    const isSelf = (!uid || isNaN(uid) || uid === state.currentUser?.userId);
    const backBtn = document.getElementById("profileBackBtn");
    const deleteBtn = document.getElementById("deleteAccountBtn");
    const t = I18N[state.uiLang || "ru"] || I18N.ru;

    if (backBtn) backBtn.style.display = isSelf ? "none" : "inline-block";
    if (deleteBtn) deleteBtn.style.display = (isSelf && uid > 0 && !state.currentUser?.isAdmin && state.currentUser?.username !== "admin") ? "inline-block" : "none";

    if (!uid || isNaN(uid) || uid <= 0) {
        state.loadedProfileUser = null;
        renderProfileUserCard();
        profileHistoryRaw = [];
        filterAndRenderProfile();
        return;
    }

    try {
        const uRes = await apiFetch(`${API_BASE}/api/users/${uid}`);
        if (uRes.ok) {
            const uData = unwrap(await uRes.json());
            state.loadedProfileUser = uData;
            renderProfileUserCard();
        }

        const hRes = await apiFetch(`${API_BASE}/api/users/${uid}/history?limit=100`);
        const hJson = hRes.ok ? await hRes.json() : [];
        profileHistoryRaw = Array.isArray(hJson) ? hJson : (unwrap(hJson) || []);
        filterAndRenderProfile();
    } catch (err) {
        console.error("Profile load error:", err);
        showToast(t.profileLoadError, "error");
    }
}

function renderProfileUserCard() {
    const t = I18N[state.uiLang || "ru"] || I18N.ru;
    const uName = document.getElementById("profUsername");
    const uRole = document.getElementById("profRoleBadge");
    const uEmail = document.getElementById("profEmail");
    const uReg = document.getElementById("profRegDate");

    const u = state.loadedProfileUser;
    if (!u || !u.userId || u.userId <= 0) {
        if (uName) uName.textContent = state.currentUser?.username || t.guestRole;
        if (uRole) uRole.textContent = t.guestRole;
        if (uEmail) uEmail.textContent = `${t.emailLabel} ${t.emailNotSpecified}`;
        if (uReg) uReg.textContent = `${t.regDateLabel} —`;
    } else {
        if (uName) uName.textContent = u.username;
        if (uRole) uRole.textContent = u.isAdmin ? t.adminRole : t.userRole;
        if (uEmail) uEmail.textContent = `${t.emailLabel} ${u.email || t.emailNotSpecified}`;
        if (uReg) {
            const dt = new Date(u.createdAt).toLocaleDateString(state.uiLang === "en" ? "en-US" : "ru-RU");
            uReg.textContent = `${t.regDateLabel} ${dt}`;
        }
    }
}

function filterAndRenderProfile() {
    const fMode = document.getElementById("profFilterMode").value;
    const fDiff = document.getElementById("profFilterDiff").value;
    const fLang = document.getElementById("profFilterLang").value;
    const t = I18N[state.uiLang || "ru"] || I18N.ru;

    const filtered = profileHistoryRaw.filter(r => {
        const matchMode = (r.modeDisplayName === (fMode === "Words" ? "Слова" : "Текст")) || (r.category === fMode);
        const matchDiff = (r.difficultyDisplayName === (fDiff === "Beginner" ? "Начинающий" : (fDiff === "Intermediate" ? "Средний" : "Профессионал"))) || (r.difficultyLevel === fDiff);
        const matchLang = (r.languageCode === fLang);
        return matchMode && matchDiff && matchLang;
    });

    const tbody = document.getElementById("profileHistoryBody");
    tbody.innerHTML = "";

    if (filtered.length === 0) {
        document.getElementById("profAvgWpm").textContent = "0 WPM";
        document.getElementById("profAvgAcc").textContent = "0%";
        document.getElementById("profTotalTests").textContent = "0";
        tbody.innerHTML = `<tr><td colspan="9" style="text-align:center; padding:20px; color:var(--text-muted);">${t.profNoHistory}</td></tr>`;
        renderEmptyCharts();
        return;
    }

    const avgWpm = Math.round(filtered.reduce((sum, r) => sum + r.netWpm, 0) / filtered.length);
    const avgAcc = (filtered.reduce((sum, r) => sum + r.accuracy, 0) / filtered.length).toFixed(2);

    document.getElementById("profAvgWpm").textContent = `${avgWpm} WPM`;
    document.getElementById("profAvgAcc").textContent = `${avgAcc}%`;
    document.getElementById("profTotalTests").textContent = filtered.length;

    filtered.forEach(r => {
        const tr = document.createElement("tr");
        const dt = new Date(r.createdAt).toLocaleString(state.uiLang === "en" ? "en-US" : "ru-RU", { day: "2-digit", month: "2-digit", hour: "2-digit", minute: "2-digit" });
        const modeText = r.category === "Words" ? t.modeWords : (r.category === "Text" ? t.modeText : r.category);
        const diffText = r.difficultyLevel === "Beginner" ? t.diffBeginner : (r.difficultyLevel === "Intermediate" ? t.diffIntermediate : (r.difficultyLevel === "Advanced" ? t.diffAdvanced : r.difficultyLevel));

        tr.innerHTML = `
            <td>${dt}</td>
            <td>${escapeHtml(modeText || "")}</td>
            <td>${escapeHtml(diffText || "")}</td>
            <td>${escapeHtml(formatLanguageCode(r.languageCode))}</td>
            <td><strong style="color:var(--accent);">${r.netWpm.toFixed(1)}</strong></td>
            <td>${Math.round(r.cpm)}</td>
            <td style="color:var(--success); font-weight:600;">${r.accuracy.toFixed(2)}%</td>
            <td>${r.errorCount}</td>
            <td>${r.durationSeconds.toFixed(1)}</td>
        `;
        tbody.appendChild(tr);
    });

    renderSvgTrendCharts(filtered);
}

function renderEmptyCharts() {
    const t = I18N[state.uiLang || "ru"] || I18N.ru;
    document.getElementById("speedChartSvg").innerHTML = `<text x="250" y="100" text-anchor="middle" fill="var(--chart-label)" font-size="12">${t.chartNoData}</text>`;
    document.getElementById("accuracyChartSvg").innerHTML = `<text x="250" y="100" text-anchor="middle" fill="var(--chart-label)" font-size="12">${t.chartNoData}</text>`;
}

function renderSvgTrendCharts(results) {
    const trend = [...results].reverse().slice(-15);
    if (trend.length < 2) {
        renderEmptyCharts();
        return;
    }

    const accValues = trend.map(t => (Number.isFinite(t.accuracy) ? t.accuracy : 0));
    const minAccRaw = Math.min(...accValues);
    const accMin = minAccRaw >= 60 ? 60 : Math.max(0, Math.floor(minAccRaw / 10) * 10);

    drawSvgChart("speedChartSvg", trend.map(t => t.netWpm), "var(--chart-speed)", "WPM");
    drawSvgChart("accuracyChartSvg", accValues, "var(--chart-accuracy)", "%", accMin, 100);
}

function drawSvgChart(svgId, values, color, unit, customMin = null, customMax = null) {
    const svg = document.getElementById(svgId);
    if (!svg || values.length === 0) return;

    const safeValues = values.map(v => (Number.isFinite(v) ? v : 0));
    const w = 500;
    const h = 200;
    const pad = 35;

    const minVal = customMin !== null ? customMin : Math.max(0, Math.floor(Math.min(...safeValues) * 0.9));
    let maxVal = customMax !== null ? customMax : Math.ceil(Math.max(...safeValues) * 1.1);
    if (customMax === null && maxVal <= minVal) {
        maxVal = minVal + 20;
    }
    const range = (maxVal - minVal) || 1;
    const midVal = Math.round((minVal + maxVal) / 2);

    const points = safeValues.map((val, idx) => {
        const x = safeValues.length === 1 ? w / 2 : pad + (idx / (safeValues.length - 1)) * (w - pad * 2);
        const normY = Math.max(0, Math.min(1, (val - minVal) / range));
        const y = (h - pad) - normY * (h - pad * 2);
        return { x, y, val };
    });

    const ptsStr = points.map(p => `${p.x.toFixed(1)},${p.y.toFixed(1)}`).join(" ");
    const areaStr = `${points[0].x},${h - pad} ${ptsStr} ${points[points.length - 1].x},${h - pad}`;

    let svgHtml = `
        <defs>
            <linearGradient id="grad-${svgId}" x1="0%" y1="0%" x2="0%" y2="100%">
                <stop offset="0%" stop-color="${color}" stop-opacity="var(--chart-area-opacity)"/>
                <stop offset="100%" stop-color="${color}" stop-opacity="0.0"/>
            </linearGradient>
        </defs>
        <line x1="${pad}" y1="${pad}" x2="${w - pad}" y2="${pad}" stroke="var(--chart-grid)" stroke-dasharray="3,3"/>
        <line x1="${pad}" y1="${h / 2}" x2="${w - pad}" y2="${h / 2}" stroke="var(--chart-grid)" stroke-dasharray="3,3"/>
        <line x1="${pad}" y1="${h - pad}" x2="${w - pad}" y2="${h - pad}" stroke="var(--chart-axis)"/>
        <text x="${pad - 8}" y="${pad + 4}" text-anchor="end" fill="var(--chart-label)" font-size="11" font-weight="600">${Math.round(maxVal)}</text>
        <text x="${pad - 8}" y="${h / 2 + 4}" text-anchor="end" fill="var(--chart-label)" font-size="11" font-weight="600">${midVal}</text>
        <text x="${pad - 8}" y="${h - pad + 4}" text-anchor="end" fill="var(--chart-label)" font-size="11" font-weight="600">${Math.round(minVal)}</text>
        <polygon points="${areaStr}" fill="url(#grad-${svgId})"/>
        <polyline points="${ptsStr}" fill="none" stroke="${color}" stroke-width="2.8" stroke-linecap="round" stroke-linejoin="round"/>
    `;

    points.forEach(p => {
        svgHtml += `
            <circle cx="${p.x.toFixed(1)}" cy="${p.y.toFixed(1)}" r="4" fill="${color}" stroke="var(--chart-dot-stroke)" stroke-width="1.75">
                <title>${p.val.toFixed(1)} ${unit}</title>
            </circle>
        `;
    });

    svg.innerHTML = svgHtml;
}

function initAdminControls() {
    initDictModal();

    const tabBtns = document.querySelectorAll(".admin-tab-btn");
    tabBtns.forEach(btn => {
        btn.addEventListener("click", () => {
            tabBtns.forEach(b => b.classList.remove("active"));
            btn.classList.add("active");
            const tab = btn.getAttribute("data-tab");
            document.querySelectorAll(".admin-tab-content").forEach(tc => tc.classList.remove("active"));
            document.getElementById(tab === "users" ? "adminTabUsers" : "adminTabDictionaries").classList.add("active");
        });
    });

    document.getElementById("addDictBtn")?.addEventListener("click", async () => {
        const title = document.getElementById("newDictTitle").value.trim();
        const category = document.getElementById("newDictCategory").value;
        const language = document.getElementById("newDictLang").value;
        const difficulty = document.getElementById("newDictDiff").value;
        const content = document.getElementById("newDictContent").value.trim();
        const t = I18N[state.uiLang || "ru"] || I18N.ru;

        if (!title || !content) {
            showToast(t.dictFillFields, "error");
            return;
        }
        if (title.length > 100) {
            showToast(t.dictTitleTooLong, "error");
            return;
        }

        try {
            const res = await apiFetch(`${API_BASE}/api/dictionaries`, {
                method: "POST",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify({
                    title,
                    category,
                    languageCode: language,
                    difficultyLevel: difficulty,
                    textContent: content,
                    symbolCount: content.length,
                    isActive: true
                })
            });

            if (res.ok) {
                showToast(t.dictAddedSuccess, "success");
                document.getElementById("newDictTitle").value = "";
                document.getElementById("newDictContent").value = "";
                clearDictionaryCache();
                state.dictionariesDirty = true;
                loadAdminData();
            } else {
                let errMsg = t.dictSaveError;
                try {
                    const errData = await res.json();
                    if (errData?.message) errMsg = errData.message;
                } catch { }
                showToast(errMsg, "error");
            }
        } catch {
            showToast(t.networkError, "error");
        }
    });

    document.getElementById("exportJsonBtn")?.addEventListener("click", () => {
        window.location.href = `${API_BASE}/api/dictionaries/export/json`;
    });

    const importBtn = document.getElementById("importJsonBtn");
    const fileInput = document.getElementById("importJsonFileInput");
    importBtn?.addEventListener("click", () => fileInput?.click());

    const userSearchInput = document.getElementById("adminUserSearchInput");
    userSearchInput?.addEventListener("input", (e) => {
        const query = e.target.value.trim().toLowerCase();
        if (!state.adminUsersList) return;
        const filtered = query
            ? state.adminUsersList.filter(u => u.username && u.username.toLowerCase().includes(query))
            : state.adminUsersList;
        renderAdminUsersTable(filtered, query);
    });

    fileInput?.addEventListener("change", async (e) => {
        const file = e.target.files?.[0];
        if (!file) return;

        const t = I18N[state.uiLang || "ru"] || I18N.ru;
        const formData = new FormData();
        formData.append("file", file);

        try {
            const res = await apiFetch(`${API_BASE}/api/dictionaries/import/json`, {
                method: "POST",
                body: formData
            });

            if (res.ok) {
                const data = unwrap(await res.json());
                const count = data?.importedCount ?? "";
                const msg = (t.dictImportSuccess || "Успешно импортировано словарей: {0}!").replace("{0}", count);
                showToast(msg, "success");
                fileInput.value = "";
                clearDictionaryCache();
                state.dictionariesDirty = true;
                loadAdminData();
            } else {
                showToast(t.dictImportError || "Ошибка импорта словарей из JSON.", "error");
            }
        } catch {
            showToast(t.networkError, "error");
        }
    });
}

function countWords(text) {
    if (!text) return 0;
    const trimmed = text.trim();
    if (!trimmed) return 0;
    return trimmed.split(/\s+/).filter(w => w.length > 0).length;
}

function updateDictStatsElement(elId, text, langObj) {
    const el = document.getElementById(elId);
    if (!el) return;
    const t = langObj || I18N[state.uiLang || "ru"] || I18N.ru;
    const trimmed = (text || "").trim();
    const symCount = trimmed.length;
    const wordCount = countWords(trimmed);
    el.textContent = (t.dictStatsFormat || "Символов: {0} | Слов: {1}")
        .replace("{0}", symCount)
        .replace("{1}", wordCount);
}

function renderDictViewMeta(dict, langObj) {
    const metaEl = document.getElementById("dictViewMeta");
    if (!metaEl || !dict) return;
    const t = langObj || I18N[state.uiLang || "ru"] || I18N.ru;
    const modeText = dict.category === "Words" ? t.modeWords : (dict.category === "Text" ? t.modeText : dict.category);
    const diffText = dict.difficultyLevel === "Beginner" ? t.diffBeginner : (dict.difficultyLevel === "Intermediate" ? t.diffIntermediate : (dict.difficultyLevel === "Advanced" ? t.diffAdvanced : dict.difficultyLevel));
    const statusText = dict.isActive ? t.statusActive : t.statusBlocked;
    metaEl.innerHTML = `
        <span><strong>${escapeHtml(t.colId)}:</strong> ${dict.dictionaryId}</span>
        <span><strong>${escapeHtml(t.colTitle)}:</strong> ${escapeHtml(dict.title)}</span>
        <span><strong>${escapeHtml(t.colCategory)}:</strong> ${escapeHtml(modeText)}</span>
        <span><strong>${escapeHtml(t.colLang)}:</strong> ${escapeHtml(formatLanguageCode(dict.languageCode))}</span>
        <span><strong>${escapeHtml(t.colDiff)}:</strong> ${escapeHtml(diffText)}</span>
        <span><strong>${escapeHtml(t.colStatus)}:</strong> ${escapeHtml(statusText)}</span>
    `;
}

function applyDictModalLanguage(langObj) {
    const t = langObj || I18N[state.uiLang || "ru"] || I18N.ru;
    const titleEl = document.getElementById("dictModalTitle");
    if (titleEl) {
        titleEl.textContent = state.activeDictModalMode === "edit" ? t.dictEditTitle : t.dictViewTitle;
    }
    const lblView = document.getElementById("labelDictViewContent");
    if (lblView) lblView.textContent = t.labelDictViewContent;
    const closeViewBtn = document.getElementById("dictViewCloseBtn");
    if (closeViewBtn) closeViewBtn.textContent = t.btnClose;
    const switchEditBtn = document.getElementById("dictSwitchToEditBtn");
    if (switchEditBtn) switchEditBtn.textContent = t.actionEdit;

    const lblTitle = document.getElementById("labelEditDictTitle");
    if (lblTitle) lblTitle.textContent = t.labelEditDictTitle;
    const editTitleInput = document.getElementById("editDictTitle");
    if (editTitleInput) editTitleInput.placeholder = t.dictTitlePlaceholder;
    const lblCat = document.getElementById("labelEditDictCategory");
    if (lblCat) lblCat.textContent = t.labelEditDictCategory;
    const lblLang = document.getElementById("labelEditDictLang");
    if (lblLang) lblLang.textContent = t.labelEditDictLang;
    const lblDiff = document.getElementById("labelEditDictDiff");
    if (lblDiff) lblDiff.textContent = t.labelEditDictDiff;
    const lblEditContent = document.getElementById("labelEditDictContent");
    if (lblEditContent) lblEditContent.textContent = t.labelEditDictContent;
    const editContentArea = document.getElementById("editDictContent");
    if (editContentArea) editContentArea.placeholder = t.dictContentPlaceholder;
    const cancelEditBtn = document.getElementById("dictEditCancelBtn");
    if (cancelEditBtn) cancelEditBtn.textContent = t.btnCancel;
    const saveEditBtn = document.getElementById("dictEditSaveBtn");
    if (saveEditBtn) saveEditBtn.textContent = t.btnSave;

    if (state.activeDictModalItem) {
        renderDictViewMeta(state.activeDictModalItem, t);
        updateDictStatsElement("dictViewStats", document.getElementById("dictViewText")?.value || "", t);
        updateDictStatsElement("dictEditStats", document.getElementById("editDictContent")?.value || "", t);
    }
}

function initDictModal() {
    const modal = document.getElementById("dictModal");
    if (!modal) return;

    const closeModal = () => {
        modal.classList.remove("active");
        state.editingDictId = null;
        state.activeDictModalItem = null;
    };

    document.getElementById("dictModalCloseBtn")?.addEventListener("click", closeModal);
    document.getElementById("dictViewCloseBtn")?.addEventListener("click", closeModal);
    document.getElementById("dictEditCancelBtn")?.addEventListener("click", closeModal);

    modal.addEventListener("click", (e) => {
        if (e.target === modal) {
            closeModal();
        }
    });

    document.getElementById("dictSwitchToEditBtn")?.addEventListener("click", () => {
        if (state.activeDictModalItem) {
            openDictionaryModal(state.activeDictModalItem, "edit");
        }
    });

    document.getElementById("editDictContent")?.addEventListener("input", (e) => {
        updateDictStatsElement("dictEditStats", e.target.value);
    });

    document.getElementById("dictEditSaveBtn")?.addEventListener("click", async () => {
        const t = I18N[state.uiLang || "ru"] || I18N.ru;
        const dictId = state.editingDictId;
        if (!dictId) return;

        const title = document.getElementById("editDictTitle").value.trim();
        const category = document.getElementById("editDictCategory").value;
        const languageCode = document.getElementById("editDictLang").value;
        const difficultyLevel = document.getElementById("editDictDiff").value;
        const textContent = document.getElementById("editDictContent").value.trim();

        if (!title || !textContent) {
            showToast(t.dictFillFields, "error");
            return;
        }
        if (title.length > 100) {
            showToast(t.dictTitleTooLong, "error");
            return;
        }

        const saveBtn = document.getElementById("dictEditSaveBtn");
        if (saveBtn) saveBtn.disabled = true;

        try {
            const res = await apiFetch(`${API_BASE}/api/dictionaries/${dictId}`, {
                method: "PUT",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify({
                    title,
                    category,
                    languageCode,
                    difficultyLevel,
                    textContent
                })
            });

            if (res.ok) {
                showToast(t.dictUpdatedSuccess, "success");
                clearDictionaryCache();
                state.dictionariesDirty = true;
                closeModal();
                await loadAdminData();
            } else {
                let errMsg = t.dictSaveError;
                try {
                    const errData = await res.json();
                    if (errData?.message) errMsg = errData.message;
                } catch { }
                showToast(errMsg, "error");
            }
        } catch {
            showToast(t.networkError, "error");
        } finally {
            if (saveBtn) saveBtn.disabled = false;
        }
    });
}

function openDictionaryModal(dict, mode = "view") {
    const modal = document.getElementById("dictModal");
    if (!modal || !dict) return;

    const t = I18N[state.uiLang || "ru"] || I18N.ru;
    state.activeDictModalItem = dict;
    state.activeDictModalMode = mode === "edit" ? "edit" : "view";
    state.editingDictId = dict.dictionaryId;

    const viewSec = document.getElementById("dictViewSection");
    const editSec = document.getElementById("dictEditSection");

    if (state.activeDictModalMode === "edit") {
        if (viewSec) viewSec.style.display = "none";
        if (editSec) editSec.style.display = "block";

        document.getElementById("editDictTitle").value = dict.title || "";
        document.getElementById("editDictCategory").value = dict.category || "Words";
        document.getElementById("editDictLang").value = dict.languageCode || "ru-RU";
        document.getElementById("editDictDiff").value = dict.difficultyLevel || "Beginner";
        document.getElementById("editDictContent").value = dict.textContent || "";
        updateDictStatsElement("dictEditStats", dict.textContent || "", t);
    } else {
        if (editSec) editSec.style.display = "none";
        if (viewSec) viewSec.style.display = "block";

        renderDictViewMeta(dict, t);
        document.getElementById("dictViewText").value = dict.textContent || "";
        updateDictStatsElement("dictViewStats", dict.textContent || "", t);
    }

    applyDictModalLanguage(t);
    modal.classList.add("active");
}

function renderAdminUsersTable(usersToRender, filterQuery = "") {
    const t = I18N[state.uiLang || "ru"] || I18N.ru;
    const uBody = document.getElementById("adminUsersBody");
    const countBadge = document.getElementById("adminUserCountBadge");
    if (!uBody) return;
    uBody.innerHTML = "";

    const totalCount = state.adminUsersList ? state.adminUsersList.length : (usersToRender ? usersToRender.length : 0);
    if (countBadge) {
        if (filterQuery) {
            countBadge.innerHTML = (t.adminUsersFound || "Найдено: <strong style='color:var(--accent);'>{0}</strong> из {1}")
                .replace("{0}", usersToRender ? usersToRender.length : 0)
                .replace("{1}", totalCount);
        } else {
            countBadge.innerHTML = (t.adminUsersTotal || "Всего пользователей: <strong style='color:var(--accent);'>{0}</strong>")
                .replace("{0}", totalCount);
        }
    }

    if (!usersToRender || usersToRender.length === 0) {
        const tr = document.createElement("tr");
        const emptyMsg = filterQuery
            ? (t.adminUsersNotFound || "Пользователи по запросу «{0}» не найдены.").replace("{0}", escapeHtml(filterQuery))
            : (t.adminUsersEmpty || "Список пользователей пуст.");
        tr.innerHTML = `<td colspan="7" style="text-align: center; color: var(--text-muted); padding: 28px; font-size: 14px;">${emptyMsg}</td>`;
        uBody.appendChild(tr);
        return;
    }

    usersToRender.forEach(u => {
        const tr = document.createElement("tr");
        const regDate = new Date(u.createdAt).toLocaleDateString(state.uiLang === "en" ? "en-US" : "ru-RU");
        const statusText = u.isActive ? t.statusActive : t.statusBlocked;
        const blockActionText = u.isActive ? t.actionBlock : t.actionUnblock;
        const isTargetAdmin = u.isAdmin || u.username === "admin";
        const delBtnHtml = isTargetAdmin ? "" : `<button class="btn btn-danger-outline btn-sm del-btn">${t.actionDelete}</button>`;

        tr.innerHTML = `
            <td>${u.userId}</td>
            <td><strong>${escapeHtml(u.username)}</strong></td>
            <td>${escapeHtml(u.email)}</td>
            <td><span class="badge-role">${escapeHtml(u.isAdmin ? t.adminRole : t.userRole)}</span></td>
            <td>${statusText}</td>
            <td>${regDate}</td>
            <td>
                <button class="btn btn-secondary btn-sm prof-btn" style="margin-right:4px;">${t.actionProfile}</button>
                <button class="btn btn-secondary btn-sm admin-btn" style="margin-right:4px;">${t.actionAdmin}</button>
                <button class="btn btn-secondary btn-sm status-btn" style="margin-right:4px;">${blockActionText}</button>
                ${delBtnHtml}
            </td>
        `;

        tr.querySelector(".prof-btn").addEventListener("click", () => {
            loadUserProfile(u.userId, u.username);
        });

        tr.querySelector(".admin-btn").addEventListener("click", async () => {
            const res = await apiFetch(`${API_BASE}/api/users/${u.userId}/toggle-admin`, { method: "PUT" });
            if (res.ok) loadAdminData();
            else showToast(t.adminRightsError, "error");
        });

        tr.querySelector(".status-btn").addEventListener("click", async () => {
            const res = await apiFetch(`${API_BASE}/api/users/${u.userId}/toggle-status`, { method: "PUT" });
            if (res.ok) loadAdminData();
            else showToast(t.statusChangeError, "error");
        });

        const delBtn = tr.querySelector(".del-btn");
        if (delBtn) {
            delBtn.addEventListener("click", async () => {
                const confirmMsg = t.confirmDeleteUser.replace("{0}", u.username);
                const confirmed = await showConfirm(confirmMsg, t.actionDelete, t.btnCancel);
                if (!confirmed) return;
                const res = await apiFetch(`${API_BASE}/api/users/${u.userId}`, { method: "DELETE" });
                if (res.ok) loadAdminData();
                else showToast(t.userDeleteError, "error");
            });
        }

        uBody.appendChild(tr);
    });
}

async function loadAdminData() {
    const t = I18N[state.uiLang || "ru"] || I18N.ru;
    try {
        const uRes = await apiFetch(`${API_BASE}/api/users`);
        const users = unwrap(await uRes.json()) || [];
        state.adminUsersList = users;

        const searchInput = document.getElementById("adminUserSearchInput");
        const query = searchInput ? searchInput.value.trim().toLowerCase() : "";
        const filtered = query
            ? users.filter(u => u.username && u.username.toLowerCase().includes(query))
            : users;

        renderAdminUsersTable(filtered, query);

        const dRes = await apiFetch(`${API_BASE}/api/dictionaries/admin`);
        const dicts = unwrap(await dRes.json());
        const dBody = document.getElementById("adminDictsBody");
        if (!dBody) return;
        dBody.innerHTML = "";

        dicts.forEach(d => {
            const tr = document.createElement("tr");
            const modeText = d.category === "Words" ? t.modeWords : (d.category === "Text" ? t.modeText : d.category);
            const diffText = d.difficultyLevel === "Beginner" ? t.diffBeginner : (d.difficultyLevel === "Intermediate" ? t.diffIntermediate : (d.difficultyLevel === "Advanced" ? t.diffAdvanced : d.difficultyLevel));

            const toggleActionText = d.isActive ? t.actionBlock : t.actionUnblock;

            tr.innerHTML = `
                <td>${d.dictionaryId}</td>
                <td>${escapeHtml(d.title)}</td>
                <td>${escapeHtml(modeText || "Words")}</td>
                <td>${escapeHtml(formatLanguageCode(d.languageCode))}</td>
                <td>${escapeHtml(diffText)}</td>
                <td>${d.symbolCount}</td>
                <td>${d.isActive ? t.statusActive : t.statusBlocked}</td>
                <td>
                    <div class="dict-actions-cell">
                        <button class="btn btn-secondary btn-sm dict-view-btn">${t.actionView}</button>
                        <button class="btn btn-secondary btn-sm dict-edit-btn">${t.actionEdit}</button>
                        <button class="btn btn-secondary btn-sm dict-status-btn">${toggleActionText}</button>
                        <button class="btn btn-danger-outline btn-sm dict-del-btn">${t.actionDelete}</button>
                    </div>
                </td>
            `;

            tr.querySelector(".dict-view-btn").addEventListener("click", () => {
                openDictionaryModal(d, "view");
            });

            tr.querySelector(".dict-edit-btn").addEventListener("click", () => {
                openDictionaryModal(d, "edit");
            });

            tr.querySelector(".dict-status-btn").addEventListener("click", async () => {
                const res = await apiFetch(`${API_BASE}/api/dictionaries/${d.dictionaryId}/status`, {
                    method: "PUT",
                    headers: { "Content-Type": "application/json" },
                    body: JSON.stringify({ isActive: !d.isActive })
                });
                if (res.ok) {
                    showToast(t.dictStatusUpdated || "Статус словаря успешно обновлен.", "success");
                    clearDictionaryCache();
                    state.dictionariesDirty = true;
                    loadAdminData();
                } else {
                    showToast(t.statusChangeError, "error");
                }
            });

            tr.querySelector(".dict-del-btn").addEventListener("click", async () => {
                const confirmMsg = (t.confirmDeleteDict || "Удалить словарь «{0}» и все связанные с ним результаты тестов?").replace("{0}", d.title);
                const confirmed = await showConfirm(confirmMsg, t.actionDelete, t.btnCancel);
                if (!confirmed) return;

                try {
                    const res = await apiFetch(`${API_BASE}/api/dictionaries/${d.dictionaryId}`, { method: "DELETE" });
                    if (res.ok) {
                        showToast(t.dictDeletedSuccess || "Словарь успешно удален.", "success");
                        clearDictionaryCache();
                        state.dictionariesDirty = true;
                        if (state.currentDictionary?.dictionaryId === d.dictionaryId) {
                            state.currentDictionary = null;
                        }
                        loadAdminData();
                    } else {
                        let errMsg = t.dictDeleteError;
                        try {
                            const errData = await res.json();
                            if (errData?.message) errMsg = errData.message;
                        } catch { }
                        showToast(errMsg, "error");
                    }
                } catch {
                    showToast(t.networkError, "error");
                }
            });

            dBody.appendChild(tr);
        });
    } catch {
        showToast(t.adminLoadError, "error");
    }
}

function resetRegistrationForm() {
    clearInterval(state.regTimerInterval);
    state.regTimerInterval = null;
    state.regTimerSeconds = 300;
    state.regPendingData = null;

    const regUser = document.getElementById("regUsernameInput");
    const regEmail = document.getElementById("regEmailInput");
    const regPass = document.getElementById("regPasswordInput");
    const regPass2 = document.getElementById("regPasswordConfirmInput");
    const codeInput = document.getElementById("verificationCodeInput");
    const targetEmail = document.getElementById("codeTargetEmail");
    const timerDisplay = document.getElementById("codeTimerDisplay");
    const stepInputs = document.getElementById("regStepInputs");
    const stepCode = document.getElementById("regStepCode");
    const errEl = document.getElementById("authErrorMsg");
    const reqBtn = document.getElementById("requestEmailCodeBtn");
    const confirmBtn = document.getElementById("confirmRegCodeBtn");

    if (regUser) regUser.value = "";
    if (regEmail) regEmail.value = "";
    if (regPass) regPass.value = "";
    if (regPass2) regPass2.value = "";
    if (codeInput) codeInput.value = "";
    if (targetEmail) targetEmail.textContent = "";
    if (timerDisplay) timerDisplay.textContent = "05:00";
    if (stepInputs) stepInputs.style.display = "block";
    if (stepCode) stepCode.style.display = "none";
    if (errEl) errEl.style.display = "none";
    if (reqBtn) reqBtn.disabled = false;
    if (confirmBtn) confirmBtn.disabled = false;
}

function resetLoginForm() {
    const loginInput = document.getElementById("loginInput");
    const loginPass = document.getElementById("loginPasswordInput");
    const errEl = document.getElementById("authErrorMsg");

    if (loginInput) loginInput.value = "";
    if (loginPass) loginPass.value = "";
    if (errEl) errEl.style.display = "none";
}

function activateAuthTab(tabName) {
    const tabLogin = document.getElementById("tabLoginBtn");
    const tabRegister = document.getElementById("tabRegisterBtn");
    const formLogin = document.getElementById("loginFormContainer");
    const formRegister = document.getElementById("registerFormContainer");
    const errEl = document.getElementById("authErrorMsg");
    const isRegister = tabName === "register";

    tabLogin?.classList.toggle("active", !isRegister);
    tabRegister?.classList.toggle("active", isRegister);
    formLogin?.classList.toggle("active", !isRegister);
    formRegister?.classList.toggle("active", isRegister);
    if (errEl) errEl.style.display = "none";
}

function initAuthModal() {
    const modal = document.getElementById("authModal");
    const authBtn = document.getElementById("authActionBtn");
    const closeBtn = document.getElementById("authModalCloseBtn");
    const tabLogin = document.getElementById("tabLoginBtn");
    const tabRegister = document.getElementById("tabRegisterBtn");
    const errEl = document.getElementById("authErrorMsg");

    authBtn?.addEventListener("click", () => {
        if (state.currentUser && state.currentUser.userId > 0) {
            logout();
        } else {
            if (!state.regPendingData) {
                const stepInputs = document.getElementById("regStepInputs");
                const stepCode = document.getElementById("regStepCode");
                if (stepInputs) stepInputs.style.display = "block";
                if (stepCode) stepCode.style.display = "none";
            }
            modal.classList.add("active");
            if (errEl) errEl.style.display = "none";
        }
    });

    closeBtn?.addEventListener("click", () => modal.classList.remove("active"));

    tabLogin?.addEventListener("click", () => activateAuthTab("login"));
    tabRegister?.addEventListener("click", () => activateAuthTab("register"));

    document.getElementById("submitLoginBtn")?.addEventListener("click", async (e) => {
        const loginBtn = e.currentTarget;
        if (loginBtn.disabled) return;
        const curT = I18N[state.uiLang || "ru"] || I18N.ru;
        const login = document.getElementById("loginInput").value.trim();
        const pass = document.getElementById("loginPasswordInput").value;
        if (!login || !pass) {
            showAuthError(curT.authFillLoginPass);
            return;
        }

        loginBtn.disabled = true;
        try {
            const res = await apiFetch(`${API_BASE}/api/auth/login`, {
                method: "POST",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify({ loginOrEmail: login, password: pass })
            });

            if (res.ok) {
                const u = unwrap(await res.json());
                state.currentUser = u;
                localStorage.setItem("tt_user", JSON.stringify(u));
                updateUserBadge();
                resetLoginForm();
                resetRegistrationForm();
                activateAuthTab("login");
                modal.classList.remove("active");
                switchView("typing");
                loadDictionaryAndRestart();
            } else {
                const err = await res.json();
                showAuthError(err.message || curT.authFillLoginPass);
            }
        } catch {
            showAuthError(curT.networkError);
        } finally {
            loginBtn.disabled = false;
        }
    });

    document.getElementById("guestLoginBtn")?.addEventListener("click", () => {
        state.currentUser = { userId: 0, username: "Гость", roleDisplayName: "Гость", isAdmin: false };
        localStorage.removeItem("tt_user");
        updateUserBadge();
        resetLoginForm();
        resetRegistrationForm();
        activateAuthTab("login");
        modal.classList.remove("active");
        switchView("typing");
        loadDictionaryAndRestart();
    });

    document.getElementById("requestEmailCodeBtn")?.addEventListener("click", async (e) => {
        const reqBtn = e.currentTarget;
        if (reqBtn.disabled) return;
        const curT = I18N[state.uiLang || "ru"] || I18N.ru;
        const username = document.getElementById("regUsernameInput").value.trim();
        const email = document.getElementById("regEmailInput").value.trim();
        const pass = document.getElementById("regPasswordInput").value;
        const pass2 = document.getElementById("regPasswordConfirmInput").value;

        if (!username || !email || !pass) {
            showAuthError(curT.authRequiredFields);
            return;
        }
        if (pass.length < 6) {
            showAuthError(curT.authMinPass);
            return;
        }
        if (pass !== pass2) {
            showAuthError(curT.authPassMismatch);
            return;
        }

        if (errEl) errEl.style.display = "none";
        reqBtn.disabled = true;
        try {
            const res = await apiFetch(`${API_BASE}/api/auth/send-code`, {
                method: "POST",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify({ username, email })
            });

            if (res.ok) {
                state.regPendingData = { username, email, password: pass };
                const codeInput = document.getElementById("verificationCodeInput");
                if (codeInput) codeInput.value = "";
                const notice = document.getElementById("codeSentNotice");
                if (notice) {
                    notice.innerHTML = curT.codeSentTo.replace("{0}", `<strong id="codeTargetEmail">${escapeHtml(email)}</strong>`);
                } else {
                    document.getElementById("codeTargetEmail").textContent = email;
                }
                document.getElementById("regStepInputs").style.display = "none";
                document.getElementById("regStepCode").style.display = "block";
                startRegTimer(300);
            } else {
                const err = await res.json();
                showAuthError(err.message || curT.networkError);
            }
        } catch {
            showAuthError(curT.networkError);
        } finally {
            reqBtn.disabled = false;
        }
    });

    document.getElementById("backToRegInputsBtn")?.addEventListener("click", () => {
        clearInterval(state.regTimerInterval);
        state.regTimerInterval = null;
        state.regTimerSeconds = 300;
        state.regPendingData = null;
        const codeInput = document.getElementById("verificationCodeInput");
        if (codeInput) codeInput.value = "";
        const timerDisplay = document.getElementById("codeTimerDisplay");
        if (timerDisplay) timerDisplay.textContent = "05:00";
        if (errEl) errEl.style.display = "none";
        document.getElementById("regStepInputs").style.display = "block";
        document.getElementById("regStepCode").style.display = "none";
    });

    document.getElementById("confirmRegCodeBtn")?.addEventListener("click", async (e) => {
        const confirmBtn = e.currentTarget;
        if (confirmBtn.disabled) return;
        const curT = I18N[state.uiLang || "ru"] || I18N.ru;
        const code = document.getElementById("verificationCodeInput").value.trim();
        if (!code || code.length !== 6) {
            showAuthError(curT.authEnterCode);
            return;
        }
        if (!state.regPendingData) {
            resetRegistrationForm();
            showAuthError(curT.authRequiredFields);
            return;
        }
        if (state.regTimerSeconds <= 0) {
            showAuthError(curT.regCodeExpired);
            return;
        }

        confirmBtn.disabled = true;
        try {
            const vRes = await apiFetch(`${API_BASE}/api/auth/verify-code`, {
                method: "POST",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify({ email: state.regPendingData.email, code })
            });

            if (!vRes.ok) {
                const vErr = await vRes.json();
                showAuthError(vErr.message || curT.authEnterCode);
                return;
            }

            const regRes = await apiFetch(`${API_BASE}/api/auth/register`, {
                method: "POST",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify(state.regPendingData)
            });

            if (regRes.ok) {
                const newUser = unwrap(await regRes.json());
                state.currentUser = newUser;
                localStorage.setItem("tt_user", JSON.stringify(newUser));
                updateUserBadge();
                resetRegistrationForm();
                resetLoginForm();
                activateAuthTab("login");
                modal.classList.remove("active");
                showToast(curT.regSuccess, "success");
                switchView("typing");
                loadDictionaryAndRestart();
            } else {
                const regErr = await regRes.json();
                showAuthError(regErr.message || curT.networkError);
            }
        } catch {
            showAuthError(curT.networkError);
        } finally {
            confirmBtn.disabled = false;
        }
    });
}

function startRegTimer(seconds) {
    clearInterval(state.regTimerInterval);
    state.regTimerSeconds = seconds;
    updateTimerDisplay();

    state.regTimerInterval = setInterval(() => {
        state.regTimerSeconds--;
        if (state.regTimerSeconds <= 0) {
            clearInterval(state.regTimerInterval);
            state.regTimerInterval = null;
            document.getElementById("codeTimerDisplay").textContent = "00:00";
            showAuthError((I18N[state.uiLang || "ru"] || I18N.ru).regCodeExpired);
        } else {
            updateTimerDisplay();
        }
    }, 1000);
}

function updateTimerDisplay() {
    const mins = Math.floor(state.regTimerSeconds / 60);
    const secs = state.regTimerSeconds % 60;
    document.getElementById("codeTimerDisplay").textContent = `${String(mins).padStart(2, "0")}:${String(secs).padStart(2, "0")}`;
}

function showAuthError(msg) {
    const errEl = document.getElementById("authErrorMsg");
    if (!errEl) return;
    errEl.textContent = msg;
    errEl.style.display = "block";
}

function logout() {
    state.currentUser = { userId: 0, username: "Гость", roleDisplayName: "Гость", isAdmin: false };
    localStorage.removeItem("tt_user");
    resetLoginForm();
    resetRegistrationForm();
    activateAuthTab("login");
    updateUserBadge();
    switchView("typing");
    loadDictionaryAndRestart();
}

function escapeHtml(text) {
    if (!text) return "";
    return text.toString()
        .replace(/&/g, "&amp;")
        .replace(/</g, "&lt;")
        .replace(/>/g, "&gt;")
        .replace(/"/g, "&quot;")
        .replace(/'/g, "&#039;");
}
