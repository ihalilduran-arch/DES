using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using System.Threading;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace DES {
 class Desk:Form {
    static Color Hex(string c){return ColorTranslator.FromHtml("#"+c);}
    static Color paper=Hex("F8F6F0"),ink=Hex("173D35"),green=Hex("135E4A"),mint=Hex("E0EFE6"),gold=Hex("F5D695"),grey=Hex("49675E"),white=Color.White;
    static Font FontOf(int n,bool b=false){return new Font("Segoe UI",n,b?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);}
    readonly string file=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"preferences.xml");
    Settings cfg;bool tr;string T(string a,string b){return tr?a:b;}
    readonly string[] keys={"project","docs","image","design","video","audio","app","zip","mix","empty","other"};
    string Cat(string k){
        int i=Array.IndexOf(keys,k);
        if(i<0)return k;
        return (tr?new[]{"Yazılım","Belgeler","Görseller","Tasarım","Video","Ses","Programlar","Arşiv","Karma","Boş","Diğer"}:new[]{"Code","Documents","Pictures","Design","Video","Audio","Apps","Archives","Mixed","Empty","Other"})[i];
    }
    string Category(Item x){var c=cfg.Custom(x.Path);return c==null?Cat(x.Kind):c.StartsWith("@")?Cat(c.Substring(1)):c;}
    static Label LabelAt(Control c,string s,int x,int y,int w,int h,int n,Color color,bool bold=false){
        var l=new Label{Text=s,Font=FontOf(n,bold),ForeColor=color,AutoEllipsis=true,UseMnemonic=false,TextAlign=ContentAlignment.MiddleLeft};
        l.SetBounds(x,y,w,h);c.Controls.Add(l);return l;
    }
    static Button Btn(Control c,string s,int x,int y,int w,int h,Color bg,Color fg,Action act){
        var b=new Button{Text=s,Cursor=Cursors.Hand,UseMnemonic=false,FlatStyle=FlatStyle.Flat,BackColor=bg,ForeColor=fg,Font=FontOf(14,true),AutoEllipsis=true};
        b.FlatAppearance.BorderSize=0;b.SetBounds(x,y,w,h);b.Click+=(o,e)=>act();c.Controls.Add(b);return b;
    }
    Panel side=new Panel(),content=new Panel(),cats=new Panel(),intro=new Panel();
    Button add,refresh,manage,home,attention,up,open,edit,exclude,lang;
    Label stats,heading,summary,info,detail,privacy;
    TextBox search=new TextBox();
    DataGridView grid=new DataGridView();
    Index index;CancellationTokenSource cancel;
    bool busy=false,review=false;
    Item focus;string filter="";
    List<Item> shown=new List<Item>();
    Action afterScan;
    static string SizeOf(long bytes){int i=0;double n=bytes;while(n>=1024&&i<4){n/=1024;i++;}return n.ToString(i>0?"0.#":"0")+" "+new[]{"B","KB","MB","GB","TB"}[i];}
    string Notes(Item x){
        var messages=new List<string>();
        if(x.Errors>0)messages.Add(T("Eksik tarama","Partial scan")+" ("+x.Errors+")");
        if(x.Empty)messages.Add(T("Boş klasör","Empty folder"));
        if(x.Direct>=100)messages.Add(T("Yoğun","Crowded")+" ("+x.Direct+")");
        if(x.Large>0)messages.Add(x.Large+" × ≥1 GB");
        if(x.Kind=="mix")messages.Add(T("Farklı türler","Mixed types"));
        if(x.Skipped>0)messages.Add(x.Skipped+T(" atlandı"," skipped"));
        return messages.Count==0?"—":String.Join(" · ",messages);
    }
    void Save(){
        try{cfg.Save(file);}catch(Exception ex){MessageBox.Show(T("Tercihler kaydedilemedi. Programı yazılabilir bir klasöre çıkarın.","Cannot save preferences. Extract the app to a writable folder.")+"\n"+ex.Message);}
    }
    public Desk(string preview){
        if(preview==null)cfg=Settings.Load(file);
        else{cfg=new Settings{Language="tr"};if(preview.Length>0)cfg.Add(preview);}
        tr=cfg.Language=="tr";Text="DES "+T("Çalışma Merkezi","Workspace")+"   ·   V2";
        BackColor=paper;Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);StartPosition=FormStartPosition.CenterScreen;
        AutoScaleMode=AutoScaleMode.None;MinimumSize=new Size(920,580);ClientSize=new Size(1160,750);
        if(Screen.PrimaryScreen.WorkingArea.Height<Height)Height=Screen.PrimaryScreen.WorkingArea.Height-15;
        side.Dock=DockStyle.Left;side.Width=222;side.BackColor=mint;content.Dock=DockStyle.Fill;Controls.Add(content);Controls.Add(side);
        LabelAt(side,"DES",74,16,88,52,30,green,true);side.Controls.Add(new PictureBox{Image=new Icon(Icon,40,40).ToBitmap(),SizeMode=PictureBoxSizeMode.Zoom,Bounds=new Rectangle(24,22,40,40)});
        lang=Btn(side,tr?"EN":"TR",158,28,43,31,white,green,()=>{if(busy)return;cfg.Language=tr?"en":"tr";Save();Application.Restart();});
        home=Btn(side,T("Tüm klasörler","All folders"),14,87,194,42,green,white,()=>{focus=null;review=false;filter="";search.Clear();Draw();});
        attention=Btn(side,T("İncelenecekler","Review"),14,136,194,42,mint,ink,()=>{focus=null;filter="";review=true;search.Clear();Draw();});
        LabelAt(side,T("KATEGORİLER","CATEGORIES"),22,191,183,27,12,grey,true);
        side.Controls.Add(cats);cats.AutoScroll=true;
        manage=Btn(side,T("Görünümü yönet","Manage visibility"),14,0,194,41,white,green,Manage);
        privacy=LabelAt(side,T("Yalnızca bu cihazda","Local only"),23,0,186,28,12,grey);
        heading=LabelAt(content,T("Çalışma alanım","My workspace"),26,15,370,46,27,ink,true);
        add=Btn(content,T("+  Klasör ekle","+  Add folder"),0,19,148,42,green,white,Add);
        refresh=Btn(content,T("Tara   F5","Scan   F5"),0,19,105,42,gold,ink,()=>{if(busy)cancel.Cancel();else Scan();});
        stats=LabelAt(content,"",28,68,500,29,14,grey);
        up=Btn(content,T("↑  Üst","↑  Up"),28,110,87,35,white,green,()=>{if(focus!=null)focus=focus.Parent;search.Clear();Draw();});
        search.Font=FontOf(16);content.Controls.Add(search);search.TextChanged+=(s,e)=>Draw();
        LabelAt(content,T("Ara","Find"),127,108,45,35,14,ink,true);
        summary=LabelAt(content,"",27,151,500,34,14,ink,true);
        SetupGrid();
        detail=LabelAt(content,"",28,0,450,32,13,ink,true);
        info=LabelAt(content,"",28,0,450,30,13,grey);
        open=Btn(content,T("Klasörü aç","Open folder"),0,0,134,40,green,white,Explore);
        edit=Btn(content,T("Kategoriyi değiştir","Set category"),0,0,176,40,gold,ink,Edit);
        exclude=Btn(content,T("Gizle","Hide"),0,0,95,40,white,green,HideSelected);
        intro.BackColor=white;content.Controls.Add(intro);
        LabelAt(intro,T("Nereden başlayalım?","Where shall we start?"),30,22,550,49,25,ink,true);
        LabelAt(intro,T("Belgeler, İndirilenler veya bir proje klasörü seçin.\nAlt klasörler dosya türlerine göre otomatik gruplansın.","Choose Documents, Downloads, or a project folder.\nSubfolders will be grouped automatically by file type."),32,81,580,66,16,grey);
        Btn(intro,T("İlk klasörü seç","Choose a folder"),32,166,188,46,green,white,Add);
        LabelAt(intro,T("Dosyalar taşınmaz. Kategorileri dilediğiniz gibi değiştirebilirsiniz.","No files are moved. You can change any category later."),32,222,601,40,14,grey);
        Resize+=(o,e)=>Arrange();content.Resize+=(o,e)=>Arrange();
        KeyPreview=true;KeyDown+=(o,e)=>{if(e.KeyCode==Keys.F5&&!busy)Scan();if(e.Control&&e.KeyCode==Keys.F){search.Focus();search.SelectAll();e.SuppressKeyPress=true;}if(e.KeyCode==Keys.Escape){if(busy)cancel.Cancel();else if(search.Text!="")search.Clear();else up.PerformClick();}};
        FormClosing+=(o,e)=>{if(cancel!=null)cancel.Cancel();};
        Shown+=(o,e)=>{Arrange();Scan();};
    }
    void Arrange(){
        int w=content.Width,h=content.Height;
        cats.SetBounds(10,222,206,Math.Max(140,h-320));manage.Top=h-85;privacy.Top=h-41;
        heading.Width=w-326;add.Left=w-176;refresh.Left=w-290;stats.Width=w-54;
        search.SetBounds(174,114,w-202,30);summary.Width=w-55;grid.SetBounds(28,191,w-56,Math.Max(145,h-320));
        detail.SetBounds(28,h-124,w-56,28);info.SetBounds(28,h-96,w-56,28);
        open.Location=new Point(28,h-58);edit.Location=new Point(173,h-58);exclude.Location=new Point(w-123,h-58);
        intro.SetBounds(28,110,w-56,h-138);
    }
    void SetupGrid(){
        content.Controls.Add(grid);grid.ReadOnly=true;grid.MultiSelect=false;grid.AllowUserToAddRows=false;grid.AllowUserToDeleteRows=false;grid.AllowUserToResizeRows=false;
        grid.RowHeadersVisible=false;grid.SelectionMode=DataGridViewSelectionMode.FullRowSelect;
        grid.BackgroundColor=white;grid.GridColor=paper;grid.BorderStyle=BorderStyle.None;
        grid.CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal;grid.RowTemplate.Height=41;
        grid.EnableHeadersVisualStyles=false;grid.ColumnHeadersHeight=38;grid.ColumnHeadersBorderStyle=DataGridViewHeaderBorderStyle.None;
        grid.ColumnHeadersDefaultCellStyle.BackColor=Hex("CDE4D6");grid.ColumnHeadersDefaultCellStyle.ForeColor=ink;
        grid.ColumnHeadersDefaultCellStyle.Font=FontOf(13,true);grid.DefaultCellStyle.Font=FontOf(13);
        grid.DefaultCellStyle.SelectionBackColor=Hex("FFF1CF");grid.DefaultCellStyle.SelectionForeColor=ink;grid.DefaultCellStyle.ForeColor=ink;
        grid.DefaultCellStyle.Padding=new Padding(5,0,0,0);grid.AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill;
        string[] titles=tr?new[]{"Klasör","Kategori","Dosya","Boyut","İnceleme notu"}:new[]{"Folder","Category","Files","Size","Review notes"};
        for(int i=0;i<titles.Length;i++){grid.Columns.Add("c"+i,titles[i]);var c=grid.Columns[i];c.FillWeight=new[]{240,128,78,94,204}[i];c.SortMode=DataGridViewColumnSortMode.Programmatic;}
        grid.Columns[0].DefaultCellStyle.Font=FontOf(14,true);grid.Columns[1].DefaultCellStyle.ForeColor=green;
        grid.VirtualMode=true;
        grid.CellValueNeeded+=(o,e)=>{if(e.RowIndex>=0&&e.RowIndex<shown.Count){var x=shown[e.RowIndex];switch(e.ColumnIndex){
            case 0:e.Value=x.Name;break;case 1:e.Value=Category(x);break;case 2:e.Value=x.Files;break;case 3:e.Value=SizeOf(x.Bytes);break;case 4:e.Value=Notes(x);break;}}};
        grid.SelectionChanged+=(o,e)=>Details();
        grid.CellDoubleClick+=(o,e)=>{if(e.RowIndex<0)return;var item=Selected();if(item==null)return;if(e.ColumnIndex==1)Edit();else if(item.Children==0)Explore();else{focus=item;review=false;filter="";search.Clear();Draw();}};
        grid.ColumnHeaderMouseClick+=(o,e)=>{reverse=sort==e.ColumnIndex?!reverse:e.ColumnIndex==2||e.ColumnIndex==3;sort=e.ColumnIndex;Draw();};
    }
    int sort=0;bool reverse=false;
    Item Selected(){int i=grid.CurrentCell==null?-1:grid.CurrentCell.RowIndex;return i>=0&&i<shown.Count?shown[i]:null;}
    void Details(){
        var x=Selected();open.Enabled=edit.Enabled=exclude.Enabled=x!=null&&!busy;
        detail.Text=x==null?"":x.Path;
        if(x==null){info.Text="";return;}
        string reason=x.Reason;foreach(var k in keys)reason=reason.Replace(k+":",Cat(k)+" ");
        info.Text=(cfg.Custom(x.Path)!=null?T("Özel kategori","Custom category"):T("Otomatik","Automatic"))+"   /   "+reason+"   ·   "+Notes(x);
    }
    void Busy(bool b){busy=b;add.Enabled=manage.Enabled=lang.Enabled=!b;refresh.Text=b?T("Durdur","Stop"):T("Tara   F5","Scan   F5");Details();}
    void Scan(){
        if(busy)return;Busy(true);stats.Text=T("Klasörler okunuyor…","Reading folders…");cancel=new CancellationTokenSource();var token=cancel.Token;
        var temp=new Index(cfg);
        ThreadPool.QueueUserWorkItem(o=>{
            string error=null;
            try{temp.Scan(token);}catch(OperationCanceledException){error=T("Tarama durduruldu.","Scan cancelled.");}catch(Exception ex){error=ex.Message;}
            try{BeginInvoke((Action)(()=>{
                Busy(false);
                if(error==null){index=temp;focus=null;BuildCats();Draw();}else stats.Text=error;
                if(afterScan!=null)afterScan();
            }));}catch(InvalidOperationException){}
        });
    }
    void BuildCats(){
        cats.SuspendLayout();while(cats.Controls.Count>0)cats.Controls[0].Dispose();
        int y=0;foreach(var group in index.Items.GroupBy(Category).OrderByDescending(g=>g.Count()).ThenBy(g=>g.Key)){
            string key=group.Key;
            var btn=Btn(cats,key+"   "+group.Count(),2,y,181,36,mint,ink,()=>{filter=key;focus=null;review=false;search.Clear();Draw();});
            btn.TextAlign=ContentAlignment.MiddleLeft;btn.Padding=new Padding(9,0,0,0);btn.Tag=key;y+=38;
        }cats.ResumeLayout();
    }

    static string Normal(string s){return new string(s.Replace('İ','I').ToLowerInvariant().Replace('ı','i').Normalize(System.Text.NormalizationForm.FormD).Where(Char.IsLetterOrDigit).ToArray());}
    void Draw(){
        if(index==null)return;
        string q=Normal(search.Text);var items=index.Items.AsEnumerable();
        if(focus!=null)items=items.Where(x=>x.Parent==focus);
        if(review)items=items.Where(x=>x.Attention);
        if(filter!="")items=items.Where(x=>Category(x)==filter);
        if(q.Length>0)items=items.Where(x=>Normal(x.Name+" "+Category(x)).Contains(q));
        Func<Item,object> order=x=>sort==2?(object)x.Files:sort==3?(object)x.Bytes:sort==1?Category(x):sort==4?Notes(x):x.Name;
        grid.RowCount=0;shown=(reverse?items.OrderByDescending(order):items.OrderBy(order)).ThenBy(x=>x.Path).ToList();
        grid.RowCount=shown.Count;grid.Invalidate();
        foreach(DataGridViewColumn col in grid.Columns)col.HeaderCell.SortGlyphDirection=col.Index==sort?(reverse?SortOrder.Descending:SortOrder.Ascending):SortOrder.None;
        if(shown.Count>0){grid.CurrentCell=grid.Rows[0].Cells[0];grid.FirstDisplayedScrollingRowIndex=0;}Details();
        home.BackColor=(!review&&filter==""&&focus==null)?green:mint;home.ForeColor=home.BackColor==green?white:ink;
        attention.BackColor=review?gold:mint;attention.Text=T("İncelenecekler","Review")+"   "+index.Items.Count(x=>x.Attention);
        foreach(Control c in cats.Controls)c.BackColor=filter==(string)c.Tag?white:mint;
        var roots=index.Items.Where(x=>x.Parent==null).ToArray();
        stats.Text=cfg.Roots.Count+T(" kaynak"," sources")+"   /   "+index.Items.Count+T(" klasör"," folders")+"   /   "+roots.Sum(x=>(long)x.Files)+T(" dosya"," files")+"   /   "+SizeOf(roots.Sum(x=>x.Bytes))+(index.Limited?T("   •   Tarama sınırı","   •   Scan limit"):"");
        up.Enabled=focus!=null;
        summary.Text=(focus==null?(review?T("İncelenecekler","Review"):filter==""?T("Tüm klasörler","All folders"):filter):focus.Path)+"   ·   "+shown.Count;
        intro.Visible=cfg.Roots.Count==0;
        if(intro.Visible)intro.BringToFront();
        if(shown.Count==0&&!intro.Visible)detail.Text=T("Sonuç yok. Başka bir filtre deneyin.","No results. Try a different filter.");
        else if(shown.Count>0&&focus==null)summary.Text+=T("     /     Çift tıkla içeri gir","     /     Double-click to browse");
    }
    void Reset(){filter="";focus=null;review=false;search.Clear();Save();Scan();}
    void Add(){
        using(var d=new FolderBrowserDialog{ShowNewFolderButton=false,Description=T("Görmek istediğiniz klasörü seçin. Alt klasörler de taranır.","Select a folder. Subfolders will be included.")}){
            if(d.ShowDialog(this)!=DialogResult.OK)return;
            var p=Settings.Clean(d.SelectedPath);
            if(cfg.Ignored(p)){MessageBox.Show(T("Görünümü yönet bölümünden gizlemeyi kaldırın.","Restore this folder in Manage visibility first."));return;}
            if(!cfg.Add(p)){MessageBox.Show(T("Bu klasör zaten tarama kapsamında.","Already covered by an existing source."));return;}
            Reset();
        }
    }
    void Explore(){
        var x=Selected();if(x==null)return;
        try{if(!Directory.Exists(x.Path))throw new DirectoryNotFoundException(x.Path);
            Process.Start(new ProcessStartInfo("explorer.exe","\""+x.Path.TrimEnd('\\')+(x.Path.Length==3?"\\":"")+"\""){UseShellExecute=true});}
        catch(Exception ex){MessageBox.Show(ex.Message);}
    }
    Form Dialog(string title,int height){return new Form{Text=title,BackColor=paper,Font=FontOf(14),ClientSize=new Size(590,height),FormBorderStyle=FormBorderStyle.FixedDialog,StartPosition=FormStartPosition.CenterParent,MaximizeBox=false,MinimizeBox=false};}
    void Edit(){
        var x=Selected();if(x==null)return;
        using(var f=Dialog(T("Kategori","Category"),267)){
            LabelAt(f,x.Name,22,15,536,44,20,ink,true);
            LabelAt(f,T("Bir kategori seçin veya kendi kategori adınızı yazın.","Choose a category or type your own."),23,61,530,36,14,grey);
            var entry=new ComboBox{Font=FontOf(16),MaxLength=60,DropDownStyle=ComboBoxStyle.DropDown};
            entry.SetBounds(25,104,536,35);f.Controls.Add(entry);
            foreach(var v in keys.Select(Cat).Concat(cfg.Rules.Select(r=>r.Category).Where(k=>!k.StartsWith("@"))).Distinct())entry.Items.Add(v);
            entry.Text=Category(x);
            LabelAt(f,T("Otomatik öneri","Automatic suggestion")+"   ·   "+Cat(x.Kind),23,145,536,32,14,grey);
            Btn(f,T("Otomatiğe dön","Reset to automatic"),24,196,184,44,white,green,()=>{cfg.Set(x.Path,null);f.DialogResult=DialogResult.OK;});
            Btn(f,T("Vazgeç","Cancel"),316,196,106,44,white,green,()=>f.Close());
            f.AcceptButton=Btn(f,T("Kaydet","Save"),433,196,128,44,green,white,()=>{
                string val=entry.Text.Trim();
                if(val==""||val.StartsWith("@")){MessageBox.Show(T("Geçerli bir ad girin.","Enter a valid name."));return;}
                string key=keys.FirstOrDefault(k=>String.Equals(Cat(k),val,StringComparison.CurrentCultureIgnoreCase));
                cfg.Set(x.Path,key==null?val:"@"+key);f.DialogResult=DialogResult.OK;
            });
            if(f.ShowDialog(this)==DialogResult.OK){Save();filter="";review=false;BuildCats();Draw();int i=shown.IndexOf(x);if(i>=0)grid.CurrentCell=grid.Rows[i].Cells[0];}
        }
    }
    void HideSelected(){
        var x=Selected();if(x==null)return;
        if(MessageBox.Show(this,x.Path+"\n\n"+T("Bu klasör ve alt klasörleri gizlensin mi? Dosyalar yerinde kalır.","Hide this folder and its subfolders? Files stay in place."),Text,MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
        cfg.Hidden.Add(x.Path);Reset();
    }
    void Manage(){
        using(var f=Dialog(T("Görünümü yönet","Manage visibility"),485)){
            ListBox roots=new ListBox{HorizontalScrollbar=true},hidden=new ListBox{HorizontalScrollbar=true};
            LabelAt(f,T("Taranan klasörler","Sources"),22,13,390,34,17,ink,true);
            LabelAt(f,T("Gizlenen klasörler","Hidden folders"),22,190,400,34,17,ink,true);
            roots.SetBounds(24,56,542,120);hidden.SetBounds(24,234,542,120);f.Controls.Add(roots);f.Controls.Add(hidden);
            foreach(string p in cfg.Roots)roots.Items.Add(p);foreach(string p in cfg.Hidden)hidden.Items.Add(p);
            Btn(f,T("Listeden çıkar","Remove source"),403,10,163,36,white,green,()=>{if(roots.SelectedIndex>=0)roots.Items.RemoveAt(roots.SelectedIndex);});
            Btn(f,T("Tekrar göster","Restore"),403,188,163,36,white,green,()=>{if(hidden.SelectedIndex>=0)hidden.Items.RemoveAt(hidden.SelectedIndex);});
            var skip=new CheckBox{Checked=cfg.SkipBuild,Text=T("Bağımlılık ve önbellek klasörlerini atla","Skip dependency and cache folders"),ForeColor=ink};
            skip.SetBounds(23,356,530,32);f.Controls.Add(skip);
            LabelAt(f,T("Dosyalar silinmez.","Files are never deleted."),23,411,230,42,14,grey);
            Btn(f,T("Vazgeç","Cancel"),312,411,111,42,white,green,()=>f.Close());
            Btn(f,T("Uygula","Apply"),435,411,131,42,green,white,()=>f.DialogResult=DialogResult.OK);
            if(f.ShowDialog(this)!=DialogResult.OK)return;
            cfg.Roots=roots.Items.Cast<string>().ToList();cfg.Hidden=hidden.Items.Cast<string>().ToList();cfg.SkipBuild=skip.Checked;Reset();
        }
    }
    [DllImport("user32.dll")]static extern bool SetProcessDPIAware();
    [STAThread]static void Main(string[] args){
        SetProcessDPIAware();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        try{
            bool test=args.Length==2&&args[0]=="--preview";
            using(var win=new Desk(test?args[1]:null)){
                if(test)win.afterScan=()=>{win.detail.Text=win.detail.Text.Replace(Path.GetFullPath(args[1]),"Örnekler");win.Refresh();using(var img=new Bitmap(win.Width,win.Height)){win.DrawToBitmap(img,new Rectangle(Point.Empty,win.Size));img.Save("preview.png");}win.BeginInvoke((Action)win.Close);};
                Application.Run(win);
            }
        }catch(Exception ex){MessageBox.Show(ex.Message,"DES Çalışma Merkezi");}
    }
 }
}


