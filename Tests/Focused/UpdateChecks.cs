using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Threading;
using FeatherLine;

class UpdateChecks {
    static void Assert(bool condition,string label){if(!condition)throw new Exception(label);}
    static void Reject(Action action,string label){
        try{action();}catch(InvalidDataException){return;}
        throw new Exception(label);
    }
    static void VerifyPackages(string dir){
        Assert(ReleaseUpdate.Newer("v1.10","1.9.9") && ReleaseUpdate.Newer("v1.1.1","1.1") &&
            !ReleaseUpdate.Newer("v1.1","1.1.0") && !ReleaseUpdate.Newer("v1.0","1.1.0-dev") &&
            ReleaseUpdate.Newer("v1.1","1.1.0-dev"),"version");
        Reject(()=>ReleaseUpdate.Newer("v1.2-rc1","1.1"),"preview");
        Assert(ReleaseUpdate.LatestTag("https://github.com/Mickey0703/FeatherLine/releases/tag/v1.1")=="v1.1","redirect");
        Reject(()=>ReleaseUpdate.LatestTag("https://example.com/v1.1"),"redirect owner");
        var a=new ReleaseUpdate.Asset{name="FeatherLine-v1.2-Windows-x64.zip",size=23,digest="sha256:"+new string('0',64),state="uploaded"};
        var release=new ReleaseUpdate.Release{tag_name="v1.2",assets=new[]{a}};
        a.browser_download_url="https://invalid.example/"+a.name;
        Reject(()=>ReleaseUpdate.Select(release,"1.1",false),"foreign asset");
        a.browser_download_url="https://github.com/Mickey0703/FeatherLine/releases/download/v1.2/"+a.name;
        Assert(ReleaseUpdate.Select(release,"1.1",false)==a,"platform");
        release.prerelease=true;Assert(ReleaseUpdate.Select(release,"1.1",false)==null,"beta");
        string zip=Path.Combine(dir,"download.zip");
        using(var f=File.Create(zip))using(var z=new ZipArchive(f,ZipArchiveMode.Create))z.CreateEntry("../reject");
        a.size=new FileInfo(zip).Length;
        Reject(()=>ReleaseUpdate.Prepare(dir,a,false),"digest");
        using(var sha=SHA256.Create())a.digest="sha256:"+BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(zip))).Replace("-","");
        Reject(()=>ReleaseUpdate.Prepare(dir,a,false),"unsafe path");
        Assert(!Directory.Exists(Path.Combine(dir,"next")),"no extraction");
        using(var f=File.Create(zip))using(var z=new ZipArchive(f,ZipArchiveMode.Create))
            z.CreateEntry("link").ExternalAttributes=unchecked((int)0xA1FF0000);
        a.size=new FileInfo(zip).Length;
        using(var sha=SHA256.Create())a.digest="sha256:"+BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(zip))).Replace("-","");
        try{ReleaseUpdate.Prepare(dir,a,false);throw new Exception("link accepted");}
        catch(InvalidDataException e){Assert(e.Message=="Archive","link classification");}
        using(var f=File.Create(zip))using(var z=new ZipArchive(f,ZipArchiveMode.Create)){
            foreach(string file in new[]{"FeatherLine.exe","UnityPlayer.dll","FeatherLine_Data/Managed/Assembly-CSharp.dll","MonoBleedingEdge/EmbedRuntime/mono-2.0-bdwgc.dll"}){
                var entry=z.CreateEntry(file);
                entry.ExternalAttributes=unchecked((int)0x81B60000);
                using(var stream=entry.Open())stream.WriteByte(1);
            }
        }
        a.size=new FileInfo(zip).Length;
        using(var sha=SHA256.Create())a.digest="sha256:"+BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(zip))).Replace("-","");
        ReleaseUpdate.Prepare(dir,a,false);
        Assert(File.Exists(Path.Combine(dir,"next","FeatherLine.exe")),"regular file attributes");
        Console.WriteLine("RELEASE_CHECK_PASS");
    }
    // A local stand-in player with no network or Unity dependencies.
    static int Main(string[] args){
        if(args.Length==2 && args[0].StartsWith("--fl-")){
            if(args[0]=="--fl-updated" && File.ReadAllText("UnityPlayer.dll")=="broken")return 11;
            File.WriteAllText(Path.Combine(args[1],args[0]=="--fl-updated"?"started":"restored"),"ok");return 0;
        }
        if(args.Length==1 && ReleaseUpdate.JobName(args[0])){
            string dir=Path.GetFullPath(args[0]);
            Process.Start(new ProcessStartInfo(Path.Combine(dir,"FeatherLineUpdate.exe"),Process.GetCurrentProcess().Id.ToString()){
                WorkingDirectory=dir,UseShellExecute=false,CreateNoWindow=true});
            for(int i=0;i<200;i++){if(File.Exists(Path.Combine(dir,"waiting")))return 0;Thread.Sleep(50);}
            return 10;
        }
        string test=Path.Combine(Path.GetFullPath("Builds"),"UpdateCheck-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(test);Console.WriteLine(test);
        VerifyPackages(test);
        string player=Process.GetCurrentProcess().MainModule.FileName;
        foreach(bool fail in new[]{false,true}){
            string root=Path.Combine(test,fail?"回滚 test":"安装 test");
            string name=ReleaseUpdate.JobPrefix+Guid.NewGuid().ToString("N");
            string job=Path.Combine(root,name),next=Path.Combine(job,"next");
            Directory.CreateDirectory(next);
            File.Copy("Builds/Release110/FeatherLineUpdate.exe",Path.Combine(job,"FeatherLineUpdate.exe"));
            foreach(string dest in new[]{root,next}){
                File.Copy(player,Path.Combine(dest,"FeatherLine.exe"));
                Directory.CreateDirectory(Path.Combine(dest,"FeatherLine_Data"));
                File.WriteAllText(Path.Combine(dest,"FeatherLine_Data","id"),dest==root?"old":"new");
                File.WriteAllText(Path.Combine(dest,"UnityPlayer.dll"),dest==root?"old":fail?"broken":"new");
            }
            File.WriteAllText(Path.Combine(root,"my-save.txt"),"untouched");
            using(var parent=Process.Start(new ProcessStartInfo(Path.Combine(root,"FeatherLine.exe"),name){
                WorkingDirectory=root,UseShellExecute=false,CreateNoWindow=true})){
                Assert(parent.WaitForExit(15000) && parent.ExitCode==0,"handoff");
            }
            string flag=Path.Combine(job,fail?"restored":"started");
            for(int i=0;i<200 && !File.Exists(flag);i++)Thread.Sleep(50);
            Assert(File.Exists(flag),"restart");
            Assert(File.ReadAllText(Path.Combine(root,"FeatherLine_Data","id"))==(fail?"old":"new"),"data");
            Assert(File.ReadAllText(Path.Combine(root,"UnityPlayer.dll"))==(fail?"old":"new"),"runtime");
            Assert(File.ReadAllText(Path.Combine(root,"my-save.txt"))=="untouched","preserve unrelated file");
            if(!fail)Assert(File.Exists(Path.Combine(job,"previous","FeatherLine.exe")),"backup");
            Console.WriteLine(fail?"ROLLBACK_PASS":"INSTALL_PASS");
        }
        return 0;
    }
}
