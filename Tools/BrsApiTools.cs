using System.ComponentModel;
using System.Text.RegularExpressions;
using BrsApiMcp.Services;
using ModelContextProtocol.Server;

namespace BrsApiMcp.Tools;

[McpServerToolType]
public sealed class BrsApiTools(BrsApiClient client)
{
    private static readonly Regex JalaliDateRegex = new(@"^\d{4}-\d{2}-\d{2}$", RegexOptions.Compiled);

    private static readonly TimeSpan RealtimeTtl = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan ShortTtl = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan MediumTtl = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan LongTtl = TimeSpan.FromMinutes(10);

    [McpServerTool(Name = "brsapi_all_symbols", ReadOnly = true, Idempotent = true, OpenWorld = true)]
    [Description("Get a TSETMC snapshot for all symbols. type: 1=stocks+ETFs+rights, 2=IME symbols in TSETMC, 3=futures, 4=debt securities, 5=housing facility certificates. The full response can be large; prefer brsapi_symbol for a single symbol.")]
    public Task<string> AllSymbols(
        [Description("Security type: 1=stocks+ETFs+rights (default), 2=IME, 3=futures, 4=debt, 5=housing certificates.")] int type = 1,
        [Description("Bypass cache and fetch fresh data from BrsApi.")] bool refresh = false)
    {
        return Execute(async () =>
        {
            EnsureRange(type, 1, 5, nameof(type));
            return await client.GetAsync(
                "/Tsetmc/AllSymbols.php",
                Query(("type", type.ToString())),
                RealtimeTtl,
                refresh);
        });
    }

    [McpServerTool(Name = "brsapi_symbol", ReadOnly = true, Idempotent = true, OpenWorld = true)]
    [Description("Get full TSETMC detail for one symbol: company info, prices, order book, fundamentals, market/board, and assembly notices.")]
    public Task<string> Symbol(
        [Description("Persian ticker symbol, e.g. خودرو or دوایکس.")] string l18,
        [Description("Bypass cache and fetch fresh data from BrsApi.")] bool refresh = false)
    {
        return Execute(async () =>
        {
            EnsureSymbol(l18);
            return await client.GetAsync(
                "/Tsetmc/Symbol.php",
                Query(("l18", l18.Trim())),
                RealtimeTtl,
                refresh);
        });
    }

    [McpServerTool(Name = "brsapi_index", ReadOnly = true, Idempotent = true, OpenWorld = true)]
    [Description("Get market index data. type: 1=Tehran Stock Exchange indices, 2=FaraBourse indices, 3=selected indices.")]
    public Task<string> Index(
        [Description("Index group: 1=TSE, 2=FaraBourse, 3=selected indices.")] int type,
        [Description("Bypass cache and fetch fresh data from BrsApi.")] bool refresh = false)
    {
        return Execute(async () =>
        {
            EnsureRange(type, 1, 3, nameof(type));
            return await client.GetAsync(
                "/Tsetmc/Index.php",
                Query(("type", type.ToString())),
                RealtimeTtl,
                refresh);
        });
    }

    [McpServerTool(Name = "brsapi_etf_nav", ReadOnly = true, Idempotent = true, OpenWorld = true)]
    [Description("Get latest issue and redemption NAV for an ETF symbol.")]
    public Task<string> EtfNav(
        [Description("ETF ticker symbol, e.g. اهرم or طلا.")] string l18,
        [Description("Bypass cache and fetch fresh data from BrsApi.")] bool refresh = false)
    {
        return Execute(async () =>
        {
            EnsureSymbol(l18);
            return await client.GetAsync(
                "/Tsetmc/Nav.php",
                Query(("l18", l18.Trim())),
                ShortTtl,
                refresh);
        });
    }

    [McpServerTool(Name = "brsapi_option", ReadOnly = true, Idempotent = true, OpenWorld = true)]
    [Description("Get a snapshot of all TSETMC option contracts, including strike, expiry, open interest, prices, and order book.")]
    public Task<string> Option(
        [Description("Bypass cache and fetch fresh data from BrsApi.")] bool refresh = false)
    {
        return Execute(() => client.GetAsync(
            "/Tsetmc/Option.php",
            Query(),
            RealtimeTtl,
            refresh));
    }

    [McpServerTool(Name = "brsapi_transaction", ReadOnly = true, Idempotent = true, OpenWorld = true)]
    [Description("Get tick-by-tick transactions for one symbol. If date is omitted, returns the latest trading day.")]
    public Task<string> Transaction(
        [Description("Persian ticker symbol, e.g. اهرم.")] string l18,
        [Description("Jalali date in YYYY-MM-DD format, e.g. 1404-02-22. Optional.")] string? date = null,
        [Description("Bypass cache and fetch fresh data from BrsApi.")] bool refresh = false)
    {
        return Execute(async () =>
        {
            EnsureSymbol(l18);
            EnsureDate(date, nameof(date));
            return await client.GetAsync(
                "/Tsetmc/Transaction.php",
                Query(("l18", l18.Trim()), ("date", date?.Trim())),
                ShortTtl,
                refresh);
        });
    }

