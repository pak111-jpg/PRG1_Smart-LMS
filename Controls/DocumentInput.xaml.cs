using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;

namespace SchulApp.Controls;

/// <summary>
/// User control with the input form for a new document (entity 2).
/// Contains UI logic only: saving is done by the window, which reacts to the
/// <see cref="AddRequested"/> event and reads the inputs through the properties.
/// </summary>
public partial class DocumentInput : UserControl
{
    /// <summary>Raised when "Dokument ablegen" was clicked or Enter was pressed.</summary>
    public event EventHandler? AddRequested;

    public DocumentInput()
    {
        InitializeComponent();
    }

    public string DocumentTitle => TxtDocumentTitle.Text.Trim();

    public string? DocumentType => CmbType.SelectedItem as string;

    public string FilePath => TxtFilePath.Text;

    public DateTime? DueDate => DpDueDate.SelectedDate;

    /// <summary>Without a selected subject nothing can be filed.</summary>
    public bool IsAddEnabled
    {
        get => BtnAddDocument.IsEnabled;
        set => BtnAddDocument.IsEnabled = value;
    }

    /// <summary>Fills the type selection and preselects the first entry.</summary>
    public void SetTypes(IReadOnlyList<string> types)
    {
        CmbType.ItemsSource = types;
        CmbType.SelectedIndex = 0;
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

    private void BtnAddDocument_Click(object sender, RoutedEventArgs e)
    {
        AddRequested?.Invoke(this, EventArgs.Empty);
    }

    private void TxtDocumentTitle_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && IsAddEnabled)
            AddRequested?.Invoke(this, EventArgs.Empty);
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
