# TypingTrainer

**English** | [Русский](README.ru.md)

TypingTrainer is a fast, responsive web-based touch typing trainer designed with sub-millisecond input latency, per-keystroke biometric telemetry (Dwell Time, Flight Time), competitive typing metrics (Net WPM, Gross WPM, CPM, Accuracy, Consistency), and text difference analysis using the Levenshtein distance algorithm.

Inspired by Monkeytype and competitive speed typing standards. Author's benchmark profile: [Monkeytype (GarNOx21)](https://monkeytype.com/profile/GarNOx21).

## Features

- Zero-latency Single Page Application on pure vanilla JavaScript without heavy frontend frameworks.
- Live competitive metrics: Net WPM, Gross WPM, CPM, Accuracy, and Consistency (rhythm stability).
- Keystroke telemetry tracking individual key hold duration (Dwell Time) and inter-key transition intervals (Flight Time).
- Text divergence analysis with Levenshtein distance backtracking (substitutions, insertions, deletions).
- Catppuccin Mocha (dark) and Latte (light) color themes with segmented controls.
- Bilingual interface (RU / EN) and dictionaries for Russian (`ru-RU`) and English (`en-US`) across three difficulty tiers (Beginner, Intermediate, Advanced) and two modes (Words, Text).
- Leaderboard with dynamic filtering and OpenXML Excel (`.xlsx`) export via ClosedXML.
- User profiles with interactive SVG trend charts (WPM & Accuracy) and test history.
- Admin dashboard: user role management, account status toggles, dictionary catalog management with JSON export and import.
- Security: PBKDF2-SHA512 password hashing (100,000 iterations, 128-bit salt), 2FA email verification via SMTP, and guest mode.

## Hotkeys

| Key | Action |
|---|---|
| Any character | Begin typing and start session timer |
| Backspace | Delete previous character |
| Ctrl + Backspace | Delete current or previous word |
| Tab | Instantly restart session with new text |

## Quick Start

### Prerequisites
- .NET SDK 10.0 or higher
- Microsoft SQL Server 2019 / 2022 / 2025 (including SQL Server Express)
- Modern web browser (Chrome, Edge, Firefox)

### 1. Database Setup
Run the deployment batch script:
```powershell
.\database\deploy.bat
```
Or execute `database/full_setup.sql` in SQL Server Management Studio (SSMS).

### 2. SMTP Configuration (Optional)
To enable email verification codes during registration, provide your credentials in the gitignored `src/TypingTrainer.WebApi/appsettings.Local.json` file (or via `dotnet user-secrets` / environment variables `EmailSettings__SenderEmail` and `EmailSettings__AppPassword`):
```json
{
  "EmailSettings": {
    "SenderEmail": "your-email@example.com",
    "AppPassword": "your-app-password"
  }
}
```

### 3. Run Application
Run the launcher script (starts server and opens browser):
```powershell
.\run.bat
```
Or use the .NET CLI:
```powershell
dotnet run --project src/TypingTrainer.WebApi
```

The application will be accessible at:
- Web UI (Local): http://localhost:5000
- OpenAPI specification: http://localhost:5000/openapi/v1.json

### 4. Connecting to an Existing Host (No Local Build Required)
If the server is already hosted on another developer's machine, teammates on the same local network (Wi-Fi, Ethernet, Hotspot) do not need to install .NET SDK or set up the database locally. Simply navigate to the host's IP address in any modern browser:
```text
http://<host-ip>:5000
```
Example:
```text
http://192.168.1.139:5000
```
The host PC displays its active LAN IP directly in the console upon server launch.

### Default Credentials

| Role | Username | Password | Email |
|---|---|---|---|
| Administrator | admin | admin123 | admin@bsuir.by |
| Guest | - | - | Instant access via "Guest Login" |

## License

MIT
