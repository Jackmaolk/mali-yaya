namespace CodexUsageWidget;

internal sealed class QuotaResetDeadline
{
    private static readonly TimeSpan FullWindowTolerance = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan ConfirmationDelay = TimeSpan.FromSeconds(90);
    private long? _duration;
    private long? _confirmed;
    private long? _candidate;
    private DateTimeOffset _candidateSince;

    internal bool IsPending => _candidate.HasValue;

    internal long? Observe(RateLimitWindow? window, DateTimeOffset now)
    {
        if (window is null || window.WindowDurationMins != _duration)
        {
            Clear();
            _duration = window?.WindowDurationMins;
        }
        if (window is not { UsedPercent: >= 0 and <= 100, WindowDurationMins: > 0 and <= 525600,
            ResetsAt: >= -62135596800 and <= 253402300799 })
        {
            _candidate = null;
            return null;
        }
        var deadline = window.ResetsAt.Value;
        var remaining = DateTimeOffset.FromUnixTimeSeconds(deadline) - now;
        var duration = TimeSpan.FromMinutes(window.WindowDurationMins.Value);
        if (remaining > duration + FullWindowTolerance)
        {
            _candidate = null;
            return null;
        }

        if (window.UsedPercent > 0 || deadline == _confirmed || remaining < duration - FullWindowTolerance)
            return Confirm(deadline);

        if (_candidate != deadline || now < _candidateSince)
        {
            _candidate = deadline;
            _candidateSince = now;
        }
        else if (now - _candidateSince >= ConfirmationDelay)
        {
            return Confirm(deadline);
        }
        return _confirmed;
    }

    private long Confirm(long deadline)
    {
        _candidate = null;
        _confirmed = deadline;
        return deadline;
    }

    internal void Clear()
    {
        _duration = null;
        _confirmed = null;
        _candidate = null;
    }
}
