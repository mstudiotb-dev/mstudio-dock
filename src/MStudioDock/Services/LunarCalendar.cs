namespace MStudioDock.Services;

/// <summary>Âm lịch Việt Nam (thuật toán Hồ Ngọc Đức, múi giờ +7).</summary>
public static class LunarCalendar
{
    private const double TimeZone = 7.0;

    public readonly record struct LunarDate(int Day, int Month, int Year, bool Leap);

    private static int JdFromDate(int dd, int mm, int yy)
    {
        int a = (14 - mm) / 12;
        int y = yy + 4800 - a;
        int m = mm + 12 * a - 3;
        int jd = dd + (153 * m + 2) / 5 + 365 * y + y / 4 - y / 100 + y / 400 - 32045;
        if (jd < 2299161) jd = dd + (153 * m + 2) / 5 + 365 * y + y / 4 - 32083;
        return jd;
    }

    private static (int dd, int mm, int yy) JdToDate(int jd)
    {
        int a, b, c;
        if (jd > 2299160)
        {
            a = jd + 32044;
            b = (4 * a + 3) / 146097;
            c = a - b * 146097 / 4;
        }
        else { b = 0; c = jd + 32082; }
        int d = (4 * c + 3) / 1461;
        int e = c - 1461 * d / 4;
        int m = (5 * e + 2) / 153;
        int dd = e - (153 * m + 2) / 5 + 1;
        int mm = m + 3 - 12 * (m / 10);
        int yy = b * 100 + d - 4800 + m / 10;
        return (dd, mm, yy);
    }

    private static int GetNewMoonDay(int k)
    {
        double T = k / 1236.85;
        double T2 = T * T, T3 = T2 * T;
        double dr = Math.PI / 180;
        double Jd1 = 2415020.75933 + 29.53058868 * k + 0.0001178 * T2 - 0.000000155 * T3
            + 0.00033 * Math.Sin((166.56 + 132.87 * T - 0.009173 * T2) * dr);
        double M = 359.2242 + 29.10535608 * k - 0.0000333 * T2 - 0.00000347 * T3;
        double Mpr = 306.0253 + 385.81691806 * k + 0.0107306 * T2 + 0.00001236 * T3;
        double F = 21.2964 + 390.67050646 * k - 0.0016528 * T2 - 0.00000239 * T3;
        double C1 = (0.1734 - 0.000393 * T) * Math.Sin(M * dr) + 0.0021 * Math.Sin(2 * dr * M)
            - 0.4068 * Math.Sin(Mpr * dr) + 0.0161 * Math.Sin(2 * dr * Mpr) - 0.0004 * Math.Sin(3 * dr * Mpr)
            + 0.0104 * Math.Sin(2 * dr * F) - 0.0051 * Math.Sin(dr * (M + Mpr)) - 0.0074 * Math.Sin(dr * (M - Mpr))
            + 0.0004 * Math.Sin(dr * (2 * F + M)) - 0.0004 * Math.Sin(dr * (2 * F - M))
            - 0.0006 * Math.Sin(dr * (2 * F + Mpr)) + 0.0010 * Math.Sin(dr * (2 * F - Mpr)) + 0.0005 * Math.Sin(dr * (2 * Mpr + M));
        double deltat = T < -11 ? 0.001 + 0.000839 * T + 0.0002261 * T2 - 0.00000845 * T3 - 0.000000081 * T * T3
            : -0.000278 + 0.000265 * T + 0.000262 * T2;
        return (int)Math.Floor(Jd1 + C1 - deltat + 0.5 + TimeZone / 24.0);
    }

    private static int GetSunLongitude(int jdn)
    {
        double T = (jdn - 2451545.5 - TimeZone / 24.0) / 36525;
        double T2 = T * T, dr = Math.PI / 180;
        double M = 357.52910 + 35999.05030 * T - 0.0001559 * T2 - 0.00000048 * T * T2;
        double L0 = 280.46645 + 36000.76983 * T + 0.0003032 * T2;
        double DL = (1.914600 - 0.004817 * T - 0.000014 * T2) * Math.Sin(dr * M)
            + (0.019993 - 0.000101 * T) * Math.Sin(dr * 2 * M) + 0.000290 * Math.Sin(dr * 3 * M);
        double L = (L0 + DL) * dr;
        L -= Math.PI * 2 * Math.Floor(L / (Math.PI * 2));
        return (int)Math.Floor(L / Math.PI * 6);
    }

    private static int GetLunarMonth11(int yy)
    {
        int off = JdFromDate(31, 12, yy) - 2415021;
        int k = (int)Math.Floor(off / 29.530588853);
        int nm = GetNewMoonDay(k);
        if (GetSunLongitude(nm) >= 9) nm = GetNewMoonDay(k - 1);
        return nm;
    }

    private static int GetLeapMonthOffset(int a11)
    {
        int k = (int)Math.Floor((a11 - 2415021.076998695) / 29.530588853 + 0.5);
        int i = 1, arc = GetSunLongitude(GetNewMoonDay(k + i));
        do { i++; arc = GetSunLongitude(GetNewMoonDay(k + i)); } while (arc != GetSunLongitude(GetNewMoonDay(k + i - 1)) && i < 14);
        return i - 1;
    }

    public static LunarDate ConvertSolar2Lunar(int dd, int mm, int yy)
    {
        int dayNumber = JdFromDate(dd, mm, yy);
        int k = (int)Math.Floor((dayNumber - 2415021.076998695) / 29.530588853);
        int monthStart = GetNewMoonDay(k + 1);
        if (monthStart > dayNumber) monthStart = GetNewMoonDay(k);
        int a11 = GetLunarMonth11(yy);
        int b11 = a11, lunarYear;
        if (a11 >= monthStart) { lunarYear = yy; a11 = GetLunarMonth11(yy - 1); }
        else { lunarYear = yy + 1; b11 = GetLunarMonth11(yy + 1); }
        int lunarDay = dayNumber - monthStart + 1;
        int diff = (int)Math.Floor((monthStart - a11) / 29.0);
        bool leap = false;
        int lunarMonth = diff + 11;
        if (b11 - a11 > 365)
        {
            int leapOff = GetLeapMonthOffset(a11);
            if (diff >= leapOff) { lunarMonth = diff + 10; if (diff == leapOff) leap = true; }
        }
        if (lunarMonth > 12) lunarMonth -= 12;
        if (lunarMonth >= 11 && diff < 4) lunarYear -= 1;
        return new LunarDate(lunarDay, lunarMonth, lunarYear, leap);
    }

    public static string Format(DateTime solar)
    {
        var l = ConvertSolar2Lunar(solar.Day, solar.Month, solar.Year);
        return $"{l.Day}/{l.Month}{(l.Leap ? " nhuận" : "")} âm lịch";
    }
}
