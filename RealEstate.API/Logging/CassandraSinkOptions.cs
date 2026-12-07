namespace RealEstate.API.Logging
{
    public sealed class CassandraSinkOptions
    {
        public string[] ContactPoints { get; set; } = [];
        public int Port { get; set; } = 9042;
        public string Keyspace { get; set; } = string.Empty;
        public string TableName { get; set; } = "service_logs";
        public string ServiceName { get; set; } = "RealEstate.API";
        public string? Username { get; set; }
        public string? Password { get; set; }
        public int BatchSizeLimit { get; set; } = 50;
        public int BatchPeriodSeconds { get; set; } = 2;
    }
}
