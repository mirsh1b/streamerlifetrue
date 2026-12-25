#if DEVELOPMENT_BUILD && !UNITY_EDITOR
using System;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;

namespace StreamerLifeTrue
{
    internal static class WindowsNativeIdentity
    {
        internal static void Verify(string expectedVersion)
        {
            if(Application.platform!=RuntimePlatform.WindowsPlayer||!UnityEngine.Debug.isDebugBuild||
               Application.companyName!=WindowsGameIdentityContract.Company||Application.productName!=WindowsGameIdentityContract.Product||
               Application.version!=expectedVersion||string.IsNullOrEmpty(expectedVersion))
                throw new InvalidDataException("Actual Windows Development Player platform/company/product/version changed.");
            using(var process=Process.GetCurrentProcess())
            {
                var module=process.MainModule;
                if(module==null||!Environment.Is64BitProcess)throw new InvalidDataException("Actual native Windows x64 process module unavailable.");
                WindowsGameIdentityContract.Verify(module.FileName,Application.dataPath,expectedVersion,true);
            }
            // Report the real API value without inferring an unsupported Win32 application-ID
            // mapping or exposing actual file paths/OS profile data.
            string raw=Application.identifier;
            string escaped=raw==null?"<null>":raw.Length==0?"<empty>":
                raw.Length<=128&&Regex.IsMatch(raw,@"\A[A-Za-z0-9 ._-]+\z")?"'"+raw+"'":"<non-token>";
            if(!string.IsNullOrEmpty(raw))
                UnityEngine.Debug.Log("STL_WIN32_IDENTITY_OBSERVED: effectiveApplicationIdentifier="+escaped);
            WindowsGameIdentityContract.ValidateEffectiveStandaloneIdentifier(raw);
            UnityEngine.Debug.Log("STL_WIN32_IDENTITY_READY: effectiveApplicationIdentifier="+escaped+
                "; configuredIdentifier="+WindowsGameIdentityContract.ConfiguredIdentifier+
                "; company="+Application.companyName+"; product="+Application.productName+
                "; executable="+WindowsGameIdentityContract.Exe+"; data="+WindowsGameIdentityContract.Data+
                "; version="+Application.version);
        }
    }
}
#endif
