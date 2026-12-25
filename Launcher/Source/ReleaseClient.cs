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
    // Safe public reasons only: never echo a response body, request URL, proxy address, username
    // or exception message from Windows. Useful on machines where a generic offline label hid
    // the difference between a missing game build and a local HTTPS connection problem.
    internal sealed class ReleaseRequestFailure : HttpRequestException
    {
        public readonly int Code;
        public readonly bool RateLimited,Asset;
        public ReleaseRequestFailure(int code,bool rateLimited,bool asset)
            :base("Release HTTP "+code){Code=code;RateLimited=rateLimited;Asset=asset;}
        public static string Describe(Exception error)
        {
            for(Exception e=error;e!=null;e=e.InnerException)
            {
                if(e is ReleaseRequestFailure f)
                {
                    if(f.RateLimited)return "Лимит GitHub (HTTP "+f.Code+"). Проверим позже.";
                    if(f.Code==407)return "Прокси требует входа (HTTP 407).";
                    if(f.Code==401||f.Code==403)return "GitHub отказал в доступе (HTTP "+f.Code+").";
                    if(f.Code==404)return (f.Asset?"Файл выпуска":"Репозиторий")+" не найден (HTTP 404).";
                    if(f.Code>=500)return "Сбой сервера GitHub (HTTP "+f.Code+").";
                    return "GitHub вернул ошибку HTTP "+f.Code+".";
                }
                if(e is System.Security.Authentication.AuthenticationException)
                    return "Windows отклонила защищённое соединение с GitHub.";
                if(e is WebException w)
                    switch(w.Status)
                    {
                        case WebExceptionStatus.NameResolutionFailure:return "DNS не нашёл адрес GitHub.";
                        case WebExceptionStatus.ProxyNameResolutionFailure:return "DNS не нашёл системный прокси.";
                        case WebExceptionStatus.Timeout:return "GitHub не ответил вовремя.";
                        case WebExceptionStatus.TrustFailure:return "Windows не приняла сертификат GitHub.";
                        case WebExceptionStatus.SecureChannelFailure:return "Не удалось установить TLS-соединение с GitHub.";
                        case WebExceptionStatus.ConnectFailure:return "Соединение с GitHub не установлено.";
                        case WebExceptionStatus.ConnectionClosed:return "Соединение с GitHub было прервано.";
                    }
                if(e is System.Net.Sockets.SocketException sock)
                    switch(sock.SocketErrorCode)
                    {
                        case System.Net.Sockets.SocketError.HostNotFound:
                        case System.Net.Sockets.SocketError.TryAgain:return "DNS не нашёл адрес GitHub.";
                        case System.Net.Sockets.SocketError.TimedOut:return "GitHub не ответил вовремя.";
                        case System.Net.Sockets.SocketError.NetworkUnreachable:
                        case System.Net.Sockets.SocketError.HostUnreachable:return "Нет сетевого маршрута до GitHub.";
                    }
            }
            return "GitHub недоступен. Повторим проверку автоматически.";
        }
    }

    internal sealed partial class ReleaseClient : IDisposable
    {
        static readonly Uri Releases = new Uri("https://api.github.com/repos/" + Wire.Repo + "/releases?per_page=20");
        readonly HttpClient http;
        public DateTime RetryAfterUtc { get; private set; }
        internal int SignalRequests { get; private set; }
        internal int RestRequests { get; private set; }
        internal int AssetRequests { get; private set; }
        public ReleaseClient(HttpMessageHandler handler=null,string cachePath=null)
        {
            indexCachePath=cachePath;
            http = new HttpClient(handler ?? new HttpClientHandler
            {
                AllowAutoRedirect = false,
                UseCookies = false,
                AutomaticDecompression = DecompressionMethods.None
            });
            http.DefaultRequestHeaders.UserAgent.ParseAdd("StreamerLife-Launcher/"+System.Reflection.Assembly.GetExecutingAssembly().GetName().Version.ToString(3));
            http.Timeout=Timeout.InfiniteTimeSpan;
            LoadIndexCache();
        }
        static bool CdnRoute(Uri uri)
        {
            if (uri == null || !uri.IsAbsoluteUri || uri.Scheme != "https" || !uri.IsDefaultPort ||
                uri.UserInfo.Length != 0 || uri.Fragment.Length != 0) return false;
            return (uri.Host == "release-assets.githubusercontent.com" || uri.Host == "objects.githubusercontent.com") &&
                uri.AbsolutePath.StartsWith("/github-production-release-asset", StringComparison.Ordinal);
        }
        async Task<HttpResponseMessage> Open(Uri pinnedSource,bool file,CancellationToken token,string etag=null,bool allowNotModified=false)
        {
            // Apply Retry-After at the actual request boundary too: a caller cannot bypass
            // it by retrying Update or direct metadata instead of entering PollLatest.
            var now=DateTime.UtcNow;
            if(now<RetryAfterUtc||(pinnedSource.Host=="api.github.com"&&now<apiHardUtc))
                throw new ReleaseRequestFailure(429,true,file);
            Uri current = pinnedSource;
            for (int i = 0; i < 4; ++i)
            {
                HttpResponseMessage response;
                using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(token))
                {
                    timeout.CancelAfter(TimeSpan.FromSeconds(15));
                    using (var request=new HttpRequestMessage(HttpMethod.Get,current))
                    {
                        if(current.Host=="api.github.com")request.Headers.Accept.ParseAdd("application/vnd.github+json");
                        if(etag!=null&&i==0){request.Headers.IfNoneMatch.ParseAdd(etag);request.Headers.CacheControl=new System.Net.Http.Headers.CacheControlHeaderValue{NoCache=true};}
                        if(current.Host=="api.github.com")RestRequests++;
                        else if(current.Host=="raw.githubusercontent.com")SignalRequests++;
                        else AssetRequests++;
                        response=await http.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,timeout.Token).ConfigureAwait(false);
                    }
                }
                int code=(int)response.StatusCode;
                if(current.Host=="api.github.com")TrackApiBudget(response);
                if(code==304&&allowNotModified)return response;
                if (code >= 300 && code < 400)
                {
                    var redirect = response.Headers.Location; response.Dispose();
                    if (!file || !CdnRoute(redirect)) throw Wire.Bad("GitHub вернул неподтверждённый адрес файла.");
                    current = redirect; continue;
                }
                if (!response.IsSuccessStatusCode)
                {
                    bool exhausted=response.Headers.TryGetValues("X-RateLimit-Remaining",out var remaining)&&remaining.Contains("0");
                    bool rate=code==429||(code==403&&(exhausted||response.Headers.RetryAfter!=null));
                    if (rate)
                    {
                        var retry = response.Headers.RetryAfter;
                        var hint = retry?.Date?.UtcDateTime ?? DateTime.UtcNow.Add(retry?.Delta ?? TimeSpan.FromMinutes(3));
                        if(exhausted&&response.Headers.TryGetValues("X-RateLimit-Reset",out var values)&&
                            long.TryParse(values.FirstOrDefault(),out var seconds)&&seconds>0&&seconds<4102444800L)
                        {var reset=DateTimeOffset.FromUnixTimeSeconds(seconds).UtcDateTime.AddSeconds(3);if(reset>hint)hint=reset;}
                        if(current.Host=="api.github.com"){if(hint>apiHardUtc)apiHardUtc=hint;}
                        else if(hint>RetryAfterUtc)RetryAfterUtc=hint;
                        SaveIndexCache();
                    }
                    if(code==403&&current.Host=="api.github.com"&&!rate)
                    {var slow=DateTime.UtcNow.AddMinutes(1);if(slow>apiHardUtc)apiHardUtc=slow;SaveIndexCache();}
                    response.Dispose();
                    throw new ReleaseRequestFailure(code,rate,file);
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
            using(var response=await Open(Releases,false,token,indexETag,indexETag!=null).ConfigureAwait(false))
            {
                if(response.StatusCode==HttpStatusCode.NotModified)
                {
                    if(indexReleases==null)throw Wire.Bad("GitHub вернул пустой кэш выпусков.");
                }
                else
                {
                    using(var input=await response.Content.ReadAsStreamAsync().ConfigureAwait(false))
                    using(var output=new MemoryStream())
                    {
                        if(response.Content.Headers.ContentLength>3*1024*1024)throw Wire.Bad("Список выпусков слишком велик.");
                        await Copy(input,output,3*1024*1024,null,token).ConfigureAwait(false);
                        var body=output.ToArray();var parsed=Wire.Read<List<GitRelease>>(body);
                        if(parsed==null)throw Wire.Bad("Не удалось прочитать список выпусков.");
                        indexReleases=parsed;indexBody=body;
                        indexETag=SanitizeTag(response.Headers.ETag?.ToString());
                        foundIndex=null;
                    }
                }
                indexConfirmed=true;nextPeriodicApi=DateTime.UtcNow.AddSeconds(signalAvailable?120:PollPlan.CadenceSeconds);
                SaveIndexCache();return indexReleases;
            }
        }
        public async Task<AvailableBuild> Latest(CancellationToken token) => await Find(await ListReleases(token).ConfigureAwait(false),false,token).ConfigureAwait(false);
        public async Task<AvailableBuild> Find(List<GitRelease> releases, bool launcher, CancellationToken token)
        {
            if(!ReferenceEquals(foundIndex,releases)){foundIndex=releases;foundGame=foundLauncher=null;checkedGame=checkedLauncher=false;}
            if(launcher?checkedLauncher:checkedGame)return launcher?foundLauncher:foundGame;
            var archiveName=launcher?Wire.LauncherArchive:Wire.Archive;
            var manifestName=launcher?Wire.LauncherManifest:Wire.Manifest;
            bool awaitingDescriptor=false;
            foreach (var release in releases.Where(r => r != null && !r.Draft && !r.Prerelease && r.Assets != null)
                .OrderByDescending(r => r.Published, StringComparer.Ordinal))
            {
                var bundle = release.Assets.FirstOrDefault(x => x != null && x.Name == archiveName);
                var metadata = release.Assets.FirstOrDefault(x => x != null && x.Name == manifestName);
                if (bundle == null || metadata == null) continue;
                var uri = Wire.AssetUri(release.Tag, archiveName, bundle.Url);
                var descriptor = Wire.AssetUri(release.Tag,manifestName,metadata.Url);
                byte[] bytes;
                try{bytes=await Small(descriptor,true,32768,token).ConfigureAwait(false);}
                catch(ReleaseRequestFailure e) when(e.Code==404){awaitingDescriptor=true;continue;}
                VerifyAsset(metadata,bytes);
                var manifest = Wire.Read<ReleaseManifest>(bytes);
                if (manifest == null) throw Wire.Bad("Описание выпуска пустое.");
                manifest.Validate(launcher);
                if (manifest.Size != bundle.Size || (!string.IsNullOrEmpty(bundle.Digest) &&
                    !string.Equals(bundle.Digest, "sha256:" + manifest.Sha256, StringComparison.OrdinalIgnoreCase)))
                    throw Wire.Bad("Сведения GitHub и описание сборки не совпадают.");
                var available=new AvailableBuild{Manifest=manifest,ArchiveUri=uri,Release=release};
                if(launcher){foundLauncher=available;checkedLauncher=!awaitingDescriptor;}else{foundGame=available;checkedGame=!awaitingDescriptor;}
                return available;
            }
            if(launcher)checkedLauncher=!awaitingDescriptor;else checkedGame=!awaitingDescriptor;
            return null;
        }
        public Task Download(AvailableBuild build,string path,IProgress<int> progress,CancellationToken token)
            => DownloadFile(build.ArchiveUri,build.Manifest.Size,path,progress,token);

        async Task DownloadFile(Uri uri,long size,string path,IProgress<int> progress,CancellationToken token)
        {
            using (var response = await Open(uri,true,token).ConfigureAwait(false))
            using (var input = await response.Content.ReadAsStreamAsync().ConfigureAwait(false))
            using (var output = new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None,81920,true))
            {
                if (response.Content.Headers.ContentLength.HasValue && response.Content.Headers.ContentLength.Value != size)
                    throw Wire.Bad("Размер файла выпуска изменился.");
                var bytes = await Copy(input,output,size,
                    n => progress?.Report((int)(100L*n/size)),token).ConfigureAwait(false);
                if (bytes != size) throw Wire.Bad("Файл загрузился не полностью.");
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
