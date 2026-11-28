using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using HidroLab;

static class CalibrationChecks {
    public static void Run(Action<string,bool,string> check){
        var options=new CalibrationOptions{ReferenceDate=new DateTime(2026,1,1),SampleMinutes=60,SensorDelayMinutes=15};
        var tz=ObservationSeries.Parse("zaman;sicaklik_C\n2026-01-01T21:15:00Z;20,5\n2026-01-02T01:15:00+03:00;21\n2026-01-02T01:15:00+03:00;21\n2026-01-02 02:15;NA\n2026-01-02 03:15;18\nbozuk;17",options);
        check("UTC → Ankara, gecikme, eksikler ve yinelenen ölçüm",tz.Dated&&tz.Points.Count==3&&tz.Points[0].LocalTime==new DateTime(2026,1,2)&&tz.Missing==1&&tz.GapSlots==1&&tz.Duplicates==1&&tz.Rejected.Count==1,tz.Diagnosis());
        var clash=ObservationSeries.Parse("00:30;20\n00:30;21\n24:00;23",new CalibrationOptions{ReferenceDate=new DateTime(2026,1,1)});
        check("Saatlik eski CSV ve çelişkili eşzamanlı örnek",!clash.Dated&&clash.Points.Count==1&&clash.Points[0].LocalTime==new DateTime(2026,1,2),clash.Diagnosis());
        var truth=new StudioCase{ModelRevision=7};truth.House["heat"]=0;truth.House["cool"]=0;truth.House["u"]=5.5;
        var layout=LayoutResult.Solve(truth);var temperature=new Celsius(truth.House["start"]);
        var csv=new StringBuilder("zaman,sicaklik_C\n");
        for(int d=0;d<8;d++){
            DateTime date=new DateTime(2026,1,29).AddDays(d);var day=Energy.RunDay(truth,layout,date.Month,temperature);temperature=day.FinalTemperature;
            for(int h=0;h<24;h++)csv.AppendLine(date.AddHours(h).ToString("yyyy-MM-dd HH:mm",CultureInfo.InvariantCulture)+","+day.Indoor[h*4].ToString("R",CultureInfo.InvariantCulture));
        }
        var data=ObservationSeries.Parse(csv.ToString(),new CalibrationOptions());
        var trial=new StudioCase{ModelRevision=7};trial.House["heat"]=0;trial.House["cool"]=0;trial.House["u"]=3;
        var estimate=CalibrationEngine.Estimate(trial,data,"u",CancellationToken.None);
        var rec=estimate.Record;
        check("Sentetik U katsayısı geri kazanımı",Math.Abs(rec.Estimate-5.5)<.04&&rec.Lower<=rec.Estimate&&rec.Upper>=rec.Estimate,"U="+Model.F(rec.Estimate));
        check("Eğitim ve sonraki günlerde bağımsız hata hesabı",rec.TrainDays==6&&rec.Training.Count==144&&rec.Holdout.Count==48&&rec.Holdout.Rmse<rec.Before.Rmse&&trial.House["u"]==3,rec.Holdout.Display());
        foreach(var point in data.Points.Skip(144))point.Temperature=new Celsius(point.Temperature.Value+2);
        var changed=CalibrationEngine.Estimate(trial,data,"u",CancellationToken.None).Record;
        check("Ayrılan son günler katsayıyı etkilemez",Math.Abs(changed.Estimate-rec.Estimate)<1e-10&&changed.Holdout.Rmse>1.8,"");
        trial.ApplyCalibration(rec);var path=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".sera");
        try{StudioCase.Save(path,trial);var loaded=StudioCase.Load(path);var saved=loaded.Calibrations.Single();
            check("Katsayı, belirsizlik, zaman ayarı ve ölçüm izi .sera içinde",saved.FileHash==data.FileHash&&saved.Lower==rec.Lower&&loaded.House["u"]==rec.Estimate&&saved.ModelVersion=="7.0","");
        }finally{if(File.Exists(path))File.Delete(path);}
    }
}
