using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace StreamerLife.Launcher
{
    internal sealed class ReleaseClient : IDisposable
    {
        static readonly Uri Releases = new Uri("https://api.github.com/repos/" + Wire.Repo + "/releases?per_page=20");
        readonly HttpClient http;
        public DateTime RetryAfterUtc { get; private set; }
        public ReleaseClient(HttpMessageHandler handler = null)
        {
            http = new HttpClient(handler ?? new HttpClientHandler
            {
                AllowAutoRedirect = false,
                UseCookies = false,
                AutomaticDecompression = DecompressionMethods.None
            });
            http.DefaultRequestHeaders.UserAgent.ParseAdd("StreamerLifeTrue-Launcher/"+System.Reflection.Assembly.GetExecutingAssembly().GetName().Version.ToString(3));
            http.Timeout = Timeout.InfiniteTimeSpan; // Timeouts cover both response headers and each read below.
        }
        static bool CdnRoute(Uri uri)
        {
            if (uri == null || !uri.IsAbsoluteUri || uri.Scheme != "https" || !uri.IsDefaultPort ||
                uri.UserInfo.Length != 0 || uri.Fragment.Length != 0) return false;
            return (uri.Host == "release-assets.githubusercontent.com" || uri.Host == "objects.githubusercontent.com") &&
                uri.AbsolutePath.StartsWith("/github-production-release-asset", StringComparison.Ordinal);
        }
        async Task<HttpResponseMessage> Open(Uri pinnedSource, bool file, CancellationToken token)
        {
            Uri current = pinnedSource;
            for (int i = 0; i < 4; ++i)
            {
                HttpResponseMessage response;
                using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(token))
                {
                    timeout.CancelAfter(TimeSpan.FromSeconds(15));
                    response = await http.GetAsync(current, HttpCompletionOption.ResponseHeadersRead, timeout.Token).ConfigureAwait(false);
                }
                int code = (int)response.StatusCode;
                if (code >= 300 && code < 400)
                {
                    var redirect = response.Headers.Location; response.Dispose();
                    if (!file || !CdnRoute(redirect)) throw Wire.Bad("GitHub вернул неподтверждённый адрес файла.");
                    current = redirect; continue;
                }
                if (!response.IsSuccessStatusCode)
                {
                    if (code == 403 || code == 429)
                    {
                        var retry = response.Headers.RetryAfter;
                        var hint = retry?.Date?.UtcDateTime ?? DateTime.UtcNow.Add(retry?.Delta ?? TimeSpan.FromMinutes(3));
                        if (response.Headers.TryGetValues("X-RateLimit-Reset",out var values) &&
                            long.TryParse(values.FirstOrDefault(),out var seconds) && seconds>0 && seconds<4102444800L)
                            hint=DateTimeOffset.FromUnixTimeSeconds(seconds).UtcDateTime.AddSeconds(3);
                        RetryAfterUtc = hint;
                    }
                    response.Dispose();
                    if (code == 403 || code == 429) throw Wire.Bad("GitHub временно ограничил проверки. Попробуйте позже.");
                    throw new HttpRequestException("GitHub: HTTP " + code);
                }
                return response;
            }
            throw Wire.Bad("Слишком много перенаправлений.");
        }
        async Task<byte[]> Small(Uri url, bool asset, int max, CancellationToken token)
        {
            using (var response = await Open(url, asset, token).ConfigureAwait(false))
            using (var input = await response.Content.ReadAsStreamAsync().ConfigureAwait(false))
            using (var output = new MemoryStream())
            {
                if (response.Content.Headers.ContentLength > max) throw Wire.Bad("Ответ превышает ожидаемый размер.");
                await Copy(input, output, max, null, token).ConfigureAwait(false);
                return output.ToArray();
            }
        }
        public async Task<List<GitRelease>> ListReleases(CancellationToken token)
        {
            var releases = Wire.Read<List<GitRelease>>(await Small(Releases,false,3 * 1024 * 1024,token).ConfigureAwait(false));
            if (releases == null) throw Wire.Bad("Не удалось прочитать список выпусков.");
            return releases;
        }
        public async Task<AvailableBuild> Latest(CancellationToken token) => await Find(await ListReleases(token).ConfigureAwait(false),false,token).ConfigureAwait(false);
        public async Task<AvailableBuild> Find(List<GitRelease> releases, bool launcher, CancellationToken token)
        {
            var archiveName=launcher?Wire.LauncherArchive:Wire.Archive;
            var manifestName=launcher?Wire.LauncherManifest:Wire.Manifest;
            foreach (var release in releases.Where(r => r != null && !r.Draft && !r.Prerelease && r.Assets != null)
                .OrderByDescending(r => r.Published, StringComparer.Ordinal))
            {
                var bundle = release.Assets.FirstOrDefault(x => x != null && x.Name == archiveName);
                var metadata = release.Assets.FirstOrDefault(x => x != null && x.Name == manifestName);
                if (bundle == null || metadata == null) continue;
                var uri = Wire.AssetUri(release.Tag, archiveName, bundle.Url);
                var descriptor = Wire.AssetUri(release.Tag,manifestName,metadata.Url);
                var manifest = Wire.Read<ReleaseManifest>(await Small(descriptor,true,32768,token).ConfigureAwait(false));
                if (manifest == null) throw Wire.Bad("Описание выпуска пустое.");
                manifest.Validate(launcher);
                if (manifest.Size != bundle.Size || (!string.IsNullOrEmpty(bundle.Digest) &&
                    !string.Equals(bundle.Digest, "sha256:" + manifest.Sha256, StringComparison.OrdinalIgnoreCase)))
                    throw Wire.Bad("Сведения GitHub и описание сборки не совпадают.");
                return new AvailableBuild { Manifest = manifest, ArchiveUri = uri };
            }
            return null;
        }
        public async Task Download(AvailableBuild build, string path, IProgress<int> progress, CancellationToken token)
        {
            using (var response = await Open(build.ArchiveUri,true,token).ConfigureAwait(false))
            using (var input = await response.Content.ReadAsStreamAsync().ConfigureAwait(false))
            using (var output = new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None,81920,true))
            {
                if (response.Content.Headers.ContentLength.HasValue && response.Content.Headers.ContentLength.Value != build.Manifest.Size)
                    throw Wire.Bad("Размер файла выпуска изменился.");
                var bytes = await Copy(input,output,build.Manifest.Size,
                    n => progress?.Report((int)(100L*n/build.Manifest.Size)),token).ConfigureAwait(false);
                if (bytes != build.Manifest.Size) throw Wire.Bad("Файл загрузился не полностью.");
                output.Flush(true);
            }
        }
        static async Task<long> Copy(Stream input, Stream output, long max, Action<long> update, CancellationToken token)
        {
            long total = 0; int lastPercent = -1; byte[] buffer = new byte[81920];
            using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(token))
            {
                while (true)
                {
                    timeout.CancelAfter(TimeSpan.FromSeconds(22));
                    int count = await input.ReadAsync(buffer,0,buffer.Length,timeout.Token).ConfigureAwait(false);
                    if (count == 0) break;
                    total += count;
                    if (total > max) throw Wire.Bad("Файл превышает ожидаемый размер.");
                    await output.WriteAsync(buffer,0,count,token).ConfigureAwait(false);
                    int percent = (int)(100L*total/max);
                    if (percent != lastPercent) { update?.Invoke(total); lastPercent = percent; }
                }
            }
            return total;
        }
        public void Dispose() => http.Dispose();
    }
}
