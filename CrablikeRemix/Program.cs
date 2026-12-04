using CrablikeRemix;
using SadConsole.Configuration;

Settings.WindowTitle = "Crablike";

Builder configuration = new Builder()
    .SetScreenSize(GameSettings.GAME_WIDTH, GameSettings.GAME_HEIGHT + GameSettings.CONSOLE_HEIGHT + GameSettings.MESSAGEQUEUE_HEIGHT)
    .SetStartingScreen<RootScreen>()
    .ConfigureFonts((fontConfig, game) => game.DefaultFontSize = IFont.Sizes.Two)
    .IsStartingScreenFocused(false)
    ;

Game.Create(configuration);
Game.Instance.Run();
Game.Instance.Dispose();