    [McpServerTool(Name = "brsapi_history", ReadOnly = true, Idempotent = true, OpenWorld = true)]
    [Description("Get daily history for one symbol. type: 0=price/trades history, 1=real/legal history.")]
    public Task<string> History(
        [Description("Persian ticker symbol, e.g. فملی.")] string l18,
        [Description("History type: 0=price/trades (default), 1=real/legal.")] int type = 0,
        [Description("Bypass cache and fetch fresh data from BrsApi.")] bool refresh = false)
    {
        return Execute(async () =>
        {
            EnsureSymbol(l18);
            EnsureRange(type, 0, 1, nameof(type));
            return await client.GetAsync(
                "/Tsetmc/History.php",
                Query(("l18", l18.Trim()), ("type", type.ToString())),
                LongTtl,
                refresh);
        });
    }

    [McpServerTool(Name = "brsapi_candlestick", ReadOnly = true, Idempotent = true, OpenWorld = true)]
    [Description("Get OHLCV candlesticks for one symbol. type: 1=intraday 2-minute candles for today, 2=unadjusted daily history, 3=adjusted daily history.")]
    public Task<string> Candlestick(
        [Description("Persian ticker symbol, e.g. فملی.")] string l18,
        [Description("Candlestick type: 1=intraday 2-min today, 2=unadjusted daily, 3=adjusted daily.")] int type = 1,
        [Description("Bypass cache and fetch fresh data from BrsApi.")] bool refresh = false)
    {
        return Execute(async () =>
        {
            EnsureSymbol(l18);
            EnsureRange(type, 1, 3, nameof(type));
            return await client.GetAsync(
                "/Tsetmc/Candlestick.php",
                Query(("l18", l18.Trim()), ("type", type.ToString())),
                type == 1 ? ShortTtl : LongTtl,
                refresh);
        });
    }

    [McpServerTool(Name = "brsapi_shareholder", ReadOnly = true, Idempotent = true, OpenWorld = true)]
    [Description("Get major shareholders for one symbol. If date is omitted, returns the latest shareholder snapshot.")]
    public Task<string> Shareholder(
        [Description("Persian ticker symbol, e.g. شتران.")] string l18,
        [Description("Jalali date in YYYY-MM-DD format, e.g. 1404-02-22. Optional.")] string? date = null,
        [Description("Bypass cache and fetch fresh data from BrsApi.")] bool refresh = false)
    {
        return Execute(async () =>
        {
            EnsureSymbol(l18);
            EnsureDate(date, nameof(date));
            return await client.GetAsync(
                "/Tsetmc/Shareholder.php",
                Query(("l18", l18.Trim()), ("date", date?.Trim())),
                LongTtl,
                refresh);
        });
    }

    [McpServerTool(Name = "brsapi_codal", ReadOnly = true, Idempotent = true, OpenWorld = true)]
    [Description("Search Codal announcements (v2). All filters are optional and combined with AND; results are paginated at 20 announcements per page. Dates must be Jalali YYYY-MM-DD.")]
    public Task<string> Codal(
        [Description("Exact symbol match, e.g. شتیریز.")] string? l18 = null,
        [Description("Company name substring, e.g. پتروشیمی.")] string? l30 = null,
        [Description("Announcement title substring, e.g. افزایش سرمایه.")] string? title = null,
        [Description("Jalali start date YYYY-MM-DD, e.g. 1405-08-01.")] string? dateStart = null,
        [Description("Jalali end date YYYY-MM-DD, e.g. 1405-08-14.")] string? dateEnd = null,
        [Description("Date field for the range: date_send (default), date_publish, or date_title.")] string? dateField = null,
        [Description("Page number (1-based, default 1).")] int page = 1,
        [Description("Bypass cache and fetch fresh data from BrsApi.")] bool refresh = false)
    {
        return Execute(async () =>
        {
            EnsureDate(dateStart, nameof(dateStart));
            EnsureDate(dateEnd, nameof(dateEnd));
            if (page < 1)
            {
                throw new ArgumentException("page must be greater than or equal to 1.", nameof(page));
            }

            if (!string.IsNullOrWhiteSpace(dateField))
            {
                var normalized = dateField.Trim();
                if (normalized is not ("date_send" or "date_publish" or "date_title"))
                {
                    throw new ArgumentException(
                        "dateField must be one of: date_send, date_publish, date_title.",
                        nameof(dateField));
                }

                dateField = normalized;
            }

            return await client.GetAsync(
                "/Codal/v2/Announcement.php",
                Query(
                    ("l18", l18?.Trim()),
                    ("l30", l30?.Trim()),
                    ("title", title?.Trim()),
                    ("date_start", dateStart?.Trim()),
                    ("date_end", dateEnd?.Trim()),
                    ("date_field", dateField?.Trim()),
                    ("page", page.ToString())),
                MediumTtl,
                refresh);
        });
    }

