using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace HidroLab {
    public sealed partial class StudioForm {
        void ShowCalibrationDialog(){
            using(var d=HarvestDialog("Saha kalibrasyonu")){
                d.Size=new Size(940,670);d.MinimumSize=new Size(740,540);
                var root=Style.Table(1,6);Style.Row(root,38);Style.Row(root,60);Style.Row(root,43);Style.Row(root,77);Style.Row(root,-1);Style.Row(root,42);
                d.Controls.Add(root);
                var open=Small("CSV yükle",108);var template=Small("Boş CSV şablonu",145);
                var fileBar=Bar();fileBar.Controls.Add(open);fileBar.Controls.Add(template);
                var channel=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=156,AccessibleName="Ölçüm türü"};
                channel.Items.AddRange(new[]{"İç sıcaklık (°C)","Bağıl nem (%)","Elektrik sayacı (kWh)"});channel.SelectedIndex=0;fileBar.Controls.Add(channel);
                Func<string> signal=()=>new[]{"temp","rh","energy"}[channel.SelectedIndex];
                var fileName=Style.Label("Ölçüm dosyası",13);fileName.AutoSize=true;fileName.Margin=new Padding(10,8,0,0);fileBar.Controls.Add(fileName);root.Controls.Add(fileBar,0,0);
                var inputs=Style.Table(5,2);foreach(float w in new[]{27,14,19,20,20})Style.Column(inputs,w);Style.Row(inputs,23);Style.Row(inputs,-1);
                var zone=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Dock=DockStyle.Fill};
                zone.Items.AddRange(new object[]{"Türkiye yerel saati","UTC","Sabit UTC farkı"});zone.SelectedIndex=0;
                var offset=new NumericUpDown{Minimum=-14,Maximum=14,Increment=.25m,DecimalPlaces=2,Value=3,Dock=DockStyle.Fill,Enabled=false};
                var delay=new NumericUpDown{Minimum=-1440,Maximum=1440,Value=0,Dock=DockStyle.Fill};
                var frequency=new NumericUpDown{Minimum=1,Maximum=1440,Value=60,Dock=DockStyle.Fill};
                var reference=new DateTimePicker{Format=DateTimePickerFormat.Short,Dock=DockStyle.Fill,Value=new DateTime(s.Harvest.Start().Year,s.Month,1)};
                var editors=new Control[]{zone,offset,delay,frequency,reference};
                string[] fieldNames={"Dosyanın saat dilimi","UTC farkı (sa)","Sensör gecikmesi (dk)","Kayıt aralığı (dk)","Saat satırlarının tarihi"};
                for(int i=0;i<editors.Length;i++){inputs.Controls.Add(Style.Label(fieldNames[i],12,true),i,0);editors[i].AccessibleName=fieldNames[i];inputs.Controls.Add(editors[i],i,1);}
                root.Controls.Add(inputs,0,1);
                var commands=Bar();var parameter=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=180,AccessibleName="Tahmin edilecek katsayı"};
                Action resetParameters=()=>{parameter.Items.Clear();foreach(var key in CalibrationEngine.Keys(signal()))parameter.Items.Add(CalibrationEngine.Spec(key).name+" ("+key+")");parameter.SelectedIndex=0;};
                resetParameters();
                var compare=Small("Karşılaştır",110);var fitButton=Small("Katsayıyı tahmin et",155);
                commands.Controls.Add(parameter);commands.Controls.Add(compare);commands.Controls.Add(fitButton);root.Controls.Add(commands,0,2);
                var info=new TextBox{Multiline=true,ReadOnly=true,BorderStyle=BorderStyle.None,BackColor=Color.White,Dock=DockStyle.Fill,ScrollBars=ScrollBars.Vertical,AccessibleName="Kalibrasyon sonucu",
                    Text="Tarih ve saat içeren ölçümleri yükleyin. Saat farkı yazılı zaman damgaları önceliklidir. Pozitif gecikme kayıt saatinden çıkartılır. Eksik değerler atlanır. Katsayı tahmininde son günler doğrulamaya ayrılır. Dış hava, ilin aylık temsilî günüdür."};
                root.Controls.Add(info,0,3);
                var pages=new TabControl{Dock=DockStyle.Fill};var preview=new TabPage("Ölçümler");var history=new TabPage("Senaryodaki kayıtlar");pages.TabPages.Add(preview);pages.TabPages.Add(history);
                var grid=Grid("Türkiye saati","Ölçülen (°C)","Model (°C)","Model − ölçüm (°C)");preview.Controls.Add(grid);
                var records=Grid("Katsayı","Tahmin","%95 aralık","Eğitim / ayrılan günler","Ayrılan RMSE","Model / veri");
                foreach(var rec in s.Calibrations)records.Rows.Add(rec.Parameter+" · "+rec.Unit,Model.F(rec.Estimate),Model.F(rec.Lower)+" – "+Model.F(rec.Upper),rec.FirstDate+" / "+rec.HoldoutStart,rec.Holdout.Display(),rec.ModelVersion+" / "+rec.DataVersion);
                history.Controls.Add(records);root.Controls.Add(pages,0,4);
                var footer=Bar();var apply=Small("Senaryoya uygula",155);footer.Controls.Add(apply);root.Controls.Add(footer,0,5);
                string path=null;CalibrationRecord pending=null;bool busy=false;
                using(var cancellation=new CancellationTokenSource()){
                    Action state=()=>{
                        apply.Enabled=!busy&&pending!=null;compare.Enabled=fitButton.Enabled=!busy&&path!=null;
                        open.Enabled=template.Enabled=parameter.Enabled=channel.Enabled=inputs.Enabled=!busy;
                    };
                    Action invalidate=()=>{pending=null;grid.Rows.Clear();if(path!=null)info.Text="Güncel ayarlarla karşılaştırın veya katsayıyı tahmin edin.";state();};
                    Func<bool,Task> run=async estimate=>{
                        if(busy||path==null)return;
                        var opts=new CalibrationOptions{Signal=signal(),InputIsTurkey=zone.SelectedIndex==0,UtcOffsetMinutes=zone.SelectedIndex==1?0:(int)(offset.Value*60),
                            SensorDelayMinutes=(int)delay.Value,SampleMinutes=(int)frequency.Value,ReferenceDate=reference.Value.Date};
                        string key=CalibrationEngine.Keys(opts.Signal)[parameter.SelectedIndex],selectedPath=path;
                        var serializer=new System.Web.Script.Serialization.JavaScriptSerializer();
                        var snapshot=serializer.Deserialize<StudioCase>(serializer.Serialize(s));
                        var token=cancellation.Token;busy=true;pending=null;state();info.Text=estimate?"Günlere göre katsayı ve belirsizlik hesaplanıyor…":"Ölçümler zaman eksenine yerleştiriliyor…";
                        string ident=null;
                        try{
                            ObservationSeries series=null;FitStatistics[] paired=null;
                            var result=await Task.Run(()=>{
                                series=ObservationSeries.Parse(File.ReadAllText(selectedPath),opts);
                                if(series.Points.Count==0)throw new InvalidDataException("Geçerli ölçüm bulunamadı. "+series.Diagnosis()+" "+string.Join(" · ",series.Rejected.Take(2)));
                                ident=CalibrationEngine.Identifiability(snapshot,series,token);
                                if(!estimate&&series.Dated&&series.Signal=="temp")paired=CalibrationEngine.CompareVersions(snapshot,series,token);
                                return estimate?CalibrationEngine.Estimate(snapshot,series,key,token):CalibrationEngine.Compare(snapshot,series,token);
                            },token);
                            if(d.IsDisposed||token.IsCancellationRequested)return;
                            pending=result.Record;grid.Rows.Clear();for(int j=1;j<4;j++)grid.Columns[j].HeaderText=new[]{"Ölçüm","Model","Model − ölçüm"}[j-1]+" ("+series.Unit+")";
                            for(int i=0;i<Math.Min(series.Points.Count,500);i++){var point=series.Points[i];grid.Rows.Add(point.LocalTime.ToString("dd.MM.yyyy HH:mm"),Model.F(point.Value),Model.F(result.Predictions[i]),Model.F(result.Predictions[i]-point.Value));}
                            info.Text=series.Diagnosis()+(series.Points.Count>500?" · İlk 500 satır gösteriliyor.":"")+(series.Rejected.Count>0?" · "+string.Join(", ",series.Rejected.Take(2)):"");
                            if(pending==null)info.AppendText("\r\n"+result.Statistics.Display());
                            else info.AppendText("\r\n"+key+" = "+Model.F(pending.Estimate)+" "+pending.Unit+" · Gün bloklarından yaklaşık %95 aralık "+Model.F(pending.Lower)+" – "+Model.F(pending.Upper)+(pending.AtBoundary?" · Arama sınırında":"")
                                +"\r\n"+pending.HoldoutStart+" ve sonrası · "+pending.Holdout.Display()+" · Önceki RMSE "+Model.F(pending.Before.Rmse)+" "+series.Unit);
                            if(paired!=null)info.AppendText("\r\n"+(ModelAudit.Independent(snapshot,series)?"Ayrı ölçüm dönemi":"Kalibrasyonla örtüşen ölçümler")+" · Model 7 "+paired[0].Display()+"\r\nModel 8 "+paired[1].Display());
                            info.AppendText("\r\n"+ident);pages.SelectedTab=preview;
                        }catch(OperationCanceledException){}catch(Exception ex){if(!d.IsDisposed)info.Text=ex.GetBaseException().Message+(ident==null?"":Environment.NewLine+ident);}
                        finally{busy=false;if(!d.IsDisposed)state();}
                    };
                    open.Click+=async(o,e)=>{using(var picker=new OpenFileDialog{Filter="Ölçüm verileri (*.csv;*.txt)|*.csv;*.txt"}){
                        if(picker.ShowDialog(d)!=DialogResult.OK)return;path=picker.FileName;fileName.Text=Path.GetFileName(path);}await run(false);};
                    template.Click+=(o,e)=>{using(var save=new SaveFileDialog{Filter="CSV (*.csv)|*.csv",FileName="sera-olcum-sablonu.csv"}){
                        if(save.ShowDialog(d)!=DialogResult.OK)return;
                        try{var text=new StringBuilder("zaman;"+(signal()=="temp"?"sicaklik_C":signal()=="rh"?"nem_pct":"sayac_kwh")+"\r\n");
                            for(int h=0;h<24;h++)text.AppendLine(reference.Value.Date.AddHours(h).ToString("yyyy-MM-dd HH:mm",CultureInfo.InvariantCulture)+";");
                            File.WriteAllText(save.FileName,text.ToString(),new UTF8Encoding(true));info.Text="Şablon kaydedildi. Ölçüm sütununu doldurun. Elektrikte sayac_kwh toplam endeks, aralik_kwh biten kayıt aralığının tüketimidir.";
                        }catch(Exception ex){info.Text=ex.Message;}
                    }};
                    channel.SelectedIndexChanged+=(o,e)=>{resetParameters();invalidate();info.Text=signal()=="energy"?"sayac_kwh kümülatif endekstir. aralik_kwh önceki kayıt aralığının tüketimidir. Sıfırlamada yeni bir seri başlar.":"Seçtiğiniz ölçüm türünde CSV yükleyin veya açık dosyayı karşılaştırın.";};
                    zone.SelectedIndexChanged+=(o,e)=>{offset.Enabled=zone.SelectedIndex==2;invalidate();};offset.ValueChanged+=(o,e)=>invalidate();
                    delay.ValueChanged+=(o,e)=>invalidate();frequency.ValueChanged+=(o,e)=>invalidate();reference.ValueChanged+=(o,e)=>invalidate();parameter.SelectedIndexChanged+=(o,e)=>invalidate();
                    compare.Click+=async(o,e)=>await run(false);fitButton.Click+=async(o,e)=>await run(true);
                    apply.Click+=(o,e)=>{if(pending!=null){s.ApplyCalibration(pending);d.DialogResult=DialogResult.OK;}};
                    d.FormClosing+=(o,e)=>cancellation.Cancel();state();
                    if(d.ShowDialog(this)==DialogResult.OK)BindAll();
                }
            }
        }
    }
}
