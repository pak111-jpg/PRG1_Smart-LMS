using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;

namespace SchulApp.UI.Controls;

/// <summary>
/// User control with the input form for a document (entity 2). Used twice: in the
/// main window to file a new document and in the edit dialog to change one.
/// Contains UI logic only: saving is done by the window, which reacts to the
/// <see cref="SubmitRequested"/> event and reads the inputs through the properties.
/// </summary>
public partial class DocumentInput : UserControl
{
    /// <summary>Raised when the button was clicked or Enter was pressed in the title.</summary>
    public event EventHandler? SubmitRequested;

    public DocumentInput()
    {
        InitializeComponent();
    }

    public string DocumentTitle => TxtDocumentTitle.Text.Trim();

    public string? DocumentType => CmbType.SelectedItem as string;

    public string FilePath => TxtFilePath.Text;

    public DateTime? DueDate => DpDueDate.SelectedDate;

    /// <summary>Without a selected subject nothing can be filed.</summary>
    public bool IsSubmitEnabled
    {
        get => BtnSubmit.IsEnabled;
        set => BtnSubmit.IsEnabled = value;
    }

    /// <summary>Label of the button: "Dokument ablegen" in the main window, "Speichern" in the edit dialog.</summary>
    public string SubmitText
    {
        get => BtnSubmit.Content as string ?? string.Empty;
        set => BtnSubmit.Content = value;
    }

    /// <summary>Fills the type selection and preselects the first entry.</summary>
    public void SetTypes(IReadOnlyList<string> types)
    {
        CmbType.ItemsSource = types;
        CmbType.SelectedIndex = 0;
    }

    /// <summary>Shows existing values - used by the edit dialog. Call <see cref="SetTypes"/> first.</summary>
    public void ShowValues(string title, string type, string? filePath, DateTime? dueDate)
    {
        TxtDocumentTitle.Text = title;
        CmbType.SelectedItem = type;
        TxtFilePath.Text = filePath ?? string.Empty;
        DpDueDate.SelectedDate = dueDate;
    }

    /// <summary>Clears the form after saving; the type stays for the next input.</summary>
    public void Clear()
    {
        TxtDocumentTitle.Clear();
        TxtFilePath.Clear();
        DpDueDate.SelectedDate = null;
    }

    public void FocusTitle()
    {
        TxtDocumentTitle.Focus();
    }

    private void BtnSubmit_Click(object sender, RoutedEventArgs e)
    {
        SubmitRequested?.Invoke(this, EventArgs.Empty);
    }

    private void TxtDocumentTitle_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && IsSubmitEnabled)
            SubmitRequested?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// A typed date that the DatePicker cannot read (e.g. "31.02.2026") would
    /// otherwise be dropped without a word and the document saved without a due date.
    /// </summary>
    private void DpDueDate_DateValidationError(object? sender, DatePickerDateValidationErrorEventArgs e)
    {
        MessageBox.Show(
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

        if (dialog.ShowDialog(Window.GetWindow(this)) == true)
        {
            TxtFilePath.Text = dialog.FileName;
            if (TxtDocumentTitle.Text.Trim().Length == 0)
                TxtDocumentTitle.Text = System.IO.Path.GetFileNameWithoutExtension(dialog.FileName);
        }
    }
}
