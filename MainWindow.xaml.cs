// ============================================================
// File   : MainWindow.xaml.cs
// Author : Gomolemo Tshenye
// Module : PROG6221 — POE Part 3 (CyberBuddy_GUI)
// Purpose: GUI controller. Wires the four tabs (Chat, Tasks,
//          Quiz, Activity Log) to the shared ChatbotEngine so
//          an action taken on one tab is reflected on the
//          others. Uses the WPF event-driven pattern
//          (Microsoft Learn, 2025g) and DispatcherTimer for
//          quiz auto-advance (Microsoft Learn, 2025i).
//
// UI palette: "Ink & Blue" — ink backgrounds (#0A0820, #15123A,
//             #1E1A48), electric blue primary (#4DA8FF), hot
//             pink secondary (#FF4FA3), mint success (#56F0B8).
// ============================================================

using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using CyberBuddy_GUI.Core;
using CyberBuddy_GUI.Services;

namespace CyberBuddy_GUI
{
    // ============================================================
    // DELEGATE REQUIREMENT (rubric: "Use Delegates" carried over
    // from Part 2). Used to push chat messages into the UI without
    // tightly coupling the engine to the visual layer
    // (Microsoft Learn, 2025j).
    // ============================================================
    public delegate void ChatUpdateHandler(string message, bool isBot);

    public partial class MainWindow : Window
    {
        // ---- Engine + state ----
        private readonly ChatbotEngine _engine;
        private readonly ChatUpdateHandler _updateChatUI;
        private int _logVisibleCount = 5;          // start with 5 visible per the rubric
        private int _quizHighScore = -1;           // best score this session
        private bool _quizAnswerLocked = false;    // prevent double-click

        // ---- Centralised palette constants ----
        // Keeping the hex values in one place keeps the "Ink & Blue"
        // theme consistent across XAML and code-behind (Adobe Inc., 2024).
        private const string ClrBgPanel    = "#15123A"; // ink panel
        private const string ClrBgCard     = "#1E1A48"; // card
        private const string ClrBgCardHi   = "#2A2358"; // card hover
        private const string ClrBgTask     = "#1A1640"; // completed task bg
        private const string ClrBorder     = "#3A2D60";
        private const string ClrBorderSoft = "#231347";
        private const string ClrBlue       = "#4DA8FF"; // primary
        private const string ClrPink       = "#FF4FA3"; // secondary
        private const string ClrSuccess    = "#56F0B8";
        private const string ClrDanger     = "#FF5577";
        private const string ClrWarning    = "#FFC857";
        private const string ClrTextPri    = "#EAE6FF";
        private const string ClrTextSec    = "#A4A0CF";
        private const string ClrTextDim    = "#6E6A99";
        private const string ClrBubbleUser = "#1A4A7A"; // user chat bubble bg
        private const string ClrBubbleUserBd = "#4DA8FF"; // user chat bubble border
        private const string ClrBubbleSelf = "#FFD9EC"; // pastel pink for user-name label

        // Rotating tip strings shown in the sidebar.
        // Tips synthesised from NIST and CISA guidance
        // (NIST, 2020; CISA, 2024).
        private readonly string[] _tips = new[]
        {
            "Use a long passphrase — length beats complexity.",
            "Enable 2FA on email first — email controls password resets.",
            "Never click unexpected attachments — phishing's #1 trick.",
            "Back up offline — ransomware can't encrypt what it can't reach.",
            "On public Wi-Fi, assume someone is watching. Use a VPN.",
            "Patch your OS — updates fix real, exploited holes.",
            "Lock down social profiles — attackers harvest them for targeted scams.",
        };
        private int _tipIndex = 0;

        public MainWindow()
        {
            InitializeComponent();
            _engine = new ChatbotEngine();
            _updateChatUI = AddMessageToScreen;

            // React to quiz state changes so the visual UI stays in sync
            // whether the user answered via chat or via the Quiz tab.
            // Uses the EventHandler publish/subscribe pattern
            // (Microsoft Learn, 2025k).
            _engine.Quiz.StateChanged += (_, __) => RefreshQuizUI();
        }

