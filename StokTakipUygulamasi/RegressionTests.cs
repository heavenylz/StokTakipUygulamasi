using System.Data;
using System.Reflection;
using Microsoft.Data.Sqlite;
namespace StokTakipUygulamasi;

internal static class RegressionTests
{
    static void Check(bool condition,string name){if(!condition)throw new Exception("FAILED: "+name);}
    static long Count(string table)=>Db.Number(Db.Query("SELECT COUNT(*) FROM "+table).Rows[0][0]);
    static long Value(string sql,params object?[] args)=>Db.Number(Db.Query(sql,args).Rows[0][0]);
    static T Field<T>(object target,string name) where T:class
    {
        for(Type? type=target.GetType();type!=null;type=type.BaseType)
        {
            var f=type.GetField(name,BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.DeclaredOnly);
            if(f!=null)return (T)f.GetValue(target)!;
        }
        throw new MissingFieldException(name);
    }
    static void Call(object target,string name,params object[] args)
    {
        for(Type? type=target.GetType();type!=null;type=type.BaseType)
        {
            var m=type.GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.DeclaredOnly);
            if(m!=null){try{m.Invoke(target,args);return;}catch(TargetInvocationException ex){throw ex.InnerException??ex;}}
        }
        throw new MissingMethodException(name);
    }
    static void Expected(Action action,string name)
    {
        try{action();}catch(InvalidOperationException){return;}catch(SqliteException){return;}
        throw new Exception("Expected failure: "+name);
    }
    static void Set(KayitFormu f,string name,object value)
    {
        var control=Field<Dictionary<string,Control>>(f,"inputs")[name];
        switch(control)
        {
            case ComboBox c:c.SelectedValue=value;Check(c.SelectedIndex>=0,"combo "+name);break;
            case NumericUpDown n:n.Value=Convert.ToDecimal(value);break;
            default:control.Text=Convert.ToString(value)??"";break;
        }
    }
    static void Select(DataGridView g,long id)
    {
        g.ClearSelection();
        foreach(DataGridViewRow row in g.Rows)
            if(!row.IsNewRow&&Db.Number(row.Cells[0].Value)==id){g.CurrentCell=row.Cells[0];row.Selected=true;return;}
        throw new Exception("Missing row: "+id);
    }
    static void Show(Form f){f.Show();Application.DoEvents();}
    static void Edit(KayitFormu f,long id)
    {
        Select(Field<DataGridView>(f,"grid"),id);Call(f,"SelectRow");
    }
    static void Crud(Action<string> log)
    {
        using(var f=new frmKategoriIslemleri())
        {
            Show(f);Set(f,"kategori_adi","Donanım");Call(f,"Save",false);
            Check(Count("kategoriler")==1,"category insert");
            Set(f,"kategori_adi","Donanım");Expected(()=>Call(f,"Save",false),"duplicate category");
            long id=Value("SELECT kategori_id FROM kategoriler");
            Edit(f,id);Set(f,"kategori_adi","Bilgisayar");Call(f,"Save",true);
            Field<TextBox>(f,"search").Text="bilgisayar";Check(Field<DataGridView>(f,"grid").Rows.Count==1,"category search");
            Field<TextBox>(f,"search").Text="not found";Check(Field<DataGridView>(f,"grid").Rows.Count==0,"empty search");
            Field<TextBox>(f,"search").Clear();Edit(f,id);Call(f,"Delete");Check(Count("kategoriler")==0,"category delete");
            Set(f,"kategori_adi","Donanım");Call(f,"Save",false);f.Close();
        }
        log("PASS category add/update/delete/duplicate/search/rebind");
        using(var f=new frmTedarikciIslemleri())
        {
            Show(f);Set(f,"firma_adi","Test Firma");Set(f,"telefon","5551111111");Set(f,"yetkili_adsoyad","Test Yetkili");Set(f,"adres","Test adres");Call(f,"Save",false);
            Check(Count("tedarikciler")==1,"supplier insert");
            Edit(f,Value("SELECT id FROM tedarikciler"));Set(f,"mail","test@example.com");Call(f,"Save",true);
            f.Close();
        }
        log("PASS supplier add/update with optional null mail");
        using(var f=new frmMusteriIslemleri())
        {
            Show(f);Set(f,"ad_soyad","Test Müşteri");Set(f,"telefon","5552222222");Call(f,"Save",false);
            Check(Count("musteriler")==1,"customer insert");
            Edit(f,Value("SELECT id FROM musteriler"));Set(f,"firma_adi","Firma");Call(f,"Save",true);
            f.Close();
        }
        log("PASS customer add/update");
        var admin=new Session(Value("SELECT id FROM personeller WHERE yetki_id=1"),"Test Admin",1);
        using(var f=new frmPersonelIslemleri(admin))
        {
            Show(f);Set(f,"ad","Test");Set(f,"soyad","Personel");Set(f,"telefon","5553333333");Set(f,"kullanici_adi","personel");Set(f,"sifre","TestPassword123");Set(f,"yetki_id",2L);Call(f,"Save",false);
            Check(Count("personeller")==2,"personnel insert");
            long id=Value("SELECT id FROM personeller WHERE yetki_id=2");
            Edit(f,id);Set(f,"ad","Yeni");Call(f,"Save",true);
            Check(Db.Verify("TestPassword123",Db.Str(Db.Query("SELECT sifre FROM personeller WHERE id=@p0",id).Rows[0][0])),"password unchanged");
            Edit(f,id);Call(f,"Delete");Check(Count("personeller")==1,"personnel delete");
            f.Close();
        }
        log("PASS personnel add/update/delete/password preservation");
        long category=Value("SELECT kategori_id FROM kategoriler"),supplier=Value("SELECT id FROM tedarikciler");
        using(var f=new frmUrunIslemleri())
        {
            Show(f);Set(f,"urun_adi","Mouse");Set(f,"kategori_id",category);Set(f,"tedarikci_id",supplier);Set(f,"stok_adedi",25m);Set(f,"fiyat",159.99m);Call(f,"Save",false);
            Check(Count("urunler")==1,"product insert");
            long id=Value("SELECT urun_kodu FROM urunler");
            Edit(f,id);Set(f,"aciklama","Test");Call(f,"Save",true);
            Check(Value("SELECT fiyat FROM urunler")==15999,"money in cents");
            Field<TextBox>(f,"search").Text="mouse";Check(Field<DataGridView>(f,"grid").Rows.Count==1,"product search");f.Close();
        }
        log("PASS product add/update/combo/price/search");
        Expected(()=>Db.Exec("DELETE FROM kategoriler WHERE kategori_id=@p0",category),"referenced category");
        using(var f=new CustomerPicker()){Show(f);var search=Field<TextBox>(f,"search");search.Text="5552222222";Check(Field<DataGridView>(f,"grid").Rows.Count==1,"picker search");f.Close();}
        long code=Value("SELECT urun_kodu FROM urunler"),customer=Value("SELECT id FROM musteriler");
        using(var f=new frmAnaSayfa(admin))
        {
            Show(f);Field<MaskedTextBox>(f,"phone").Text="5552222222";Call(f,"FindCustomer");
            var products=Field<DataGridView>(f,"products");
            Select(products,code);Call(f,"AddItem");Call(f,"AddItem");
            var cart=Field<DataGridView>(f,"cart");Check(cart.Rows.Count==1&&Db.Number(cart.Rows[0].Cells["Qty"].Value)==2,"cart quantity");
            cart.Rows[0].Cells["Qty"].Value=7;Call(f,"Calculate");Call(f,"Sell");
            Check(Count("satislar")==1&&Value("SELECT stok_adedi FROM urunler")==18,"sale and stock");
            Check(cart.Rows.Count==0,"cart clear");f.Close();
        }
        log("PASS real sale form add/increment/commit/clear");
        Expected(()=>Db.Sale(customer,admin.Id,"",new[]{(code,19,15999L)}),"oversell rollback");
        Check(Count("satislar")==1&&Value("SELECT stok_adedi FROM urunler")==18,"rollback unchanged");
        using(var f=new frmStokuAzalanUrunler()){Show(f);Check(Field<DataGridView>(f,"grid").Rows.Count==1,"low stock");f.Close();}
        using(var f=new frmSatisDetaylari())
        {
            Show(f);Select(Field<DataGridView>(f,"sales"),Value("SELECT satis_id FROM satislar"));Call(f,"LoadDetails");Call(f,"Cancel");
            Check(Count("satislar")==0&&Count("satis_detaylari")==0&&Value("SELECT stok_adedi FROM urunler")==25,"cancel and restock");
            f.Close();
        }
        log("PASS oversell rollback/low stock/sale cancellation");
        using(var f=new BentoDashboard(admin)){Show(f);Call(f,"RefreshSummary");f.Close();}
        using(var f=new frmGiris()){Show(f);f.Close();}
        Db.Init();Check(Count("urunler")==1,"database persisted");
        log("PASS dashboard/login/database reinitialization");
    }
    internal static int Run(string report)
    {
        string dir=Path.Combine(Path.GetTempPath(),"StokTakipTest-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);Db.TestPath=Path.Combine(dir,"test.sqlite3");Ui.TestMode=true;
        var lines=new List<string>();
        try
        {
            Db.Init();
            Check(Version.Parse(Db.Str(Db.Query("SELECT sqlite_version()").Rows[0][0]))>=new Version(3,50,2),"native SQLite >= 3.50.2");
            Db.Exec("INSERT INTO personeller(ad,soyad,telefon,kullanici_adi,sifre,yetki_id) VALUES('Test','Admin','0000000000','admin',@p0,1)",Db.Password("TestPassword123"));
            Crud(lines.Add);
            lines.Add("ALL REGRESSION TESTS PASSED");return 0;
        }
        catch(Exception ex){lines.Add(ex.ToString());return 1;}
        finally
        {
            File.WriteAllLines(report,lines);
            SqliteConnection.ClearAllPools();
            try{Directory.Delete(dir,true);}catch{}
            Db.TestPath=null;Ui.TestMode=false;
        }
    }
}
