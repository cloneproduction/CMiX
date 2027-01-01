using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Logging;
using Avalonia.LogicalTree;

namespace CMiX.Studio.Avalonia.Tests.Support;

// Wraps whatever sink was installed so tests can capture log lines without silencing the
// normal Avalonia trace output, and restore the previous sink afterward.
public class RecordingLogSink : ILogSink
{
    private readonly ILogSink? _inner;

    public RecordingLogSink(ILogSink? inner)
    {
        _inner = inner;
    }

    public List<LogEntry> Entries { get; } = [];

    // One line for each error: the property, the expression, the text, and the view with its parents.
    public List<string> BindingErrors => Entries.Where(entry => entry.IsBindingError).Select(entry => $"{entry.Message} In {entry.View}").ToList();

    public bool IsEnabled(LogEventLevel level, string area)
    {
        return true;
    }

    public void Log(LogEventLevel level, string area, object? source, string messageTemplate)
    {
        Entries.Add(new LogEntry(level, area, source, messageTemplate, []));
        _inner?.Log(level, area, source, messageTemplate);
    }

    public void Log<T0>(LogEventLevel level, string area, object? source, string messageTemplate, T0 propertyValue0)
    {
        Entries.Add(new LogEntry(level, area, source, messageTemplate, [propertyValue0]));
        _inner?.Log(level, area, source, messageTemplate, propertyValue0);
    }

    public void Log<T0, T1>(LogEventLevel level, string area, object? source, string messageTemplate, T0 propertyValue0, T1 propertyValue1)
    {
        Entries.Add(new LogEntry(level, area, source, messageTemplate, [propertyValue0, propertyValue1]));
        _inner?.Log(level, area, source, messageTemplate, propertyValue0, propertyValue1);
    }

    public void Log<T0, T1, T2>(LogEventLevel level, string area, object? source, string messageTemplate, T0 propertyValue0, T1 propertyValue1, T2 propertyValue2)
    {
        Entries.Add(new LogEntry(level, area, source, messageTemplate, [propertyValue0, propertyValue1, propertyValue2]));
        _inner?.Log(level, area, source, messageTemplate, propertyValue0, propertyValue1, propertyValue2);
    }

    public void Log(LogEventLevel level, string area, object? source, string messageTemplate, params object?[] propertyValues)
    {
        propertyValues ??= [];
        Entries.Add(new LogEntry(level, area, source, messageTemplate, propertyValues));
        _inner?.Log(level, area, source, messageTemplate, propertyValues);
    }

    public readonly struct LogEntry
    {
        public LogEntry(LogEventLevel level, string area, object? source, string messageTemplate, object?[] propertyValues)
        {
            Level = level;
            Area = area;
            MessageTemplate = messageTemplate;
            PropertyValues = propertyValues;
            View = IsBindingError ? PathOf(source) : string.Empty;
        }

        public LogEventLevel Level { get; }
        public string Area { get; }
        public string MessageTemplate { get; }
        public object?[] PropertyValues { get; }

        // The path at the time of the error: the view can leave its parents later.
        public string View { get; }

        public bool IsBindingError => Area == LogArea.Binding && Level >= LogEventLevel.Warning;

        public string Message
        {
            get
            {
                var values = new Queue<object?>(PropertyValues);
                return Regex.Replace(MessageTemplate, @"\{\w+\}", hole => values.TryDequeue(out var value) ? $"{value}" : hole.Value);
            }
        }

        // Cheap stand in for structured template formatting: good enough to substring
        // search for a known fragment across both the template and its property values.
        public string FlattenedText =>
            MessageTemplate + " " + string.Join(" ", PropertyValues.Select(v => v?.ToString() ?? string.Empty));

        private static string PathOf(object? source) =>
            source is ILogical view ? string.Join(" < ", view.GetSelfAndLogicalAncestors().Select(NameOf)) : $"{source}";

        private static string NameOf(ILogical view) =>
            view is StyledElement { Name.Length: > 0 } named ? $"{view.GetType().Name}#{named.Name}" : view.GetType().Name;
    }
}
