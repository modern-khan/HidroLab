using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;

namespace HidroLab {
    public sealed class FitStatistics {
        public int Count;public double Rmse,Mae,Bias;
        internal static FitStatistics Compare(ObservationSeries series,double[] predicted,int start,int end){
            if(end<=start)throw new InvalidDataException("Karşılaştırılabilir sıcaklık ölçümü bulunamadı.");
            var s=new FitStatistics{Count=end-start};
            for(int i=start;i<end;i++){double e=predicted[i]-series.Points[i].Temperature.Value;s.Rmse+=e*e;s.Mae+=Math.Abs(e);s.Bias+=e;}
            s.Rmse=Math.Sqrt(s.Rmse/s.Count);s.Mae/=s.Count;s.Bias/=s.Count;return s;
        }
        public string Display(){return Count+" ölçüm · RMSE "+Model.F(Rmse)+" °C · MAE "+Model.F(Mae)+" °C · model−ölçüm "+Model.F(Bias)+" °C";}
    }
    public sealed class CalibrationRecord {
        public string Parameter,Unit,FileHash,ModelVersion,DataVersion,FirstDate,HoldoutStart,LastDate,InputZone,ReferenceDate;
        public double Estimate,Lower,Upper,Original;
        public int DelayMinutes,SampleMinutes,TrainDays,BootstrapReplicates;
        public bool AtBoundary;
        public FitStatistics Before,Training,Holdout;
        static bool ValidStats(FitStatistics stats){
            return stats!=null&&stats.Count>0&&stats.Rmse>=0&&stats.Mae>=0&&!double.IsInfinity(stats.Rmse)&&!double.IsInfinity(stats.Mae)&&!double.IsNaN(stats.Bias)&&!double.IsInfinity(stats.Bias);
        }
        public void Check(){
            if(Parameter!="u"&&Parameter!="ach")throw new InvalidDataException("Kalibrasyon katsayısı tanınmıyor.");
            var p=Catalog.Data.parameters["climate."+Parameter];
            DateTime first,split,last;
            if(!(Lower>=p.range[0]&&Upper<=p.range[1]&&Estimate>=Lower&&Estimate<=Upper)||FileHash==null||FileHash.Length!=64||!FileHash.All(Uri.IsHexDigit)
                ||!ValidStats(Training)||!ValidStats(Holdout)||!ValidStats(Before)||string.IsNullOrEmpty(ModelVersion)||string.IsNullOrEmpty(DataVersion)
                ||!DateTime.TryParseExact(FirstDate,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out first)
                ||!DateTime.TryParseExact(HoldoutStart,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out split)
                ||!DateTime.TryParseExact(LastDate,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out last)||split<=first||split>last)
                throw new InvalidDataException("Kalibrasyon kaydının sınırları veya kaynağı geçersiz.");
        }
    }
    public sealed class CalibrationEvaluation {
        public double[] Predictions;
        public FitStatistics Statistics;
        public CalibrationRecord Record;
    }
    public static class CalibrationEngine {
        static double[] Predict(StudioCase scenario,ObservationSeries data,CancellationToken token,bool alignPlan=false){
            if(data.Points.Count==0)throw new InvalidDataException("Geçerli sıcaklık ölçümü bulunamadı.");
            var prediction=new double[data.Points.Count];var layout=LayoutResult.Solve(scenario);
            DateTime date=data.Points[0].LocalTime.Date;
            DateTime planStart=scenario.Harvest.Start();
            if((scenario.ModelRevision==8||alignPlan)&&date>=planStart&&date<planStart.AddYears(1))date=planStart;
            var engine=scenario.ModelRevision==8?new BioClimate(scenario,layout):null;
            var initial=new Celsius(scenario.House["start"]);
            int index=0;
            while(index<data.Points.Count){
                token.ThrowIfCancellationRequested();
                DateTime next=data.Points[index].LocalTime.Date;
                if(date<next){
                    if(engine!=null){engine.Advance(date,null,false);date=date.AddDays(1);continue;}
                    int days=Math.Min((next-date).Days,DateTime.DaysInMonth(date.Year,date.Month)-date.Day+1);
                    initial=Energy.OperatingDays(scenario,layout,date.Month,days,initial,null);date=date.AddDays(days);continue;
                }
                if(engine!=null&&!scenario.Harvest.YearRound&&date>=planStart.AddDays(scenario.Harvest.SeasonDays)&&date<planStart.AddYears(1))
                    throw new InvalidDataException("Ölçüm gününde sera işletme takviminde kapalı görünüyor. Pilot senaryosunun tarihlerini kontrol edin.");
                var day=engine!=null?engine.Advance(date,null,true).Trace:Energy.RunDay(scenario,layout,date.Month,initial);
                while(index<data.Points.Count&&data.Points[index].LocalTime.Date==date){
                    double position=data.Points[index].LocalTime.TimeOfDay.TotalHours*4;
                    int left=Math.Min(95,(int)Math.Floor(position));double fraction=position-left;
                    prediction[index++]=day.Indoor[left]*(1-fraction)+day.Indoor[left+1]*fraction;
                }
                initial=day.FinalTemperature;date=date.AddDays(1);
            }
            return prediction;
        }
        public static CalibrationEvaluation Compare(StudioCase scenario,ObservationSeries series,CancellationToken token){
            var prediction=Predict(scenario,series,token);
            return new CalibrationEvaluation{Predictions=prediction,Statistics=FitStatistics.Compare(series,prediction,0,prediction.Length)};
        }
        public static FitStatistics Validate(StudioCase scenario,ObservationSeries series){return Compare(scenario,series,CancellationToken.None).Statistics;}
        public static FitStatistics[] CompareVersions(StudioCase scenario,ObservationSeries series,CancellationToken token){
            return new[]{7,8}.Select(v=>FitStatistics.Compare(series,Predict(scenario.AsRevision(v),series,token,true),0,series.Points.Count)).ToArray();
        }
        // The loss table is computed once. Each resample draws whole local training days.
        static double Minimum(double[,] loss,int[] counts,double lower,double step){
            int n=loss.GetLength(0);var scores=new double[n];
            for(int i=0;i<n;i++)for(int d=0;d<counts.Length;d++)scores[i]+=loss[i,d]*counts[d];
            int best=Array.IndexOf(scores,scores.Min());double offset=0;
            if(best>0&&best<n-1){
                double curve=scores[best-1]-2*scores[best]+scores[best+1];
                if(curve>0)offset=Math.Max(-.5,Math.Min(.5,(scores[best-1]-scores[best+1])/(2*curve)));
            }
            return lower+(best+offset)*step;
        }
        public static CalibrationEvaluation Estimate(StudioCase scenario,ObservationSeries data,string parameter,CancellationToken token){
            if(parameter!="u"&&parameter!="ach")throw new ArgumentException("Örtü U veya sızıntı katsayısı seçin.");
            var dates=data.Points.Select(p=>p.LocalTime.Date).Distinct().ToArray();
            if(!data.Dated||dates.Length<4)throw new InvalidDataException("Katsayı tahmini için en az dört farklı günün tarih damgalı ölçümleri gerekir.");
            int trainingDays=Math.Min(dates.Length-1,Math.Max(3,(int)Math.Floor(dates.Length*.75)));
            int split=data.Points.FindIndex(p=>p.LocalTime.Date>=dates[trainingDays]);
            var groups=dates.Take(trainingDays).Select((d,i)=>new{d,i}).ToDictionary(x=>x.d,x=>x.i);
            var dayForPoint=data.Points.Take(split).Select(p=>groups[p.LocalTime.Date]).ToArray();
            var spec=Catalog.Data.parameters["climate."+parameter];
            double lower=spec.range[0].Value,upper=spec.range[1].Value;
            const int grid=49,replicates=400;
            double step=(upper-lower)/(grid-1);var losses=new double[grid,trainingDays];
            var trainSeries=new ObservationSeries();trainSeries.Points.AddRange(data.Points.Take(split));
            var totals=new double[grid];double original=scenario.House[parameter];
            for(int j=0;j<grid;j++){
                var prediction=Predict(scenario.WithHouseValue(parameter,lower+j*step),trainSeries,token);
                for(int i=0;i<split;i++){double e=prediction[i]-data.Points[i].Temperature.Value;losses[j,dayForPoint[i]]+=e*e;totals[j]+=e*e;}
            }
            if((totals.Max()-totals.Min())/split<.0001)throw new InvalidDataException("Veride bu katsayıyı ayırt edecek sıcaklık değişimi yok.");
            double estimate=Minimum(losses,Enumerable.Repeat(1,trainingDays).ToArray(),lower,step);
            var distribution=new double[replicates];var random=new Random(61);
            for(int r=0;r<replicates;r++){
                token.ThrowIfCancellationRequested();var counts=new int[trainingDays];
                for(int j=0;j<trainingDays;j++)counts[random.Next(trainingDays)]++;
                distribution[r]=Minimum(losses,counts,lower,step);
            }
            Array.Sort(distribution);
            var best=Compare(scenario.WithHouseValue(parameter,estimate),data,token);
            var before=Predict(scenario,data,token);
            best.Record=new CalibrationRecord{Parameter=parameter,Unit=spec.unit,Original=original,Estimate=estimate,
                Lower=Math.Min(estimate,distribution[(int)(.025*(replicates-1))]),Upper=Math.Max(estimate,distribution[(int)Math.Ceiling(.975*(replicates-1))]),
                AtBoundary=estimate<=lower+step*.01||estimate>=upper-step*.01,TrainDays=trainingDays,BootstrapReplicates=replicates,
                Before=FitStatistics.Compare(data,before,split,before.Length),Training=FitStatistics.Compare(data,best.Predictions,0,split),
                Holdout=FitStatistics.Compare(data,best.Predictions,split,best.Predictions.Length),
                FirstDate=dates[0].ToString("yyyy-MM-dd"),HoldoutStart=dates[trainingDays].ToString("yyyy-MM-dd"),LastDate=dates.Last().ToString("yyyy-MM-dd"),
                FileHash=data.FileHash,ModelVersion=scenario.ModelRevision+".0",DataVersion=Catalog.Data.dataVersion,
                InputZone=data.Options.InputIsTurkey?"Europe/Istanbul":"UTC dakika "+data.Options.UtcOffsetMinutes.ToString(CultureInfo.InvariantCulture),
                ReferenceDate=data.Options.ReferenceDate.ToString("yyyy-MM-dd"),DelayMinutes=data.Options.SensorDelayMinutes,SampleMinutes=data.Options.SampleMinutes};
            best.Record.Check();return best;
        }
    }
}
