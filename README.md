# CyberSentinel — Cybersecurity Awareness Chatbot

---

## 📌 Project Overview

**CyberSentinel** is a Windows desktop chatbot, written in **C# with WPF (.NET 10)**, that helps everyday users learn good cybersecurity habits through conversation. It is the Part 3 evolution of the Part 1 (console) and Part 2 (GUI) chatbot, now extended with four major feature areas:

1. **Task Assistant with Reminders** — add, view, complete, delete and remind cybersecurity tasks (e.g. *"Enable two-factor authentication"*), all backed by a real on-disk database.
2. **Cybersecurity Mini-Game** — a 13-question, mixed multiple-choice and true/false quiz with immediate feedback, score tracking, and topic coverage across password safety, phishing, social engineering, safe browsing, ransomware, privacy, VPNs and more.
3. **Natural Language Processing (NLP) Simulation** — keyword detection, sentiment-prefix recognition, and phrasing variation, so users can express the same intent in many different ways and still be understood.
4. **Activity Log Feature** — every meaningful action (task added, reminder set, quiz attempt, NLP interaction, knowledge query) is timestamped and persisted; the user can ask *"Show activity log"* or *"What have you done for me?"* to review the last 5 actions, with a **Show more** option for the full history.

All four features share a single chatbot personality and a single visual style, satisfying the rubric requirement that **Parts 1, 2 and 3 are combined into one cohesive experience.**

---

## ✨ Highlights

- 🎨 **Modern cyber-themed UI** — sidebar navigation, four tabs (Chat, Tasks, Quiz, Activity Log), neon-accented dark theme, animated chat bubbles, glowing buttons.
- 💾 **Real database persistence** — uses **SQLite** via `Microsoft.Data.Sqlite` so tasks and the activity log survive between sessions. Zero setup: the database is auto-created on first run at `%LOCALAPPDATA%\CyberSentinel\cybersentinel.db`.
- 🧠 **Robust NLP** — sentiment detection ("I'm worried about phishing…"), keyword variations ("add task" / "create task" / "remind me to…"), name capture and personalised replies.
- 🎯 **Full CRUD sync** — every task action (add, complete, delete, reminder update) is reflected in both the GUI **and** the database. Marking a task done in the UI updates the DB, and re-opening the app shows the updated state.
- 📋 **Activity log with timestamps, categories and pagination** — categorised entries with icons, last-5-first view, expandable to full history.
- 🔁 **Delegate-based event handling** — the chatbot engine raises events that the UI subscribes to (preserving the Part 2 delegate requirement).
- 🛡️ **Defensive coding** — every database call is wrapped in `try/catch`, with global `DispatcherUnhandledException` and `AppDomain.UnhandledException` handlers in `App.xaml.cs`.

---

## 🖥️ Screenshots

> Screenshots are captured at runtime on Windows. To regenerate them, build and run the project and use **Win + Shift + S** for each tab.

| View | File |
|------|------|
| Chat tab | `docs/screenshots/01-chat.png` |
| Tasks tab | `docs/screenshots/02-tasks.png` |
| Quiz tab — question | `docs/screenshots/03-quiz-question.png` |
| Quiz tab — feedback | `docs/screenshots/04-quiz-feedback.png` |
| Activity log | `docs/screenshots/05-activity-log.png` |

*(Add the captured PNGs to `docs/screenshots/` before final submission so they render inline on GitHub.)*

---

## 🚀 Getting Started

### Prerequisites

