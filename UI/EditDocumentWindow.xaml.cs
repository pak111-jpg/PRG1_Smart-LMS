using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;
using SchulApp.Dtos;
using SchulApp.Services;

namespace SchulApp.UI;

/// <summary>
/// Dialog for changing title, type, due date and file of a document. UI logic only:
/// the rules are checked by the DocumentService. It works with a DocumentEditDto in
/// both directions - no entity reaches the window. On a rule violation the dialog
/// stays open so the inputs are not lost.
/// </summary>
public partial class EditDocumentWindow : Window
{
    private readonly DocumentService _documentService;
    private readonly DocumentEditDto _document;

    public EditDocumentWindow(DocumentService documentService, DocumentEditDto document)
    {
        InitializeComponent();
        _documentService = documentService;
        _document = document;
    }

    /// <summary>The document as it was saved - for the status line of the main window.</summary>
    public DocumentDto? SavedDocument { get; private set; }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        TxtSubtitle.Text = _document.Title;

        CmbType.ItemsSource = _documentService.GetDocumentTypes();

        TxtDocumentTitle.Text = _document.Title;
        CmbType.SelectedItem = _document.Type;
        TxtFilePath.Text = _document.FilePath ?? string.Empty;
        DpDueDate.SelectedDate = _document.DueDate;
        TxtDocumentTitle.Focus();
    }

    private void BtnSave_Click(object sender, RoutedEventArgs e)
    {
        Save();
    }

    private void TxtDocumentTitle_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && BtnSave.IsEnabled)
            Save();
    }

    /// <summary>
    /// A typed date that the DatePicker cannot read (e.g. "31.02.2026") would
    /// otherwise be dropped without a word and the document saved without a due date.
    /// </summary>
    private void DpDueDate_DateValidationError(object? sender, DatePickerDateValidationErrorEventArgs e)
    {
        MessageBox.Show(this,
            $"\"{e.Text}\" ist kein gültiges Datum. Bitte wähle die Frist im Kalender oder schreibe sie als TT.MM.JJJJ.",
            "Hinweis", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void BtnChooseFile_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Datei verknüpfen",
            Filter = "Alle Dateien (*.*)|*.*"
        };

        if (dialog.ShowDialog(this) == true)
        {
            TxtFilePath.Text = dialog.FileName;
            if (TxtDocumentTitle.Text.Trim().Length == 0)
                TxtDocumentTitle.Text = System.IO.Path.GetFileNameWithoutExtension(dialog.FileName);
        }
    }

    private void Save()
    {
        var changes = new DocumentEditDto
        {
            Id = _document.Id,
            Title = TxtDocumentTitle.Text.Trim(),
            Type = CmbType.SelectedItem as string ?? string.Empty,
            FilePath = TxtFilePath.Text,
            DueDate = DpDueDate.SelectedDate
        };

        try
        {
            SavedDocument = _documentService.Update(changes);
            DialogResult = true;
        }
        catch (ValidationException ex)
        {
            MessageBox.Show(this, ex.Message, "Hinweis", MessageBoxButton.OK, MessageBoxImage.Information);
            TxtDocumentTitle.Focus();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Das Dokument konnte nicht gespeichert werden.\n\n{ex.Message}", "Fehler",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
