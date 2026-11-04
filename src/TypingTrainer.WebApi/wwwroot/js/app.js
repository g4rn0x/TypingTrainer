const API_BASE = "";

function unwrap(obj) {
    if (obj && typeof obj === "object" && "data" in obj && obj.data !== undefined && "success" in obj) {
        return obj.data;
    }
    return obj;
}

const state = {
    currentUser: { userId: 0, username: "Гость", roleDisplayName: "Гость", isAdmin: false },
    theme: localStorage.getItem("tt_theme") || "dark",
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
    speedHistory: [],
    telemetry: [],
    typedHistory: [],

    regTimerInterval: null,
    regTimerSeconds: 300,
    regPendingData: null
};

document.addEventListener("DOMContentLoaded", () => {
    initTheme();
    initNavigation();
    initPillControls();
    initTypingEngine();
    initTrieSearch();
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
    const themeBtn = document.getElementById("themeToggleBtn");
    themeBtn.textContent = state.theme === "dark" ? "☀️" : "🌙";
    themeBtn.addEventListener("click", () => {
        state.theme = state.theme === "dark" ? "light" : "dark";
        document.documentElement.setAttribute("data-theme", state.theme);
        localStorage.setItem("tt_theme", state.theme);
        themeBtn.textContent = state.theme === "dark" ? "☀️" : "🌙";
        if (state.currentView === "profile") {
            filterAndRenderProfile();
        }
    });
}

function initNavigation() {
    const navButtons = document.querySelectorAll(".nav-link");
    navButtons.forEach(btn => {
        btn.addEventListener("click", () => {
            const targetView = btn.getAttribute("data-view");
            switchView(targetView);
        });
    });

    document.getElementById("logoBtn").addEventListener("click", () => {
        switchView("typing");
    });
}

function switchView(viewName) {
    state.currentView = viewName;
    document.querySelectorAll(".view-section").forEach(sec => sec.classList.remove("active"));
    document.querySelectorAll(".nav-link").forEach(link => {
        link.classList.toggle("active", link.getAttribute("data-view") === viewName);
    });

    const targetSection = document.getElementById(viewName + "View");
    if (targetSection) targetSection.classList.add("active");

    if (viewName === "typing") {
        document.getElementById("typingArea").focus();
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
    const badgeName = document.getElementById("userBadgeName");
    const badgeRole = document.getElementById("userBadgeRole");
    const authBtn = document.getElementById("authActionBtn");
    const adminLink = document.querySelector(".nav-link.admin-only");

    badgeName.textContent = state.currentUser.username;
    badgeRole.textContent = state.currentUser.roleDisplayName || (state.currentUser.isAdmin ? "Админ" : "Пользователь");

    if (state.currentUser.userId > 0) {
        authBtn.textContent = "Выйти";
        if (state.currentUser.isAdmin) {
            adminLink.style.display = "inline-block";
        } else {
            adminLink.style.display = "none";
        }
    } else {
        authBtn.textContent = "Войти";
        badgeRole.textContent = "Гость";
        adminLink.style.display = "none";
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

    document.getElementById("restartBtn").addEventListener("click", () => {
        loadDictionaryAndRestart();
    });
}

async function loadDictionaryAndRestart() {
    try {
        const url = `${API_BASE}/api/dictionaries?language=${encodeURIComponent(state.selectedLang)}&difficulty=${encodeURIComponent(state.selectedDiff)}&category=${encodeURIComponent(state.selectedMode)}`;
        const res = await fetch(url);
        const dicts = unwrap(await res.json());

        if (dicts && dicts.length > 0) {
            state.currentDictionary = dicts[0];
            generateSessionText(dicts[0]);
        } else {
            state.targetText = "Текст не найден для выбранного режима.";
            state.currentDictionary = null;
            renderTypingArea();
        }
    } catch {
        state.targetText = "Ошибка соединения с сервером.";
        renderTypingArea();
    }
}

function generateSessionText(dict) {
    if (dict.category === "Words") {
        const rawWords = dict.textContent.split(/\s+/).filter(w => w.length > 0);
        const poolSize = 30;
        const selected = [];
        for (let i = 0; i < poolSize; i++) {
            const rnd = rawWords[Math.floor(Math.random() * rawWords.length)];
            selected.push(rnd);
        }
        state.targetText = selected.join(" ");
    } else {
        state.targetText = dict.textContent.trim();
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
    state.speedHistory = [];
    state.telemetry = [];
    state.typedHistory = [];

    document.getElementById("metricNetWpm").textContent = "0";
    document.getElementById("metricCpm").textContent = "0";
    document.getElementById("metricAccuracy").textContent = "100%";
    document.getElementById("metricErrors").textContent = "0";
    document.getElementById("metricTime").textContent = "0.0";
    document.getElementById("typingProgressBar").style.width = "0%";

    renderTypingArea();
}

function renderTypingArea() {
    const container = document.getElementById("wordsContainer");
    container.innerHTML = "";

    const text = state.targetText;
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

        container.appendChild(wordSpan);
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

            container.appendChild(spaceSpan);
            charOffset += 1;
        }
    });

    const activeEl = document.getElementById("ch-" + state.currentIndex);
    if (activeEl) {
        activeEl.scrollIntoView({ block: "nearest", inline: "nearest" });
    }
}

function initTypingEngine() {
    const area = document.getElementById("typingArea");

    area.addEventListener("click", () => area.focus());

    window.addEventListener("keydown", (e) => {
        if (state.currentView !== "typing") return;
        if (state.isCompleted || !state.targetText) return;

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

        if (e.key === "Tab") {
            e.preventDefault();
            loadDictionaryAndRestart();
            return;
        }

        if (e.key.length === 1 && !e.ctrlKey && !e.altKey && !e.metaKey) {
            e.preventDefault();
            handleCharacterInput(e.key);
        }
    });

    document.getElementById("modalCloseBtn").addEventListener("click", () => {
        document.getElementById("testCompleteModal").classList.remove("active");
        loadDictionaryAndRestart();
    });
}

function handleCharacterInput(char) {
    if (!state.startTime) {
        state.startTime = Date.now();
        state.timerInterval = setInterval(updateLiveMetrics, 100);
    }

    const expected = state.targetText[state.currentIndex];
    const isCorrect = (char === expected);

    state.typedHistory.push(char);
    state.telemetry.push({
        character: char,
        timestampOffsetMs: Date.now() - state.startTime,
        isCorrect: isCorrect
    });

    if (isCorrect) {
        state.charStatuses[state.currentIndex] = "correct";
    } else {
        state.charStatuses[state.currentIndex] = "incorrect";
        state.errorCount++;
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

    if (state.typedHistory.length > 0) {
        state.typedHistory.pop();
    }
    state.telemetry.push({
        character: "\b",
        timestampOffsetMs: state.startTime ? (Date.now() - state.startTime) : 0,
        isCorrect: true
    });

    state.currentIndex--;
    state.charStatuses[state.currentIndex] = "pending";
    updateCharDisplay(state.currentIndex);
    updateCharDisplay(state.currentIndex + 1);

    const progress = (state.currentIndex / state.targetText.length) * 100;
    document.getElementById("typingProgressBar").style.width = progress + "%";
    updateLiveMetrics();
}

function handleCtrlBackspace() {
    if (state.currentIndex <= 0) return;

    let target = state.currentIndex - 1;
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
    if (idx === state.currentIndex && !state.isCompleted) el.classList.add("current");
}

function updateLiveMetrics() {
    if (!state.startTime) return;

    const now = state.endTime || Date.now();
    const elapsedSec = Math.max(0.1, (now - state.startTime) / 1000);
    const elapsedMin = elapsedSec / 60;

    let correctCount = 0;
    for (let i = 0; i < state.currentIndex; i++) {
        if (state.charStatuses[i] === "correct") correctCount++;
    }

    const grossWpm = (state.currentIndex / 5) / elapsedMin;
    const accuracy = state.currentIndex > 0 ? (correctCount / state.currentIndex) * 100 : 100;
    const netWpm = Math.max(0, grossWpm * (accuracy / 100));
    const cpm = (state.currentIndex / elapsedMin);

    document.getElementById("metricNetWpm").textContent = Math.round(netWpm);
    document.getElementById("metricCpm").textContent = Math.round(cpm);
    document.getElementById("metricAccuracy").textContent = accuracy.toFixed(1) + "%";
    document.getElementById("metricErrors").textContent = state.errorCount;
    document.getElementById("metricTime").textContent = elapsedSec.toFixed(1);

    state.speedHistory.push(netWpm);

    return { netWpm, grossWpm, cpm, accuracy, elapsedSec };
}

async function finishSession() {
    clearInterval(state.timerInterval);
    state.endTime = Date.now();
    state.isCompleted = true;

    const metrics = updateLiveMetrics();
    const consistency = computeConsistency(state.speedHistory);

    document.getElementById("modalNetWpm").textContent = metrics.netWpm.toFixed(1) + " WPM";
    document.getElementById("modalAccuracy").textContent = metrics.accuracy.toFixed(1) + "%";
    document.getElementById("modalConsistency").textContent = consistency.toFixed(1) + "%";

    const modalSaveMsg = document.getElementById("modalSaveStatus");
    const diffEl = document.getElementById("modalLevenshteinDiff");
    if (diffEl) {
        diffEl.style.display = "none";
        diffEl.innerHTML = "";
    }

    if (state.currentUser.userId > 0 && state.currentDictionary) {
        modalSaveMsg.textContent = "Сохранение результата...";
        try {
            const body = {
                userId: state.currentUser.userId,
                dictionaryId: state.currentDictionary.dictionaryId,
                grossWpm: metrics.grossWpm,
                netWpm: metrics.netWpm,
                cpm: metrics.cpm,
                accuracy: metrics.accuracy,
                errorCount: state.errorCount,
                durationSeconds: metrics.elapsedSec
            };
            const res = await fetch(`${API_BASE}/api/sessions`, {
                method: "POST",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify(body)
            });
            if (res.ok) {
                const sessionJson = await res.json();
                const sessionData = unwrap(sessionJson);
                modalSaveMsg.textContent = "Результат успешно сохранен в базе данных.";

                const resultId = sessionData?.resultId || sessionData?.ResultId;
                if (resultId && state.telemetry.length > 0) {
                    fetch(`${API_BASE}/api/sessions/telemetry`, {
                        method: "POST",
                        headers: { "Content-Type": "application/json" },
                        body: JSON.stringify({
                            resultId: resultId,
                            telemetry: state.telemetry
                        })
                    }).catch(() => {});
                }
            } else {
                modalSaveMsg.textContent = "Ошибка сохранения в БД.";
            }
        } catch {
            modalSaveMsg.textContent = "Сетевая ошибка при сохранении.";
        }
    } else {
        modalSaveMsg.textContent = "Гостевой сеанс: результат не сохранен в профиль.";
    }

    try {
        const cmpRes = await fetch(`${API_BASE}/api/analytics/compare-text`, {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({
                targetText: state.targetText,
                typedText: state.typedHistory.join("")
            })
        });
        if (cmpRes.ok) {
            const cmpJson = await cmpRes.json();
            const diff = unwrap(cmpJson);
            if (diff && diffEl) {
                diffEl.innerHTML = `<strong>Анализ расстояния Левенштейна:</strong> ${diff.distance} операций (Сходство: ${diff.similarityPercentage}%)<br><span style="color:var(--text-muted); font-size:12px;">Замен: ${diff.substitutions} &bull; Вставок: ${diff.insertions} &bull; Удалений: ${diff.deletions}</span>`;
                diffEl.style.display = "block";
            }
        }
    } catch {}

    document.getElementById("testCompleteModal").classList.add("active");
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
        el.addEventListener("change", () => loadLeaderboard());
    });

    document.getElementById("exportExcelBtn").addEventListener("click", () => {
        window.location.href = `${API_BASE}/api/reports/leaderboard.xlsx`;
    });
}

