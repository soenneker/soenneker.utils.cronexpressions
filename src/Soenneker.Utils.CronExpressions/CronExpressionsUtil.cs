using Soenneker.Enums.DayOfWeek;
using Soenneker.Utils.PooledStringBuilders;
using System;
using System.Diagnostics.Contracts;
using System.Runtime.CompilerServices;
using System.Threading;

namespace Soenneker.Utils.CronExpressions;

/// <summary>
/// A utility class for generating CRON expressions for common scheduling patterns.
/// </summary>
public static class CronExpressionUtil
{
    private static readonly string?[] _minuteIntervals = new string?[59];

    /// <summary>
    /// Creates a CRON expression that triggers every specified number of minutes.
    /// </summary>
    /// <param name="interval">The interval in minutes (1 to 59).</param>
    /// <returns>A CRON expression string.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown if <paramref name="interval"/> is less than 1 or greater than 59.</exception>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string EveryXMinutes(int interval)
    {
        if ((uint)(interval - 1) > 58u)
            throw new ArgumentOutOfRangeException(nameof(interval));

        // The validated range bounds retention to 59 immutable expressions.
        ref string? slot = ref _minuteIntervals[interval - 1];
        string? cached = Volatile.Read(ref slot);
        if (cached is not null)
            return cached;

        string expression = string.Create(interval < 10 ? 11 : 12, interval, static (text, minutes) =>
        {
            text[0] = '*';
            text[1] = '/';
            WriteField(text[2..], minutes);
            " * * * *".AsSpan().CopyTo(text[^8..]);
        });

        Volatile.Write(ref slot, expression);
        return expression;
    }

    /// <summary>
    /// Creates a CRON expression that triggers every specified number of hours at a specific minute past the hour.
    /// </summary>
    /// <param name="interval">The interval in hours (1 to 23).</param>
    /// <param name="minute">The minute within the hour to trigger (default is 0).</param>
    /// <returns>A CRON expression string.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown if <paramref name="interval"/> is less than 1 or greater than 23.</exception>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string EveryXHours(int interval, int minute = 0)
    {
        if ((uint)(interval - 1) > 22u)
            throw new ArgumentOutOfRangeException(nameof(interval));

        if ((uint)minute > 59u)
            throw new ArgumentOutOfRangeException(nameof(minute));

        return FormatSchedule(minute, interval, " */", " * * *");
    }

    /// <summary>
    /// Creates a CRON expression that triggers daily at a specific hour and minute.
    /// </summary>
    /// <param name="hour">The hour of the day (0 to 23).</param>
    /// <param name="minute">The minute of the hour (default is 0).</param>
    /// <returns>A CRON expression string.</returns>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string DailyAt(int hour, int minute = 0)
    {
        ValidateHourMinute(hour, minute);
        return FormatSchedule(minute, hour, " ", " * * *");
    }

    /// <summary>
    /// Creates a CRON expression that triggers weekly on a specific day at a given time.
    /// </summary>
    /// <param name="day">The day of the week.</param>
    /// <param name="hour">The hour of the day (default is 0).</param>
    /// <param name="minute">The minute of the hour (default is 0).</param>
    /// <returns>A CRON expression string.</returns>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string WeeklyAt(DayOfWeekType day, int hour = 0, int minute = 0)
    {
        ValidateHourMinute(hour, minute);
        return Format(minute, hour, "*", "*", ToCronDay(day));
    }

    /// <summary>
    /// Creates a CRON expression that triggers monthly on a specific day at a given time.
    /// </summary>
    /// <param name="dayOfMonth">The day of the month (1 to 31).</param>
    /// <param name="hour">The hour of the day (default is 0).</param>
    /// <param name="minute">The minute of the hour (default is 0).</param>
    /// <returns>A CRON expression string.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown if <paramref name="dayOfMonth"/> is less than 1 or greater than 31.</exception>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string MonthlyAt(int dayOfMonth, int hour = 0, int minute = 0)
    {
        if ((uint)(dayOfMonth - 1) > 30u)
            throw new ArgumentOutOfRangeException(nameof(dayOfMonth));

        ValidateHourMinute(hour, minute);

        int length = Width(minute) + Width(hour) + Width(dayOfMonth) + 6;
        return string.Create(length, (minute, hour, dayOfMonth), static (text, fields) =>
        {
            int pos = WriteField(text, fields.minute);
            text[pos++] = ' ';
            pos += WriteField(text[pos..], fields.hour);
            text[pos++] = ' ';
            pos += WriteField(text[pos..], fields.dayOfMonth);
            " * *".AsSpan().CopyTo(text[pos..]);
        });
    }

    /// <summary>
    /// Creates a CRON expression that triggers on weekdays (Monday to Friday) at a given time.
    /// </summary>
    /// <param name="hour">The hour of the day.</param>
    /// <param name="minute">The minute of the hour (default is 0).</param>
    /// <returns>A CRON expression string.</returns>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string WeekdaysAt(int hour, int minute = 0)
    {
        ValidateHourMinute(hour, minute);
        return FormatSchedule(minute, hour, " ", " * * MON-FRI");
    }

