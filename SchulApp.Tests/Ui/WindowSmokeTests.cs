using System.Windows;
using System.Windows.Controls;
using SchulApp.Controls;
using SchulApp.DataAccess;
using SchulApp.Dtos;
using SchulApp.Models;
using SchulApp.Services;
using SchulApp.Tests.Fakes;
using SchulApp.Tests.Integration;

namespace SchulApp.Tests.Ui;

/// <summary>
/// Opens the real windows: a XAML error (e.g. a missing style) only shows up at
/// runtime, not when compiling. The main window runs through all layers down to an
/// in-memory SQLite database; the edit dialogs are filled and saved like by a user.
/// </summary>
public class WindowSmokeTests
{
    [Fact]
    public void MainWindow_Start_LoadsSampleDataThroughAllLayers()
    {
        // Arrange
        using var database = new SqliteTestDatabase(applyMigrations: false);

        WpfTestHost.Run(() =>
        {
            MainWindow window = CreateMainWindow(database);
            try
            {
                // Act
                window.Show();
                WpfTestHost.DoEvents();
                WpfTestHost.SaveScreenshot(window, "hauptfenster");

                // Assert
                var subjects = (ListBox)window.FindName("LstSubjects");
                var documents = (DataGrid)window.FindName("GrdDocuments");
                var dueDates = (ItemsControl)window.FindName("LstDueDates");
                var status = (TextBlock)window.FindName("TxtStatus");

                Assert.Equal(3, subjects.Items.Count);
                Assert.NotNull(subjects.SelectedItem);
                Assert.False(documents.Items.IsEmpty, "The documents of the selected subject are missing");
                Assert.False(dueDates.Items.IsEmpty, "The due date list is empty");
                Assert.EndsWith("Bereit.", status.Text);

                var input = (DocumentInput)window.FindName("InputForm");
                AssertFullyVisible(window, window, "BtnAddSubject", "BtnEditSubject", "BtnDeleteSubject");
                AssertFullyVisible(window, input, "BtnSubmit", "BtnChooseFile");
            }
            finally
            {
                window.Close();
            }
        });
    }

    [Fact]
    public void MainWindow_DefaultSize_ShowsAllDocumentColumns()
    {
        // Arrange
        using var database = new SqliteTestDatabase(applyMigrations: false);
        double columnsWidth = 0;
        double tableWidth = 0;
        string columnWidths = string.Empty;

        WpfTestHost.Run(() =>
        {
            MainWindow window = CreateMainWindow(database);
            try
            {
                // Act
                window.Show();
                WpfTestHost.DoEvents();
                window.UpdateLayout();

                var documents = (DataGrid)window.FindName("GrdDocuments");
                columnsWidth = documents.Columns.Sum(column => column.ActualWidth);
                tableWidth = documents.ActualWidth;
                columnWidths = string.Join(", ", documents.Columns.Select(column => $"{column.ActualWidth:F0}"));
            }
            finally
            {
                window.Close();
            }
        });

        // Assert
        Assert.True(columnsWidth > 0, "The column widths were not calculated");
        Assert.True(columnsWidth <= tableWidth + 1,
            $"The columns need {columnsWidth:F0} px ({columnWidths}), but the table is only {tableWidth:F0} px wide");
    }

    [Fact]
    public void EditSubjectWindow_ChangeName_ShowsOldValuesAndSavesThroughService()
    {
        // Arrange
        var repository = new FakeSubjectRepository();
        var service = new SubjectService(repository);
        int subjectId = service.Add("Mathe", "T. Muster");
        SubjectDto subject = service.GetAll().Single();
        string shownName = string.Empty;
        string shownTeacher = string.Empty;
        bool isSaveVisible = false;
        bool? dialogResult = null;

        WpfTestHost.Run(() =>
        {
            var window = new EditSubjectWindow(service, subject);

            // Act
            dialogResult = WpfTestHost.ShowDialog(window, () =>
            {
                var nameBox = (TextBox)window.FindName("TxtName");
                shownName = nameBox.Text;
                shownTeacher = ((TextBox)window.FindName("TxtTeacher")).Text;
                WpfTestHost.SaveScreenshot(window, "fach-bearbeiten");
                isSaveVisible = WpfTestHost.IsFullyVisible((Button)window.FindName("BtnSave"), window);

                nameBox.Text = "Mathematik";
                WpfTestHost.Click((Button)window.FindName("BtnSave"));
            });
        });

        // Assert
        Assert.Equal("Mathe", shownName);
        Assert.Equal("T. Muster", shownTeacher);
        Assert.True(isSaveVisible, "The Save button is cut off");
        Assert.True(dialogResult == true, "The dialog was not closed with Save");
        Assert.Equal("Mathematik", repository.GetById(subjectId)!.Name);
    }

