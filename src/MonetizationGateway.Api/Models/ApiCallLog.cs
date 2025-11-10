namespace MonetizationGateway.Core.Models
{
    public class ApiCallLog
    {
        public int LogId { get; set; }

        // ? Make this nullable so we can log 401 / 429 without a customer
        public Guid? CustomerId { get; set; }

        public string Endpoint { get; set; } = string.Empty;
        public string HttpMethod { get; set; } = string.Empty;
        public DateTime TimestampUtc { get; set; }
        public int ResponseStatus { get; set; }
        public string? PayloadSummary { get; set; }
    }
}
