using System.Windows;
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

        InputForm.SubmitText = "Speichern";
        InputForm.SetTypes(_documentService.GetDocumentTypes());
        InputForm.ShowValues(_document.Title, _document.Type, _document.FilePath, _document.DueDate);
        InputForm.FocusTitle();
    }

    private void InputForm_SubmitRequested(object? sender, EventArgs e)
    {
        var changes = new DocumentEditDto
        {
            Id = _document.Id,
            Title = InputForm.DocumentTitle,
            Type = InputForm.DocumentType ?? string.Empty,
            FilePath = InputForm.FilePath,
            DueDate = InputForm.DueDate
        };

        try
        {
            SavedDocument = _documentService.Update(changes);
            DialogResult = true;
        }
        catch (ValidationException ex)
        {
            MessageBox.Show(this, ex.Message, "Hinweis", MessageBoxButton.OK, MessageBoxImage.Information);
            InputForm.FocusTitle();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Das Dokument konnte nicht gespeichert werden.\n\n{ex.Message}", "Fehler",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