        // -------------------------------------------------------------
        //  WINDOW LOAD — initial population
        // -------------------------------------------------------------
        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            // Guard with OperatingSystem.IsWindows() so the WPF audio
            // call is skipped on non-Windows tooling
            // (Microsoft Learn, 2025l).
            if (OperatingSystem.IsWindows())
            {
                AudioService.PlayVoiceGreeting();
            }

            DbPathLabel.Text = "DB: " + System.IO.Path.GetFileName(_engine.Database.DatabasePath);

            // Initial bot greeting (asks for the user's name)
            _updateChatUI(_engine.Greeting(), true);

            RefreshTaskList();
            RefreshLog();
            RefreshHeaderStats();
            RefreshQuizUI();
            RotateTip();
        }

        // -------------------------------------------------------------
        //  NAVIGATION
        // -------------------------------------------------------------
        private void Nav_Click(object sender, RoutedEventArgs e)
        {
            // Visually mark active tab. The pink left-edge indicator is
            // driven by the NavButton style triggers (Microsoft Learn, 2025h).
            foreach (var b in new[] { NavChatBtn, NavTasksBtn, NavQuizBtn, NavLogBtn })
                b.Tag = null;

            TabChat.Visibility  = Visibility.Collapsed;
            TabTasks.Visibility = Visibility.Collapsed;
            TabQuiz.Visibility  = Visibility.Collapsed;
            TabLog.Visibility   = Visibility.Collapsed;

            if (sender == NavChatBtn)
            {
                NavChatBtn.Tag = "active";
                TabChat.Visibility = Visibility.Visible;
                HeaderTitle.Text = "Chat Assistant";
                HeaderSub.Text = "Ask me anything about cybersecurity, or use commands to manage tasks.";
                UserInputBox.Focus();
            }
            else if (sender == NavTasksBtn)
            {
                NavTasksBtn.Tag = "active";
                TabTasks.Visibility = Visibility.Visible;
                HeaderTitle.Text = "Task Assistant";
                HeaderSub.Text = "Plan, track, and complete your cybersecurity hygiene tasks.";
                RefreshTaskList();
            }
            else if (sender == NavQuizBtn)
            {
                NavQuizBtn.Tag = "active";
                TabQuiz.Visibility = Visibility.Visible;
                HeaderTitle.Text = "Cybersecurity Quiz";
                HeaderSub.Text = "Test your knowledge with 13 questions covering today's biggest threats.";
                RefreshQuizUI();
            }
            else if (sender == NavLogBtn)
            {
                NavLogBtn.Tag = "active";
                TabLog.Visibility = Visibility.Visible;
                HeaderTitle.Text = "Activity Log";
                HeaderSub.Text = "Every action CyberBuddy has taken on your behalf.";
                _logVisibleCount = 5;
                RefreshLog();
            }

            RefreshHeaderStats();
            RotateTip();
        }

        // -------------------------------------------------------------
        //  CHAT TAB
        // -------------------------------------------------------------
        private void SendButton_Click(object sender, RoutedEventArgs e) => ProcessUserMessage();

