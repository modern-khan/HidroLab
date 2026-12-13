using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HidroLab {
    public sealed partial class StudioForm {
        static string AnnualFitText(LayoutResult plan,DayFit result){
            return plan.Sites==0?"Yer yok":result==null?"Ölçüm gerekli":result.AnnualMeanScore+" / 100";
        }
        string SettingsFitText(){
            if(s.Mushroom)return s.Fungus.Score(s.ModelRevision)+" / 100";
            return crop.Error==null?crop.Total+" / 100":"Ölçüm gerekli";
        }
        void ShowFitBreakdown(){
            if(layout.Sites==0){tabs.SelectedTab=planPage;return;}
            if(fit==null){tabs.SelectedTab=culturePage;return;}
            var year=energy.BioYear;
            using(var d=HarvestDialog("Uyum puanları nasıl hesaplanıyor?")){
                d.Size=new Size(845,615);d.MinimumSize=new Size(620,420);
                var body=Style.Table(1,4);d.Controls.Add(body);
                bool tank=year!=null&&!s.Mushroom&&s.Bio["reservoirEnabled"]==1;
                Style.Row(body,42);Style.Row(body,tank?112:78);Style.Row(body,-1);Style.Row(body,42);
                var title=Style.Label("Ayar uyumu  "+SettingsFitText()+"      •      Yıllık simülasyon  "+AnnualFitText(layout,fit),18,true);
                title.BackColor=Color.FromArgb(233,243,230);title.Padding=new Padding(10,0,0,0);body.Controls.Add(title,0,0);
                var note=Style.Label("",14);
                DataGridView grid;
                if(year==null){
                    note.Text="Ayar puanı girilen koşullara aittir. Model 7 her ayın temsilî gününde iç sıcaklığı simüle eder. Yıllık puan, aylık puanların ay uzunluklarına göre ağırlıklı ortalamasıdır.";
                    grid=Grid("Temsilî ay","Gün sayısı","Uyum / 100");
                    for(int m=0;m<12;m++)grid.Rows.Add(Ankara.Months[m],Ankara.Days[m],fit.MonthlyScores[m]);
                }else{
                    note.Text=(s.Mushroom?"Ayar puanı seçili evrenin girilen değerlerini karşılaştırır. Yıl içinde evreye göre oda koşulları değişir. Başlangıç substrat nemi oda puanına katılmaz.":
                        "Ayar puanı girdiğiniz değerleri karşılaştırır. Yıl içinde sera sıcaklığı ve nemi simülasyondaki değerleriyle hesaba girer.")+
                        "\nYıllık puan "+year.Electricity.OperatingDays+" açık günün ortalamasıdır. Aylık değerler simülasyon ortalamalarıdır.";
                    if(tank)note.Text+="\nTank derişimleri 15 dakikada bir değerlendirilir. En az bir elementin alt sınırın altında kaldığı gün sayısı "+year.Days.Count(x=>x.Operating&&x.NutrientShortfall)+".";
                    grid=Grid("Dönem","Açık gün","İç hava °C","Nem %","CO₂ ppm","Uygun sıcaklık sa/gün","Uyum / 100");
                    grid.ColumnHeadersHeight=44;grid.ColumnHeadersDefaultCellStyle.WrapMode=DataGridViewTriState.True;
                    grid.Columns[5].FillWeight=135;
                    foreach(var group in year.Days.GroupBy(x=>new DateTime(x.Date.Year,x.Date.Month,1))){
                        string monthName=group.Key.ToString("MMM yyyy",Model.Culture);
                        var open=group.Where(x=>x.Operating).ToList();
                        if(open.Count==0){grid.Rows.Add(monthName,0,"—","—","—","—","Kapalı");continue;}
                        grid.Rows.Add(monthName,open.Count,Model.F(open.Average(x=>x.MeanT)),Model.F(open.Average(x=>x.Rh)),
                            Model.F(open.Average(x=>x.Co2)),Model.F(open.Average(x=>x.AirHours)),Model.F(open.Average(x=>x.Fit)));
                    }
                }
                grid.AccessibleName="Aylara göre simülasyon uyumu";grid.ClearSelection();
                body.Controls.Add(note,0,1);body.Controls.Add(grid,0,2);
                var actions=Bar();body.Controls.Add(actions,0,3);
                actions.Controls.Add(Small("Ayarları incele",142,()=>{d.Close();tabs.SelectedTab=culturePage;}));
                actions.Controls.Add(Small("İklim ve enerji",142,()=>{d.Close();tabs.SelectedTab=climatePage;}));
                var close=Small("Kapat",90,()=>d.Close());actions.Controls.Add(close);d.CancelButton=close;
                d.ShowDialog(this);
            }
        }
    }
}
