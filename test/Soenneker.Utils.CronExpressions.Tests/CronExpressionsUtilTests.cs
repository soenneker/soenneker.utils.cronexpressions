using System;
using System.Collections.Generic;
using AwesomeAssertions;
using Soenneker.Enums.DayOfWeek;
using Soenneker.Tests.HostedUnit;

namespace Soenneker.Utils.CronExpressions.Tests;

[ClassDataSource<Host>(Shared = SharedType.PerTestSession)]
public class CronExpressionsUtilTests : HostedUnitTest
{
    public CronExpressionsUtilTests(Host host) : base(host)
    {
    }

    [Test]
    public void FieldWidthsAndIntervalLimits()
    {
        for (int interval = 1; interval <= 59; interval++)
            CronExpressionUtil.EveryXMinutes(interval).Should().Be($"*/{interval} * * * *");

        CronExpressionUtil.EveryXHours(23, 59).Should().Be("59 */23 * * *");
        CronExpressionUtil.EveryXHours(1).Should().Be("0 */1 * * *");
        CronExpressionUtil.MonthlyAt(31, 23, 59).Should().Be("59 23 31 * *");
        CronExpressionUtil.WeekdaysAt(9).Should().Be("0 9 * * MON-FRI");
        CronExpressionUtil.WeekendsAt(12, 5).Should().Be("5 12 * * SAT,SUN");

        Assert.Throws<ArgumentOutOfRangeException>(() => CronExpressionUtil.EveryXMinutes(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => CronExpressionUtil.EveryXMinutes(60));
    }

    [Test]
    public void FormatPreservesArbitraryFields()
    {
        CronExpressionUtil.Format(0, 12, "1,2", "*", "MON").Should().Be("0 12 1,2 * MON");
        CronExpressionUtil.Format(int.MinValue, 100, "*", "*", "*").Should().Be("-2147483648 100 * * *");
        CronExpressionUtil.Format(59, 23, "", "", "").Should().Be("59 23   ");
    }

    [Test]
    public void Default()
    {
        CronExpressionUtil.DailyAt(9, 30).Should().Be("30 9 * * *");
        CronExpressionUtil.MonthlyAt(15, 9, 30).Should().Be("30 9 15 * *");
        CronExpressionUtil.WeeklyAt(DayOfWeekType.Monday, 9, 30).Should().Be("30 9 * * MON");
    }

    public static IEnumerable<object[]> ToCronDayCases()
    {
        yield return [DayOfWeekType.Monday, "MON"];
        yield return [DayOfWeekType.Tuesday, "TUE"];
        yield return [DayOfWeekType.Wednesday, "WED"];
        yield return [DayOfWeekType.Thursday, "THU"];
        yield return [DayOfWeekType.Friday, "FRI"];
        yield return [DayOfWeekType.Saturday, "SAT"];
        yield return [DayOfWeekType.Sunday, "SUN"];
    }

    [Test]
    [MethodDataSource(nameof(ToCronDayCases))]
    public void ToCronDay_returns_expected_abbreviation(DayOfWeekType day, string expected)
    {
        string result = CronExpressionUtil.ToCronDay(day);
        result.Should().Be(expected);
    }

    [Test]
    public void ToCronDay_invalid_throws_ArgumentOutOfRangeException()
    {
        var invalidDay = (DayOfWeekType)null!;
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => CronExpressionUtil.ToCronDay(invalidDay));
        ex.ParamName.Should().Be("day");
    }
}