async function loadLeaderboard() {
    const mode = document.getElementById("leadFilterMode").value;
    const diff = document.getElementById("leadFilterDiff").value;
    const lang = document.getElementById("leadFilterLang").value;

    const tbody = document.getElementById("leaderboardBody");
    tbody.innerHTML = `<tr><td colspan="9" style="text-align:center; padding:20px;">Загрузка...</td></tr>`;

    try {
        const url = `${API_BASE}/api/leaderboard?category=${encodeURIComponent(mode)}&difficulty=${encodeURIComponent(diff)}&language=${encodeURIComponent(lang)}`;
        const res = await fetch(url);
        const list = unwrap(await res.json());

        tbody.innerHTML = "";
        if (!list || list.length === 0) {
            tbody.innerHTML = `<tr><td colspan="9" style="text-align:center; padding:20px; color:var(--text-muted);">Нет данных для выбранных фильтров.</td></tr>`;
            loadSpeedDistribution();
            return;
        }

        list.forEach((entry, idx) => {
            const rank = idx + 1;
            const rankClass = rank === 1 ? "rank-1" : (rank === 2 ? "rank-2" : (rank === 3 ? "rank-3" : "rank-other"));
            const tr = document.createElement("tr");

            tr.innerHTML = `
                <td><span class="rank-badge ${rankClass}">#${rank}</span></td>
                <td><a class="user-link" data-userid="${entry.userId}">${escapeHtml(entry.username)}</a></td>
                <td>${escapeHtml(entry.modeDisplayName || entry.category || "")}</td>
                <td>${escapeHtml(entry.difficultyDisplayName || entry.difficultyLevel || "")}</td>
                <td>${escapeHtml(entry.languageCode || "")}</td>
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

        loadSpeedDistribution();
    } catch {
        tbody.innerHTML = `<tr><td colspan="9" style="text-align:center; padding:20px; color:var(--error);">Ошибка загрузки таблицы лидеров.</td></tr>`;
    }
}

async function loadSpeedDistribution() {
    try {
        const res = await fetch(`${API_BASE}/api/analytics/speed-distribution`);
        if (!res.ok) return;
        const resJson = await res.json();
        const stats = unwrap(resJson);
        if (!stats) return;

        const totalEl = document.getElementById("analyticsSessionsTotal");
        if (totalEl) totalEl.textContent = `Сессий: ${stats.totalSessions}`;
        const meanEl = document.getElementById("statMeanWpm");
        if (meanEl) meanEl.textContent = `${stats.mean} WPM`;
        const medEl = document.getElementById("statMedianWpm");
        if (medEl) medEl.textContent = `${stats.median} WPM`;
        const p90El = document.getElementById("statP90Wpm");
        if (p90El) p90El.textContent = `${stats.p90} WPM`;
        const p95El = document.getElementById("statP95Wpm");
        if (p95El) p95El.textContent = `${stats.p95} WPM`;

        const container = document.getElementById("statDistributionBars");
        if (!container) return;
        container.innerHTML = "";

        if (!stats.distribution || stats.distribution.length === 0) {
            container.innerHTML = `<div style="color:var(--text-muted); font-size:13px; text-align:center; padding:10px;">Нет накопленных данных для гистограммы.</div>`;
            return;
        }

        const maxCount = Math.max(...stats.distribution.map(d => d.count), 1);
        stats.distribution.forEach(item => {
            const pct = Math.round((item.count / maxCount) * 100);
            const row = document.createElement("div");
            row.className = "dist-bar-row";
            row.innerHTML = `
                <div class="dist-bar-label">${item.range}</div>
                <div class="dist-bar-track">
                    <div class="dist-bar-fill" style="width: ${pct}%;"></div>
                </div>
                <div class="dist-bar-count">${item.count}</div>
            `;
            container.appendChild(row);
        });
    } catch {}
}

function initProfileControls() {
    const fMode = document.getElementById("profFilterMode");
    const fDiff = document.getElementById("profFilterDiff");
    const fLang = document.getElementById("profFilterLang");

    [fMode, fDiff, fLang].forEach(el => {
        el.addEventListener("change", () => filterAndRenderProfile());
    });

    document.getElementById("profileBackBtn").addEventListener("click", () => {
        switchView("leaderboard");
    });

    document.getElementById("deleteAccountBtn").addEventListener("click", async () => {
        if (state.currentUser.isAdmin || state.currentUser.username === "admin") {
            alert("Удаление учетной записи администратора запрещено правилами безопасности системы.");
            return;
        }
        if (!confirm("Вы уверены, что хотите безвозвратно удалить свой аккаунт и всю статистику?")) return;
        try {
            const res = await fetch(`${API_BASE}/api/users/${state.currentUser.userId}`, { method: "DELETE" });
            if (res.ok) {
                alert("Аккаунт успешно удален.");
                logout();
            } else {
                alert("Ошибка удаления аккаунта.");
            }
        } catch {
            alert("Сетевая ошибка при удалении.");
        }
    });
}

let profileHistoryRaw = [];

async function loadUserProfile(userId, knownUsername) {
    state.currentView = "profile";
    document.querySelectorAll(".view-section").forEach(sec => sec.classList.remove("active"));
    document.querySelectorAll(".nav-link").forEach(link => {
        link.classList.toggle("active", link.getAttribute("data-view") === "profile");
    });
    const targetSection = document.getElementById("profileView");
    if (targetSection) targetSection.classList.add("active");

    const uid = parseInt(userId, 10);
    const isSelf = (!uid || isNaN(uid) || uid === state.currentUser?.userId);
    const backBtn = document.getElementById("profileBackBtn");
    const deleteBtn = document.getElementById("deleteAccountBtn");
    const titleEl = document.getElementById("profileTitle");

    if (backBtn) backBtn.style.display = isSelf ? "none" : "inline-block";
    if (deleteBtn) deleteBtn.style.display = (isSelf && uid > 0 && !state.currentUser?.isAdmin && state.currentUser?.username !== "admin") ? "inline-block" : "none";
    if (titleEl) titleEl.textContent = isSelf ? "Профиль" : `Профиль: ${knownUsername || ""}`;

    if (!uid || isNaN(uid) || uid <= 0) {
        const uName = document.getElementById("profUsername");
        const uRole = document.getElementById("profRoleBadge");
        const uEmail = document.getElementById("profEmail");
        const uReg = document.getElementById("profRegDate");
        if (uName) uName.textContent = state.currentUser?.username || "Гость";
        if (uRole) uRole.textContent = state.currentUser?.roleDisplayName || "Гость";
        if (uEmail) uEmail.textContent = state.currentUser?.email ? `Почта: ${state.currentUser.email}` : "Почта: не указана";
        if (uReg) uReg.textContent = "Текущий сеанс";
        profileHistoryRaw = [];
        filterAndRenderProfile();
        return;
    }

    try {
        const uRes = await fetch(`${API_BASE}/api/users/${uid}`);
        if (uRes.ok) {
            const uData = unwrap(await uRes.json());
            if (uData) {
                const uName = document.getElementById("profUsername");
                const uRole = document.getElementById("profRoleBadge");
                const uEmail = document.getElementById("profEmail");
                const uReg = document.getElementById("profRegDate");
                if (uName) uName.textContent = uData.username || "";
                if (uRole) uRole.textContent = uData.roleDisplayName || (uData.isAdmin ? "Админ" : "Пользователь");
                if (uEmail) uEmail.textContent = uData.email ? `Почта: ${uData.email}` : "Почта: не указана";
                const regDate = uData.createdAt ? new Date(uData.createdAt).toLocaleDateString("ru-RU") : "—";
                if (uReg) uReg.textContent = `Дата регистрации: ${regDate}`;
                if (!isSelf && titleEl) {
                    titleEl.textContent = `Профиль: ${uData.username}`;
                }
            }
        }

        const hRes = await fetch(`${API_BASE}/api/users/${uid}/history?limit=100`);
        const hJson = hRes.ok ? await hRes.json() : [];
        profileHistoryRaw = Array.isArray(hJson) ? hJson : (unwrap(hJson) || []);
        filterAndRenderProfile();
    } catch (err) {
        console.error("Profile load error:", err);
        alert("Ошибка загрузки данных профиля.");
    }
}

function filterAndRenderProfile() {
    const fMode = document.getElementById("profFilterMode").value;
    const fDiff = document.getElementById("profFilterDiff").value;
    const fLang = document.getElementById("profFilterLang").value;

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
        tbody.innerHTML = `<tr><td colspan="9" style="text-align:center; padding:20px; color:var(--text-muted);">Нет результатов для выбранного режима.</td></tr>`;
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
        const dt = new Date(r.createdAt).toLocaleString("ru-RU", { day: "2-digit", month: "2-digit", hour: "2-digit", minute: "2-digit" });
        tr.innerHTML = `
            <td>${dt}</td>
            <td>${escapeHtml(r.modeDisplayName || r.category || "")}</td>
            <td>${escapeHtml(r.difficultyDisplayName || r.difficultyLevel || "")}</td>
            <td>${escapeHtml(r.languageCode || "")}</td>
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
    document.getElementById("speedChartSvg").innerHTML = `<text x="250" y="100" text-anchor="middle" fill="var(--text-muted)" font-size="12">Недостаточно данных для графика</text>`;
    document.getElementById("accuracyChartSvg").innerHTML = `<text x="250" y="100" text-anchor="middle" fill="var(--text-muted)" font-size="12">Недостаточно данных для графика</text>`;
}

function renderSvgTrendCharts(results) {
    const trend = [...results].reverse().slice(-15);
    if (trend.length < 2) {
        renderEmptyCharts();
        return;
    }

    drawSvgChart("speedChartSvg", trend.map(t => t.netWpm), "#f9e2af", "WPM");
    drawSvgChart("accuracyChartSvg", trend.map(t => t.accuracy), "#a6e3a1", "%", 60, 100);
}

function drawSvgChart(svgId, values, color, unit, customMin = null, customMax = null) {
    const svg = document.getElementById(svgId);
    const w = 500, h = 200, padL = 40, padR = 20, padT = 20, padB = 30;
    const plotW = w - padL - padR;
    const plotH = h - padT - padB;

    let min = customMin !== null ? customMin : Math.min(...values);
    let max = customMax !== null ? customMax : Math.max(...values);
    if (min === max) { min = 0; max = max * 1.2 || 100; }

    const points = values.map((val, idx) => {
        const x = padL + (idx * plotW / (values.length - 1));
        const normY = (val - min) / (max - min);
        const y = (h - padB) - (normY * plotH);
        return { x, y, val };
    });

    const ptsStr = points.map(p => `${p.x.toFixed(1)},${p.y.toFixed(1)}`).join(" ");
    const areaStr = `${padL},${h - padB} ${ptsStr} ${padL + plotW},${h - padB}`;

    let svgHtml = `
        <defs>
            <linearGradient id="grad-${svgId}" x1="0" y1="0" x2="0" y2="1">
                <stop offset="0%" stop-color="${color}" stop-opacity="0.35"/>
                <stop offset="100%" stop-color="${color}" stop-opacity="0.0"/>
            </linearGradient>
        </defs>
        <line x1="${padL}" y1="${padT}" x2="${w - padR}" y2="${padT}" stroke="var(--border)" stroke-dasharray="3 3"/>
        <line x1="${padL}" y1="${h - padB}" x2="${w - padR}" y2="${h - padB}" stroke="var(--border)"/>
        <text x="${padL - 6}" y="${padT + 4}" text-anchor="end" fill="var(--text-muted)" font-size="10">${Math.round(max)}${unit}</text>
        <text x="${padL - 6}" y="${h - padB}" text-anchor="end" fill="var(--text-muted)" font-size="10">${Math.round(min)}${unit}</text>
        <polygon points="${areaStr}" fill="url(#grad-${svgId})"/>
        <polyline points="${ptsStr}" fill="none" stroke="${color}" stroke-width="2.5" stroke-linecap="round"/>
    `;

    points.forEach((p, idx) => {
        svgHtml += `
            <circle cx="${p.x.toFixed(1)}" cy="${p.y.toFixed(1)}" r="4" fill="${color}">
                <title>Тест #${idx + 1}: ${p.val.toFixed(1)} ${unit}</title>
            </circle>
            <text x="${p.x.toFixed(1)}" y="${(p.y - 8).toFixed(1)}" text-anchor="middle" fill="${color}" font-size="10" font-weight="700">${Math.round(p.val)}</text>
        `;
    });

    svg.innerHTML = svgHtml;
}

function initAdminControls() {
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

    document.getElementById("addDictBtn").addEventListener("click", async () => {
        const title = document.getElementById("newDictTitle").value.trim();
        const category = document.getElementById("newDictCategory").value;
        const language = document.getElementById("newDictLang").value;
        const difficulty = document.getElementById("newDictDiff").value;
        const content = document.getElementById("newDictContent").value.trim();

        if (!title || !content) {
            alert("Заполните название и текст словаря.");
            return;
        }

        try {
            const res = await fetch(`${API_BASE}/api/dictionaries`, {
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
                alert("Словарь успешно добавлен!");
                document.getElementById("newDictTitle").value = "";
                document.getElementById("newDictContent").value = "";
                loadAdminData();
            } else {
                alert("Ошибка сохранения словаря.");
            }
        } catch {
            alert("Сетевая ошибка при добавлении словаря.");
        }
    });
}

async function loadAdminData() {
    try {
        const uRes = await fetch(`${API_BASE}/api/users`);
        const users = unwrap(await uRes.json());
        const uBody = document.getElementById("adminUsersBody");
        uBody.innerHTML = "";

        users.forEach(u => {
            const tr = document.createElement("tr");
            const regDate = new Date(u.createdAt).toLocaleDateString("ru-RU");
            const statusText = u.isActive ? "Активен" : "Заблокирован";
            const blockActionText = u.isActive ? "Блок" : "Разблок";
            const isTargetAdmin = u.isAdmin || u.username === "admin";
            const delBtnHtml = isTargetAdmin ? "" : `<button class="btn btn-danger-outline btn-sm del-btn">Удалить</button>`;

            tr.innerHTML = `
                <td>${u.userId}</td>
                <td><strong>${escapeHtml(u.username)}</strong></td>
                <td>${escapeHtml(u.email)}</td>
                <td><span class="badge-role">${escapeHtml(u.roleDisplayName || (u.isAdmin ? "Админ" : "Пользователь"))}</span></td>
                <td>${statusText}</td>
                <td>${regDate}</td>
                <td>
                    <button class="btn btn-secondary btn-sm prof-btn" style="margin-right:4px;">Профиль</button>
                    <button class="btn btn-secondary btn-sm admin-btn" style="margin-right:4px;">Админ</button>
                    <button class="btn btn-secondary btn-sm status-btn" style="margin-right:4px;">${blockActionText}</button>
                    ${delBtnHtml}
                </td>
            `;

            tr.querySelector(".prof-btn").addEventListener("click", () => {
                loadUserProfile(u.userId, u.username);
            });

            tr.querySelector(".admin-btn").addEventListener("click", async () => {
                const res = await fetch(`${API_BASE}/api/users/${u.userId}/toggle-admin`, { method: "PUT" });
                if (res.ok) loadAdminData();
                else alert("Ошибка изменения прав администратора.");
            });

            tr.querySelector(".status-btn").addEventListener("click", async () => {
                const res = await fetch(`${API_BASE}/api/users/${u.userId}/toggle-status`, { method: "PUT" });
                if (res.ok) loadAdminData();
                else alert("Ошибка изменения статуса блокировки.");
            });

            const delBtn = tr.querySelector(".del-btn");
            if (delBtn) {
                delBtn.addEventListener("click", async () => {
                    if (!confirm(`Удалить пользователя «${u.username}» и все его тесты?`)) return;
                    const res = await fetch(`${API_BASE}/api/users/${u.userId}`, { method: "DELETE" });
                    if (res.ok) loadAdminData();
                    else alert("Ошибка удаления пользователя.");
                });
            }

            uBody.appendChild(tr);
        });

        const dRes = await fetch(`${API_BASE}/api/dictionaries/admin`);
        const dicts = unwrap(await dRes.json());
        const dBody = document.getElementById("adminDictsBody");
        dBody.innerHTML = "";

        dicts.forEach(d => {
            const tr = document.createElement("tr");
            tr.innerHTML = `
                <td>${d.dictionaryId}</td>
                <td>${escapeHtml(d.title)}</td>
                <td>${escapeHtml(d.category || "Words")}</td>
                <td>${escapeHtml(d.languageCode)}</td>
                <td>${escapeHtml(d.difficultyLevel)}</td>
                <td>${d.symbolCount}</td>
                <td>${d.isActive ? "Активен" : "Отключен"}</td>
            `;
            dBody.appendChild(tr);
        });
    } catch {
        alert("Ошибка загрузки данных админ-панели.");
    }
}

function initAuthModal() {
    const modal = document.getElementById("authModal");
    const authBtn = document.getElementById("authActionBtn");
    const closeBtn = document.getElementById("authModalCloseBtn");
    const tabLogin = document.getElementById("tabLoginBtn");
    const tabRegister = document.getElementById("tabRegisterBtn");
    const formLogin = document.getElementById("loginFormContainer");
    const formRegister = document.getElementById("registerFormContainer");
    const errEl = document.getElementById("authErrorMsg");

    authBtn.addEventListener("click", () => {
        if (state.currentUser.userId > 0) {
            logout();
        } else {
            modal.classList.add("active");
            errEl.style.display = "none";
        }
    });

    closeBtn.addEventListener("click", () => modal.classList.remove("active"));

    tabLogin.addEventListener("click", () => {
        tabLogin.classList.add("active");
        tabRegister.classList.remove("active");
        formLogin.classList.add("active");
        formRegister.classList.remove("active");
        errEl.style.display = "none";
    });

    tabRegister.addEventListener("click", () => {
        tabRegister.classList.add("active");
        tabLogin.classList.remove("active");
        formRegister.classList.add("active");
        formLogin.classList.remove("active");
        errEl.style.display = "none";
    });

    document.getElementById("submitLoginBtn").addEventListener("click", async () => {
        const login = document.getElementById("loginInput").value.trim();
        const pass = document.getElementById("loginPasswordInput").value;
        if (!login || !pass) {
            showAuthError("Заполните логин и пароль.");
            return;
        }

        try {
            const res = await fetch(`${API_BASE}/api/auth/login`, {
                method: "POST",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify({ loginOrEmail: login, password: pass })
            });

            if (res.ok) {
                const u = unwrap(await res.json());
                state.currentUser = u;
                localStorage.setItem("tt_user", JSON.stringify(u));
                updateUserBadge();
                modal.classList.remove("active");
                loadDictionaryAndRestart();
            } else {
                const err = await res.json();
                showAuthError(err.message || "Неверный логин или пароль.");
            }
        } catch {
            showAuthError("Ошибка сервера при авторизации.");
        }
    });

    document.getElementById("guestLoginBtn").addEventListener("click", () => {
        state.currentUser = { userId: 0, username: "Гость", roleDisplayName: "Гость", isAdmin: false };
        localStorage.removeItem("tt_user");
        updateUserBadge();
        modal.classList.remove("active");
        loadDictionaryAndRestart();
    });

    document.getElementById("requestEmailCodeBtn").addEventListener("click", async () => {
        const username = document.getElementById("regUsernameInput").value.trim();
        const email = document.getElementById("regEmailInput").value.trim();
        const pass = document.getElementById("regPasswordInput").value;
        const pass2 = document.getElementById("regPasswordConfirmInput").value;

        if (!username || !email || !pass) {
            showAuthError("Заполните все обязательные поля.");
            return;
        }
        if (pass.length < 6) {
            showAuthError("Пароль должен содержать минимум 6 символов.");
            return;
        }
        if (pass !== pass2) {
            showAuthError("Введенные пароли не совпадают.");
            return;
        }

        errEl.style.display = "none";
        try {
            const res = await fetch(`${API_BASE}/api/auth/send-code`, {
                method: "POST",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify({ username, email })
            });

            if (res.ok) {
                state.regPendingData = { username, email, password: pass };
                document.getElementById("codeTargetEmail").textContent = email;
                document.getElementById("regStepInputs").style.display = "none";
                document.getElementById("regStepCode").style.display = "block";
                startRegTimer(300);
            } else {
                const err = await res.json();
                showAuthError(err.message || "Ошибка отправки кода.");
            }
        } catch {
            showAuthError("Сетевая ошибка при отправке кода подтверждения.");
        }
    });

    document.getElementById("backToRegInputsBtn").addEventListener("click", () => {
        clearInterval(state.regTimerInterval);
        document.getElementById("regStepInputs").style.display = "block";
        document.getElementById("regStepCode").style.display = "none";
    });

    document.getElementById("confirmRegCodeBtn").addEventListener("click", async () => {
        const code = document.getElementById("verificationCodeInput").value.trim();
        if (!code || code.length !== 6) {
            showAuthError("Введите 6-значный проверочный код.");
            return;
        }

        try {
            const vRes = await fetch(`${API_BASE}/api/auth/verify-code`, {
                method: "POST",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify({ email: state.regPendingData.email, code })
            });

            if (!vRes.ok) {
                const vErr = await vRes.json();
                showAuthError(vErr.message || "Неверный проверочный код.");
                return;
            }

            const regRes = await fetch(`${API_BASE}/api/auth/register`, {
                method: "POST",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify(state.regPendingData)
            });

            if (regRes.ok) {
                const newUser = unwrap(await regRes.json());
                state.currentUser = newUser;
                localStorage.setItem("tt_user", JSON.stringify(newUser));
                updateUserBadge();
                clearInterval(state.regTimerInterval);
                modal.classList.remove("active");
                alert("Регистрация успешно завершена! Добро пожаловать.");
                loadDictionaryAndRestart();
            } else {
                const regErr = await regRes.json();
                showAuthError(regErr.message || "Ошибка завершения регистрации.");
            }
        } catch {
            showAuthError("Сетевая ошибка при регистрации.");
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
            document.getElementById("codeTimerDisplay").textContent = "Истек";
            showAuthError("Срок действия кода истек. Запросите новый код.");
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
    errEl.textContent = msg;
    errEl.style.display = "block";
}

function logout() {
    state.currentUser = { userId: 0, username: "Гость", roleDisplayName: "Гость", isAdmin: false };
    localStorage.removeItem("tt_user");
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

function initTrieSearch() {
    const input = document.getElementById("triePrefixInput");
    const container = document.getElementById("trieResultsContainer");
    if (!input || !container) return;

    let debounceTimer = null;
    input.addEventListener("input", () => {
        clearTimeout(debounceTimer);
        const prefix = input.value.trim();
        if (prefix.length === 0) {
            container.style.display = "none";
            container.innerHTML = "";
            return;
        }

        debounceTimer = setTimeout(async () => {
            try {
                const res = await fetch(`${API_BASE}/api/dictionaries/search-prefix?prefix=${encodeURIComponent(prefix)}&limit=12`);
                if (res.ok) {
                    const resJson = await res.json();
                    const words = unwrap(resJson);
                    container.innerHTML = "";
                    if (words && words.length > 0) {
                        words.forEach(word => {
                            const tag = document.createElement("span");
                            tag.className = "trie-word-tag";
                            tag.textContent = word;
                            tag.title = "Выбрать для тренировки";
                            tag.addEventListener("click", () => {
                                state.targetText = word;
                                resetSession();
                            });
                            container.appendChild(tag);
                        });
                        container.style.display = "flex";
                    } else {
                        container.innerHTML = `<span style="color:var(--text-muted); font-size:12px;">Слов с префиксом «${escapeHtml(prefix)}» не найдено в префиксном дереве</span>`;
                        container.style.display = "block";
                    }
                }
            } catch {}
        }, 180);
    });
}