    /// <summary>
    /// Creates a CRON expression that triggers on weekends (Saturday and Sunday) at a given time.
    /// </summary>
    /// <param name="hour">The hour of the day.</param>
    /// <param name="minute">The minute of the hour (default is 0).</param>
    /// <returns>A CRON expression string.</returns>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string WeekendsAt(int hour, int minute = 0)
    {
        ValidateHourMinute(hour, minute);
        return FormatSchedule(minute, hour, " ", " * * SAT,SUN");
    }

    /// <summary>
    /// Formats a CRON expression string from the given parts.
    /// </summary>
    /// <param name="minute">Minute field.</param>
    /// <param name="hour">Hour field.</param>
    /// <param name="dom">Day of month field.</param>
    /// <param name="month">Month field.</param>
    /// <param name="dow">Day of week field.</param>
    /// <returns>A full CRON expression string.</returns>
    [Pure]
    public static string Format(int minute, int hour, string dom, string month, string dow)
    {
        // Format also accepts arbitrary signed fields. Keep the general path for those inputs.
        if ((uint)minute < 100 && (uint)hour < 100)
        {
            int length = checked(Width(minute) + Width(hour) + 4 + dom.AsSpan().Length + month.AsSpan().Length + dow.AsSpan().Length);
            return string.Create(length, (minute, hour, dom, month, dow), static (text, fields) =>
            {
                int pos = WriteField(text, fields.minute);
                text[pos++] = ' ';
                pos += WriteField(text[pos..], fields.hour);
                text[pos++] = ' ';
                fields.dom.AsSpan().CopyTo(text[pos..]);
                pos += fields.dom.AsSpan().Length;
                text[pos++] = ' ';
                fields.month.AsSpan().CopyTo(text[pos..]);
                pos += fields.month.AsSpan().Length;
                text[pos++] = ' ';
                fields.dow.AsSpan().CopyTo(text[pos..]);
            });
        }

        using var psb = new PooledStringBuilder(stackalloc char[48]);

        psb.Append(minute);
        psb.Append(' ');
        psb.Append(hour);
        psb.Append(' ');
        psb.Append(dom);
        psb.Append(' ');
        psb.Append(month);
        psb.Append(' ');
        psb.Append(dow);

        return psb.ToString();
    }

    /// <summary>
    /// Converts a <see cref="DayOfWeekType"/> to a CRON-compatible three-letter day abbreviation (e.g., "MON", "TUE").
    /// </summary>
    /// <returns>Converts a <see cref="DayOfWeekType"/> to a CRON-compatible three-letter day abbreviation (e.g., "MON", "TUE").</returns>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToCronDay(DayOfWeekType day)
    {
        // EnumValue instances are singletons here, so ReferenceEquals is ideal.
        if (ReferenceEquals(day, DayOfWeekType.Monday))
            return "MON";
        if (ReferenceEquals(day, DayOfWeekType.Tuesday))
            return "TUE";
        if (ReferenceEquals(day, DayOfWeekType.Wednesday))
            return "WED";
        if (ReferenceEquals(day, DayOfWeekType.Thursday))
            return "THU";
        if (ReferenceEquals(day, DayOfWeekType.Friday))
            return "FRI";
        if (ReferenceEquals(day, DayOfWeekType.Saturday))
            return "SAT";
        if (ReferenceEquals(day, DayOfWeekType.Sunday))
            return "SUN";

        throw new ArgumentOutOfRangeException(nameof(day));
    }

    private static string FormatSchedule(int minute, int hour, string separator, string suffix)
    {
        int length = Width(minute) + separator.Length + Width(hour) + suffix.Length;
        return string.Create(length, (minute, hour, separator, suffix), static (text, fields) =>
        {
            int pos = WriteField(text, fields.minute);
            fields.separator.AsSpan().CopyTo(text[pos..]);
            pos += fields.separator.Length;
            pos += WriteField(text[pos..], fields.hour);
            fields.suffix.AsSpan().CopyTo(text[pos..]);
        });
    }

    // Validated schedule fields are always one or two decimal digits.
    private static int Width(int value) => value < 10 ? 1 : 2;

    private static int WriteField(Span<char> text, int value)
    {
        if (value < 10)
        {
            text[0] = (char)('0' + value);
            return 1;
        }

        text[0] = (char)('0' + value / 10);
        text[1] = (char)('0' + value % 10);
        return 2;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void ValidateHourMinute(int hour, int minute)
    {
        if ((uint)hour > 23u)
            throw new ArgumentOutOfRangeException(nameof(hour));

        if ((uint)minute > 59u)
            throw new ArgumentOutOfRangeException(nameof(minute));
    }
}
