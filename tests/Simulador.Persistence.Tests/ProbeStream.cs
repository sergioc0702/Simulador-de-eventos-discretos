namespace Simulador.Persistence.Tests;

internal sealed class ProbeStream : Stream
{
    private readonly MemoryStream _inner = new();
    private readonly int _inputLength;
    internal ProbeStream(byte[] initialBytes)
    {
        _inner.Write(initialBytes);
        _inner.Position = 0;
        _inputLength = initialBytes.Length;
    }
    internal IOException? ReadFailure { get; init; }
    internal IOException? WriteFailure { get; init; }
    internal Action? AfterRead { get; init; }
    internal Action? AfterWrite { get; init; }
    internal bool Disposed { get; private set; }
    public override bool CanRead => !Disposed;
    public override bool CanWrite => !Disposed;
    public override bool CanSeek => false;
    public override long Length => throw new NotSupportedException();
    public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
    public override void Flush() => _inner.Flush();
    public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();

    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
        if (ReadFailure is not null) throw ReadFailure;
        var remaining = Math.Max(0, _inputLength - (int)_inner.Position);
        var read = await _inner.ReadAsync(buffer[..Math.Min(remaining, buffer.Length)], cancellationToken);
        AfterRead?.Invoke();
        return read;
    }

    public override async ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
    {
        if (WriteFailure is not null) throw WriteFailure;
        await _inner.WriteAsync(buffer, cancellationToken);
        AfterWrite?.Invoke();
    }

    protected override void Dispose(bool disposing)
    {
        Disposed = true;
        if (disposing) _inner.Dispose();
        base.Dispose(disposing);
    }
}
