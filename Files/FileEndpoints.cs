using Microsoft.EntityFrameworkCore;
using Microsoft.Net.Http.Headers;
using Portofolio.Data;

namespace Portofolio.Files;

/// <summary><c>GET /files/{id}</c>: menyajikan file upload dari database.</summary>
public static class FileEndpoints
{
    public static IEndpointRouteBuilder MapFiles(this IEndpointRouteBuilder app)
    {
        app.MapGet("/files/{id:guid}", async (Guid id, HttpContext http, PortfolioDb db, CancellationToken ct) =>
        {
            // Isi file tidak pernah berubah untuk id yang sama (mengganti file = id baru), jadi ETag cukup dari id.
            var etag = new EntityTagHeaderValue($"\"{id:N}\"");
            var res = http.Response;
            res.Headers.XContentTypeOptions = "nosniff";

            if (http.Request.Headers.IfNoneMatch.ToString() == etag.Tag.ToString()
                && await db.Files.AnyAsync(f => f.Id == id, ct))
            {
                SetCaching(res, etag);
                return Results.StatusCode(StatusCodes.Status304NotModified);
            }

            var file = await db.Files.AsNoTracking()
                .Where(f => f.Id == id)
                .Select(f => new { f.FileName, f.ContentType, f.Content })
                .SingleOrDefaultAsync(ct);
            if (file is null)
            {
                return Results.NotFound();
            }

            SetCaching(res, etag);
            res.Headers.ContentDisposition = new ContentDispositionHeaderValue("inline")
            {
                FileNameStar = file.FileName,
            }.ToString();
            return Results.Bytes(file.Content, file.ContentType);
        });
        return app;
    }

    /// <summary>
    /// Tolak request yang body-nya melebihi batas sebelum dibaca, dengan pesan yang jelas (413). Tanpa ini,
    /// form upload yang terlalu besar gagal saat pemeriksaan antiforgery membaca form dan hanya menghasilkan 400 kosong.
    /// </summary>
    public static IApplicationBuilder UseUploadLimit(this IApplicationBuilder app) =>
        app.Use(async (ctx, next) =>
        {
            if (ctx.Request.ContentLength > FileStore.MaxRequestBytes)
            {
                ctx.Response.StatusCode = StatusCodes.Status413PayloadTooLarge;
                ctx.Response.ContentType = "text/html; charset=utf-8";
                ctx.Response.Headers.Connection = "close";
                await ctx.Response.WriteAsync(
                    "<!DOCTYPE html><html lang=\"id\"><meta charset=\"utf-8\"><title>File terlalu besar</title>" +
                    "<body style=\"font-family:system-ui;background:#0b0d10;color:#e8eaed;padding:3rem\">" +
                    "<h1>File terlalu besar</h1>" +
                    $"<p>Ukuran kiriman maksimal {FileStore.MaxRequestBytes / 1024 / 1024} MB. " +
                    $"Gunakan {FileStore.Describe(FileKind.Image)}, atau {FileStore.Describe(FileKind.Pdf)}.</p>" +
                    "<p><a style=\"color:#e5484d\" href=\"javascript:history.back()\">← Kembali ke form</a></p></body></html>");
                return;
            }
            await next();
        });

    private static void SetCaching(HttpResponse res, EntityTagHeaderValue etag)
    {
        res.Headers.CacheControl = "public, max-age=31536000, immutable";
        res.Headers.ETag = etag.ToString();
    }
}
