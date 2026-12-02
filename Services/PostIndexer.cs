using System.Security.Cryptography;
using System.Text;
using aznews.Helpers;
using aznews.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace aznews.Services
{
    public class IndexResult
    {
        public int PostsIndexed { get; set; }
        public int PostsSkipped { get; set; }
        public int PostsRemoved { get; set; }
        public int ChunksCreated { get; set; }
        public List<string> Errors { get; } = new();
    }

    public class PostIndexer
    {
        private readonly DataContext _db;
        private readonly EmbeddingClient _embed;
        private readonly RagOptions _opt;

        public PostIndexer(DataContext db, EmbeddingClient embed, IOptions<RagOptions> options)
        {
            _db = db;
            _embed = embed;
            _opt = options.Value;
        }

        public async Task<IndexResult> IndexAllAsync(bool force, CancellationToken ct = default)
        {
            var result = new IndexResult();

            var posts = await _db.Posts.AsNoTracking()
                .Where(p => p.IsActive == true)
                .Select(p => new { p.PostID, p.Title, p.Abstract, p.Contents })
                .ToListAsync(ct);

            var activeIds = posts.Select(p => p.PostID).ToList();
            var stale = await _db.PostChunks.Where(c => !activeIds.Contains(c.PostID)).ToListAsync(ct);
            result.PostsRemoved = stale.Select(c => c.PostID).Distinct().Count();
            _db.PostChunks.RemoveRange(stale);
            await _db.SaveChangesAsync(ct);

            foreach (var p in posts)
            {
                ct.ThrowIfCancellationRequested();
                try
                {
                    await IndexOneAsync(p.PostID, p.Title ?? string.Empty, p.Abstract, p.Contents, force, result, ct);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    result.Errors.Add($"Bài #{p.PostID}: {ex.Message}");
                    _db.ChangeTracker.Clear();
                }
            }

            PostRetriever.Invalidate();
            return result;
        }

        private async Task IndexOneAsync(
            long postId,
            string title,
            string? abstractText,
            string? contents,
            bool force,
            IndexResult result,
            CancellationToken ct)
        {
            string body = TextChunker.CleanHtml(contents);
            string text = string.Join("\n", new[] { abstractText, body }.Where(s => !string.IsNullOrWhiteSpace(s)));

            string hash = Hash(title + "\n" + text + "\n" + _opt.ChunkSize + "\n" + _opt.ChunkOverlap);
            bool upToDate = !force && await _db.PostChunks.AnyAsync(c =>
                c.PostID == postId && c.PostHash == hash && c.EmbeddingModel == _opt.EmbeddingModel, ct);

            if (upToDate)
            {
                result.PostsSkipped++;
                return;
            }

            var pieces = TextChunker.Split(text, _opt.ChunkSize, _opt.ChunkOverlap);
            var vectors = pieces.Count == 0
                ? new List<float[]>()
                : await _embed.EmbedAsync(pieces.Select(c => title + ": " + c).ToList(), ct);

            var old = await _db.PostChunks.Where(c => c.PostID == postId).ToListAsync(ct);
            _db.PostChunks.RemoveRange(old);

            for (int i = 0; i < pieces.Count; i++)
            {
                _db.PostChunks.Add(new tblPostChunk
                {
                    PostID = postId,
                    ChunkIndex = i,
                    Content = pieces[i],
                    PostHash = hash,
                    EmbeddingModel = _opt.EmbeddingModel,
                    Embedding = VectorHelper.ToBytes(vectors[i])
                });
            }

            await _db.SaveChangesAsync(ct);
            result.PostsIndexed++;
            result.ChunksCreated += pieces.Count;
        }

        private static string Hash(string s) =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(s)));
    }
}