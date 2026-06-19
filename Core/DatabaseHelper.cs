// ============================================================
// File   : Core/DatabaseHelper.cs
// Author : Gomolemo Tshenye
// Module : PROG6221 — POE Part 3 (CyberBuddy_GUI)
// Purpose: Persistent storage for tasks and activity log.
//
// Note on technology choice
// -------------------------
// The POE brief mentions MySQL as an example of a "simple database".
// We use SQLite (Microsoft.Data.Sqlite) because it is an embedded
// relational database — no server installation, no connection string,
// no configuration (Microsoft Learn, 2025t). The data file lives in
// %LOCALAPPDATA%\CyberBuddy so the marker can run the project on a
// fresh machine without any DB setup, while still demonstrating
// proper relational CRUD with parameterised queries (Microsoft
// Learn, 2025u; OWASP, 2024).
// ============================================================
using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Data.Sqlite;

namespace CyberBuddy_GUI.Core
{
    public class DatabaseHelper
    {
        private readonly string _connectionString;
        private readonly string _dbPath;

        public DatabaseHelper()
        {
            // Store DB in %LOCALAPPDATA%\CyberBuddy — survives reboots,
            // isolated per Windows user account (Microsoft Learn, 2025v).
            string folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "CyberBuddy");
            Directory.CreateDirectory(folder);
            _dbPath = Path.Combine(folder, "cyberbuddy.db");
            _connectionString = $"Data Source={_dbPath}";

            InitializeSchema();
        }

        /// <summary>Absolute path to the SQLite file (used by the UI status bar).</summary>
        public string DatabasePath => _dbPath;

        // ---------- SCHEMA ----------

        // Idempotent schema creation — CREATE IF NOT EXISTS lets the
        // app start cleanly on first run or any later run
        // (Hipp, Wyrick & Company, 2024).
        private void InitializeSchema()
        {
            using var conn = new SqliteConnection(_connectionString);
            conn.Open();

            const string createTasks = @"
                CREATE TABLE IF NOT EXISTS Tasks (
                    Id           INTEGER PRIMARY KEY AUTOINCREMENT,
                    Title        TEXT NOT NULL,
                    Description  TEXT NOT NULL DEFAULT '',
                    ReminderDate TEXT NULL,
                    IsCompleted  INTEGER NOT NULL DEFAULT 0,
                    CreatedAt    TEXT NOT NULL
                );";

            const string createLog = @"
                CREATE TABLE IF NOT EXISTS ActivityLog (
                    Id          INTEGER PRIMARY KEY AUTOINCREMENT,
                    Timestamp   TEXT NOT NULL,
                    Category    TEXT NOT NULL,
                    Description TEXT NOT NULL
                );";

            using var cmd = conn.CreateCommand();
            cmd.CommandText = createTasks;
            cmd.ExecuteNonQuery();
            cmd.CommandText = createLog;
            cmd.ExecuteNonQuery();
        }

        // ---------- TASK CRUD ----------

        /// <summary>
        /// Insert a new task. Returns the generated row id, or -1 on failure.
        /// Uses parameterised SQL to prevent injection (OWASP, 2024).
        /// </summary>
        public int AddTask(string title, string description, DateTime? reminderDate)
        {
            try
            {
                using var conn = new SqliteConnection(_connectionString);
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = @"
                    INSERT INTO Tasks (Title, Description, ReminderDate, IsCompleted, CreatedAt)
                    VALUES ($title, $desc, $rem, 0, $created);
                    SELECT last_insert_rowid();";
                cmd.Parameters.AddWithValue("$title", title);
                cmd.Parameters.AddWithValue("$desc", description ?? string.Empty);
                cmd.Parameters.AddWithValue("$rem",
                    reminderDate.HasValue ? (object)reminderDate.Value.ToString("o") : DBNull.Value);
                cmd.Parameters.AddWithValue("$created", DateTime.Now.ToString("o"));
                var id = cmd.ExecuteScalar();
                return id != null ? Convert.ToInt32(id) : -1;
            }
            catch (Exception ex)
            {
                // Debug.WriteLine sends to the IDE output window so failures
                // are diagnosable without bothering the end-user
                // (Microsoft Learn, 2025w).
                System.Diagnostics.Debug.WriteLine($"[DB] AddTask failed: {ex.Message}");
                return -1;
            }
        }

        /// <summary>Return all tasks, newest first (Hipp, Wyrick & Company, 2024).</summary>
        public List<TaskItem> GetAllTasks()
        {
            var list = new List<TaskItem>();
            try
            {
                using var conn = new SqliteConnection(_connectionString);
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = @"SELECT Id, Title, Description, ReminderDate, IsCompleted, CreatedAt
                                    FROM Tasks ORDER BY IsCompleted ASC, Id DESC;";
                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    list.Add(new TaskItem
                    {
                        Id          = reader.GetInt32(0),
                        Title       = reader.GetString(1),
                        Description = reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
                        ReminderDate = reader.IsDBNull(3) ? null : (DateTime?)DateTime.Parse(reader.GetString(3)),
                        IsCompleted = reader.GetInt32(4) == 1,
                        CreatedAt   = DateTime.Parse(reader.GetString(5))
                    });
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[DB] GetAllTasks failed: {ex.Message}");
            }
            return list;
        }

