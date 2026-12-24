using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Runtime.Serialization;
using System.Threading;
using System.Threading.Tasks;

namespace StreamerLife.Launcher
{
    internal sealed partial class ReleaseClient
    {
        static readonly Uri SignalAddress=new Uri("https://raw.githubusercontent.com/"+Wire.Repo+"/main/Launcher/release-signal.json");
        readonly string indexCachePath;
        string indexETag,signalETag;
        byte[] indexBody;
        List<GitRelease> indexReleases,foundIndex;
        AvailableBuild foundGame,foundLauncher;
        bool checkedGame,checkedLauncher,indexConfirmed,signalAvailable,signalNeedsRefresh;
        DateTime apiPaceUtc,apiHardUtc,nextPeriodicApi,nextSignalUtc;
        public DateTime ApiRetryAfterUtc=>apiHardUtc;
        ReleaseSignal previousSignal;
        string directGameTag,directLauncherTag;
        AvailableBuild directGame,directLauncher;

#pragma warning disable CS0649 // Serialized public release metadata.
        [DataContract] sealed class ReleaseSignal
        {
            [DataMember(Name="schemaVersion")]public int Schema;
            [DataMember(Name="repo")]public string Repo;
            [DataMember(Name="gameTag")]public string Game;
            [DataMember(Name="launcherTag")]public string Launcher;
            public bool Valid=>Schema==1&&Repo==Wire.Repo&&(Game==null||Wire.TagSafe(Game))&&(Launcher==null||Wire.TagSafe(Launcher));
            public bool Matches(ReleaseSignal other)=>other!=null&&Game==other.Game&&Launcher==other.Launcher;
        }
        [DataContract] sealed class IndexCache
        {
            [DataMember]public int Schema;
            [DataMember]public string Repo,ETag,Sha256,HardUtc,ApiHardUtc,PaceUtc;
            [DataMember]public byte[] Body;
        }
#pragma warning restore CS0649
        static string SanitizeTag(string value)
        {
            if(value==null||value=="*"||value.Length>256||value.Any(char.IsControl)||!EntityTagHeaderValue.TryParse(value,out _))return null;
            return value;
        }
        static bool NoLink(string path)=>!File.Exists(path)&&!Directory.Exists(path)||(File.GetAttributes(path)&FileAttributes.ReparsePoint)==0;
        static DateTime ParseUtc(string value)
            =>DateTime.TryParse(value,CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind,out var t)?t.ToUniversalTime():DateTime.MinValue;
        void LoadIndexCache()
        {
            if(indexCachePath==null)return;
            try
            {
                if(!NoLink(Path.GetDirectoryName(indexCachePath))||!NoLink(indexCachePath)||!File.Exists(indexCachePath)||
                    new FileInfo(indexCachePath).Length>12*1024*1024)return;
                var m=Wire.Read<IndexCache>(File.ReadAllBytes(indexCachePath));
                if(m==null||m.Schema!=1||m.Repo!=Wire.Repo)return;
                DateTime now=DateTime.UtcNow;RetryAfterUtc=ParseUtc(m.HardUtc);apiHardUtc=ParseUtc(m.ApiHardUtc);apiPaceUtc=ParseUtc(m.PaceUtc);
                if(RetryAfterUtc<now)RetryAfterUtc=DateTime.MinValue;
                if(apiHardUtc<now)apiHardUtc=DateTime.MinValue;
                if(apiPaceUtc<now)apiPaceUtc=DateTime.MinValue;
                if(m.Body==null||m.Body.Length>3*1024*1024||SanitizeTag(m.ETag)==null)return;
                using(var stream=new MemoryStream(m.Body,false))
                    if(ArchiveInstall.Hash(stream)!=m.Sha256)return;
                var releases=Wire.Read<List<GitRelease>>(m.Body);if(releases==null)return;
                indexBody=m.Body;indexETag=m.ETag;indexReleases=releases;
            }
            catch(Exception e) when(e is IOException||e is UnauthorizedAccessException||e is SerializationException||
                e is ArgumentException||e is FormatException||e is InvalidDataException){}
        }
        void SaveIndexCache()
        {
            if(indexCachePath==null)return;
            string temp=null;
            try
            {
                string folder=Path.GetDirectoryName(indexCachePath);
                if(!NoLink(folder)||!NoLink(indexCachePath))return;
                Directory.CreateDirectory(folder);
                var m=new IndexCache{Schema=1,Repo=Wire.Repo,ETag=indexETag,Body=indexBody,HardUtc=RetryAfterUtc.ToString("O"),ApiHardUtc=apiHardUtc.ToString("O"),PaceUtc=apiPaceUtc.ToString("O")};
                if(indexBody!=null)using(var stream=new MemoryStream(indexBody,false))m.Sha256=ArchiveInstall.Hash(stream);
                temp=Path.Combine(folder,".index-"+Guid.NewGuid().ToString("N"));
                using(var file=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                {var data=Wire.Write(m);file.Write(data,0,data.Length);file.Flush(true);}
                if(File.Exists(indexCachePath))File.Replace(temp,indexCachePath,null,true);else File.Move(temp,indexCachePath);
            }
            catch(Exception e) when(e is IOException||e is UnauthorizedAccessException||e is ArgumentException){}
            finally{try{if(temp!=null&&File.Exists(temp))File.Delete(temp);}catch(IOException){}catch(UnauthorizedAccessException){}}
        }
        static bool HeaderLong(HttpResponseMessage response,string name,out long value)
        {value=0;return response.Headers.TryGetValues(name,out var values)&&long.TryParse(values.FirstOrDefault(),NumberStyles.Integer,CultureInfo.InvariantCulture,out value);}
        void TrackApiBudget(HttpResponseMessage response)
        {
            var now=DateTime.UtcNow;apiPaceUtc=now.AddSeconds(PollPlan.CadenceSeconds);
            if(HeaderLong(response,"X-RateLimit-Remaining",out long remaining)&&remaining>=0&&
               HeaderLong(response,"X-RateLimit-Reset",out long reset)&&reset>0&&reset<4102444800L)
            {
                DateTime until=DateTimeOffset.FromUnixTimeSeconds(reset).UtcDateTime.AddSeconds(2);
                // 304 unauthenticated can still consume GitHub's shared IP quota. Save two for
                // other callers and spread the rest over this window rather than exhausting it.
                if(until>now)
                {
                    if(remaining<=2){if(until>apiHardUtc)apiHardUtc=until;apiPaceUtc=until;}
                    else apiPaceUtc=now.AddSeconds(Math.Max(PollPlan.CadenceSeconds,(until-now).TotalSeconds/(remaining-2)));
                }
            }
            if(HeaderLong(response,"X-Poll-Interval",out long seconds)&&seconds>0&&seconds<86400)
            {
                var min=now.AddSeconds(seconds);if(min>apiPaceUtc)apiPaceUtc=min;
                if(min>apiHardUtc)apiHardUtc=min;
            }
        }
        async Task CheckSignal(CancellationToken token)
        {
            var now=DateTime.UtcNow;
            if(now>=nextSignalUtc&&now>=RetryAfterUtc)
            {
                try{await PollSignal(token).ConfigureAwait(false);}
                catch(ReleaseRequestFailure e) when(e.Code==404)
                {signalAvailable=false;nextSignalUtc=DateTime.UtcNow.AddMinutes(2);}
                catch(Exception e) when(!token.IsCancellationRequested&&!(e is ReleaseRequestFailure failure&&failure.RateLimited)&&
                    (e is HttpRequestException||e is InvalidDataException||e is IOException||e is SerializationException||e is OperationCanceledException))
                {signalAvailable=false;nextSignalUtc=DateTime.UtcNow.AddSeconds(30);}
            }
        }
        public async Task<List<GitRelease>> PollReleases(CancellationToken token)
        {
            await CheckSignal(token).ConfigureAwait(false);
            var now=DateTime.UtcNow;
            // A changed public signal may request a budgeted API revalidation when allowed. Unchanged
            // signal/CDN or missing signal use the shared budgeted periodic revalidation.
            bool wants=!indexConfirmed||signalNeedsRefresh||now>=nextPeriodicApi;
            bool allowed=now>=RetryAfterUtc&&now>=apiHardUtc&&now>=apiPaceUtc;
            if(wants&&allowed)
            {
                var releases=await ListReleases(token).ConfigureAwait(false);
                signalNeedsRefresh=false;return releases;
            }
            if(indexReleases!=null&&indexConfirmed)return indexReleases;
            if(now<RetryAfterUtc||now<apiHardUtc||now<apiPaceUtc)throw Wire.Bad("GitHub ограничивает частоту проверок. Повторим автоматически.");
            return await ListReleases(token).ConfigureAwait(false);
        }
        // A public repo-owned lightweight signal avoids REST quota entirely during normal 15 s
        // checks. Tags only, never URLs or executable data. Revalidate each changed manifest from
        // its exact published GitHub release path. Legacy/absent signals fall back to REST.
        public async Task<ReleasePair> PollLatest(CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            if(DateTime.UtcNow<RetryAfterUtc)throw Wire.Bad("GitHub ограничивает частоту проверок. Повторим автоматически.");
            await CheckSignal(token).ConfigureAwait(false);
            if(signalAvailable&&previousSignal!=null)
            {
                try
                {
                    if(directLauncherTag!=previousSignal.Launcher)
                    {directLauncher=await DirectBuild(previousSignal.Launcher,true,token).ConfigureAwait(false);directLauncherTag=previousSignal.Launcher;}
                    if(directGameTag!=previousSignal.Game)
                    {directGame=await DirectBuild(previousSignal.Game,false,token).ConfigureAwait(false);directGameTag=previousSignal.Game;}
                    return new ReleasePair{Game=directGame,Launcher=directLauncher};
                }
                catch(Exception e) when(!token.IsCancellationRequested&&!(e is ReleaseRequestFailure failure&&failure.RateLimited)&&
                    (e is HttpRequestException||e is InvalidDataException||e is IOException||e is SerializationException||e is OperationCanceledException))
                {signalAvailable=false;nextSignalUtc=DateTime.UtcNow.AddSeconds(15);}
            }
            var releases=await PollReleases(token).ConfigureAwait(false);
            // Game and launcher are distinct stable products. One transient or invalid
            // descriptor must not conceal a separately verified available other product.
            AvailableBuild game=null,launcher=null;Exception unavailable=null;string notice=null;
            try{game=await Find(releases,false,token).ConfigureAwait(false);}
            catch(Exception error) when(IndependentLookupFailure(error,token))
            {unavailable=error;notice="Не удалось проверить выпуск игры.";}
            token.ThrowIfCancellationRequested();
            try{launcher=await Find(releases,true,token).ConfigureAwait(false);}
            catch(Exception error) when(IndependentLookupFailure(error,token))
            {unavailable=unavailable??error;notice=notice==null?"Не удалось проверить выпуск лаунчера.":"Не удалось проверить выпуски.";}
            if(game==null&&launcher==null&&unavailable!=null)throw unavailable;
            return new ReleasePair{Launcher=launcher,Game=game,DiscoveryNotice=notice};
        }
        static bool IndependentLookupFailure(Exception e,CancellationToken token)
            =>!token.IsCancellationRequested&&!(e is ReleaseRequestFailure rate&&rate.RateLimited)&&
                (e is HttpRequestException||e is InvalidDataException||e is IOException||e is SerializationException||e is OperationCanceledException);
        internal static Uri TaggedAsset(string tag,string name)
            =>Wire.AssetUri(tag,name,"https://github.com/"+Wire.Repo+"/releases/download/"+tag+"/"+name);
        async Task<AvailableBuild> DirectBuild(string tag,bool launcher,CancellationToken token)
        {
            if(tag==null)return null;
            var manifest=Wire.Read<ReleaseManifest>(await Small(TaggedAsset(tag,launcher?Wire.LauncherManifest:Wire.Manifest),true,32768,token).ConfigureAwait(false));
            if(manifest==null)throw Wire.Bad("Опубликованное описание сборки отсутствует.");
            manifest.Validate(launcher);
            return new AvailableBuild{Manifest=manifest,ArchiveUri=TaggedAsset(tag,launcher?Wire.LauncherArchive:Wire.Archive),SignalTag=tag};
        }
        async Task PollSignal(CancellationToken token)
        {
            using(var response=await Open(SignalAddress,false,token,signalETag,signalETag!=null).ConfigureAwait(false))
            {
                var now=DateTime.UtcNow;nextSignalUtc=now.AddSeconds(PollPlan.CadenceSeconds);
                if(HeaderLong(response,"X-Poll-Interval",out long interval)&&interval>PollPlan.CadenceSeconds&&interval<86400)
                    nextSignalUtc=now.AddSeconds(interval);
                if(response.StatusCode==HttpStatusCode.NotModified){signalAvailable=previousSignal!=null;return;}
                using(var input=await response.Content.ReadAsStreamAsync().ConfigureAwait(false))
                using(var output=new MemoryStream())
                {
                    if(response.Content.Headers.ContentLength>16384)throw Wire.Bad("Сигнал выпусков некорректен.");
                    await Copy(input,output,16384,null,token).ConfigureAwait(false);
                    var current=Wire.Read<ReleaseSignal>(output.ToArray());
                    if(current==null||!current.Valid)throw Wire.Bad("Сигнал выпусков не относится к игре.");
                    if(!current.Matches(previousSignal))signalNeedsRefresh=true;
                    previousSignal=current;signalAvailable=true;
                    signalETag=SanitizeTag(response.Headers.ETag?.ToString());
                }
            }
        }
    }
}
