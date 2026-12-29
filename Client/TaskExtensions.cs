using System.Threading.Tasks;

namespace FleaUI.Client;

internal static class TaskExtensions
{
    public static async void HandleExceptions(this Task task)
    {
        try
        {
            await task;
        }
        catch (System.Exception exception)
        {
            Plugin.Log.LogError(exception);
        }
    }
}
