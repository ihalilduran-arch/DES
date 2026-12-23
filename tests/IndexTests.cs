using System;
using System.IO;
using System.Linq;
using System.Threading;
namespace DES {
 class Tests {
    static void Check(bool ok){if(!ok)throw new Exception("Check failed");}
    static void Main(){
        var dir=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")));
        try {
            string root=dir.CreateSubdirectory("Sample").FullName;
            string album=Directory.CreateDirectory(root+@"\Albüm").FullName;
            File.WriteAllText(album+@"\file.JPG","demo");
            Directory.CreateDirectory(root+@"\Empty");
            Directory.CreateDirectory(root+@"\node_modules");
            File.WriteAllText(root+@"\package.json","{}");
            var c=new Settings();
            Check(c.Add(album)&&c.Add(root)&&!c.Add(album)&&c.Roots.Count==1);
            var index=new Index(c);
            index.Scan(CancellationToken.None);
            Check(index.Items.Count==3 && index.Items[0].Kind=="project" && index.Items[0].Files==2);
            Check(index.Items.Single(x=>x.Path==album).Kind=="image");
            Check(index.Items.Single(x=>x.Name=="Empty").Attention);
            c.Set(album,"Anılar");
            string path=dir.FullName+@"\test.xml";
            c.Save(path);c.Hidden.Add(album);c.Save(path);
            c=Settings.Load(path);
            index=new Index(c);index.Scan(CancellationToken.None);
            Check(index.Items.Count==2 && index.Items[0].Files==1 && !c.Ignored(album+"2"));
            c.Hidden.Clear();index.Scan(CancellationToken.None);
            Check(index.Items.Count==3&&c.Custom(album)=="Anılar");
            c.Set(album,null);Check(c.Custom(album)==null);
            try {index.Scan(new CancellationToken(true));Check(false);}catch(OperationCanceledException){}
            c.Add(dir.FullName+@"\missing");index.Scan(CancellationToken.None);
            Check(index.Items.Last().Errors>0 && File.ReadAllText(album+@"\file.JPG")=="demo");
            Console.WriteLine("OK");
        } finally {dir.Delete(true);}
    }
 }
}

