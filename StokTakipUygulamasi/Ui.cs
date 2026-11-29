using System.Data;
namespace StokTakipUygulamasi;
internal static class Ui
{
    internal static void Setup(Form f,string title,int w,int h){f.Text=title;f.ClientSize=new Size(w,h);f.StartPosition=FormStartPosition.CenterScreen;f.Font=new Font("Segoe UI",10);f.BackColor=Theme.Background;f.ForeColor=Theme.Text;f.MinimumSize=new Size(Math.Min(w,1000)+16,Math.Min(h,620)+39);f.Load+=(_,_)=>Theme.Apply(f);if(f is not frmGiris){if(Theme.Motion)f.Opacity=.05;f.Shown+=(_,_)=>Theme.Fade(f);}}
    internal static T Put<T>(Control parent,T c,int x,int y,int w,int h) where T:Control {c.SetBounds(x,y,w,h);parent.Controls.Add(c);return c;}
    internal static Label Label(Control p,string text,int x,int y,int w=105,int h=24)=>Put(p,new Label{Text=text,TextAlign=ContentAlignment.MiddleRight},x,y,w,h);
    internal static TextBox Text(Control p,int x,int y,int w,int h=24,bool multi=false)=>Put(p,new TextBox{Multiline=multi,MaxLength=250},x,y,w,h);
    internal static Button Button(Control p,string text,int x,int y,int w,Action a,int h=31){var b=Put(p,new Button{Text=text},x,y,w,h);b.Click+=(_,_)=>Safe(a);return b;}
    internal static bool TestMode;
    internal static void Safe(Action a){try{a();}catch(Exception ex){if(TestMode)throw;Report(ex);}}
    internal static void Report(Exception ex,string title="Hata")
    {
        // Log the exception type and stack, not user-entered values, credentials or SQL parameters.
        try{var dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"StokTakipUygulamasi");Directory.CreateDirectory(dir);var path=Path.Combine(dir,"errors.log");if(File.Exists(path)&&new FileInfo(path).Length>1_000_000)File.Move(path,path+".old",true);File.AppendAllText(path,$"{DateTime.Now:O} {ex.GetType().Name} {(ex is Microsoft.Data.Sqlite.SqliteException sx?sx.SqliteExtendedErrorCode:0)}\n{ex.StackTrace}\n");}catch{}
        var message=ex is Microsoft.Data.Sqlite.SqliteException se?se.SqliteExtendedErrorCode switch{2067 or 1555=>"Bu bilgi zaten kayıtlı.",787 or 1811=>"Bu kayıt başka kayıtlar tarafından kullanılıyor; silinemez.",275=>"Girilen değer geçersiz veya izin verilen sınırın dışında.",_ when se.SqliteErrorCode is 5 or 6=>"Veritabanı şu anda meşgul. Lütfen tekrar deneyiniz.",_=>"Veritabanı işlemi tamamlanamadı. Hata kodu: "+se.SqliteExtendedErrorCode}:ex.Message;
        MessageBox.Show(message,title,MessageBoxButtons.OK,MessageBoxIcon.Warning);
    }
    internal static void Info(string s){if(!TestMode)MessageBox.Show(s,"Bilgi",MessageBoxButtons.OK,MessageBoxIcon.Information);}
    internal static bool Confirm(string s)=>TestMode || MessageBox.Show(s,"Onay",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes;
    internal static DataGridView Grid(Control p,int x,int y,int w,int h,bool edit=false)=>Put(p,new DataGridView{ReadOnly=!edit,AllowUserToAddRows=false,AllowUserToDeleteRows=false,MultiSelect=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,RowHeadersVisible=true,AutoSizeRowsMode=DataGridViewAutoSizeRowsMode.None,BackgroundColor=SystemColors.AppWorkspace},x,y,w,h);
    internal static void Bind(DataGridView g,DataTable t)
    {
        if(g.IsDisposed)return;
        g.SuspendLayout();
        try
        {
            g.DataSource=null;g.DataSource=t;
            g.ClearSelection();if(g.CurrentCell!=null)g.CurrentCell=null;
            foreach(DataGridViewColumn c in g.Columns)
            {if(c.Name is "Fiyat" or "Birim Fiyat" or "Toplam")c.DefaultCellStyle.Format="N2";}
        }
        finally{g.ResumeLayout();}
    }
    internal static long Selected(DataGridView g){if(g.SelectedRows.Count==0||g.SelectedRows[0].IsNewRow||g.SelectedRows[0].Cells.Count==0||g.SelectedRows[0].Cells[0].Value is null or DBNull)throw new InvalidOperationException("Lütfen bir kayıt seçiniz.");return Db.Number(g.SelectedRows[0].Cells[0].Value);}
    internal static string Phone(string s){var digits=new string(s.Where(char.IsAsciiDigit).ToArray());if(digits.Length!=10)throw new InvalidOperationException("Telefon numarası 10 haneli olmalıdır (başında 0 olmadan).");return digits;}
    internal static MaskedTextBox PhoneBox(Control p,int x,int y,int w)=>Put(p,new MaskedTextBox("(000) 000-0000"){TextMaskFormat=MaskFormat.ExcludePromptAndLiterals},x,y,w,24);
}
