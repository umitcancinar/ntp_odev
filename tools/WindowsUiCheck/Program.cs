using System.Drawing.Imaging;
using System.Reflection;

namespace WindowsUiCheck;

internal static partial class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        // The hosted Windows test account has disposable application data.
        if (args.Length != 4 || Environment.GetEnvironmentVariable("GITHUB_ACTIONS") != "true")
        {
            Console.Error.WriteLine("Expected a GitHub Actions Windows job: app, checkout, artifact folder, fixtures.");
            return 2;
        }

        string app = args[0];
        string checkout = Path.GetFullPath(args[1]);
        string output = Path.GetFullPath(args[2]);
        string fixtures = Path.GetFullPath(args[3]);
        Directory.CreateDirectory(output);

        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        string assembly = app == "ImageClassifier" ? "YMH219-ImageClassifier" : app;
        string type = app == "ImageClassifier" ? "Ymh219ImageClassifier.MainForm" : app + ".MainForm";
        using var form = (Form)Activator.CreateInstance(Assembly.Load(assembly).GetType(type, true)!)!;
        int exitCode = 1;
        form.Shown += async (_, _) =>
        {
            try
            {
                await Task.Yield();
                Check(form.Visible, $"WinForms açıldı; {form.DeviceDpi} DPI.");
                Console.WriteLine(Environment.OSVersion);
                switch (app)
                {
                    case "ImageClassifier": await ImageClassifier(form, checkout, output); break;
                    case "NotepadApp": await Notepad(form, output); break;
                    case "FaceRecognition": await Face(form, fixtures, output); break;
                    case "ChatApp": await Chat(form, output); break;
                    case "KeyEventLogger": await KeyEvents(form, output); break;
                    case "FlappyBird": await Game(form, output); break;
#if SPEECH
                    case "SpeechApp": await Speech(form, output); break;
#endif
                    default: throw new ArgumentException("Unknown app: " + app);
                }
                exitCode = 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex);
            }
            finally
            {
                form.Close();
            }
        };

        Application.Run(form);
        return exitCode;
    }

    private static T Field<T>(object target, string name) =>
        (T)(target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(target)
            ?? throw new MissingFieldException(target.GetType().Name, name));

    private static object? Call(object target, string name, params object?[] args) =>
        (target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new MissingMethodException(target.GetType().Name, name)).Invoke(target, args);

    private static void Raise(Form form, string name, EventArgs args) =>
        typeof(Form).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(form, [args]);

    private static void Check(bool passed, string description)
    {
        if (!passed) throw new InvalidOperationException(description);
        Console.WriteLine("OK " + description);
    }

    private static async Task WaitUntil(Func<bool> condition, string description, int seconds = 8)
    {
        DateTime deadline = DateTime.UtcNow.AddSeconds(seconds);
        while (!condition() && DateTime.UtcNow < deadline) await Task.Delay(35);
        Check(condition(), description);
    }

    private static void Capture(Form form, string folder, string filename)
    {
        form.PerformLayout();
        form.Update();
        using var bitmap = new Bitmap(form.Width, form.Height);
        form.DrawToBitmap(bitmap, new Rectangle(Point.Empty, form.Size));
        bitmap.Save(Path.Combine(folder, filename), ImageFormat.Png);
    }
}
