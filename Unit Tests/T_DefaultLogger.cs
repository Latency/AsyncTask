using AsyncTask;
using AsyncTask.Interfaces;
using Microsoft.Extensions.Logging;

namespace Unit_Tests;

public class DefaultLoggerTests
{
    [Fact]
    public void InitLoggerForwardsMessagesAndRaisesHandlers()
    {
        var backend = new RecordingLogger();
        var logger = new DefaultLogger(SynchronizationContext.Current) { Logger = backend };
        AsyncTask.Interfaces.ILogger logging = logger;
        IMessageEventArgs? received = null;
        logging.Add(LogLevel.Error, message => received = message);
        var error = new InvalidOperationException("failure");

        logging.Error("message", error);

        Assert.Same(backend, logger.Logger);
        Assert.Equal(LogLevel.Error, backend.Level);
        Assert.Equal("message", backend.Message);
        Assert.Same(error, backend.Exception);
        Assert.NotNull(received);
        Assert.Same(error, received.Exception);
        Assert.Contains("message", received.Message);
    }

    [Fact]
    public void ExistingLoggerConstructorForwardsAndDisableStopsConvenienceMethods()
    {
        var backend = new RecordingLogger();
        var logger = new DefaultLogger(SynchronizationContext.Current, backend);
        logger.Information("first");
        logger.Disable();
        logger.Warning("ignored");

        Assert.Equal(LogLevel.Information, backend.Level);
        Assert.Equal("first", backend.Message);
        Assert.False(logger.IsEnabled(LogLevel.Warning));
    }

    [Fact]
    public void UnconfiguredLoggerFailsExplicitly()
    {
        var logger = new DefaultLogger(SynchronizationContext.Current);

        var exception = Assert.Throws<InvalidOperationException>(() => logger.Information("message"));
        Assert.Contains("Configure DefaultLogger.Logger", exception.Message);
    }

    private sealed class RecordingLogger : Microsoft.Extensions.Logging.ILogger
    {
        public LogLevel Level { get; private set; }
        public string? Message { get; private set; }
        public Exception? Exception { get; private set; }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            Level = logLevel;
            Message = formatter(state, exception);
            Exception = exception;
        }
    }
}
