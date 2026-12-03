using System.Windows;
using SchulApp.Dtos;
using SchulApp.Services;

namespace SchulApp.UI;

/// <summary>
/// Dialog for changing a subject. UI logic only: the rules (name not empty, not too
/// long, unique) are checked by the SubjectService. On a rule violation the dialog
/// stays open so the inputs are not lost.
/// </summary>
public partial class EditSubjectWindow : Window
{
    private readonly SubjectService _subjectService;
    private readonly SubjectDto _subject;

    public EditSubjectWindow(SubjectService subjectService, SubjectDto subject)
    {
        InitializeComponent();
        _subjectService = subjectService;
        _subject = subject;
    }

    /// <summary>The name as it was saved - for the status line of the main window.</summary>
    public string SavedName { get; private set; } = string.Empty;

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        TxtSubtitle.Text = _subject.Name;
        TxtName.Text = _subject.Name;
        TxtTeacher.Text = _subject.Teacher;

        TxtName.SelectAll();
        TxtName.Focus();
    }

    private void BtnSave_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            _subjectService.Update(_subject.Id, TxtName.Text, TxtTeacher.Text);

            SavedName = TxtName.Text.Trim();
            DialogResult = true;
        }
        catch (ValidationException ex)
        {
            MessageBox.Show(this, ex.Message, "Hinweis", MessageBoxButton.OK, MessageBoxImage.Information);
            TxtName.SelectAll();
            TxtName.Focus();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Das Fach konnte nicht gespeichert werden.\n\n{ex.Message}", "Fehler",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
