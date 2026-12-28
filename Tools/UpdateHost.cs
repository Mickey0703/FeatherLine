using System;
using System.IO;
using System.Diagnostics;
using System.Collections.Generic;
using System.Threading;
using System.Text.RegularExpressions;

// Runs from the unique staging directory after the Unity player hands off.
// Do not rename the game directory itself: a portable ZIP may share it with other files.
internal static class UpdateHost {
    static readonly string job=AppDomain.CurrentDomain.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar);
    static readonly string root=Path.GetDirectoryName(job);
    static readonly string next=Path.Combine(job,"next"),old=Path.Combine(job,"previous");
    static void Move(string source,string destination){
        for(int i=0;;i++){
            try{
                if(Directory.Exists(source))Directory.Move(source,destination);
                else File.Move(source,destination);
                return;
            }catch(IOException){if(i>=20)throw;Thread.Sleep(150);}
            catch(UnauthorizedAccessException){if(i>=20)throw;Thread.Sleep(150);}
        }
    }
    static Process Launch(string status){
        return Process.Start(new ProcessStartInfo(Path.Combine(root,"FeatherLine.exe"),
            status+" "+Path.GetFileName(job)){WorkingDirectory=root,UseShellExecute=false});
    }
    static int Main(string[] args){
        int pid;
        if(args.Length!=1 || !int.TryParse(args[0],out pid) ||
           !Regex.IsMatch(Path.GetFileName(job),@"^\.featherline-update-[a-f0-9]{32}\z") ||
           !File.Exists(Path.Combine(root,"FeatherLine.exe")) || !File.Exists(Path.Combine(next,"FeatherLine.exe")) ||
           !File.Exists(Path.Combine(next,"UnityPlayer.dll")) || Directory.Exists(old))return 2;
        try{
            using(var parent=Process.GetProcessById(pid)){
                if(!string.Equals(parent.MainModule.FileName,Path.Combine(root,"FeatherLine.exe"),StringComparison.OrdinalIgnoreCase))return 3;
                File.WriteAllText(Path.Combine(job,"waiting"),"");
                if(!parent.WaitForExit(120000))return 4;
            }
        }catch(Exception ex){File.WriteAllText(Path.Combine(job,"error.log"),ex.ToString());return 5;}
        var saved=new Stack<string>();var installed=new Stack<string>();
        try{
            Directory.CreateDirectory(old);
            var names=new List<string>();
            foreach(string item in Directory.GetFileSystemEntries(next)){
                string name=Path.GetFileName(item);
                if((File.GetAttributes(item)&FileAttributes.ReparsePoint)!=0 ||
                   !(name=="FeatherLine.exe" || name=="FeatherLineUpdate.exe" || name=="UnityCrashHandler64.exe" ||
                     name=="AMD-FSR-LICENSE.md" || name=="FeatherLine_Data" || name=="MonoBleedingEdge" ||
                     name=="D3D12" || name.EndsWith(".dll",StringComparison.OrdinalIgnoreCase)))
                    throw new InvalidDataException("Unexpected package item "+name);
                names.Add(name);
            }
            foreach(string name in names){
                string current=Path.Combine(root,name);
                if(!File.Exists(current) && !Directory.Exists(current))continue;
                if((File.GetAttributes(current)&FileAttributes.ReparsePoint)!=0)throw new IOException("Linked item");
                Move(current,Path.Combine(old,name));saved.Push(name);
            }
            foreach(string name in names){
                Move(Path.Combine(next,name),Path.Combine(root,name));installed.Push(name);
            }
            using(var child=Launch("--fl-updated")){
                for(int i=0;i<1200;i++){
                    if(File.Exists(Path.Combine(job,"started")))return 0;
                    if(child.WaitForExit(100)){
                        if(File.Exists(Path.Combine(job,"started")))return 0;
                        throw new IOException("Player exited before reaching the home screen");
                    }
                }
                // A slow but running player still owns the files.
                File.WriteAllText(Path.Combine(job,"timeout.log"),"Startup not confirmed. Backup retained.");
                return 6;
            }
        }catch(Exception ex){
            try{
                foreach(var name in installed)Move(Path.Combine(root,name),Path.Combine(next,name));
                foreach(var name in saved)Move(Path.Combine(old,name),Path.Combine(root,name));
                File.WriteAllText(Path.Combine(job,"error.log"),ex.ToString());
                Launch("--fl-restored").Dispose();
            }catch(Exception recovery){
                File.WriteAllText(Path.Combine(job,"error.log"),ex+Environment.NewLine+recovery);
            }
            return 1;
        }
    }
}