    [McpServerTool(Name = "brsapi_ime_futures", ReadOnly = true, Idempotent = true, OpenWorld = true)]
    [Description("Get a snapshot of all Iran Mercantile Exchange (IME) futures contracts.")]
    public Task<string> ImeFutures(
        [Description("Bypass cache and fetch fresh data from BrsApi.")] bool refresh = false)
    {
        return Execute(() => client.GetAsync(
            "/IME/Futures.php",
            Query(),
            RealtimeTtl,
            refresh));
    }

    [McpServerTool(Name = "brsapi_ime_option", ReadOnly = true, Idempotent = true, OpenWorld = true)]
    [Description("Get a snapshot of all IME option contracts (paired call and put fields per row).")]
    public Task<string> ImeOption(
        [Description("Bypass cache and fetch fresh data from BrsApi.")] bool refresh = false)
    {
        return Execute(() => client.GetAsync(
            "/IME/Option.php",
            Query(),
            RealtimeTtl,
            refresh));
    }

    [McpServerTool(Name = "brsapi_ime_certificate", ReadOnly = true, Idempotent = true, OpenWorld = true)]
    [Description("Get a snapshot of all IME commodity deposit certificates.")]
    public Task<string> ImeCertificate(
        [Description("Bypass cache and fetch fresh data from BrsApi.")] bool refresh = false)
    {
        return Execute(() => client.GetAsync(
            "/IME/Certificate.php",
            Query(),
            RealtimeTtl,
            refresh));
    }

    [McpServerTool(Name = "brsapi_ime_fund", ReadOnly = true, Idempotent = true, OpenWorld = true)]
    [Description("Get a snapshot of all IME commodity funds.")]
    public Task<string> ImeFund(
        [Description("Bypass cache and fetch fresh data from BrsApi.")] bool refresh = false)
    {
        return Execute(() => client.GetAsync(
            "/IME/Fund.php",
            Query(),
            RealtimeTtl,
            refresh));
    }

    [McpServerTool(Name = "brsapi_ime_physical", ReadOnly = true, Idempotent = true, OpenWorld = true)]
    [Description("Get IME physical trade statistics for a Jalali date range. Both dates optional; defaults to today. Use the same start and end date for a single day.")]
    public Task<string> ImePhysical(
        [Description("Jalali start date YYYY-MM-DD, e.g. 1404-03-18. Optional.")] string? dateStart = null,
        [Description("Jalali end date YYYY-MM-DD, e.g. 1404-03-18. Optional.")] string? dateEnd = null,
        [Description("Bypass cache and fetch fresh data from BrsApi.")] bool refresh = false)
    {
        return Execute(async () =>
        {
            EnsureDate(dateStart, nameof(dateStart));
            EnsureDate(dateEnd, nameof(dateEnd));
            return await client.GetAsync(
                "/IME/Physical.php",
                Query(("date_start", dateStart?.Trim()), ("date_end", dateEnd?.Trim())),
                LongTtl,
                refresh);
        });
    }

    [McpServerTool(Name = "brsapi_commodity", ReadOnly = true, Idempotent = true, OpenWorld = true)]
    [Description("Get global commodity prices (precious metals, base metals, and energy).")]
    public Task<string> Commodity(
        [Description("Bypass cache and fetch fresh data from BrsApi.")] bool refresh = false)
    {
        return Execute(() => client.GetAsync(
            "/Market/Commodity.php",
            Query(),
            RealtimeTtl,
            refresh));
    }

    private static async Task<string> Execute(Func<Task<string>> action)
    {
        try
        {
            return await action();
        }
        catch (BrsApiException ex)
        {
            return $"ERROR: BrsApi returned HTTP {ex.StatusCode}. {ex.Message}";
        }
        catch (Exception ex)
        {
            return $"ERROR: {ex.Message}";
        }
    }

    private static Dictionary<string, string?> Query(params (string Key, string? Value)[] values)
    {
        var result = new Dictionary<string, string?>(StringComparer.Ordinal);
        foreach (var (key, value) in values)
        {
            result[key] = value;
        }

        return result;
    }

    private static void EnsureSymbol(string l18)
    {
        if (string.IsNullOrWhiteSpace(l18))
        {
            throw new ArgumentException("l18 (symbol) is required.", nameof(l18));
        }
    }

    private static void EnsureRange(int value, int min, int max, string name)
    {
        if (value < min || value > max)
        {
            throw new ArgumentException($"{name} must be between {min} and {max}.", name);
        }
    }

    private static void EnsureDate(string? value, string name)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        if (!JalaliDateRegex.IsMatch(value.Trim()))
        {
            throw new ArgumentException($"{name} must be in Jalali YYYY-MM-DD format (e.g. 1404-02-22).", name);
        }
    }
}
