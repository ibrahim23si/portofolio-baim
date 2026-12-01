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

    private static void SetCaching(HttpResponse res, EntityTagHeaderValue etag)
    {
        res.Headers.CacheControl = "public, max-age=31536000, immutable";
        res.Headers.ETag = etag.ToString();
    }
}
