using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace FleaUI.Client;

internal static class PreviewFileIo
{
    private static readonly SemaphoreSlim Workers = new(2, 2);

    public static Task<byte[]?> ReadAsync(string path) => RunAsync(() =>
        File.Exists(path) ? File.ReadAllBytes(path) : null);

    public static async Task<T> RunAsync<T>(Func<T> action)
    {
        await Workers.WaitAsync();
        try
        {
            // Only ordinary byte/file operations belong in this delegate.
            // Callers resume on their captured Unity context after completion.
            return await Task.Run(action);
        }
        finally
        {
            Workers.Release();
        }
    }
}
