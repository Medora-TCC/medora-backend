using System.Diagnostics.Metrics;

namespace Medora.Worker.Observability;

public sealed class WorkerMetrics
{
    public const string MeterName = "Medora.Worker";

    private readonly Counter<long> _processed;
    private readonly Counter<long> _failed;
    private readonly Counter<long> _retried;
    private readonly Counter<long> _deadLettered;
    private readonly Histogram<double> _duration;

    public WorkerMetrics(IMeterFactory meterFactory)
    {
        var meter = meterFactory.Create(MeterName);
        _processed    = meter.CreateCounter<long>("medora.worker.messages.processed");
        _failed       = meter.CreateCounter<long>("medora.worker.messages.failed");
        _retried      = meter.CreateCounter<long>("medora.worker.messages.retried");
        _deadLettered = meter.CreateCounter<long>("medora.worker.messages.dead_lettered");
        _duration     = meter.CreateHistogram<double>("medora.worker.message.duration", unit: "ms");
    }

    public void Processed(double ms) { _processed.Add(1); _duration.Record(ms); }
    public void Failed(string errorType) => _failed.Add(1, new KeyValuePair<string, object?>("error_type", errorType));
    public void Retried() => _retried.Add(1);
    public void DeadLettered(string reason) => _deadLettered.Add(1, new KeyValuePair<string, object?>("reason", reason));
}