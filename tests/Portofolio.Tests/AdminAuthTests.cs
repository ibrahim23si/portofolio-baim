using System.Net;
using System.Text.RegularExpressions;
using Portofolio.Auth;

namespace Portofolio.Tests;

/// <summary>Login admin (Task 12).</summary>
public sealed partial class AdminAuthTests(PostgresFixture pg) : AppTest(pg)
{
    private readonly PostgresFixture _pg = pg;

    [Theory]
    [InlineData("/admin")]
    [InlineData("/admin/apa-saja")]
    public async Task Anonymous_visitor_is_sent_to_login(string path)
    {
        using var browser = App.CreateBrowser();
        var res = await browser.GetAsync(path);

        if (path == "/admin")
        {
            Assert.Equal(HttpStatusCode.Redirect, res.StatusCode);
            Assert.StartsWith("/admin/login?ReturnUrl=%2Fadmin", res.Headers.Location!.PathAndQuery);
        }
        else
        {
            // Halaman admin yang tidak ada tetap tidak membocorkan apa pun: 404 biasa.
            Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
        }
    }

    [Fact]
    public async Task Wrong_password_is_rejected_with_a_generic_message()
    {
        using var browser = App.CreateBrowser();
        var res = await Login(browser, PortfolioFactory.AdminUsername, "password-salah");
        var html = await res.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Contains("Username atau password salah.", html);
        Assert.False(res.Headers.Contains("Set-Cookie") && res.Headers.GetValues("Set-Cookie").Any(c => c.StartsWith(".portofolio.admin")));
        Assert.Equal(HttpStatusCode.Redirect, (await browser.GetAsync("/admin")).StatusCode);
    }

    [Fact]
    public async Task Wrong_username_is_rejected_with_the_same_message()
    {
        using var browser = App.CreateBrowser();
        var html = await (await Login(browser, "bukan-baim", PortfolioFactory.AdminPassword)).Content.ReadAsStringAsync();
        Assert.Contains("Username atau password salah.", html);
    }

    [Fact]
    public async Task Correct_login_opens_dashboard_and_logout_closes_it()
    {
        using var browser = App.CreateBrowser();
        var res = await Login(browser, "BAIM", PortfolioFactory.AdminPassword); // username tidak peka huruf besar-kecil

        Assert.Equal(HttpStatusCode.Redirect, res.StatusCode);
        Assert.Equal("/admin", res.Headers.Location!.OriginalString);
        var cookie = res.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith(".portofolio.admin="));
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=lax", cookie, StringComparison.OrdinalIgnoreCase);

