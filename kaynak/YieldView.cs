using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace HidroLab {
    public sealed partial class StudioForm {
        void ShowHarvestCalibration(){
            if(s.Mushroom||s.ModelRevision!=8){MessageBox.Show(this,"Hasat eşiği kalibrasyonu için Model 8 ve bir bitki seçin.");return;}
            using(var d=HarvestDialog("Gerçek hasatlardan ısı toplamı")){
                d.Size=new Size(780,545);var t=Style.Table(1,5);Style.Row(t,63);Style.Row(t,41);Style.Row(t,-1);Style.Row(t,88);Style.Row(t,45);d.Controls.Add(t);
                t.Controls.Add(Style.Label("Her satıra bir partinin dikim ve ilk hasat tarihini yazın. ort_ic_C isteğe bağlıdır. Boş bırakılırsa iç sıcaklık, tesis ayarları ve tarihteki dış hava ile hesaplanır.",14),0,0);
                var bar=Bar();var load=Small("CSV aç",95);var run=Small("Eşiği hesapla",122);bar.Controls.Add(load);bar.Controls.Add(run);t.Controls.Add(bar,0,1);
                var raw=new TextBox{Multiline=true,Dock=DockStyle.Fill,ScrollBars=ScrollBars.Both,Text="dikim;ilk_hasat;ort_ic_C"+Environment.NewLine,AccessibleName="Hasat tarihleri CSV"};t.Controls.Add(raw,0,2);
                var info=Style.Label("En az bir parti gerekir. İki veya daha fazla yerel eşik varsa risk hesabı bunlardan örnekler.",13);t.Controls.Add(info,0,3);
                var footer=Bar();var use=Small("Senaryoya uygula",153);use.Enabled=false;footer.Controls.Add(use);t.Controls.Add(footer,0,4);ThermalOverride fitted=null;CancellationTokenSource active=null;
                raw.TextChanged+=(o,e)=>{fitted=null;use.Enabled=false;};
                load.Click+=(o,e)=>{using(var file=new OpenFileDialog{Filter="Hasat tarihleri (*.csv;*.txt)|*.csv;*.txt"})if(file.ShowDialog(d)==DialogResult.OK)try{raw.Text=File.ReadAllText(file.FileName);}catch(IOException ex){info.Text=ex.Message;}};
                run.Click+=async(o,e)=>{var snapshot=s.Snapshot();string content=raw.Text;var cts=new CancellationTokenSource();active=cts;var token=cts.Token;
                    raw.ReadOnly=true;load.Enabled=run.Enabled=use.Enabled=false;fitted=null;info.Text="Parti kayıtları hesaplanıyor…";
                    try{var r=await Task.Run(()=>HarvestCalibration.Fit(snapshot,content,token),token);if(d.IsDisposed)return;
                        fitted=r;info.Text=r.Provenance+Environment.NewLine+"Medyan "+Amt(r.First)+" °C·gün   ·   gözlenen aralık "+Amt(r.Samples.Min())+"–"+Amt(r.Samples.Max());use.Enabled=true;
                    }catch(OperationCanceledException){}catch(Exception ex){if(!d.IsDisposed)info.Text=ex.GetBaseException().Message;}
                    finally{active=null;cts.Dispose();if(!d.IsDisposed){raw.ReadOnly=false;load.Enabled=run.Enabled=true;}}};
                use.Click+=(o,e)=>{if(fitted!=null){s.ThermalOverrides[s.Plant.Plant]=fitted;d.DialogResult=DialogResult.OK;}};
                d.FormClosing+=(o,e)=>{if(active!=null)active.Cancel();};if(d.ShowDialog(this)==DialogResult.OK)BindAll();
            }
        }
        void ShowLightYield(){
            if(s.Mushroom||s.ModelRevision!=8){MessageBox.Show(this,"Işık yakalama hesabı için Model 8 ve bir bitki seçin.");return;}
            bool carbon=s.Bio["dynamicCarbon"]==1;
            using(var d=HarvestDialog("Verim yöntemlerini karşılaştır")){
                d.Size=new Size(790,610);var t=Style.Table(1,5);Style.Row(t,55);Style.Row(t,208);Style.Row(t,46);Style.Row(t,-1);Style.Row(t,44);d.Controls.Add(t);
                var note=Style.Label(carbon?"Dinamik karbon açık. Net karbon iki yöntemde de üretimi sınırlar. Erken ve geç LUE katsayıları devre dışıdır. Yenilebilir pay ve kuru madde oranı iki yöntem için de geçerlidir.":"Yakalanan ışık = yaprağa ulaşan fotonlar × (1 − exp(−k × LAI)). Erken ve geç LUE marul deneyinden gelir. Yenilebilir ve kuru madde paylarını ürününüze göre düzenleyin.",13);t.Controls.Add(note,0,0);
                var host=new Panel{Dock=DockStyle.Fill};t.Controls.Add(host,0,1);var pane=new InputPane(host);var values=new System.Collections.Generic.Dictionary<string,double>(s.LightParameters());
                var grid=Grid("Aynı koşullarda",s.YieldMethodName(false),s.YieldMethodName(true));t.Controls.Add(grid,0,3);
                foreach(var input in Catalog.Inputs("lightYield")){
                    var number=pane.Number(input,values[input.Key],x=>{values[input.Key]=x;grid.Rows.Clear();});
                    if(carbon&&(input.Key=="early"||input.Key=="late"))number.Enabled=false;
                }
                var settings=Bar();var use=new CheckBox{Text=carbon?"Net karbon eşdeğerini kullan":"Bu senaryoda ışık yakalamayı kullan",Checked=s.LightYield,AutoSize=true};var sample=new CheckBox{Text="Riskte hasat eşiğini örnekle",Checked=s.SampleThreshold,AutoSize=true};settings.Controls.Add(use);settings.Controls.Add(sample);t.Controls.Add(settings,0,2);
                Action compare=()=>{var test=s.Snapshot();test.LightByPlant[test.Plant.Plant]=values;test.LightYield=false;var a=LayoutResult.Solve(test);var simple=BioYear.Calculate(test,a,null,false);
                    test.LightYield=true;var light=BioYear.Calculate(test,a,null,false);grid.Rows.Clear();
                    grid.Rows.Add("Sezon ürünü (kg)",simple.Harvest.YieldText(simple.Harvest.Season.Low,simple.Harvest.Season.High),light.Harvest.YieldText(light.Harvest.Season.Low,light.Harvest.Season.High));
                    grid.Rows.Add("Yıl ürünü (kg)",simple.Harvest.YieldText(simple.Harvest.Year.Low,simple.Harvest.Year.High),light.Harvest.YieldText(light.Harvest.Year.Low,light.Harvest.Year.High));
                    grid.Rows.Add("Yıllık hasat turu",simple.Harvest.Year.Events.Count,light.Harvest.Year.Events.Count);};
                var buttons=Bar();buttons.Controls.Add(Small("Yeniden karşılaştır",158,compare));buttons.Controls.Add(Small("Senaryoya uygula",151,()=>{s.LightByPlant[s.Plant.Plant]=values;s.LightYield=use.Checked;s.SampleThreshold=sample.Checked;d.DialogResult=DialogResult.OK;}));
                t.Controls.Add(buttons,0,4);d.Shown+=(o,e)=>compare();if(d.ShowDialog(this)==DialogResult.OK)BindAll();
            }
        }
    }
}
