using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using SchulApp.Dtos;
using SchulApp.Services;

namespace SchulApp.UI;

/// <summary>
/// Code-behind: only UI logic and calls to the service layer.
/// Works only with DTOs - the window does not know the entity classes.
/// No MVVM, no INotifyPropertyChanged - after every change the affected lists
/// are reloaded from the database.
/// </summary>
public partial class MainWindow : Window
{
    private readonly StartupService _startupService;
    private readonly SubjectService _subjectService;
    private readonly DocumentService _documentService;
    private readonly StatisticsService _statisticsService;

    public MainWindow(StartupService startupService, SubjectService subjectService,
        DocumentService documentService, StatisticsService statisticsService)
    {
        InitializeComponent();

        _startupService = startupService;
        _subjectService = subjectService;
        _documentService = documentService;
        _statisticsService = statisticsService;
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            // Creates the database and, on the very first start, the sample data.
            _startupService.Initialize();

            InputForm.SetTypes(_documentService.GetDocumentTypes());
            TxtToday.Text = DateTime.Today.ToString("dddd, dd. MMMM yyyy");

            ReloadLists();
            ShowStatus("Bereit.");
        }
        catch (Exception ex)
        {
            ShowError("Die Datenbank konnte nicht geöffnet werden.", ex);
        }
    }

    private void LoadSubjects(int selectId = 0)
    {
        var rememberedId = selectId > 0
            ? selectId
            : (LstSubjects.SelectedItem as SubjectDto)?.Id ?? 0;

        List<SubjectDto> subjects = _subjectService.GetAll();

        LstSubjects.ItemsSource = subjects;
        TxtSubjectCount.Text = subjects.Count == 1 ? "1 Fach" : $"{subjects.Count} Fächer";
        TxtNoSubjects.Visibility = subjects.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        // Restore the previous selection, otherwise select the first subject.
        SubjectDto? selection = subjects.FirstOrDefault(subject => subject.Id == rememberedId)
                                ?? subjects.FirstOrDefault();
        LstSubjects.SelectedItem = selection;

        if (selection == null)
            LoadDocuments(null);
    }

    private void LstSubjects_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        LoadDocuments(LstSubjects.SelectedItem as SubjectDto);
    }

    private void BtnAddSubject_Click(object sender, RoutedEventArgs e)
    {
        var name = TxtNewSubject.Text.Trim();

        try
        {
            int newId = _subjectService.Add(name, TxtNewTeacher.Text);

            TxtNewSubject.Clear();
            TxtNewTeacher.Clear();
            TxtNewSubject.Focus();

            LoadSubjects(newId);
            ShowStatus($"Fach \"{name}\" angelegt.");
        }
        catch (ValidationException ex)
        {
            ShowHint(ex.Message);
            TxtNewSubject.SelectAll();
            TxtNewSubject.Focus();
        }
        catch (Exception ex)
        {
            ShowError("Das Fach konnte nicht gespeichert werden.", ex);
        }
    }

    /// <summary>
    /// Opens the edit dialog for the selected subject. The dialog saves through the
    /// SubjectService itself; afterwards the lists are reloaded in any case, because
    /// the subject name also appears in the due date list.
    /// </summary>
    private void BtnEditSubject_Click(object sender, RoutedEventArgs e)
    {
        if (LstSubjects.SelectedItem is not SubjectDto subject)
        {
            ShowHint("Wähle links ein Fach aus.");
            return;
        }

        var dialog = new EditSubjectWindow(_subjectService, subject) { Owner = this };
        bool isSaved = dialog.ShowDialog() == true;

        try
        {
            ReloadLists(subject.Id);
            if (isSaved)
                ShowStatus($"Fach \"{dialog.SavedName}\" gespeichert.");
        }
        catch (Exception ex)
        {
            ShowError("Die Daten konnten nicht geladen werden.", ex);
        }
    }

    private void BtnDeleteSubject_Click(object sender, RoutedEventArgs e)
    {
        if (LstSubjects.SelectedItem is not SubjectDto subject)
        {
            ShowHint("Wähle links ein Fach aus.");
            return;
        }

        var question = subject.DocumentCount > 0
            ? $"\"{subject.Name}\" und {subject.DocumentsDisplay} löschen?"
            : $"\"{subject.Name}\" löschen?";

        if (MessageBox.Show(this, question, "Fach löschen",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        try
        {
            _subjectService.Delete(subject.Id);
            ReloadLists();
            ShowStatus($"Fach \"{subject.Name}\" gelöscht.");
        }
        catch (Exception ex)
        {
            ShowError("Das Fach konnte nicht gelöscht werden.", ex);
        }
    }

    private void TxtNewSubject_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
            BtnAddSubject_Click(sender, e);
    }

    private void LoadDocuments(SubjectDto? subject)
    {
        if (subject == null)
        {
            GrdDocuments.ItemsSource = null;
            TxtSubjectSubtitle.Text = "Kein Fach ausgewählt";
            TxtDocumentCount.Text = string.Empty;
            TxtNoDocuments.Visibility = Visibility.Collapsed;
            PrgSubmission.Visibility = Visibility.Collapsed;
            InputForm.IsSubmitEnabled = false;
            return;
        }

        List<DocumentDto> documents = _documentService.GetBySubject(subject.Id);

        GrdDocuments.ItemsSource = documents;
        InputForm.IsSubmitEnabled = true;

        int openCount = _documentService.CountOpen(documents);
        TxtSubjectSubtitle.Text = string.IsNullOrWhiteSpace(subject.Teacher)
            ? subject.Name
            : $"{subject.Name} · {subject.Teacher}";
        TxtDocumentCount.Text = $"{DisplayTexts.DocumentCount(documents.Count)} · {openCount} offen";
        TxtNoDocuments.Visibility = documents.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        // Progress bar: share of submitted documents in this subject.
        int submittedCount = documents.Count - openCount;
        PrgSubmission.Maximum = Math.Max(documents.Count, 1);
        PrgSubmission.Value = submittedCount;
        PrgSubmission.ToolTip = $"{submittedCount} von {documents.Count} abgegeben";
        PrgSubmission.Visibility = documents.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    /// <summary>
    /// Reacts to the SubmitRequested event of the DocumentInput user control:
    /// reads the inputs from the control and saves them through the service.
    /// </summary>
    private void InputForm_SubmitRequested(object? sender, EventArgs e)
    {
        if (LstSubjects.SelectedItem is not SubjectDto subject)
        {
            ShowHint("Wähle zuerst ein Fach aus.");
            return;
        }

        var title = InputForm.DocumentTitle;

        try
        {
            DocumentDto document = _documentService.Add(
                title,
                InputForm.DocumentType,
                InputForm.FilePath,
                InputForm.DueDate,
                subject.Id);

            InputForm.Clear();
            InputForm.FocusTitle();

            // Also reloads the document list and updates the counters in the subject.
            ReloadLists(subject.Id);
            ShowStatus(document.HasDueDate
                ? $"\"{title}\" abgelegt, Frist {document.DueDateDisplay}."
                : $"\"{title}\" abgelegt.");
        }
        catch (ValidationException ex)
        {
            ShowHint(ex.Message);
            InputForm.FocusTitle();
        }
        catch (Exception ex)
        {
            ShowError("Das Dokument konnte nicht gespeichert werden.", ex);
        }
    }

    /// <summary>
    /// The core process: toggles the submission status in the database and reloads
    /// the view so the check mark, the row colour and the due date list are correct.
    /// </summary>
    private void BtnToggleSubmission_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not DocumentDto document) return;

        try
        {
            bool isNowSubmitted = _documentService.ToggleSubmission(document);

            // Also reloads the document list and updates the counters in the subject.
            ReloadLists();

            ShowStatus(isNowSubmitted
                ? $"\"{document.Title}\" ist abgegeben."
                : $"\"{document.Title}\" ist wieder offen.");
        }
        catch (ValidationException ex)
        {
            ShowHint(ex.Message);
            ReloadLists();
        }
        catch (Exception ex)
        {
            ShowError("Der Status konnte nicht geändert werden.", ex);
        }
    }

    private void BtnOpenFile_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is DocumentDto document)
            OpenFile(document);
    }

    private void MnuOpenFile_Click(object sender, RoutedEventArgs e)
    {
        if (GrdDocuments.SelectedItem is not DocumentDto document)
        {
            ShowHint("Wähle zuerst in der Tabelle ein Dokument aus.");
            return;
        }

        OpenFile(document);
    }

    /// <summary>
    /// Opens the linked file with the program that Windows uses for this file type.
    /// The service returns the checked path; a missing file is a hint, not an error.
    /// </summary>
    private void OpenFile(DocumentDto document)
    {
        try
        {
            string filePath = _documentService.GetFilePathToOpen(document.Id);

            // UseShellExecute: Windows chooses the program, like a double click in the Explorer.
            Process.Start(new ProcessStartInfo(filePath) { UseShellExecute = true });
            ShowStatus($"\"{document.FileDisplay}\" geöffnet.");
        }
        catch (ValidationException ex)
        {
            ShowHint(ex.Message);
        }
        catch (Exception ex)
        {
            ShowError("Die Datei konnte nicht geöffnet werden.", ex);
        }
    }

    private void BtnEditDocument_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is DocumentDto document)
            EditDocument(document);
    }

    private void MnuEditDocument_Click(object sender, RoutedEventArgs e)
    {
        if (GrdDocuments.SelectedItem is not DocumentDto document)
        {
            ShowHint("Wähle zuerst in der Tabelle ein Dokument aus.");
            return;
        }

        EditDocument(document);
    }

    /// <summary>
    /// Loads the current values of the document, opens the edit dialog and reloads
    /// the view afterwards. The dialog saves through the DocumentService itself.
    /// </summary>
    private void EditDocument(DocumentDto document)
    {
        try
        {
            DocumentEditDto values = _documentService.GetForEdit(document.Id);
            var dialog = new EditDocumentWindow(_documentService, values) { Owner = this };
            bool isSaved = dialog.ShowDialog() == true;

            ReloadLists();
            if (isSaved && dialog.SavedDocument != null)
                ShowStatus($"\"{dialog.SavedDocument.Title}\" gespeichert.");
        }
        catch (ValidationException ex)
        {
            ShowHint(ex.Message);
            ReloadLists();
        }
        catch (Exception ex)
        {
            ShowError("Das Dokument konnte nicht bearbeitet werden.", ex);
        }
    }

    private void BtnDeleteDocument_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not DocumentDto document) return;

        if (MessageBox.Show(this, $"\"{document.Title}\" löschen?", "Dokument löschen",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        try
        {
            _documentService.Delete(document.Id);
            ReloadLists();
            ShowStatus($"\"{document.Title}\" gelöscht.");
        }
        catch (Exception ex)
        {
            ShowError("Das Dokument konnte nicht gelöscht werden.", ex);
        }
    }

    /// <summary>
    /// Reloads the subject list - which also reloads the documents of the selected
    /// subject - and the due date list. Without MVVM this is how the view stays up to date.
    /// </summary>
    /// <param name="selectSubjectId">Subject to select afterwards; 0 keeps the current selection.</param>
    private void ReloadLists(int selectSubjectId = 0)
    {
        LoadSubjects(selectSubjectId);
        LoadDueDates();
    }

    private void LoadDueDates()
    {
        List<DocumentDto> dueDates = _documentService.GetOpenDueDates();

        LstDueDates.ItemsSource = dueDates;
        TxtDueDateCount.Text = dueDates.Count == 1 ? "1 offen" : $"{dueDates.Count} offen";
        TxtNoDueDates.Visibility = dueDates.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        int overdueCount = _documentService.CountOverdue(dueDates);
        TxtOverdue.Text = overdueCount == 1 ? "1 überfällig" : $"{overdueCount} überfällig";
        BdrOverdue.Visibility = overdueCount > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>Submitting directly from the due date list - same workflow as in the table.</summary>
    private void BtnSubmitDueDate_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not DocumentDto document) return;

        try
        {
            _documentService.MarkAsSubmitted(document.Id);

            // Also reloads the document list and updates the counters in the subject.
            ReloadLists();
            ShowStatus($"\"{document.Title}\" ist abgegeben.");
        }
        catch (ValidationException ex)
        {
            ShowHint(ex.Message);
            ReloadLists();
        }
        catch (Exception ex)
        {
            ShowError("Der Status konnte nicht geändert werden.", ex);
        }
    }

    private void MnuRefresh_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            ReloadLists();
            ShowStatus("Ansicht aktualisiert.");
        }
        catch (Exception ex)
        {
            ShowError("Die Daten konnten nicht geladen werden.", ex);
        }
    }

    private void MnuExit_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void MnuNewSubject_Click(object sender, RoutedEventArgs e)
    {
        TxtNewSubject.Focus();
    }

    private void MnuNewDocument_Click(object sender, RoutedEventArgs e)
    {
        if (LstSubjects.SelectedItem is not SubjectDto)
        {
            ShowHint("Wähle zuerst ein Fach aus.");
            return;
        }

        InputForm.FocusTitle();
    }

    /// <summary>Opens the overview of all documents with search, filter and sorting.</summary>
    private void MnuAllDocuments_Click(object sender, RoutedEventArgs e)
    {
        new AllDocumentsWindow(_documentService) { Owner = this }.ShowDialog();
    }

    /// <summary>Opens the submission statistics (StatisticsService) as a dialog.</summary>
    private void MnuStatistics_Click(object sender, RoutedEventArgs e)
    {
        new StatisticsWindow(_statisticsService) { Owner = this }.ShowDialog();
    }

    private void MnuAbout_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show(this,
            "SchulApp – Dokumente und Fristen\n\nFächer verwalten, Dokumente ablegen und Abgabefristen im Blick behalten.",
            "Über SchulApp", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void ShowStatus(string text)
    {
        TxtStatus.Text = $"{DateTime.Now:HH:mm}  ·  {text}";
    }

    private void ShowHint(string text)
    {
        ShowStatus(text);
        MessageBox.Show(this, text, "Hinweis", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void ShowError(string text, Exception ex)
    {
        ShowStatus(text);
        MessageBox.Show(this, $"{text}\n\n{ex.Message}", "Fehler",
            MessageBoxButton.OK, MessageBoxImage.Error);
    }
}
