using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Xml.Serialization;

namespace DES {
 public class Rule {
    public string Folder, Category;
 }
 public class Settings {
    public List<string> Roots = new List<string>();
    public List<string> Hidden = new List<string>();
    public List<Rule> Rules = new List<Rule>();
    public string Language = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="tr"?"tr":"en";
    public bool SkipBuild = true;
    public static readonly StringComparer Equal = StringComparer.OrdinalIgnoreCase;
    public static string Clean(string p) {
        string full=Path.GetFullPath(p);
        return full.Length==Path.GetPathRoot(full).Length?full:full.TrimEnd('\\');
    }
    public static bool Under(string p,string root) {
        return Equal.Equals(p,root)||p.StartsWith(root.TrimEnd('\\')+"\\",StringComparison.OrdinalIgnoreCase);
    }
    public bool Ignored(string p){return Hidden.Any(h=>Under(p,h));}
    public bool Add(string p){
        p=Clean(p);
        if(Ignored(p)||Roots.Any(r=>Under(p,r)))return false;
        Roots.RemoveAll(r=>Under(r,p));
        Roots.Add(p);return true;
    }
    public void Set(string path,string category){
        Rules.RemoveAll(r=>Equal.Equals(path,r.Folder));
        if(!String.IsNullOrWhiteSpace(category))Rules.Add(new Rule{Folder=path,Category=category.Trim()});
    }
    public string Custom(string path){
        Rule r=Rules.FirstOrDefault(x=>Equal.Equals(x.Folder,path));return r==null?null:r.Category;
    }
    public static Settings Load(string path) {
        if(!File.Exists(path))return new Settings();
        using(var file=File.OpenRead(path))using(var xml=System.Xml.XmlReader.Create(file,new System.Xml.XmlReaderSettings{DtdProcessing=System.Xml.DtdProcessing.Prohibit,XmlResolver=null}))
            return (Settings)new XmlSerializer(typeof(Settings)).Deserialize(xml);
    }
    public void Save(string path){
        string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{
            using(var file=File.Create(tmp))new XmlSerializer(typeof(Settings)).Serialize(file,this);
            if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
 }
 class Item {
    public string Path,Name,Kind,Reason;
    public Item Parent;
    public int Children,Direct,Files,Errors,Skipped,Large;
    public long Bytes;
    public DateTime Latest;
    public bool Project;
    public Dictionary<string,int> Counts=new Dictionary<string,int>();
    public bool Empty {get{return Children+Direct+Errors+Skipped==0;}}
    public bool Attention {get{return Empty||Errors>0||Direct>=100||Large>0||Kind=="mix";}}
    public void Count(string k,int n){
        int old;Counts.TryGetValue(k,out old);Counts[k]=old+n;
    }
    public void Merge(Item other){
        Files+=other.Files;Bytes+=other.Bytes;Errors+=other.Errors;Skipped+=other.Skipped;Large+=other.Large;
        if(other.Latest>Latest)Latest=other.Latest;
        foreach(var kv in other.Counts)Count(kv.Key,kv.Value);
    }
    public void Classify(){
        var best=Counts.OrderByDescending(x=>x.Value).ThenBy(x=>x.Key,StringComparer.Ordinal).FirstOrDefault();
        if(Project)Kind="project";
        else if(Files==0)Kind=Empty?"empty":"other";
        else if(best.Value*100L<Files*55L)Kind="mix";
        else Kind=best.Key;
        Reason=String.Join("  ·  ",Counts.OrderByDescending(x=>x.Value).Take(3).Select(x=>x.Key+":"+x.Value));
    }
 }
 class Index {
    static Dictionary<string,string> types=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
    static HashSet<string> builds=new HashSet<string>(new[]{".git",".svn","node_modules","__pycache__",".venv","venv",".vs",".cache",".next","$RECYCLE.BIN","System Volume Information"},StringComparer.OrdinalIgnoreCase);
    static HashSet<string> markers=new HashSet<string>(new[]{"package.json","pyproject.toml","cargo.toml","go.mod","pom.xml","composer.json","build.gradle","cmakelists.txt","pubspec.yaml"},StringComparer.OrdinalIgnoreCase);
    static void Register(string category,string ext){foreach(string part in ext.Split(' '))types.Add("."+part,category);}
    static Index(){
        Register("video","mov mp4 webm mkv avi mpeg mpg m4v wmv flv mts 3gp");
        Register("image","jpg jpeg png gif tif tiff webp bmp heic heif raw dng cr2 nef avif ico");
        Register("design","psd psb ai svg eps fig indesign indd aep prproj blend c4d stl obj fbx dwg sketch xcf kra");
        Register("audio","wav mp3 flac m4a ogg opus aac wma mid aiff");
        Register("docs","doc docx pdf txt md xls xlsx csv ppt pptx rtf odt ods epub pages key srt");
        Register("project","py js jsx ts tsx cs csproj sln vb go c cpp h hpp java rs sh rb php html css vue json xml yaml yml sql ipynb kt swift dart cjs mjs");
        Register("zip","zip rar tar gz 7z bz2 xz cab iso");
        Register("app","exe msi cmd bat lnk appx msix ps1");
    }
    public List<Item> Items=new List<Item>();
    public bool Limited;
    public const int MaxFolders=50000;
    readonly Settings cfg;
    public Index(Settings settings){cfg=settings;}
    public void Scan(CancellationToken stop){
        Items.Clear();Limited=false;
        foreach(var root in cfg.Roots){
            stop.ThrowIfCancellationRequested();
            if(!cfg.Ignored(root))Visit(root,null,0,stop);
        }
    }
    void Visit(string p,Item parent,int depth,CancellationToken stop){
        if(depth>90||Items.Count>=MaxFolders){Limited=true;if(parent!=null)parent.Errors++;return;}
        var item=new Item{Path=p,Name=System.IO.Path.GetFileName(p),Parent=parent};
        if(String.IsNullOrEmpty(item.Name))item.Name=p;
        Items.Add(item);
        try{
            var dir=new DirectoryInfo(p);
            if(!dir.Exists)throw new DirectoryNotFoundException();
            if((dir.Attributes&FileAttributes.ReparsePoint)!=0){item.Skipped++;return;}
            foreach(var entry in dir.EnumerateFileSystemInfos()){
                stop.ThrowIfCancellationRequested();
                try{
                    if(cfg.Ignored(entry.FullName)){item.Skipped++;continue;}
                    var a=entry.Attributes;
                    if((a&(FileAttributes.Hidden|FileAttributes.System|FileAttributes.ReparsePoint))!=0){item.Skipped++;continue;}
                    if((a&FileAttributes.Directory)!=0){
                        if(cfg.SkipBuild&&builds.Contains(entry.Name)){item.Skipped++;continue;}
                        Visit(entry.FullName,item,depth+1,stop);
                        if(Limited&&Items.Count>=MaxFolders)break;
                    }else{
                        var file=(FileInfo)entry;
                        string k;if(!types.TryGetValue(file.Extension,out k))k="other";
                        if(markers.Contains(file.Name)||file.Extension.Equals(".sln",StringComparison.OrdinalIgnoreCase)||file.Extension.Equals(".csproj",StringComparison.OrdinalIgnoreCase))item.Project=true;
                        long size=file.Length;var date=file.LastWriteTime;
                        item.Direct++;item.Files++;item.Bytes+=size;item.Count(k,1);
                        if(size>=1073741824L)item.Large++;
                        if(date>item.Latest)item.Latest=date;
                    }
                }catch(Exception e){if(!Recoverable(e))throw;item.Errors++;}
            }
        }catch(Exception e){if(!Recoverable(e))throw;item.Errors++;}
        finally{item.Classify();if(parent!=null){parent.Children++;parent.Merge(item);}}
    }
    static bool Recoverable(Exception e){return e is IOException||e is UnauthorizedAccessException||e is System.Security.SecurityException||e is NotSupportedException;}
 }
}

