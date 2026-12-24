using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;

namespace StreamerLife.Launcher
{
    internal static partial class Update120Checks
    {
        static async Task PollChecks(string root)
        {
            // Actual release signal is only version tag names. Mock never supplies a token
            // or an arbitrary downloadable URL; actual manifest GET routes are checked.
            int signal=0,api=0,descriptors=0;bool changed=false,conditional=false;
            var first=Manifest(new byte[50],1);var second=Manifest(new byte[57],2);
            var launcher=Manifest(new byte[22],1,true);
            var mock=new Mock{Respond=req=>{
                if(req.RequestUri.Host=="raw.githubusercontent.com")
                {
                    signal++;if(signal>1)conditional|=req.Headers.IfNoneMatch.Any(x=>x.ToString()=="\"signal-1\"");
                    if(signal>1&&!changed)return new HttpResponseMessage(HttpStatusCode.NotModified);
                    var response=Json("{\"schemaVersion\":1,\"repo\":\""+Wire.Repo+"\",\"gameTag\":\"game-"+(changed?"second":"first")+"\",\"launcherTag\":\"launcher-one\"}");
                    response.Headers.ETag=new System.Net.Http.Headers.EntityTagHeaderValue(changed?"\"signal-2\"":"\"signal-1\"");return response;
                }
                if(req.RequestUri.Host=="api.github.com"){api++;throw new Exception("A valid signal should avoid REST.");}
                descriptors++;return Reply(Wire.Write(req.RequestUri.AbsolutePath.EndsWith(Wire.LauncherManifest)?launcher:
                    req.RequestUri.AbsolutePath.Contains("second")?second:first));
            }};
            using(var client=new ReleaseClient(mock))
            {
                var pair=await client.PollLatest(default);
                Check(pair.Game.Manifest.Version==first.Version&&pair.Launcher.Manifest.Version==launcher.Version,"real tag signal selects both exact published types");
                Check(api==0&&descriptors==2&&signal==1,"one tiny check and two real metadata requests, zero REST");
                await client.PollLatest(default);Check(signal==1&&descriptors==2,"no overlapping/redundant immediate requests");
                await Task.Delay(15150);
                pair=await client.PollLatest(default);
                Check(signal==2&&conditional&&descriptors==2&&api==0&&pair.Game.Manifest.Version==first.Version,"fifteen-second ETag 304 reuses verified metadata without REST");
                changed=true;await Task.Delay(15150);
                pair=await client.PollLatest(default);
                Check(signal==3&&descriptors==3&&pair.Game.Manifest.Version==second.Version&&api==0,"changed actual game tag fetches only new manifest");
            }
            string cache=Path.Combine(root,"shared-index.json");api=0;signal=0;descriptors=0;
            var release=new GitRelease{Tag="fallback-game",Published=first.BuiltUtc,Assets=new List<GitAsset>{
                Asset("fallback-game",Wire.Manifest,Wire.Write(first)),Asset("fallback-game",Wire.Archive,new byte[50])}};
            bool sawETag=false;
            mock.Respond=req=>{
                if(req.RequestUri.Host=="raw.githubusercontent.com"){signal++;return new HttpResponseMessage(HttpStatusCode.NotFound);}
                if(req.RequestUri.Host=="api.github.com")
                {
                    api++;
                    if(api>1)
                    {sawETag=req.Headers.IfNoneMatch.Any(x=>x.ToString()=="\"api-index\"");return new HttpResponseMessage(HttpStatusCode.NotModified);}
                    var response=Reply(Wire.Write(new[]{release}));response.Headers.ETag=new System.Net.Http.Headers.EntityTagHeaderValue("\"api-index\"");return response;
                }
                descriptors++;return Reply(Wire.Write(first));
            };
            using(var client=new ReleaseClient(mock,cache))
            {var pair=await client.PollLatest(default);Check(pair.Game.Manifest.Version==first.Version&&signal==1&&api==1,"missing signal falls back to actual REST");}
            Check(File.Exists(cache),"shared conditional cache persisted");
            await Task.Delay(15150);
            using(var client=new ReleaseClient(mock,cache))
            {var pair=await client.PollLatest(default);Check(pair.Game.Manifest.Version==first.Version&&api==2&&sawETag,"fresh process uses same ETag and 304 cached index");}
            api=0;signal=0;
            mock.Respond=req=>{
                if(req.RequestUri.Host=="raw.githubusercontent.com"){signal++;return new HttpResponseMessage(HttpStatusCode.NotFound);}
                if(req.RequestUri.Host=="api.github.com")
                {
                    api++;var response=Reply(Wire.Write(new[]{release}));response.Headers.Add("X-RateLimit-Remaining","2");
                    response.Headers.Add("X-RateLimit-Reset",DateTimeOffset.UtcNow.AddMinutes(10).ToUnixTimeSeconds().ToString());return response;
                }
                return Reply(Wire.Write(first));
            };
            using(var client=new ReleaseClient(mock))
            {
                await client.PollLatest(default);await client.PollLatest(default);
                Check(api==1&&client.ApiRetryAfterUtc>DateTime.UtcNow.AddMinutes(9),"public REST quota reserved; unchanged index reused during backoff");
            }
            Check(!PollPlan.IsNewGame(second,first)&&PollPlan.IsNewGame(first,second),"stale pointer cannot downgrade game");
            api=0;signal=0;
            mock.Respond=req=>{
                if(req.RequestUri.Host=="raw.githubusercontent.com")
                {signal++;var r=new HttpResponseMessage((HttpStatusCode)429);r.Headers.RetryAfter=new System.Net.Http.Headers.RetryConditionHeaderValue(TimeSpan.FromMinutes(2));return r;}
                api++;throw new Exception("Rate limited signal must not start another API request.");
            };
            using(var client=new ReleaseClient(mock))
            {
                try{await client.PollLatest(default);throw new Exception("Signal rate limit ignored.");}
                catch(ReleaseRequestFailure e){Check(e.RateLimited&&client.RetryAfterUtc>DateTime.UtcNow.AddSeconds(115)&&api==0,"signal's real Retry-After stops further requests");}
                try{await client.PollLatest(default);throw new Exception("Manual refresh bypassed Retry-After.");}
                catch(InvalidDataException){Check(signal==1&&api==0,"manual refresh during rate limit sends no request");}
            }
        }
    }
}
