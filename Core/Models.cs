// ============================================================
// File   : Core/Models.cs
// Author : Gomolemo Tshenye
// Module : PROG6221 — POE Part 3 (CyberBuddy_GUI)
// Purpose: Plain data containers shared across engines and the
//          UI. Uses C# auto-properties (Microsoft Learn, 2025p)
//          and expression-bodied members (Microsoft Learn, 2025q).
// ============================================================
using System;

namespace CyberBuddy_GUI.Core
{
    /// <summary>
    /// Represents a single cybersecurity task stored in the database.
    /// Used by the Task Assistant feature and the chatbot's NLP layer.
    /// </summary>
    public class TaskItem
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public DateTime? ReminderDate { get; set; }
        public bool IsCompleted { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        /// <summary>Friendly status badge for display.</summary>
        public string StatusBadge => IsCompleted ? "✅ Done" : "⏳ Pending";

        /// <summary>
        /// Human-readable reminder string ("none", "in 3 days", etc.).
        /// Computed property pattern (Microsoft Learn, 2025q).
        /// </summary>
        public string ReminderText
        {
            get
            {
                if (!ReminderDate.HasValue) return "No reminder";
                var diff = (ReminderDate.Value.Date - DateTime.Now.Date).Days;
                if (diff < 0) return $"⚠ Overdue ({ReminderDate.Value:yyyy-MM-dd})";
                if (diff == 0) return "🔔 Today";
                if (diff == 1) return "🔔 Tomorrow";
                return $"🔔 In {diff} days ({ReminderDate.Value:yyyy-MM-dd})";
            }
        }
    }

    /// <summary>
    /// One entry in the persistent activity log. Categories drive icon
    /// colour in the UI.
    /// </summary>
    public class ActivityEntry
    {
        public int Id { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.Now;
        public string Category { get; set; } = "System"; // Task, Quiz, Reminder, NLP, Knowledge, System
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// Emoji icon by category — keeps the log visually scannable.
        /// Uses a switch expression (Microsoft Learn, 2025r).
        /// </summary>
        public string Icon => Category switch
        {
            "Task"      => "📝",
            "Quiz"      => "🎯",
            "Reminder"  => "🔔",
            "NLP"       => "🧠",
            "Knowledge" => "📚",
            _            => "⚙",
        };

        public string DisplayLine => $"{Icon}  [{Timestamp:HH:mm:ss}] {Description}";
    }
}

/*
============================================================
REFERENCES — Core/Models.cs
============================================================
Microsoft Learn (2025p) Auto-Implemented Properties (C# Programming Guide).
Available at: https://learn.microsoft.com/en-us/dotnet/csharp/programming-guide/classes-and-structs/auto-implemented-properties
(Accessed: 16 June 2026).

Microsoft Learn (2025q) Expression-bodied Members (C# Programming Guide).
Available at: https://learn.microsoft.com/en-us/dotnet/csharp/programming-guide/statements-expressions-operators/expression-bodied-members
(Accessed: 16 June 2026).

Microsoft Learn (2025r) Switch Expressions (C# Reference).
Available at: https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/operators/switch-expression
(Accessed: 16 June 2026).
============================================================
*/