        // Listen for Enter so the input feels conversational
        // (Microsoft Learn, 2025m).
        private void UserInputBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) ProcessUserMessage();
        }

        private void QuickAction_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button b && b.Tag is string tag && !string.IsNullOrWhiteSpace(tag))
            {
                UserInputBox.Text = tag;
                ProcessUserMessage();
            }
        }

        private void ClearChat_Click(object sender, RoutedEventArgs e)
        {
            ChatPanel.Children.Clear();
            _updateChatUI("Chat cleared. The activity log keeps the full history.", true);
        }

        private void ProcessUserMessage()
        {
            string input = UserInputBox.Text;
            if (string.IsNullOrWhiteSpace(input)) return;

            _updateChatUI(input, false);
            UserInputBox.Clear();

            string response = _engine.ProcessInput(input);
            _updateChatUI(response, true);

            // Refresh cross-tab views so the chat and the visual panels stay in sync.
            RefreshTaskList();
            RefreshLog();
            RefreshHeaderStats();
            RefreshQuizUI();
        }

        // Builds and appends a chat bubble. Bot bubbles use ink-card on
        // the left, user bubbles use a blue card on the right
        // (Adobe Inc., 2024). The fade-in is a DoubleAnimation
        // (Microsoft Learn, 2025n).
        private void AddMessageToScreen(string message, bool isBot)
        {
            var bubble = new Border
            {
                CornerRadius     = new CornerRadius(12),
                Padding          = new Thickness(14, 11, 14, 11),
                Margin           = new Thickness(5, 6, 5, 6),
                MaxWidth         = 620,
                HorizontalAlignment = isBot ? HorizontalAlignment.Left : HorizontalAlignment.Right,
                Background       = isBot
                    ? new SolidColorBrush((Color)ColorConverter.ConvertFromString(ClrBgCard))
                    : new SolidColorBrush((Color)ColorConverter.ConvertFromString(ClrBubbleUser)),
                BorderBrush      = isBot
                    ? new SolidColorBrush((Color)ColorConverter.ConvertFromString(ClrBorder))
                    : new SolidColorBrush((Color)ColorConverter.ConvertFromString(ClrBubbleUserBd)),
                BorderThickness  = new Thickness(1)
            };

            var stack = new StackPanel();

            var who = new TextBlock
            {
                Text = isBot ? "🛡 CyberBuddy" : "👤 You",
                // Bot label = hot pink (brand accent),
                // User label = soft pastel pink for warmth.
                Foreground = new SolidColorBrush(isBot
                    ? (Color)ColorConverter.ConvertFromString(ClrPink)
                    : (Color)ColorConverter.ConvertFromString(ClrBubbleSelf)),
                FontSize = 10,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 4)
            };
            stack.Children.Add(who);

            var text = new TextBlock
            {
                Text = message,
                Foreground = Brushes.White,
                TextWrapping = TextWrapping.Wrap,
                FontSize = 13.5,
                LineHeight = 20,
                LineStackingStrategy = LineStackingStrategy.BlockLineHeight
            };
            stack.Children.Add(text);

            bubble.Child = stack;

            // Fade-in animation (Microsoft Learn, 2025n).
            bubble.Opacity = 0;
            ChatPanel.Children.Add(bubble);
            var fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(180));
            bubble.BeginAnimation(OpacityProperty, fade);

            ChatScroll.ScrollToEnd();
        }

        // -------------------------------------------------------------
        //  TASKS TAB
        // -------------------------------------------------------------
        private void AddTask_Click(object sender, RoutedEventArgs e)
        {
            string title = TaskTitleBox.Text?.Trim() ?? "";
            string desc  = TaskDescBox.Text?.Trim() ?? "";
            DateTime? reminder = TaskReminderPicker.SelectedDate;

            if (string.IsNullOrWhiteSpace(title))
            {
                MessageBox.Show("Please enter a task title.", "CyberBuddy",
                                MessageBoxButton.OK, MessageBoxImage.Information);
                TaskTitleBox.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(desc))
            {
                // Default description when the user leaves the box blank.
                desc = "Cybersecurity task to keep you protected and organised.";
            }

            int id = _engine.Database.AddTask(title, desc, reminder);
            if (id <= 0)
            {
                MessageBox.Show("Could not save that task. Please try again.", "CyberBuddy",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            _engine.Logger.Log("Task",
                $"Added task #{id} '{title}'" +
                (reminder.HasValue ? $" (reminder {reminder:yyyy-MM-dd})" : ""));

            TaskTitleBox.Clear();
            TaskDescBox.Clear();
            TaskReminderPicker.SelectedDate = null;

            RefreshTaskList();
            RefreshLog();
            RefreshHeaderStats();
        }

        private void QuickReminder_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button b && b.Tag is string tag && int.TryParse(tag, out int days))
            {
                TaskReminderPicker.SelectedDate = days == 0 ? null : DateTime.Today.AddDays(days);
            }
        }

        private void RefreshTasks_Click(object sender, RoutedEventArgs e) => RefreshTaskList();

        private void RefreshTaskList()
        {
            TaskListPanel.Children.Clear();
            var tasks = _engine.Database.GetAllTasks();
            TaskCountLabel.Text = tasks.Count switch
            {
                0 => "No tasks yet — add one above to get started.",
                1 => "1 task",
                _ => $"{tasks.Count} tasks  ·  {tasks.Count(t => !t.IsCompleted)} pending"
            };

            if (tasks.Count == 0)
            {
                var empty = new TextBlock
                {
                    Text = "Nothing here yet. Try: \"Enable 2FA on email\".",
                    Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(ClrTextDim)),
                    FontSize = 12,
                    FontStyle = FontStyles.Italic,
                    Margin = new Thickness(4, 14, 0, 0)
                };
                TaskListPanel.Children.Add(empty);
                return;
            }

            foreach (var t in tasks)
                TaskListPanel.Children.Add(BuildTaskCard(t));
        }

        /// <summary>Builds a single visual task card (Microsoft Learn, 2025g).</summary>
        private Border BuildTaskCard(TaskItem t)
        {
            var bg = t.IsCompleted ? ClrBgTask : ClrBgCard;
            var border = new Border
            {
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(bg)),
                BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(ClrBorder)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(16, 12, 14, 12),
                Margin = new Thickness(0, 0, 0, 8)
            };

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });          // accent
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            // Left accent bar
            //   mint   = done
            //   amber  = overdue
            //   blue   = pending (default)
            string accent = t.IsCompleted
                ? ClrSuccess
                : (t.ReminderDate.HasValue && t.ReminderDate.Value.Date < DateTime.Today
                    ? ClrWarning : ClrBlue);
            var accentBar = new Border
            {
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(accent)),
                CornerRadius = new CornerRadius(3),
                Width = 4,
                Margin = new Thickness(0, 2, 12, 2)
            };
            Grid.SetColumn(accentBar, 0);
            grid.Children.Add(accentBar);

            // Middle: title, description, meta
            var middle = new StackPanel();
            Grid.SetColumn(middle, 1);

            var titleRow = new StackPanel { Orientation = Orientation.Horizontal };
            titleRow.Children.Add(new TextBlock
            {
                Text = $"#{t.Id}  ",
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(ClrTextDim)),
                FontWeight = FontWeights.Bold,
                FontSize = 12,
                VerticalAlignment = VerticalAlignment.Center
            });
            titleRow.Children.Add(new TextBlock
            {
                Text = t.Title,
                Foreground = Brushes.White,
                FontWeight = FontWeights.SemiBold,
                FontSize = 14,
                TextDecorations = t.IsCompleted ? TextDecorations.Strikethrough : null,
                VerticalAlignment = VerticalAlignment.Center
            });
            middle.Children.Add(titleRow);

            if (!string.IsNullOrWhiteSpace(t.Description))
            {
                middle.Children.Add(new TextBlock
                {
                    Text = t.Description,
                    Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(ClrTextSec)),
                    FontSize = 12,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 4, 0, 0)
                });
            }

            var meta = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 0) };
            meta.Children.Add(new TextBlock
            {
                Text = t.StatusBadge,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(t.IsCompleted ? ClrSuccess : ClrBlue)),
                FontSize = 11,
                FontWeight = FontWeights.SemiBold
            });
            meta.Children.Add(new TextBlock
            {
                Text = "  ·  " + t.ReminderText,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(ClrTextSec)),
                FontSize = 11
            });
            meta.Children.Add(new TextBlock
            {
                Text = $"  ·  added {t.CreatedAt:MMM d, HH:mm}",
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(ClrTextDim)),
                FontSize = 11
            });
            middle.Children.Add(meta);

            grid.Children.Add(middle);

            // Right: actions
            var actions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(actions, 2);

            if (!t.IsCompleted)
            {
                var completeBtn = new Button
                {
                    Content = "✓ Done",
                    Style = (Style)FindResource("GhostButton"),
                    Margin = new Thickness(0, 0, 6, 0),
                    Tag = t.Id
                };
                completeBtn.Click += CompleteTask_Click;
                actions.Children.Add(completeBtn);
            }

            var deleteBtn = new Button
            {
                Content = "🗑 Delete",
                Style = (Style)FindResource("DangerButton"),
                Tag = t.Id
            };
            deleteBtn.Click += DeleteTask_Click;
            actions.Children.Add(deleteBtn);

            grid.Children.Add(actions);
            border.Child = grid;
            return border;
        }

        private void CompleteTask_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button b && b.Tag is int id)
            {
                if (_engine.Database.MarkTaskCompleted(id))
                {
                    _engine.Logger.Log("Task", $"Marked task #{id} as complete.");
                    RefreshTaskList();
                    RefreshLog();
                    RefreshHeaderStats();
                }
            }
        }

        private void DeleteTask_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button b && b.Tag is int id)
            {
                var confirm = MessageBox.Show($"Delete task #{id}?", "Confirm",
                    MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (confirm == MessageBoxResult.Yes)
                {
                    if (_engine.Database.DeleteTask(id))
                    {
                        _engine.Logger.Log("Task", $"Deleted task #{id}.");
                        RefreshTaskList();
                        RefreshLog();
                        RefreshHeaderStats();
                    }
                }
            }
        }

        // -------------------------------------------------------------
        //  QUIZ TAB
        // -------------------------------------------------------------
        private void QuizStart_Click(object sender, RoutedEventArgs e)
        {
            _engine.Quiz.StartQuiz();
            _engine.Logger.Log("Quiz", "Started quiz from Quiz tab.");
            HideQuizFeedback();
            RefreshLog();
        }

        private void QuizAbort_Click(object sender, RoutedEventArgs e)
        {
            _engine.Quiz.AbortQuiz();
            _engine.Logger.Log("Quiz", "Aborted quiz.");
            HideQuizFeedback();
            RefreshLog();
        }

        private void RefreshQuizUI()
        {
            var quiz = _engine.Quiz;
            QuizScoreLabel.Text = $"{quiz.Score} / {quiz.Total}";

            // Progress (pink fill)
            double pct = quiz.IsQuizActive
                ? (double)quiz.CurrentQuestionIndex / quiz.Total
                : (quiz.CurrentQuestionIndex >= quiz.Total ? 1.0 : 0.0);
            double targetWidth = Math.Max(0, (QuizFeedbackBorder.ActualWidth > 0 ? QuizFeedbackBorder.ActualWidth : 600) * pct);
            QuizProgressBar.Width = Math.Max(0, targetWidth);

            // Quiz tab visibility of controls
            if (quiz.IsQuizActive)
            {
                QuizStartBtn.Visibility   = Visibility.Collapsed;
                QuizAbortBtn.Visibility   = Visibility.Visible;
                QuizRestartBtn.Visibility = Visibility.Collapsed;

                _quizAnswerLocked = false;

                var q = quiz.CurrentQuestion;
                QuizQuestionLabel.Text = $"Q{quiz.CurrentQuestionIndex + 1} of {quiz.Total} — {q.QuestionText}";
                QuizTopicLabel.Text = "TOPIC: " + q.Topic.ToUpper();

                QuizOptionsPanel.Children.Clear();

                if (q.IsTrueFalse)
                {
                    QuizOptionsPanel.Children.Add(BuildOptionButton("✓  True",  0));
                    QuizOptionsPanel.Children.Add(BuildOptionButton("✗  False", 1));
                }
                else if (q.Options != null)
                {
                    for (int i = 0; i < q.Options.Count; i++)
                    {
                        string label = $"{(char)('A' + i)}.  {q.Options[i]}";
                        QuizOptionsPanel.Children.Add(BuildOptionButton(label, i));
                    }
                }
            }
            else
            {
                // Not active: either pre-start or finished
                QuizOptionsPanel.Children.Clear();
                QuizAbortBtn.Visibility = Visibility.Collapsed;

                if (quiz.CurrentQuestionIndex >= quiz.Total && quiz.Total > 0)
                {
                    // Finished
                    QuizQuestionLabel.Text = $"🏁 Quiz complete! Final score: {quiz.Score} / {quiz.Total}";
                    QuizTopicLabel.Text = "Review your answers below, then restart to improve your score.";
                    QuizStartBtn.Visibility = Visibility.Collapsed;
                    QuizRestartBtn.Visibility = Visibility.Visible;

                    if (quiz.Score > _quizHighScore) _quizHighScore = quiz.Score;
                }
                else
                {
                    // Pre-start
                    QuizQuestionLabel.Text = "Ready when you are. 13 questions across phishing, passwords, malware, 2FA, and more.";
                    QuizTopicLabel.Text = "Press \"Start Quiz\" to begin.";
                    QuizStartBtn.Visibility = Visibility.Visible;
                    QuizRestartBtn.Visibility = Visibility.Collapsed;
                }
            }

            RefreshHeaderStats();
        }

        // Builds a single multiple-choice button using a programmatic
        // ControlTemplate so we keep rounded corners and a pink hover
        // border consistent with the XAML styles
        // (Microsoft Learn, 2025o).
        private Button BuildOptionButton(string label, int optionIndex)
        {
            var b = new Button
            {
                Content = label,
                Margin = new Thickness(0, 0, 0, 8),
                Padding = new Thickness(16, 12, 16, 12),
                HorizontalContentAlignment = HorizontalAlignment.Left,
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(ClrBgCardHi)),
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(ClrTextPri)),
                BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(ClrBorder)),
                BorderThickness = new Thickness(1),
                FontSize = 13.5,
                FontWeight = FontWeights.SemiBold,
                Cursor = Cursors.Hand,
                Tag = optionIndex
            };

            // Custom template with rounded corners (Microsoft Learn, 2025o)
            var template = new ControlTemplate(typeof(Button));
            var borderFactory = new System.Windows.FrameworkElementFactory(typeof(Border));
            borderFactory.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(BackgroundProperty));
            borderFactory.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(BorderBrushProperty));
            borderFactory.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(BorderThicknessProperty));
            borderFactory.SetValue(Border.PaddingProperty, new TemplateBindingExtension(PaddingProperty));
            borderFactory.SetValue(Border.CornerRadiusProperty, new CornerRadius(10));

            var presenterFactory = new System.Windows.FrameworkElementFactory(typeof(ContentPresenter));
            presenterFactory.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Left);
            presenterFactory.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            borderFactory.AppendChild(presenterFactory);

            template.VisualTree = borderFactory;

            // Hover trigger — pink border accent on mouseover
            var hoverTrigger = new Trigger { Property = IsMouseOverProperty, Value = true };
            hoverTrigger.Setters.Add(new Setter
            {
                Property = BackgroundProperty,
                Value = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#332760"))
            });
            hoverTrigger.Setters.Add(new Setter
            {
                Property = BorderBrushProperty,
                Value = new SolidColorBrush((Color)ColorConverter.ConvertFromString(ClrPink))
            });
            template.Triggers.Add(hoverTrigger);

            b.Template = template;
            b.Click += QuizOption_Click;
            return b;
        }

        private void QuizOption_Click(object sender, RoutedEventArgs e)
        {
            if (_quizAnswerLocked) return;
            if (sender is not Button btn) return;
            if (btn.Tag is not int idx) return;
            _quizAnswerLocked = true;

            var result = _engine.Quiz.SubmitAnswer(idx);
            _engine.Logger.Log("Quiz",
                result.IsCorrect
                    ? $"Q{result.QuestionNumber} correct."
                    : $"Q{result.QuestionNumber} incorrect (correct answer: {result.CorrectAnswerText}).");

            // Visual feedback on the buttons — green for the right answer,
            // red for the wrong one the user picked.
            foreach (var child in QuizOptionsPanel.Children)
            {
                if (child is Button b && b.Tag is int i)
                {
                    b.IsEnabled = false;
                    if (i == _engine.Quiz.Questions[Math.Max(0, result.QuestionNumber - 1)].CorrectIndex)
                    {
                        b.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0F3D2E"));
                        b.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(ClrSuccess));
                        b.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(ClrSuccess));
                    }
                    else if (b == btn && !result.IsCorrect)
                    {
                        b.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#3D0D1F"));
                        b.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(ClrDanger));
                        b.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(ClrDanger));
                    }
                }
            }

            ShowQuizFeedback(result);
            RefreshLog();

            // Auto-advance after a short delay if the quiz continues
            // (Microsoft Learn, 2025i).
            if (!result.IsQuizFinished)
            {
                var timer = new System.Windows.Threading.DispatcherTimer
                {
                    Interval = TimeSpan.FromMilliseconds(1900)
                };
                timer.Tick += (s, args) =>
                {
                    timer.Stop();
                    HideQuizFeedback();
                    RefreshQuizUI();
                };
                timer.Start();
            }
            else
            {
                RefreshQuizUI();
            }
        }

        private void ShowQuizFeedback(AnswerResult r)
        {
            QuizFeedbackBorder.Visibility = Visibility.Visible;
            QuizFeedbackTitle.Foreground = new SolidColorBrush(
                r.IsCorrect
                    ? (Color)ColorConverter.ConvertFromString(ClrSuccess)
                    : (Color)ColorConverter.ConvertFromString(ClrDanger));
            QuizFeedbackTitle.Text = r.IsCorrect
                ? "✅ Correct!"
                : $"❌ The correct answer was: {r.CorrectAnswerText}";
            QuizFeedbackBody.Text = r.Explanation;

            if (r.IsQuizFinished)
            {
                QuizFeedbackTitle.Text += $"   ·   Final score: {r.ScoreSoFar}/{r.TotalQuestions}";
                QuizFeedbackBody.Text += "\n\n" + r.FinalGrade;
            }
        }

        private void HideQuizFeedback() => QuizFeedbackBorder.Visibility = Visibility.Collapsed;

        // -------------------------------------------------------------
        //  ACTIVITY LOG TAB
        // -------------------------------------------------------------
        private void RefreshLog_Click(object sender, RoutedEventArgs e)
        {
            _logVisibleCount = Math.Max(5, _logVisibleCount);
            RefreshLog();
        }

        private void LogShowMore_Click(object sender, RoutedEventArgs e)
        {
            _logVisibleCount += 10;
            RefreshLog();
        }

        private void RefreshLog()
        {
            var entries = _engine.Logger.GetRecent(_logVisibleCount);
            int total = _engine.Logger.Count;

            LogListPanel.Children.Clear();
            LogCountLabel.Text = total == 0
                ? "No activity yet."
                : $"{total} total action{(total == 1 ? "" : "s")} logged.";

            if (entries.Count == 0)
            {
                LogListPanel.Children.Add(new TextBlock
                {
                    Text = "Nothing here yet — try chatting or adding a task.",
                    Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(ClrTextDim)),
                    FontSize = 12,
                    FontStyle = FontStyles.Italic,
                    Margin = new Thickness(4, 8, 0, 0)
                });
                LogShowingLabel.Text = "Showing 0 of 0";
                LogShowMoreBtn.Visibility = Visibility.Collapsed;
                return;
            }

            foreach (var entry in entries)
                LogListPanel.Children.Add(BuildLogRow(entry));

            LogShowingLabel.Text = $"Showing {entries.Count} of {total}";
            LogShowMoreBtn.Visibility = entries.Count < total ? Visibility.Visible : Visibility.Collapsed;
        }

        // Each log row colour-codes its category with a chip-style accent
        // (blue, pink, amber, lavender, mint, dim).
        private Border BuildLogRow(ActivityEntry e)
        {
            string accent = e.Category switch
            {
                "Task"      => ClrBlue,
                "Quiz"      => ClrPink,
                "Reminder"  => ClrWarning,
                "NLP"       => "#B894FF",    // lavender accent (fits the ink palette)
                "Knowledge" => ClrSuccess,
                _            => ClrTextDim,
            };

            var border = new Border
            {
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(ClrBgPanel)),
                BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(ClrBorderSoft)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(14, 9, 14, 9),
                Margin = new Thickness(0, 0, 0, 6)
            };
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var icon = new TextBlock
            {
                Text = e.Icon,
                FontSize = 18,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 12, 0)
            };
            Grid.SetColumn(icon, 0);
            grid.Children.Add(icon);

            var body = new StackPanel();
            var cat = new TextBlock
            {
                Text = e.Category.ToUpper(),
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(accent)),
                FontSize = 9,
                FontWeight = FontWeights.Bold
            };
            body.Children.Add(cat);
            body.Children.Add(new TextBlock
            {
                Text = e.Description,
                Foreground = Brushes.White,
                FontSize = 13,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 1, 0, 0)
            });
            Grid.SetColumn(body, 1);
            grid.Children.Add(body);

            var time = new TextBlock
            {
                Text = e.Timestamp.ToString("MMM d  HH:mm:ss"),
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(ClrTextDim)),
                FontSize = 10,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(12, 0, 0, 0)
            };
            Grid.SetColumn(time, 2);
            grid.Children.Add(time);

            border.Child = grid;
            return border;
        }

        // -------------------------------------------------------------
        //  HEADER STATS + TIPS
        // -------------------------------------------------------------
        private void RefreshHeaderStats()
        {
            var tasks = _engine.Database.GetAllTasks();
            int pending = tasks.Count(t => !t.IsCompleted);
            StatTasks.Text = pending.ToString();

            StatQuiz.Text = _quizHighScore < 0
                ? "—"
                : $"{_quizHighScore}/{_engine.Quiz.Total}";

            StatLog.Text = _engine.Logger.Count.ToString();
        }

        private void RotateTip()
        {
            TipLabel.Text = _tips[_tipIndex % _tips.Length];
            _tipIndex++;
        }
    }
}

