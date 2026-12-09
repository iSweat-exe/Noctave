using Noctave.Engine.Core;
using Noctave.Platform.Windows;

namespace Noctave.App;

internal static class Program
{
    [STAThread]
    private static int Main()
    {
        WindowsTuning.Apply();
        try
        {
            using var app = new NoctaveApp();
            app.Run();
            return 0;
        }
        catch (Exception e)
        {
            Log(e);
            return 1;
        }
        finally
        {
            WindowsTuning.Release();
        }
    }

    private static void Log(Exception e)
    {
        try
        {
            Directory.CreateDirectory(AppPaths.Logs);
            File.AppendAllText(Path.Combine(AppPaths.Logs, "crash.log"), $"{DateTime.Now:O}\n{e}\n\n");
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}
