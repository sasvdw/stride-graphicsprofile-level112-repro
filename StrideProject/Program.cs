// Minimal, code-only Stride game (Stride Community Toolkit) that reproduces the
// GraphicsProfile.Level_11_2 startup crash on the Direct3D backends - no editor / assets needed.
//
// It requests Level 11.2 (the same tier a project's Game Settings
// "Default Graphics Profile = Level 11.2" would request) and crashes during device creation:
//
//   System.InvalidOperationException: None of the graphics profiles [Level_11_2] are supported by
//   the Graphics Device. The highest available profile is [Level_11_1].
//     at Stride.Games.GraphicsDeviceManager.FindBestDevice(Boolean anySuitableDevice)
//     ...

using Stride.Engine;
using Stride.Graphics;

using var game = new Game();

// Don't let auto-loaded settings overwrite the profile we set below.
game.AutoLoadDefaultSettings = false;
game.GraphicsDeviceManager.PreferredGraphicsProfile = new[] { GraphicsProfile.Level_11_2 };

game.Run();
