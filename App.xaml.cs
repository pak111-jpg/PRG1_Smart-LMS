using System.Windows;
using System.Windows.Threading;
using SchulApp.DataAccess;
using SchulApp.Models;
using SchulApp.Services;
using SchulApp.UI;

namespace SchulApp;

/// <summary>
/// Entry point of the app and the only place that knows all layers (composition
/// root): the concrete repository classes and the database initializer are created
/// here and passed to the services through their constructors as interfaces
/// (dependency injection by hand). The windows only receive ready-made services.
/// </summary>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Last line of defence: an error that no window has caught is shown as a
        // message instead of ending the app without a word.
        DispatcherUnhandledException += App_DispatcherUnhandledException;

        IDbInitializer dbInitializer = new DbInitializer();
        IRepository<Subject> subjectRepository = new SubjectRepository();
        IRepository<Document> documentRepository = new DocumentRepository();

        var mainWindow = new MainWindow(
            new StartupService(dbInitializer, subjectRepository, documentRepository),
            new SubjectService(subjectRepository, documentRepository),
            new DocumentService(documentRepository, subjectRepository));

        mainWindow.Show();
    }

    private void App_DispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        MessageBox.Show(
            $"Ein unerwarteter Fehler ist aufgetreten. Die letzte Aktion wurde nicht ausgeführt.\n\n{e.Exception.Message}",
            "Fehler", MessageBoxButton.OK, MessageBoxImage.Error);

        e.Handled = true;
    }
}
