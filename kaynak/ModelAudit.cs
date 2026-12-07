using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace HidroLab {
    public static class ModelAudit {
        static string F(double x){return double.IsNaN(x)?"Ölçüm gerekli":x.ToString("N2",Model.Culture);}
        static double Mass(HarvestResult h){return h.YieldMissing?double.NaN:(h.Season.Low+h.Season.High)/2;}
        public static List<string[]> Compare(StudioCase scenario,CancellationToken cancel){
            var previous=scenario.AsRevision(7);var current=scenario.AsRevision(8);var a=LayoutResult.Solve(current);
            var legacyPower=ElectricityCalendar.Calculate(previous,a);cancel.ThrowIfCancellationRequested();
            var oldFit=DayFit.EvaluateYear(previous,a,Energy.Run(previous,a));var oldHarvest=Harvest.Estimate(previous,a,oldFit);
            var next=BioYear.Calculate(current,a,null,false,cancel);
            var rows=new List<string[]>();Action<string,double,double,string> add=(label,x,y,reason)=>rows.Add(new[]{label,F(x),F(y),F(y-x),reason});
            add("Açık günde ortalama kWh",legacyPower.AverageOperatingDay.Value,next.Electricity.AverageOperatingDay.Value,"Nem kontrolü, terleme ve yoğuşmanın ısısı günlük ısıtma ve cihaz enerjisine giriyor.");
            add("Sezon elektriği (kWh)",legacyPower.Season.Total.Value,next.Electricity.Season.Total.Value,"Sezonun açık günlerinde ürün evresi, su buharı ve ısı birlikte taşınıyor.");
            add("Yıl elektriği (kWh)",legacyPower.Year.Total.Value,next.Electricity.Year.Total.Value,"Birbirini izleyen partilerin ve mevsimlerin değişen gizli ısı yükleri yıl boyunca birikiyor.");
            add("Sezon ürünü, orta değer (kg)",Mass(oldHarvest),Mass(next.Harvest),current.Mushroom?"Substratın kalan suyu, kuru maddesi ve flaş koşulları ürün kütlesini sınırlıyor.":"Parti boyunca ölçüt bazlı büyüme tepkileri ile yeni hasat tarihleri ürün miktarını değiştiriyor.");add("Yılda hasat turu",oldHarvest.Year.Events.Count,next.Harvest.MissingFungusBE?double.NaN:next.Harvest.Year.Events.Count,current.Mushroom?"Flaş olgunluğu sıcaklık, nem ve parti evresine bağlı ilerliyor.":"İlk ve sonraki hasatları sera içinde biriken ısı toplamı belirliyor.");
            rows.Add(new[]{"Duyarlılık · Model 8","Başlangıç","Değişen girdi","Çıktı farkı","Değişimin mekanizması"});
            foreach(string key in new[]{"u","ach"}){
                var input=Catalog.InputFor("climate",key);double orig=current.House[key];
                double changed=Math.Min(input.Max,orig+Math.Max(input.Step,orig*.1));
                if(changed==orig)changed=Math.Max(input.Min,orig-Math.Max(input.Step,orig*.1));
                var test=BioYear.Calculate(current.WithHouseValue(key,changed),a,null,false,cancel);
                string descriptor=key.ToUpperInvariant()+" "+Model.F(orig)+" → "+Model.F(changed)+" "+input.Unit;
                add(descriptor+" · yıllık kWh",next.Electricity.Year.Total.Value,test.Electricity.Year.Total.Value,key=="u"?"Örtü iletimindeki değişim ısıtma ve soğutma yükünü etkiler.":"Dış hava değişimi duyulur ısıyı ve iç nemi etkiler.");
                add(descriptor+" · sezon kg",Mass(next.Harvest),Mass(test.Harvest),"Değişen iç iklim ürünün günlük tepkisini ve hasat takvimini etkiler.");
            }
            string bioKey=current.Mushroom?"rewater":"laiScale";var bio=current.Snapshot();double before=bio.Bio[bioKey];
            double step=current.Mushroom?.25:.1;double altered=Math.Min(Catalog.InputFor("bioInput",bioKey).Max,before+step);if(altered==before)altered=before-step;
            bio.Bio[bioKey]=altered;var stress=BioYear.Calculate(bio,a,null,false,cancel);
            string changedInput=Catalog.InputFor("bioInput",bioKey).Name+" "+Model.F(before)+" → "+Model.F(altered);
            add(changedInput+" · sezon kg",Mass(next.Harvest),Mass(stress.Harvest),current.Mushroom?"Flaş arası geri verilen su, sonraki ürünün su sınırını etkiler.":"Yaprak alanı ışık yakalamayı, terlemeyi ve iç iklimi etkiler.");
            return rows;
        }
        public static bool Independent(StudioCase s,ObservationSeries series){
            if(!series.Dated||series.Points.Count<2)return false;
            Func<string,string,bool> overlaps=(first,last)=>series.Points.Any(p=>{
                var a=(p.From??p.LocalTime).ToString("yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture);
                var b=p.LocalTime.ToString("yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture);
                return string.CompareOrdinal(a,last)<=0&&string.CompareOrdinal(first,b)<=0;});
            return !s.ThermalOverrides.Values.Any(t=>t.FirstDate!=null&&overlaps(t.FirstDate,t.LastDate))
                &&!s.Calibrations.Any(r=>r.FileHash==series.FileHash||overlaps(r.FirstDate,r.LastDate));
        }
    }
}
