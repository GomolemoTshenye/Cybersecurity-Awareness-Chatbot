// ============================================================
// File   : Core/ActivityLogger.cs
// Author : Gomolemo Tshenye
// Module : PROG6221 — POE Part 3 (CyberBuddy_GUI)
// Purpose: Thin facade over the DB log table. Lets the rest of
//          the code call `logger.Log("Task", "...")` without
//          worrying about SQL. Implements the Facade design
//          pattern (Gamma et al., 1994).
// ============================================================
using System.Collections.Generic;

namespace CyberBuddy_GUI.Core
{
    public class ActivityLogger
    {
        private readonly DatabaseHelper _db;

        public ActivityLogger(DatabaseHelper db)
        {
            // Constructor injection — keeps the logger decoupled from
            // the database technology choice (Microsoft Learn, 2025s).
            _db = db;
        }

        /// <summary>Append a new log entry (also persisted to the database).</summary>
        public void Log(string category, string description)
            => _db.InsertLog(category, description);

        /// <summary>Get the N most-recent log entries, newest first.</summary>
        public List<ActivityEntry> GetRecent(int limit) => _db.GetRecentLog(limit);

        /// <summary>Total number of entries — drives the "Show more" button visibility.</summary>
        public int Count => _db.GetLogCount();
    }
}

/*
============================================================
REFERENCES — Core/ActivityLogger.cs
============================================================
Gamma, E., Helm, R., Johnson, R. and Vlissides, J. (1994)
Design Patterns: Elements of Reusable Object-Oriented Software.
Reading, MA: Addison-Wesley. (See "Facade", pp. 185–193.)

Microsoft Learn (2025s) Dependency Injection in .NET.
Available at: https://learn.microsoft.com/en-us/dotnet/core/extensions/dependency-injection
(Accessed: 16 June 2026).
============================================================
*/
