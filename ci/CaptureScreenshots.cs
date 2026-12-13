using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using HidroLab;

static class CaptureScreenshots {
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static void Render(StudioForm form,TabControl tabs,int index,string file){
        tabs.SelectedIndex=index;
        form.PerformLayout();tabs.PerformLayout();form.Refresh();
        for(int i=0;i<8;i++){Application.DoEvents();Thread.Sleep(35);}
        using(var bitmap=new Bitmap(form.ClientSize.Width,form.ClientSize.Height)){
            form.DrawToBitmap(bitmap,new Rectangle(Point.Empty,form.ClientSize));
            bitmap.Save(file,ImageFormat.Png);
        }
    }
    [STAThread]
    static int Main(string[] args){
        if(args.Length!=1)return 2;
        Thread.CurrentThread.CurrentCulture=Model.Culture;
        Thread.CurrentThread.CurrentUICulture=Model.Culture;
        Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        Directory.CreateDirectory(args[0]);
        using(var form=new StudioForm()){
            form.StartPosition=FormStartPosition.Manual;
            form.Location=new Point(0,0);form.ClientSize=new Size(1360,840);
            form.Show();Application.DoEvents();
            var tabs=(TabControl)typeof(StudioForm).GetField("tabs",Flags).GetValue(form);
            Render(form,tabs,0,Path.Combine(args[0],"sera-plani.png"));
            Render(form,tabs,1,Path.Combine(args[0],"iklim-enerji.png"));
            Render(form,tabs,4,Path.Combine(args[0],"hasat-plani.png"));
            Render(form,tabs,6,Path.Combine(args[0],"ekonomi.png"));
            var scenario=form.CurrentCase;
            scenario.House["tiers"]=2;scenario.LightYield=true;
            scenario.Bio["zones"]=2;scenario.Bio["dynamicCarbon"]=1;
            scenario.Bio["reservoirEnabled"]=1;
            scenario.Bio["co2Injection"]=0;
            typeof(StudioForm).GetMethod("BindAll",Flags).Invoke(form,null);
            Render(form,tabs,5,Path.Combine(args[0],"biyofizik.png"));
            // Disposal avoids a save prompt for the synthetic example.
        }
        return 0;
    }
}
