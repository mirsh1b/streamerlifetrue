using System;
using System.IO;
namespace StreamerLifeTrue
{
    // The portable launcher's Game/ is a verified, replaceable tree. Personal data must
    // never be written to it. A normal standalone Player retains its older read-only convention.
    internal static class StudioAvatarPath
    {
        // Evidence builds may be run on an owner's PC. Never open their optional likeness,
        // even for automated read-only screenshots of a different subject.
        internal static string ForNormalPlay(string[] args,string dataPath)
        {
            if(args!=null)foreach(string a in args)
                if(string.Equals(a,"-probeApartmentPlayer",StringComparison.OrdinalIgnoreCase)||
                   string.Equals(a,"-probeStreamerDesktop",StringComparison.OrdinalIgnoreCase)||
                   string.Equals(a,"-probeStreamerApartment",StringComparison.OrdinalIgnoreCase)||
                   string.Equals(a,"-probeBrandStorage",StringComparison.OrdinalIgnoreCase)||
                   string.Equals(a,"-probePortableCareer",StringComparison.OrdinalIgnoreCase)||
                   string.Equals(a,"-probeVirtualEntertainment",StringComparison.OrdinalIgnoreCase)||
                   string.Equals(a,"-probeStreamerEntertainment",StringComparison.OrdinalIgnoreCase))return null;
            return Resolve(args,dataPath);
        }
        internal static string Resolve(string[] args,string dataPath)
        {
            if(string.IsNullOrWhiteSpace(dataPath)||!Path.IsPathFullyQualified(dataPath)||
                dataPath.StartsWith(@"\\",StringComparison.Ordinal)||dataPath.StartsWith("//",StringComparison.Ordinal))
                throw new ArgumentException("Нужна локальная папка игры.");
            string save=PortableCareerPaths.Resolve(args,dataPath);
            string root=save??Path.GetDirectoryName(Path.GetFullPath(dataPath).TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar));
            if(root==null)throw new ArgumentException("Папка игры недоступна.");
            var dir=Path.Combine(root,"Avatar");string file=Path.Combine(dir,"Presenter.studioactor");
            PortableCareerPaths.RejectLink(root);PortableCareerPaths.RejectLink(dir);PortableCareerPaths.RejectLink(file);
            return file;
        }
    }
}