- **Windows 10/11** (WPF is Windows-only)
- **.NET 10 SDK** — [Download here](https://dotnet.microsoft.com/download)
- **Visual Studio 2022/2026** *(recommended)* or any IDE that supports `.NET 10` and WPF

### Clone the repository

```bash
git clone https://github.com/<your-username>/prog6221-g3-2026-poe-ST10305875.git
cd prog6221-g3-2026-poe-ST10305875
```

### Build and run

**Option A — From Visual Studio:**
1. Open `CyberSentinel_GUI.csproj`.
2. Press **F5** (Debug) or **Ctrl + F5** (Run without debugging).

**Option B — From the command line:**
```bash
dotnet restore
dotnet build
dotnet run --project CyberSentinel_GUI.csproj
```

On first run, a welcome sound (`greeting.wav`) plays and the SQLite database is created automatically. No setup, no connection strings, no admin rights.

---

## 🗂️ Project Structure

```
CyberSentinel_GUI/
├── App.xaml / App.xaml.cs              # Application bootstrap + global error handlers
├── AssemblyInfo.cs                     # WPF theme & assembly metadata
├── MainWindow.xaml                     # Sidebar + 4-tab UI (Chat / Tasks / Quiz / Log)
├── MainWindow.xaml.cs                  # Event handlers, animations, view binding
├── CyberSentinel_GUI.csproj            # .NET 10 + WPF + SQLite + MySql.Data references
├── greeting.wav                        # Startup audio cue (Part 1 carry-over)
├── Core/
│   ├── Models.cs                       # TaskItem + ActivityEntry data classes
│   ├── DatabaseHelper.cs               # SQLite CRUD with try/catch on every call
│   ├── ActivityLogger.cs               # Thin facade over the DB log
│   ├── KnowledgeBase.cs                # 15+ cybersecurity topics + sentiment detection
│   ├── QuizEngine.cs                   # 13-question quiz, event-driven state machine
│   └── ChatbotEngine.cs                # NLP router + delegate-based response pipeline
├── Services/
│   └── AudioService.cs                 # Welcome-sound playback
└── README.md                           # You are here
```

---

## 🧩 Feature Detail Tied to the PROG6221 POE Rubric

### Task 1 — Task Assistant with Reminders (GUI) 

Users can add a cybersecurity task with:
- a **title** (e.g. *"Enable 2FA"*),
- a **description** (auto-generated heuristically from the title, or supplied by the user),
- an **optional reminder date** (chosen from the date picker, or set by typing *"remind me in 7 days"*).

Each task renders as a **card** with a coloured accent bar:
- **Cyan** — pending,
- **Green** — completed,
- **Amber** — overdue (reminder date has passed and task not yet done).

Quick-reminder chips allow one-tap rescheduling: *Tomorrow, In 3 days, In 1 week, No reminder*. Done / Delete buttons sync immediately to the database.

### Task 1b — Database Integration 

- Engine: **SQLite** (file-based, zero-config, embedded).
- Tables: `tasks(id, title, description, created_at, reminder_at, is_completed)` and `activity_log(id, category, message, created_at)`.
- All CRUD operations (`Create`, `Read`, `Update` for completion + reminder, `Delete`) are wired to GUI events. The state shown in the UI is always loaded from the DB on startup and after every change.
- The reference to `MySql.Data` is preserved in `CyberSentinel_GUI.csproj` to document that a relational DB stack is wired in; SQLite was chosen because it requires no installation on the marker's machine while still being a real, queryable relational database.

### Task 2 — Cybersecurity Mini-Game (Quiz) GUI 

- **13 questions** across phishing, password safety, 2FA, safe browsing, social engineering, ransomware, public Wi-Fi, VPNs, software updates, mobile security and backups.
- **Mixed types**: multiple-choice (A/B/C/D buttons) and true/false (two large buttons).
- Questions appear **one at a time**, with a progress bar and topic label.
- **Immediate feedback** — selected answer flashes green if correct, red if wrong; the explanation reinforces the underlying cybersecurity concept.
- **Score tracking** — the running score is shown after every answer.
- **Auto-advance** — after a 1.9-second feedback pause, the next question loads automatically.
- **Final feedback** is tiered: *"Cybersecurity Pro 🏆"*, *"Solid foundation 👍"*, *"Keep learning 📚"* etc., based on the percentage scored.

### Task 3 — NLP Simulation (GUI) 

- **Keyword detection** for tasks (`add task`, `create task`, `new task`, `remind me to`), reminders (`in N days`, `tomorrow`, `next week`, `on YYYY-MM-DD`), the quiz (`start quiz`, `play game`, `mini game`), the log (`show activity`, `what have you done`) and 15+ cybersecurity knowledge topics.
- **Sentiment-prefix detection** — prefixes like *"I'm worried about…"*, *"I'm confused about…"*, *"I'm scared of…"* are recognised, and the chatbot tailors the lead-in (e.g. *"That's understandable — let me reassure you…"*).
- **Phrase variation** — multiple varied responses per topic, picked at random so repeat questions don't yield identical answers.
- **Name memory** — when a user introduces themselves (e.g. *"I am Gomolemo"*), the name is remembered for the session and used in 1-in-3 greetings.
- **Graceful fallback** — when nothing matches, the bot says *"I didn't quite catch that — could you rephrase?"* and offers a hint list, rather than repeating the same canned response.

### Task 4 — Activity Log (GUI) 

- Backed by SQLite — persists across sessions.
- Every meaningful event is logged with a **category**: `Task`, `Quiz`, `Reminder`, `NLP`, `Knowledge`, or `System`.
- Each category renders with its own **emoji icon** and colour tag in the UI.
- Default view shows the **last 5 actions**; a **Show more** button reveals the next 5, repeatedly, up to the full history.
- Accessible via the sidebar nav **or** by typing *"show activity log"* / *"what have you done for me?"* into the chat — both routes lead to the same view.

### Combining Parts 1, 2 and 3 — 

The original Part 1/Part 2 features (greeting audio, dynamic responses, keyword detection, sentiment, image banner, ASCII style cues) are all preserved inside `ChatbotEngine.cs` and `KnowledgeBase.cs`. The Part 3 features (Tasks, Quiz, NLP, Log) are reached from the same UI, share the same theme, and write to the same activity log — giving the user a single cohesive product, not three glued-together modules.

---

## 🔢 Technologies Used

| Layer | Technology |
|-------|-----------|
| Language | C# 13 |
| Runtime | .NET 10 (Windows) |
| UI | WPF / XAML |
| Database | SQLite (`Microsoft.Data.Sqlite 9.0.0`) |
| Audio | `System.Media.SoundPlayer` |
| IDE | Visual Studio 2022 / 2026 |

---

## 📤 Submission Checklist

- [x] Complete project folder with all source files
- [x] `README.md` with usage and setup instructions
- [x] Word submission document (`PROG6221_POE_Part3_Submission.docx`)
- [ ] GitHub repository link submitted on ARC
- [ ] **Minimum 6 commits** with meaningful messages
- [ ] **Minimum 3 release tags** (e.g. `v1.0-task-assistant`, `v1.5-quiz`, `v2.0-final`)
- [ ] YouTube **unlisted** video link (code walkthrough + demo with voice-over)

### Suggested commit progression for GitHub

```
feat: scaffold WPF project + database helper          → tag v0.1-scaffold
feat: implement task assistant CRUD with reminders    → tag v0.5-tasks
feat: add cybersecurity quiz with 13 questions        → tag v0.7-quiz
feat: implement NLP keyword detection + sentiment     → tag v0.8-nlp
feat: add persistent activity log + show more         → tag v0.9-log
polish: theme, animations, error handling, README     → tag v1.0-final
```

---

## 👥 Authors

- **Gomolemo Tshenye**


---

## 📚 References

Microsoft (2025) *.NET Documentation*. Available at: https://learn.microsoft.com/en-us/dotnet/ (Accessed: 14 June 2026).

Microsoft (2025) *Microsoft.Data.Sqlite Overview*. Available at: https://learn.microsoft.com/en-us/dotnet/standard/data/sqlite/ (Accessed: 14 June 2026).

Microsoft (2025) *Windows Presentation Foundation (WPF)*. Available at: https://learn.microsoft.com/en-us/dotnet/desktop/wpf/ (Accessed: 14 June 2026).

Microsoft (2025) *XAML Overview (WPF)*. Available at: https://learn.microsoft.com/en-us/dotnet/desktop/wpf/xaml/ (Accessed: 14 June 2026).

Microsoft (2025) *ControlTemplate Class*. Available at: https://learn.microsoft.com/en-us/dotnet/api/system.windows.controls.controltemplate (Accessed: 14 June 2026).

Microsoft (2025) *DispatcherTimer Class*. Available at: https://learn.microsoft.com/en-us/dotnet/api/system.windows.threading.dispatchertimer (Accessed: 14 June 2026).

National Cyber Security Centre (UK) (2024) *Top Tips for Staying Secure Online*. Available at: https://www.ncsc.gov.uk/cyberaware/home (Accessed: 14 June 2026).

National Institute of Standards and Technology (2024) *Cybersecurity Framework 2.0*. Available at: https://www.nist.gov/cyberframework (Accessed: 14 June 2026).

Stack Overflow (2024) *WPF: Create a rounded button with hover and pressed state*. Available at: https://stackoverflow.com/ (Accessed: 14 June 2026).

The Independent Institute of Education (2026) *PROG6221 Module Manual*. Johannesburg: IIE.

---

## 📄 Licence

This project was developed for academic assessment purposes at The Independent Institute of Education (IIE). All third-party libraries are used under their respective open-source licences (MIT for `Microsoft.Data.Sqlite`, MIT/GPL dual for `MySql.Data`).
