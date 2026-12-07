using System.Text.Json;
using Cassandra;
using Serilog;
using Serilog.Configuration;
using Serilog.Events;
using Serilog.Sinks.PeriodicBatching;

namespace RealEstate.API.Logging
{
    public sealed class CassandraLogSink : IBatchedLogEventSink, IDisposable
    {
        private readonly CassandraSinkOptions _options;
        private readonly SemaphoreSlim _initLock = new(1, 1);
        private ICluster? _cluster;
        private Cassandra.ISession? _session;
        private PreparedStatement? _insertStatement;

        public CassandraLogSink(CassandraSinkOptions options)
        {
            _options = options;
        }

        public async Task EmitBatchAsync(IEnumerable<LogEvent> batch)
        {
            var events = batch as IList<LogEvent> ?? batch.ToList();
            if (events.Count == 0)
                return;

            var (session, statement) = await EnsureInitializedAsync();

            foreach (var logEvent in events)
            {
                var utcTimestamp = logEvent.Timestamp.UtcDateTime;
                var logDate = utcTimestamp.ToString("yyyy-MM-dd");
                var propertiesJson = JsonSerializer.Serialize(
                    logEvent.Properties.ToDictionary(kvp => kvp.Key, kvp => kvp.Value.ToString()));

                var bound = statement.Bind(
                    _options.ServiceName,
                    logDate,
                    utcTimestamp,
                    Guid.NewGuid(),
                    logEvent.Level.ToString(),
                    logEvent.RenderMessage(),
                    logEvent.Exception?.ToString(),
                    propertiesJson);

                await session.ExecuteAsync(bound);
            }
        }

        public Task OnEmptyBatchAsync() => Task.CompletedTask;

        private async Task<(Cassandra.ISession Session, PreparedStatement Statement)> EnsureInitializedAsync()
        {
            if (_session is not null && _insertStatement is not null)
                return (_session, _insertStatement);

            await _initLock.WaitAsync();
            try
            {
                if (_session is not null && _insertStatement is not null)
                    return (_session, _insertStatement);

                var builder = Cluster.Builder()
                    .AddContactPoints(_options.ContactPoints)
                    .WithPort(_options.Port);

                if (!string.IsNullOrWhiteSpace(_options.Username) && !string.IsNullOrWhiteSpace(_options.Password))
                    builder = builder.WithCredentials(_options.Username, _options.Password);

                _cluster = builder.Build();
                _session = await _cluster.ConnectAsync(_options.Keyspace);

                var safeTableName = SanitizeIdentifier(_options.TableName, "service_logs");
                await _session.ExecuteAsync(new SimpleStatement(
                    $"CREATE TABLE IF NOT EXISTS {safeTableName} (" +
                    "service_name text, " +
                    "log_date text, " +
                    "timestamp timestamp, " +
                    "id uuid, " +
                    "level text, " +
                    "message text, " +
                    "exception text, " +
                    "properties text, " +
                    "PRIMARY KEY ((service_name, log_date), timestamp, id)) " +
                    "WITH CLUSTERING ORDER BY (timestamp DESC, id ASC);"));

                _insertStatement = await _session.PrepareAsync(
                    $"INSERT INTO {safeTableName} (service_name, log_date, timestamp, id, level, message, exception, properties) " +
                    "VALUES (?, ?, ?, ?, ?, ?, ?, ?);");

                return (_session, _insertStatement);
            }
            finally
            {
                _initLock.Release();
            }
        }

        private static string SanitizeIdentifier(string? value, string fallback)
        {
            if (string.IsNullOrWhiteSpace(value))
                return fallback;

            return value.All(c => char.IsLetterOrDigit(c) || c == '_') ? value : fallback;
        }

        public void Dispose()
        {
            _session?.Dispose();
            _cluster?.Dispose();
            _initLock.Dispose();
        }
    }

    public static class CassandraLoggerConfigurationExtensions
    {
        public static LoggerConfiguration Cassandra(
            this LoggerSinkConfiguration sinkConfiguration,
            CassandraSinkOptions options)
        {
            var batchOptions = new PeriodicBatchingSinkOptions
            {
                BatchSizeLimit = Math.Max(1, options.BatchSizeLimit),
                Period = TimeSpan.FromSeconds(Math.Max(1, options.BatchPeriodSeconds))
            };

            var sink = new PeriodicBatchingSink(new CassandraLogSink(options), batchOptions);
            return sinkConfiguration.Sink(sink);
        }
    }
}
