// ============================================================
// File   : App.xaml.cs
// Author : Gomolemo Tshenye
// Module : PROG6221 — POE Part 3 (CyberBuddy_GUI)
// Purpose: Application bootstrap + global exception handling.
//          Hooks dispatcher and AppDomain unhandled-exception
//          events so the GUI never silently crashes
//          (Microsoft Learn, 2025d).
// ============================================================
using System;
using System.Windows;
using System.Windows.Threading;

namespace CyberBuddy_GUI
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // Subscribe to both UI-thread and non-UI-thread crash events
            // — a defensive pattern recommended by Microsoft (Microsoft Learn, 2025d).
            DispatcherUnhandledException += OnDispatcherUnhandledException;
            AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;
        }

        // Handles exceptions raised on the WPF dispatcher (UI) thread
        // (Microsoft Learn, 2025d).
        private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            MessageBox.Show(
                $"An unexpected error occurred and was caught safely:\n\n{e.Exception.Message}",
                "CyberBuddy — Error",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            e.Handled = true;
        }

        // Handles exceptions raised from background threads
        // (e.g. database I/O) (Microsoft Learn, 2025e).
        private void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            if (e.ExceptionObject is Exception ex)
            {
                MessageBox.Show(
                    $"A non-UI thread error occurred:\n\n{ex.Message}",
                    "CyberBuddy — Critical Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }
    }
}

/*
============================================================
REFERENCES — App.xaml.cs
============================================================
Microsoft Learn (2025d) Application.DispatcherUnhandledException Event.
Available at: https://learn.microsoft.com/en-us/dotnet/api/system.windows.application.dispatcherunhandledexception
(Accessed: 16 June 2026).

Microsoft Learn (2025e) AppDomain.UnhandledException Event.
Available at: https://learn.microsoft.com/en-us/dotnet/api/system.appdomain.unhandledexception
(Accessed: 16 June 2026).
============================================================
*/
