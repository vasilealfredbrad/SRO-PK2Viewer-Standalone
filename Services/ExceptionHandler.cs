using System;
using System.Windows;
using System.Windows.Threading;
using SRO.PK2Viewer.Views;

namespace SRO.PK2Viewer.Services
{
    /// <summary>
    /// Service for handling unhandled exceptions and application errors
    /// </summary>
    public static class ExceptionHandler
    {
        public static void Initialize()
        {
            // Handle unhandled exceptions
            AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
            
            // Handle WPF UI thread exceptions
            Application.Current.DispatcherUnhandledException += OnDispatcherUnhandledException;
            
            // Handle Task exceptions
            System.Threading.Tasks.TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
        }

        private static void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            var exception = e.ExceptionObject as Exception;
            LoggingService.LogError("Unhandled Exception", exception);
            
            if (e.IsTerminating)
            {
                ShowCriticalErrorDialog(exception);
            }
        }

        private static void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            LoggingService.LogError("Dispatcher Unhandled Exception", e.Exception);
            
            var result = MessageBox.Show(
                $"An unexpected error occurred:\n\n{e.Exception.Message}\n\nDo you want to continue running the application?",
                "Application Error",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            e.Handled = result == MessageBoxResult.Yes;
        }

        private static void OnUnobservedTaskException(object sender, System.Threading.Tasks.UnobservedTaskExceptionEventArgs e)
        {
            LoggingService.LogError("Unobserved Task Exception", e.Exception);
            e.SetObserved();
        }

        private static void ShowCriticalErrorDialog(Exception exception)
        {
            try
            {
                var crashDialog = new CrashReportDialog(exception, "Critical Application Error");
                crashDialog.ShowDialog();
            }
            catch
            {
                // Fallback to simple message box if crash dialog fails
                var errorMessage = $"A critical error occurred and the application must close:\n\n{exception?.Message ?? "Unknown error"}\n\nPlease check the log file for more details.";
                
                MessageBox.Show(
                    errorMessage,
                    "Critical Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        public static void HandleException(Exception exception, string context = null)
        {
            var message = string.IsNullOrEmpty(context) ? "Exception occurred" : $"Exception in {context}";
            LoggingService.LogError(message, exception);
            
            MessageBox.Show(
                $"An error occurred: {exception.Message}\n\nPlease check the log file for more details.",
                "Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }
}
