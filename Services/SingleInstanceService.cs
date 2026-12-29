using System.Threading;

namespace EyeCare.Services;

public sealed class SingleInstanceService : IDisposable
{
    private const string MutexName =
        @"Local\EyeCare.SingleInstance";

    private readonly Mutex _mutex;
    private bool _disposed;

    public bool IsFirstInstance { get; }

    public SingleInstanceService()
    {
        _mutex = new Mutex(
            initiallyOwned: false,
            name: MutexName,
            createdNew: out bool createdNew);

        IsFirstInstance = createdNew;
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;

        _mutex.Dispose();
    }
}