        var dashboard = await browser.GetAsync("/admin");
        var html = await dashboard.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, dashboard.StatusCode);
        Assert.Contains("Halo, baim", html);
        Assert.Contains("3 <span class=\"text-sm font-normal text-muted\">proyek</span>", html);

        var logout = await browser.PostAsync("/admin/logout", Form(("__RequestVerificationToken", Token(html))));
        Assert.Equal(HttpStatusCode.Redirect, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await browser.GetAsync("/admin")).StatusCode);
    }

    [Theory]
    [InlineData("https://evil.example/curi", "/admin")]
    [InlineData("//evil.example", "/admin")]
    [InlineData("/projects/dashboard-bi", "/admin")]
    [InlineData("/admin?tab=x", "/admin?tab=x")]
    public async Task Return_url_only_goes_back_into_admin(string returnUrl, string expected)
    {
        using var browser = App.CreateBrowser();
        var res = await Login(browser, PortfolioFactory.AdminUsername, PortfolioFactory.AdminPassword, returnUrl);

        Assert.Equal(HttpStatusCode.Redirect, res.StatusCode);
        Assert.Equal(expected, res.Headers.Location!.OriginalString);
    }

    [Fact]
    public async Task Login_post_without_antiforgery_token_is_rejected()
    {
        using var browser = App.CreateBrowser();
        var res = await browser.PostAsync("/admin/login",
            Form(("Input.Username", PortfolioFactory.AdminUsername), ("Input.Password", PortfolioFactory.AdminPassword)));

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact]
    public async Task Sixth_login_attempt_within_a_minute_gets_429()
    {
        using var browser = App.CreateBrowser();
        for (var i = 0; i < AdminSetup.LoginAttemptsPerMinute; i++)
        {
            Assert.Equal(HttpStatusCode.OK, (await Login(browser, "baim", "salah-" + i)).StatusCode);
        }

        var blocked = await Login(browser, PortfolioFactory.AdminUsername, PortfolioFactory.AdminPassword);
        Assert.Equal(HttpStatusCode.TooManyRequests, blocked.StatusCode);
        Assert.Contains("Terlalu banyak percobaan login", await blocked.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Login_survives_an_app_restart()
    {
        string cookie;
        using (var browser = App.CreateBrowser())
        {
            var res = await Login(browser, PortfolioFactory.AdminUsername, PortfolioFactory.AdminPassword);
            cookie = res.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith(".portofolio.admin=")).Split(';')[0];
        }

        // Aplikasi baru (seperti container Render setelah restart), database yang sama.
        await using var restarted = new PortfolioFactory(App.ConnectionString);
        using var client = restarted.CreateClient(new() { AllowAutoRedirect = false, HandleCookies = false });
        using var req = new HttpRequestMessage(HttpMethod.Get, "/admin");
        req.Headers.Add("Cookie", cookie);

        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(req)).StatusCode);
    }

    [Fact]
    public async Task Without_admin_configuration_nobody_can_log_in()
    {
        await using var unconfigured = new PortfolioFactory(_pg.NewDatabase(), adminConfigured: false);
        using var browser = unconfigured.CreateBrowser();

        var page = await (await browser.GetAsync("/admin/login")).Content.ReadAsStringAsync();
        Assert.Contains("Login admin belum dikonfigurasi", page);

        var res = await browser.PostAsync("/admin/login", Form(
            ("Input.Username", ""), ("Input.Password", ""), ("__RequestVerificationToken", Token(page))));
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await browser.GetAsync("/admin")).StatusCode);
    }

    [Fact]
    public async Task Admin_pages_are_not_cached_or_indexed()
    {
        using var browser = App.CreateBrowser();
        var res = await browser.GetAsync("/admin/login");
        var robots = await (await browser.GetAsync("/robots.txt")).Content.ReadAsStringAsync();

        Assert.Equal("no-store", res.Headers.CacheControl?.ToString());
        Assert.Equal("noindex, nofollow", string.Join(",", res.Headers.GetValues("X-Robots-Tag")));
        Assert.Contains("<meta name=\"robots\" content=\"noindex, nofollow\" />", await res.Content.ReadAsStringAsync());
        Assert.Contains("Disallow: /admin", robots);
    }

    [Fact]
    public void Password_hash_round_trips_and_bad_hash_fails_closed()
    {
        var hash = AdminCredentials.Hash("password-yang-panjang");
        var ok = new AdminCredentials(Microsoft.Extensions.Options.Options.Create(new AdminOptions { Username = "baim", PasswordHash = hash }));
        var broken = new AdminCredentials(Microsoft.Extensions.Options.Options.Create(new AdminOptions { Username = "baim", PasswordHash = "bukan-hash" }));

        Assert.True(ok.Verify("baim", "password-yang-panjang"));
        Assert.False(ok.Verify("baim", "password-lain"));
        Assert.False(broken.Verify("baim", "bukan-hash"));
    }

    [Theory]
    [InlineData("baim12345678", false)] // password asli yang tertempel sebagai hash
    [InlineData("", false)]
    [InlineData("AAAA", false)]
    [InlineData(null, true)] // null = pakai hash asli
    public void Hash_validity_check_catches_a_pasted_password(string? value, bool expected)
    {
        var hash = value ?? AdminCredentials.Hash("password-yang-panjang");
        var creds = new AdminCredentials(Microsoft.Extensions.Options.Options.Create(new AdminOptions { Username = "baim", PasswordHash = hash }));
        Assert.Equal(expected, creds.HashLooksValid);
    }

    [Fact]
    public void User_secrets_writer_keeps_other_keys()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "secrets.json");
        try
        {
            File.WriteAllText(EnsureDir(path), """{ "Lain:Kunci": "tetap", "Admin:Username": "lama" }""");

            UserSecrets.Write(new() { ["Admin:Username"] = "baim", ["Admin:PasswordHash"] = "hash" }, path);

            var json = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(path))!;
            Assert.Equal("tetap", (string?)json["Lain:Kunci"]);
            Assert.Equal("baim", (string?)json["Admin:Username"]);
            Assert.Equal("hash", (string?)json["Admin:PasswordHash"]);
        }
        finally
        {
            Directory.Delete(Path.GetDirectoryName(path)!, recursive: true);
        }

        static string EnsureDir(string p) { Directory.CreateDirectory(Path.GetDirectoryName(p)!); return p; }
    }

    private static async Task<HttpResponseMessage> Login(HttpClient browser, string username, string password, string? returnUrl = null)
    {
        var page = await (await browser.GetAsync("/admin/login")).Content.ReadAsStringAsync();
        var fields = new List<(string, string)>
        {
            ("Input.Username", username), ("Input.Password", password), ("__RequestVerificationToken", Token(page)),
        };
        if (returnUrl is not null) fields.Add(("ReturnUrl", returnUrl));
        return await browser.PostAsync("/admin/login", Form([.. fields]));
    }

    private static FormUrlEncodedContent Form(params (string Key, string Value)[] fields) =>
        new(fields.Select(f => new KeyValuePair<string, string>(f.Key, f.Value)));

    private static string Token(string html)
    {
        var m = TokenRegex().Match(html);
        Assert.True(m.Success, "Token antiforgery tidak ditemukan.");
        return WebUtility.HtmlDecode(m.Groups[1].Value);
    }

    [GeneratedRegex("""name="__RequestVerificationToken" type="hidden" value="([^"]+)" """)]
    private static partial Regex TokenRegex();
}
