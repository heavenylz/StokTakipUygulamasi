namespace StokTakipUygulamasi;
static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        try
        {
            SQLitePCL.Batteries_V2.Init();
            if(args.Length==2 && args[0]=="--self-test") return RegressionTests.Run(args[1]);
            Application.ThreadException += (_,e)=>Ui.Report(e.Exception);
            Db.Init();
            while(true)
            {
                using var login=new frmGiris();
                if(login.ShowDialog()!=DialogResult.OK || login.User is not Session user)return 0;
                using var dashboard=new BentoDashboard(user);
                dashboard.ShowDialog();
                if(!dashboard.SignOut)return 0;
            }
        }
        catch(Exception ex){Ui.Report(ex,"Başlatma hatası");return 1;}
    }
}