/*
============================================================
REFERENCES — MainWindow.xaml.cs
============================================================
Adobe Inc. (2024) The Adobe Color Wheel Guide.
Available at: https://color.adobe.com (Accessed: 16 June 2026).

CISA — Cybersecurity & Infrastructure Security Agency (2024)
Phishing Guidance: Stopping the Attack Cycle at Phase One.
Available at: https://www.cisa.gov/resources-tools/resources/phishing-guidance
(Accessed: 16 June 2026).

Microsoft Learn (2025g) Window Class (System.Windows).
Available at: https://learn.microsoft.com/en-us/dotnet/api/system.windows.window
(Accessed: 16 June 2026).

Microsoft Learn (2025h) Styling and Templating in WPF.
Available at: https://learn.microsoft.com/en-us/dotnet/desktop/wpf/controls/styling-and-templating
(Accessed: 16 June 2026).

Microsoft Learn (2025i) DispatcherTimer Class.
Available at: https://learn.microsoft.com/en-us/dotnet/api/system.windows.threading.dispatchertimer
(Accessed: 16 June 2026).

Microsoft Learn (2025j) Delegates (C# Programming Guide).
Available at: https://learn.microsoft.com/en-us/dotnet/csharp/programming-guide/delegates/
(Accessed: 16 June 2026).

Microsoft Learn (2025k) Events (C# Programming Guide).
Available at: https://learn.microsoft.com/en-us/dotnet/csharp/programming-guide/events/
(Accessed: 16 June 2026).

Microsoft Learn (2025l) OperatingSystem.IsWindows Method.
Available at: https://learn.microsoft.com/en-us/dotnet/api/system.operatingsystem.iswindows
(Accessed: 16 June 2026).

Microsoft Learn (2025m) KeyEventArgs Class.
Available at: https://learn.microsoft.com/en-us/dotnet/api/system.windows.input.keyeventargs
(Accessed: 16 June 2026).

Microsoft Learn (2025n) DoubleAnimation Class.
Available at: https://learn.microsoft.com/en-us/dotnet/api/system.windows.media.animation.doubleanimation
(Accessed: 16 June 2026).

Microsoft Learn (2025o) ControlTemplate Class.
Available at: https://learn.microsoft.com/en-us/dotnet/api/system.windows.controls.controltemplate
(Accessed: 16 June 2026).

NIST — National Institute of Standards and Technology (2020)
Digital Identity Guidelines (SP 800-63B).
Available at: https://pages.nist.gov/800-63-3/sp800-63b.html
(Accessed: 16 June 2026).
============================================================
*/
