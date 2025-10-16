using System;
using System.Text;
using System.Windows;

namespace SRO.PK2Viewer.Views
{
    public partial class CrashReportDialog : Window
    {
        private readonly Exception _exception;
        private readonly string _context;

        public CrashReportDialog(Exception exception, string context = null)
        {
            InitializeComponent();
            _exception = exception;
            _context = context;
            LoadErrorDetails();
        }

        private void LoadErrorDetails()
        {
            var sb = new StringBuilder();
            
            sb.AppendLine($"Error Time: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine($"Context: {_context ?? "Unknown"}");
            sb.AppendLine();
            sb.AppendLine("Exception Details:");
            sb.AppendLine($"Type: {_exception.GetType().Name}");
            sb.AppendLine($"Message: {_exception.Message}");
            sb.AppendLine();
            sb.AppendLine("Stack Trace:");
            sb.AppendLine(_exception.StackTrace);
            
            if (_exception.InnerException != null)
            {
                sb.AppendLine();
                sb.AppendLine("Inner Exception:");
                sb.AppendLine($"Type: {_exception.InnerException.GetType().Name}");
                sb.AppendLine($"Message: {_exception.InnerException.Message}");
                sb.AppendLine("Stack Trace:");
                sb.AppendLine(_exception.InnerException.StackTrace);
            }
            
            ErrorDetailsTextBox.Text = sb.ToString();
        }

        private void CopyButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Clipboard.SetText(ErrorDetailsTextBox.Text);
                MessageBox.Show("Error details copied to clipboard.", "Copied", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to copy to clipboard: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
