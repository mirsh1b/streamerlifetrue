using System;
using System.IO;
using System.Linq;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;

namespace StreamerLife.Launcher
{
    // Packaging/test inspection of metadata and IL only. Do not execute a downloaded or supplied EXE.
    internal static class LauncherMetadata
    {
        public static (bool net48,bool systemDefault,bool noCertOverrides) Inspect(string executable)
        {
            using var file=File.OpenRead(executable);
            using var pe=new PEReader(file);
            var reader=pe.GetMetadataReader();
            bool target=false,setDefault=false,noOverrides=true;
            foreach(var h in reader.GetAssemblyDefinition().GetCustomAttributes())
            {
                var a=reader.GetCustomAttribute(h);
                if(a.Constructor.Kind!=HandleKind.MemberReference)continue;
                var ctor=reader.GetMemberReference((MemberReferenceHandle)a.Constructor);
                if(ctor.Parent.Kind!=HandleKind.TypeReference)continue;
                var type=reader.GetTypeReference((TypeReferenceHandle)ctor.Parent);
                if(reader.GetString(type.Namespace)!="System.Runtime.Versioning"||reader.GetString(type.Name)!="TargetFrameworkAttribute")continue;
                var blob=reader.GetBlobReader(a.Value);
                target=blob.ReadUInt16()==1&&blob.ReadSerializedString()==".NETFramework,Version=v4.8";
            }
            int setter=0;
            foreach(var h in reader.MemberReferences)
            {
                var m=reader.GetMemberReference(h);
                string name=reader.GetString(m.Name);
                if(m.Parent.Kind!=HandleKind.TypeReference)continue;
                var type=reader.GetTypeReference((TypeReferenceHandle)m.Parent);
                string ns=reader.GetString(type.Namespace),owner=reader.GetString(type.Name);
                if(ns=="System.Net"&&owner=="ServicePointManager"&&name=="set_SecurityProtocol")setter=MetadataTokens.GetToken(h);
                if((ns=="System.Net"||ns=="System.Net.Http")&&
                    (name=="set_ServerCertificateValidationCallback"||name=="set_ServerCertificateCustomValidationCallback"||name=="set_CertificatePolicy"))
                    noOverrides=false;
            }
            if(setter!=0)
            foreach(var h in reader.MethodDefinitions)
            {
                var m=reader.GetMethodDefinition(h);
                if(m.RelativeVirtualAddress==0||reader.GetString(m.Name)!="Main")continue;
                var il=pe.GetMethodBody(m.RelativeVirtualAddress).GetILBytes();
                // ldc.i4.0 (SystemDefault), call followed by the exact metadata token of the framework setter.
                for(int i=0;il!=null&&i+6<=il.Length;i++)
                    if(il[i]==0x16&&il[i+1]==0x28&&BitConverter.ToInt32(il,i+2)==setter)setDefault=true;
            }
            return(target,setDefault,noOverrides);
        }
    }
}
