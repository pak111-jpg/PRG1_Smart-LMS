using System.Windows;
using SchulApp.Dtos;
using SchulApp.Services;

namespace SchulApp.UI;

/// <summary>
/// Window with the submission statistics per subject. UI logic only: the figures
/// are calculated by the StatisticsService.
/// </summary>
public partial class StatisticsWindow : Window
{
    private readonly StatisticsService _statisticsService;

    public StatisticsWindow(StatisticsService statisticsService)
    {
        InitializeComponent();
        _statisticsService = statisticsService;
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            GrdStatistics.ItemsSource = _statisticsService.GetStatisticsPerSubject();

            SubjectStatisticsDto overall = _statisticsService.GetOverallStatistics();
            TxtOverall.Text = overall.Total == 0
                ? "Noch keine Dokumente abgelegt."
                : $"{overall.SubjectName}: {overall.Submitted} von {overall.Total} abgegeben ({overall.PercentDisplay})"
                  + $" · {overall.Open} offen · {overall.Overdue} überfällig";
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Die Auswertung konnte nicht geladen werden.\n\n{ex.Message}",
                "Fehler", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void BtnClose_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
