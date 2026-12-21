using SportsAssist.Pages;

namespace SportsAssist.Helpers;

public static class AppDialogs
{
    /// <summary>
    /// Shows a dark-themed in-app info/warning dialog with a clear filled OK button on the bottom left.
    /// </summary>
    public static async Task InfoAsync(Page page, string title, string message, string okText = "OK")
    {
        var modal = new InfoDialogPage(title, message, okText, actionText: null);
        await page.Navigation.PushModalAsync(modal, animated: false);
        await modal.ResultTask;
    }

    /// <summary>
    /// Shows an actionable in-app warning dialog with OK on the bottom left and a navigation/action button on the bottom right.
    /// Returns true if the user tapped the action button, false if they tapped OK.
    /// </summary>
    public static async Task<bool> InfoWithActionAsync(Page page, string title, string message, string actionText, string okText = "OK")
    {
        var modal = new InfoDialogPage(title, message, okText, actionText);
        await page.Navigation.PushModalAsync(modal, animated: false);
        return await modal.ResultTask;
    }
}
