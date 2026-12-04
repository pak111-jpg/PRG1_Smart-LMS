using System.Windows;
using System.Windows.Controls;
using SchulApp.Dtos;
using SchulApp.Models;
using SchulApp.Services;

namespace SchulApp.UI;

/// <summary>
/// Overview of all documents in a DataGrid. UI logic only: search, filter and
/// sorting are passed on to the DocumentService - no DbContext in the code-behind.
/// </summary>
public partial class AllDocumentsWindow : Window
{
    private readonly DocumentService _documentService;

    public AllDocumentsWindow(DocumentService documentService)
    {
        InitializeComponent();
        _documentService = documentService;
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        LoadDocuments();
        TxtSearch.Focus();
    }

    private void TxtSearch_TextChanged(object sender, TextChangedEventArgs e)
    {
        LoadDocuments();
    }

    private void Filter_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        LoadDocuments();
    }

    private void LoadDocuments()
    {
        // The combo boxes already report their initial selection during InitializeComponent().
        if (!IsLoaded) return;

        try
        {
            // The order of the combo box entries matches the enum values.
            var filter = (DocumentFilter)CmbFilter.SelectedIndex;
            var sortOrder = (DocumentSortOrder)CmbSortOrder.SelectedIndex;

            List<DocumentDto> documents = _documentService.Search(TxtSearch.Text, filter, sortOrder);

            GrdAllDocuments.ItemsSource = documents;
            TxtCount.Text = DisplayTexts.DocumentCount(documents.Count);
            TxtNoResults.Visibility = documents.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Die Dokumente konnten nicht geladen werden.\n\n{ex.Message}",
                "Fehler", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void BtnClose_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
