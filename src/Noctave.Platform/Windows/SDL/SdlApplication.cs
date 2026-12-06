
using SDL3;

namespace Noctave.Platform.Windows.Sdl;

public static class SdlApplication
{
    private const int WindowWidth = 1280;
    private const int WindowHeight = 720;

    public static int Run()
    {
        if (!SDL.Init(SDL.InitFlags.Video))
        {
            Console.Error.WriteLine(
                $"SDL initialization failed: {SDL.GetError()}");

            return 1;
        }

        IntPtr window = IntPtr.Zero;

        try
        {
            window = SDL.CreateWindow(
                "Noctave",
                WindowWidth,
                WindowHeight,
                SDL.WindowFlags.Resizable);

            if (window == IntPtr.Zero)
            {
                Console.Error.WriteLine(
                    $"Window creation failed: {SDL.GetError()}");

                return 1;
            }

            // Set Window Icon
            nint icon = SDL.LoadSurface("assets/app/app-icon-280.png");

            if (icon != nint.Zero)
            {
                SDL.SetWindowIcon(window, icon);
                SDL.DestroySurface(icon);
            }
            else
            {
                Console.Error.WriteLine(
                    $"Icon loading failed: {SDL.GetError()}"
                );
            }

            return RunEventLoop();
        }
        finally
        {
            if (window != IntPtr.Zero)
            {
                SDL.DestroyWindow(window);
            }

            SDL.Quit();
        }
    }

    private static int RunEventLoop()
    {
        var isRunning = true;

        while (isRunning)
        {
            while (SDL.PollEvent(out var @event))
            {
                if ((SDL.EventType)@event.Type == SDL.EventType.Quit)
                {
                    isRunning = false;
                }
            }

            Thread.Sleep(1);
        }

        return 0;
    }
}
