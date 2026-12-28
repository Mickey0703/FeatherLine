using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace FeatherLine {
    // Only the official repository and exact, versioned platform assets are eligible.
    internal static class ReleaseUpdate {
        public const string Latest="https://api.github.com/repos/Mickey0703/FeatherLine/releases/latest";
        public const string Channel="https://github.com/Mickey0703/FeatherLine/releases/latest";
        const string Tags="https://github.com/Mickey0703/FeatherLine/releases/tag/";
        public static string LatestTag(string location){
            if(location==null || !location.StartsWith(Tags,StringComparison.Ordinal))throw new InvalidDataException("Location");
            string tag=location.Substring(Tags.Length);
            Newer(tag,"0.0");
            return tag;
        }
        public static string Manifest(string tag){return Downloads+tag+"/FeatherLine-update.json";}
        const string Downloads="https://github.com/Mickey0703/FeatherLine/releases/download/";
        public const string JobPrefix=".featherline-update-";
        [Serializable] public sealed class Release {
            public string tag_name="";
            public bool draft=false,prerelease=false;
            public Asset[] assets=null;
        }
        [Serializable] public sealed class Asset {
            public string name="",digest="",browser_download_url="",state="";
            public long size=0;
        }
        static Version Number(string text){
            if(!Regex.IsMatch(text??"",@"^[0-9]{1,6}\.[0-9]{1,6}(\.[0-9]{1,6})?\z"))throw new InvalidDataException("Version");
            var v=new Version(text);
            return new Version(v.Major,v.Minor,Math.Max(0,v.Build));
        }
        public static bool Newer(string tag,string local){
            if(string.IsNullOrEmpty(tag) || tag[0]!='v')throw new InvalidDataException("Tag");
            string build=local.Split('+')[0];
            int cmp=Number(tag.Substring(1)).CompareTo(Number(build.Split('-')[0]));
            return cmp>0 || cmp==0 && build.Contains("-");
        }
        public static Asset Select(Release release,string local,bool mac){
            if(release==null || release.assets==null)throw new InvalidDataException("Release");
            if(release.draft || release.prerelease || !Newer(release.tag_name,local))return null;
            string name="FeatherLine-"+release.tag_name+(mac?"-macOS-Universal.zip":"-Windows-x64.zip");
            foreach(var asset in release.assets){
                if(asset==null || asset.name!=name || asset.state!="uploaded")continue;
                if(asset.browser_download_url!=Downloads+release.tag_name+"/"+name ||
                   asset.size<=0 || asset.size>1073741824L ||
                   !Regex.IsMatch(asset.digest??"",@"^sha256:[a-fA-F0-9]{64}\z"))
                    throw new InvalidDataException("Release metadata");
                return asset;
            }
            throw new FileNotFoundException("Platform asset");
        }
        public static bool JobName(string name){
            return Regex.IsMatch(name??"","^"+Regex.Escape(JobPrefix)+"[a-f0-9]{32}\\z");
        }
        public static void Prepare(string job,Asset asset,bool mac){
            string zip=Path.Combine(job,"download.zip"),dest=Path.Combine(job,"next");
            using(var input=File.OpenRead(zip)){
                if(input.Length!=asset.size)throw new InvalidDataException("Length");
                using(var sha=SHA256.Create()){
                    string digest="sha256:"+BitConverter.ToString(sha.ComputeHash(input)).Replace("-","");
                    if(!string.Equals(digest,asset.digest,StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException("SHA256");
                }
                input.Position=0;
                using(var archive=new ZipArchive(input,ZipArchiveMode.Read)){
                    var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    long total=0;
                    foreach(var entry in archive.Entries){
                        string key=entry.FullName.TrimEnd('/');
                        // Unix file type occupies the top four bits, above the permission bits.
                        int kind=(entry.ExternalAttributes>>28)&15;
                        if((kind!=0 && kind!=4 && kind!=8) || (entry.ExternalAttributes&0x400)!=0 || !names.Add(key) || names.Count>10000 ||
                            entry.Length<0 || entry.Length>2147483648L-total)throw new InvalidDataException("Archive");
                        total+=entry.Length;
                        foreach(string part in key.Split('/')){
                            if(part.Length==0 || part.EndsWith(".") || part.EndsWith(" ") ||
                               part.IndexOfAny(new[]{'\\',':','\0'})>=0 || part.IndexOfAny(Path.GetInvalidFileNameChars())>=0)
                                throw new InvalidDataException("Path");
                        }
                        if(mac && !key.StartsWith("FeatherLine.app/",StringComparison.Ordinal) && key!="FeatherLine.app")
                            throw new InvalidDataException("Bundle");
                    }
                    string[] required=mac?new[]{"FeatherLine.app/Contents/MacOS/FeatherLine 6.7",
                        "FeatherLine.app/Contents/Info.plist","FeatherLine.app/Contents/Resources/Data/Managed/Assembly-CSharp.dll"}:
                        new[]{"FeatherLine.exe","UnityPlayer.dll","FeatherLine_Data/Managed/Assembly-CSharp.dll","MonoBleedingEdge/EmbedRuntime/mono-2.0-bdwgc.dll"};
                    foreach(string key in required)if(archive.GetEntry(key)==null || archive.GetEntry(key).Length==0)
                        throw new InvalidDataException("Missing "+key);
                    if(Directory.Exists(dest))throw new IOException("Stage exists");
                    Directory.CreateDirectory(dest);
                    if(!mac){
                        foreach(var entry in archive.Entries){
                            if(entry.FullName.EndsWith("/"))continue;
                            string path=Path.Combine(dest,entry.FullName);
                            Directory.CreateDirectory(Path.GetDirectoryName(path));
                            using(var source=entry.Open())
                            using(var output=new FileStream(path,FileMode.CreateNew,FileAccess.Write)){
                                source.CopyTo(output);
                                if(output.Length!=entry.Length)throw new InvalidDataException("Extraction");
                            }
                        }
                    }
                }
            }
            if(mac){
                // ditto restores the bundle's Unix modes. Do not change Gatekeeper settings.
                using(var unpack=System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(
                    "/usr/bin/ditto","-x -k download.zip next"){WorkingDirectory=job,UseShellExecute=false})){
                    unpack.WaitForExit();
                    if(unpack.ExitCode!=0)throw new IOException("ditto");
                }
            }
            File.Delete(zip);
        }
    }
}
