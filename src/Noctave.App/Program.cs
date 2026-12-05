
using Noctave.Platform.Windows.Sdl;

namespace Noctave.App;

internal static class Program
{
    [STAThread]
    private static int Main()
    {
        return SdlApplication.Run();
    }
}