        /// <summary>Mark a task as complete. Returns true if a row was affected.</summary>
        public bool MarkTaskCompleted(int id)
        {
            try
            {
                using var conn = new SqliteConnection(_connectionString);
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "UPDATE Tasks SET IsCompleted = 1 WHERE Id = $id;";
                cmd.Parameters.AddWithValue("$id", id);
                return cmd.ExecuteNonQuery() > 0;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[DB] MarkTaskCompleted failed: {ex.Message}");
                return false;
            }
        }

        /// <summary>Delete a task. Returns true if a row was affected.</summary>
        public bool DeleteTask(int id)
        {
            try
            {
                using var conn = new SqliteConnection(_connectionString);
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "DELETE FROM Tasks WHERE Id = $id;";
                cmd.Parameters.AddWithValue("$id", id);
                return cmd.ExecuteNonQuery() > 0;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[DB] DeleteTask failed: {ex.Message}");
                return false;
            }
        }

        /// <summary>Update a task's reminder date. Used when a user adds a reminder after creation.</summary>
        public bool UpdateTaskReminder(int id, DateTime? reminderDate)
        {
            try
            {
                using var conn = new SqliteConnection(_connectionString);
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "UPDATE Tasks SET ReminderDate = $rem WHERE Id = $id;";
                cmd.Parameters.AddWithValue("$rem",
                    reminderDate.HasValue ? (object)reminderDate.Value.ToString("o") : DBNull.Value);
                cmd.Parameters.AddWithValue("$id", id);
                return cmd.ExecuteNonQuery() > 0;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[DB] UpdateTaskReminder failed: {ex.Message}");
                return false;
            }
        }

        // ---------- ACTIVITY LOG ----------

        public void InsertLog(string category, string description)
        {
            try
            {
                using var conn = new SqliteConnection(_connectionString);
                conn.Open();
                using var cmd = conn.CreateCommand();
                // Parameterised INSERT protects against SQL injection in
                // the log description field (OWASP, 2024).
                cmd.CommandText = @"INSERT INTO ActivityLog (Timestamp, Category, Description)
                                    VALUES ($ts, $cat, $desc);";
                cmd.Parameters.AddWithValue("$ts", DateTime.Now.ToString("o"));
                cmd.Parameters.AddWithValue("$cat", category ?? "System");
                cmd.Parameters.AddWithValue("$desc", description ?? string.Empty);
                cmd.ExecuteNonQuery();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[DB] InsertLog failed: {ex.Message}");
            }
        }

        /// <summary>
        /// Return the most recent activity entries, newest first.
        /// </summary>
        public List<ActivityEntry> GetRecentLog(int limit = 10)
        {
            var list = new List<ActivityEntry>();
            try
            {
                using var conn = new SqliteConnection(_connectionString);
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = @"SELECT Id, Timestamp, Category, Description
                                    FROM ActivityLog ORDER BY Id DESC LIMIT $lim;";
                cmd.Parameters.AddWithValue("$lim", limit);
                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    list.Add(new ActivityEntry
                    {
                        Id          = reader.GetInt32(0),
                        Timestamp   = DateTime.Parse(reader.GetString(1)),
                        Category    = reader.GetString(2),
                        Description = reader.GetString(3)
                    });
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[DB] GetRecentLog failed: {ex.Message}");
            }
            return list;
        }

        /// <summary>Returns the total number of entries in the activity log.</summary>
        public int GetLogCount()
        {
            try
            {
                using var conn = new SqliteConnection(_connectionString);
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "SELECT COUNT(*) FROM ActivityLog;";
                var result = cmd.ExecuteScalar();
                return result != null ? Convert.ToInt32(result) : 0;
            }
            catch
            {
                return 0;
            }
        }
    }
}

/*
============================================================
REFERENCES — Core/DatabaseHelper.cs
============================================================
Hipp, D.R., Wyrick & Company (2024) SQLite Documentation.
Available at: https://www.sqlite.org/docs.html (Accessed: 16 June 2026).

Microsoft Learn (2025t) Microsoft.Data.Sqlite Overview.
Available at: https://learn.microsoft.com/en-us/dotnet/standard/data/sqlite/
(Accessed: 16 June 2026).

Microsoft Learn (2025u) SqliteParameter Class.
Available at: https://learn.microsoft.com/en-us/dotnet/api/microsoft.data.sqlite.sqliteparameter
(Accessed: 16 June 2026).

Microsoft Learn (2025v) Environment.SpecialFolder Enum.
Available at: https://learn.microsoft.com/en-us/dotnet/api/system.environment.specialfolder
(Accessed: 16 June 2026).

Microsoft Learn (2025w) Debug.WriteLine Method.
Available at: https://learn.microsoft.com/en-us/dotnet/api/system.diagnostics.debug.writeline
(Accessed: 16 June 2026).

OWASP — Open Worldwide Application Security Project (2024)
SQL Injection Prevention Cheat Sheet.
Available at: https://cheatsheetseries.owasp.org/cheatsheets/SQL_Injection_Prevention_Cheat_Sheet.html
(Accessed: 16 June 2026).
============================================================
*/
