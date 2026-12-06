using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Core;
using Raylib_cs;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs
{
    /// <summary>
    /// Represents the initialized Raylib application lifecycle context.
    /// </summary>
    public sealed class RaylibApp : IDisposable
    {
        private readonly RaylibAppConfig _config;
        private bool _isDisposed;

        internal RaylibApp(RaylibAppConfig config)
        {
            _config = config;
            Initialize();
        }

        private void Initialize()
        {
            // Core Window Initialization
            Raylib.InitWindow(_config.WindowWidth, _config.WindowHeight, _config.WindowTitle);
            if (_config.TargetFps > 0) Raylib.SetTargetFPS(_config.TargetFps);

            // Input Initialization
            _config.ExitKey.SetExitKey();

            // Audio Initialization
            if (_config.InitAudio)
            {
                RaylibAudioUtils.InitAudioDevice();
                if (RaylibAudioUtils.IsAudioDeviceReady())
                {
                    RaylibAudioUtils.SetMasterVolume(_config.MasterVolume);
                }
            }
        }

        /// <summary>
        /// Executes the main game loop until the window is closed.
        /// </summary>
        /// <param name="onUpdate">Action to perform game logic updates.</param>
        /// <param name="onDraw">Action to perform rendering using RaylibDraw.</param>
        public void Run(Action onUpdate, Action onDraw)
        {
            while (!Raylib.WindowShouldClose())
            {
                // Update Step
                onUpdate?.Invoke();

                // Draw Step
                RaylibDraw.Begin();
                RaylibDraw.ClearBackground(_config.BackgroundColor);
                
                onDraw?.Invoke();
                
                RaylibDraw.End();
            }
        }

        private void Dispose(bool disposing)
        {
            if (!_isDisposed)
            {
                if (disposing)
                {
                    // Dispose managed state if necessary
                }

                // Native resource cleanup guaranteed to run on the main thread via explicit disposal
                if (_config.InitAudio && RaylibAudioUtils.IsAudioDeviceReady())
                {
                    RaylibAudioUtils.CloseAudioDevice();
                }

                Raylib.CloseWindow();
                _isDisposed = true;
            }
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }
    }
}