using System.Windows;
using SchulApp.DataAccess;
using SchulApp.Services;

namespace SchulApp;

/// <summary>
/// Entry point of the app and the only place that knows all layers: the concrete
/// repository classes are created here and passed to the services through their
/// constructors as interfaces (dependency injection by hand). The windows only
/// receive ready-made services.
/// </summary>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        ISubjectRepository subjectRepository = new SubjectRepository();
        IDocumentRepository documentRepository = new DocumentRepository();

        var mainWindow = new MainWindow(
            new StartupService(subjectRepository, documentRepository),
            new SubjectService(subjectRepository),
            new DocumentService(documentRepository),
            new StatisticsService(subjectRepository, documentRepository));

        mainWindow.Show();
    }
}