    [Fact]
    public void EditDocumentWindow_ChangeTitle_ShowsOldValuesAndSavesThroughService()
    {
        // Arrange
        var repository = new FakeDocumentRepository();
        var service = new DocumentService(repository);
        var dueDate = new DateTime(2030, 5, 17);
        int documentId = service.Add("Serie 1", DocumentTypes.Exam, @"C:\Schule\serie1.pdf", dueDate, 1).Id;
        DocumentEditDto values = service.GetForEdit(documentId);
        string shownTitle = string.Empty;
        string? shownType = null;
        DateTime? shownDueDate = null;
        bool areButtonsVisible = false;
        bool? dialogResult = null;

        WpfTestHost.Run(() =>
        {
            var window = new EditDocumentWindow(service, values);

            // Act
            dialogResult = WpfTestHost.ShowDialog(window, () =>
            {
                var input = (DocumentInput)window.FindName("InputForm");
                shownTitle = input.DocumentTitle;
                shownType = input.DocumentType;
                shownDueDate = input.DueDate;
                WpfTestHost.SaveScreenshot(window, "dokument-bearbeiten");
                areButtonsVisible = WpfTestHost.IsFullyVisible((Button)input.FindName("BtnSubmit"), window)
                                    && WpfTestHost.IsFullyVisible((Button)input.FindName("BtnChooseFile"), window);

                ((TextBox)input.FindName("TxtDocumentTitle")).Text = "Serie 1 (korrigiert)";
                WpfTestHost.Click((Button)input.FindName("BtnSubmit"));
            });
        });

        // Assert
        Assert.Equal("Serie 1", shownTitle);
        Assert.Equal(DocumentTypes.Exam, shownType);
        Assert.Equal(dueDate, shownDueDate);
        Assert.True(areButtonsVisible, "A button of the input form is cut off");
        Assert.True(dialogResult == true, "The dialog was not closed with Save");

        var saved = repository.GetById(documentId)!;
        Assert.Equal("Serie 1 (korrigiert)", saved.Title);
        Assert.Equal(DocumentTypes.Exam, saved.Type);
        Assert.Equal("2030-05-17", saved.DueDate);
    }

    [Fact]
    public void StatisticsWindow_Open_ShowsOneRowPerSubject()
    {
        // Arrange
        using var database = new SqliteTestDatabase(applyMigrations: false);
        StatisticsService statistics = CreateStatisticsWithSampleData(database);

        WpfTestHost.Run(() =>
        {
            var window = new StatisticsWindow(statistics);
            try
            {
                // Act
                window.Show();
                WpfTestHost.DoEvents();
                WpfTestHost.SaveScreenshot(window, "auswertung");

                // Assert
                Assert.Equal(3, ((DataGrid)window.FindName("GrdStatistics")).Items.Count);
            }
            finally
            {
                window.Close();
            }
        });
    }

    [Fact]
    public void AllDocumentsWindow_Open_ShowsAllDocuments()
    {
        // Arrange
        using var database = new SqliteTestDatabase(applyMigrations: false);
        CreateStatisticsWithSampleData(database);
        var service = new DocumentService(new DocumentRepository(database.ContextFactory));

        WpfTestHost.Run(() =>
        {
            var window = new AllDocumentsWindow(service);
            try
            {
                // Act
                window.Show();
                WpfTestHost.DoEvents();
                WpfTestHost.SaveScreenshot(window, "alle-dokumente");

                // Assert
                Assert.Equal(5, ((DataGrid)window.FindName("GrdAllDocuments")).Items.Count);
            }
            finally
            {
                window.Close();
            }
        });
    }

    /// <summary>Checks that the named elements are completely visible in the window.</summary>
    private static void AssertFullyVisible(Window window, FrameworkElement nameScope, params string[] names)
    {
        foreach (string name in names)
        {
            var element = (FrameworkElement)nameScope.FindName(name);
            Assert.True(WpfTestHost.IsFullyVisible(element, window), $"{name} is cut off or outside the window");
        }
    }

    /// <summary>The main window wired like in App.xaml.cs - only the database is in memory.</summary>
    private static MainWindow CreateMainWindow(SqliteTestDatabase database)
    {
        var subjectRepository = new SubjectRepository(database.ContextFactory);
        var documentRepository = new DocumentRepository(database.ContextFactory);

        return new MainWindow(
            new StartupService(new DbInitializer(database.ContextFactory), subjectRepository, documentRepository),
            new SubjectService(subjectRepository),
            new DocumentService(documentRepository),
            new StatisticsService(subjectRepository, documentRepository));
    }

    /// <summary>Migrations and the sample data of the first start: 3 subjects, 5 documents.</summary>
    private static StatisticsService CreateStatisticsWithSampleData(SqliteTestDatabase database)
    {
        var subjectRepository = new SubjectRepository(database.ContextFactory);
        var documentRepository = new DocumentRepository(database.ContextFactory);
        new StartupService(new DbInitializer(database.ContextFactory), subjectRepository, documentRepository).Initialize();

        return new StatisticsService(subjectRepository, documentRepository);
    }
}
