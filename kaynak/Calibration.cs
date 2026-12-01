using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;

namespace HidroLab {
    public sealed class FitStatistics {
        public int Count;public double Rmse,Mae,Bias;public string Unit="°C";
        internal static FitStatistics Compare(ObservationSeries series,double[] predicted,int start,int end){
            if(end<=start)throw new InvalidDataException("Karşılaştırılabilir ölçüm bulunamadı.");
            var s=new FitStatistics{Count=end-start,Unit=series.Unit};
            for(int i=start;i<end;i++){double e=predicted[i]-series.Points[i].Value;s.Rmse+=e*e;s.Mae+=Math.Abs(e);s.Bias+=e;}
            s.Rmse=Math.Sqrt(s.Rmse/s.Count);s.Mae/=s.Count;s.Bias/=s.Count;return s;
        }
        public string Display(){return Count+" ölçüm · RMSE "+Model.F(Rmse)+" "+Unit+" · MAE "+Model.F(Mae)+" "+Unit+" · model−ölçüm "+Model.F(Bias)+" "+Unit;}
    }
    public sealed class CalibrationRecord {
        public string Signal="temp";public string Parameter,Unit,FileHash,ModelVersion,DataVersion,FirstDate,HoldoutStart,LastDate,InputZone,ReferenceDate;
        public double Estimate,Lower,Upper,Original;
        public int DelayMinutes,SampleMinutes,TrainDays,BootstrapReplicates;
        public bool AtBoundary;
        public FitStatistics Before,Training,Holdout;
        static bool ValidStats(FitStatistics stats){
            return stats!=null&&stats.Count>0&&stats.Rmse>=0&&stats.Mae>=0&&!double.IsInfinity(stats.Rmse)&&!double.IsInfinity(stats.Mae)&&!double.IsNaN(stats.Bias)&&!double.IsInfinity(stats.Bias);
        }
        public void Check(){
            if(!CalibrationEngine.Keys(Signal).Contains(Parameter))throw new InvalidDataException("Kalibrasyon katsayısı tanınmıyor.");
            var p=CalibrationEngine.Spec(Parameter);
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
        public static string[] Keys(string signal){return signal=="temp"?new[]{"u","ach"}:signal=="rh"?new[]{"ach","outRh","dryRate","rsScale"}:signal=="energy"?new[]{"heatCOP","coolCOP","u","ach"}:new string[0];}
        public static Parameter Spec(string key){return Catalog.Data.parameters[(new[]{"dryRate","rsScale","outRh"}.Contains(key)?"bioInput.":"climate.")+key];}
        static StudioCase Change(StudioCase s,string key,double value){
            if(s.House.ContainsKey(key))return s.WithHouseValue(key,value);
            var test=s.AsRevision(s.ModelRevision);test.Bio=new Dictionary<string,double>(s.Bio);test.Bio[key]=value;return test;
        }
        static double Interpolate(double[] values,DateTime date){
            double pos=date.TimeOfDay.TotalHours*4;int index=(int)Math.Floor(pos);
            return values[index]+(values[index+1]-values[index])*(pos-index);
        }
        static double[] PredictSensor(StudioCase s,ObservationSeries data,CancellationToken cancel){
            if(s.ModelRevision!=8)throw new InvalidDataException("Nem ve sayaç kalibrasyonu Model 8 gerektirir.");
            var start=data.Points.Min(p=>(p.From??p.LocalTime).Date);var end=data.Points.Last().LocalTime.Date;
            if((end-start).TotalDays>3660)throw new InvalidDataException("Tek karşılaştırmada en fazla on yıllık ölçüm kullanın.");
            var plan=s.Harvest.Start();if(plan<=start&&start<plan.AddYears(1))start=plan;
            var engine=new BioClimate(s,LayoutResult.Solve(s));double total=0;
            var stamps=data.Points.Select(p=>p.LocalTime).Concat(data.Points.Where(p=>p.From.HasValue).Select(p=>p.From.Value)).Distinct().GroupBy(p=>p.Date).ToDictionary(g=>g.Key,g=>g.ToArray());
            var predicted=new Dictionary<DateTime,double>();
            for(var date=start;date<=end;date=date.AddDays(1)){
                cancel.ThrowIfCancellationRequested();DateTime[] times;bool keep=stamps.TryGetValue(date,out times);
                bool open=s.Harvest.YearRound||date<plan.AddDays(s.Harvest.SeasonDays);
                if(!open){if(keep)foreach(var stamp in times){if(data.Signal=="rh")throw new InvalidDataException("Nem ölçümü kapalı üretim gününe rastlıyor.");predicted[stamp]=total;}continue;}
                var d=engine.Advance(date,null,keep);
                if(keep)foreach(var stamp in times)predicted[stamp]=data.Signal=="rh"?Interpolate(d.Trace.Humidity,stamp):total+Interpolate(d.Trace.Meter,stamp);
                total+=d.Use.Total.Value;
            }
            return data.Points.Select(p=>predicted[p.LocalTime]-(p.From.HasValue?predicted[p.From.Value]:0)).ToArray();
        }
        static double[] Predict(StudioCase scenario,ObservationSeries data,CancellationToken token,bool alignPlan=false){
            if(data.Points.Count==0)throw new InvalidDataException("Geçerli ölçüm bulunamadı.");
            if(data.Signal!="temp")return PredictSensor(scenario,data,token);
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
        public static string Identifiability(StudioCase scenario,ObservationSeries series,CancellationToken token){
            var keys=Keys(series.Signal);var vectors=new List<double[]>();var notes=new List<string>();
            foreach(var key in keys){
                var p=Spec(key);double value=scenario.House.ContainsKey(key)?scenario.House[key]:scenario.Bio[key];
                double step=Math.Max(p.step.Value,Math.Abs(value)*.1);
                double a=Math.Max(p.range[0].Value,value-step),b=Math.Min(p.range[1].Value,value+step);
                var low=Predict(Change(scenario,key,a),series,token);var high=Predict(Change(scenario,key,b),series,token);
                vectors.Add(high.Zip(low,(x,y)=>(x-y)*step/(b-a)).ToArray());
            }
            for(int i=0;i<keys.Length;i++){
                var vec=vectors[i];double rms=Math.Sqrt(vec.Average(x=>x*x));
                if(rms<1e-5){notes.Add(keys[i]+" · bu ölçümde etkisiz");continue;}
                var linked=new List<string>();
                for(int j=0;j<keys.Length;j++)if(i!=j){
                    var v=vectors[j];double len=Math.Sqrt(vec.Sum(x=>x*x)*v.Sum(x=>x*x));
                    if(len>1e-8&&Math.Abs(vec.Zip(v,(x,y)=>x*y).Sum()/len)>.98)linked.Add(keys[j]);
                }
                notes.Add(keys[i]+" · yerel RMS tepki "+rms.ToString("G3",Model.Culture)+" "+series.Unit+(linked.Count==0?" · ayrı duyarlılık örüntüsü":" · birlikte ayırt edilmesi güç: "+string.Join(", ",linked)));
            }
            return "Tanımlanabilirlik · seçili veride yaklaşık %10 girdi değişimi (en az bir katalog adımı), diğer girdiler sabit.\r\n"+string.Join("\r\n",notes);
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
            if(!Keys(data.Signal).Contains(parameter))throw new ArgumentException("Bu ölçüm türüne uygun bir katsayı seçin.");
            var dates=data.Points.Select(p=>p.LocalTime.Date).Distinct().ToArray();
            if(!data.Dated||dates.Length<4)throw new InvalidDataException("Katsayı tahmini için en az dört farklı günün tarih damgalı ölçümleri gerekir.");
            int trainingDays=Math.Min(dates.Length-1,Math.Max(3,(int)Math.Floor(dates.Length*.75)));
            int split=data.Points.FindIndex(p=>p.LocalTime.Date>=dates[trainingDays]);
            var groups=dates.Take(trainingDays).Select((d,i)=>new{d,i}).ToDictionary(x=>x.d,x=>x.i);
            var dayForPoint=data.Points.Take(split).Select(p=>groups[p.LocalTime.Date]).ToArray();
            var spec=Spec(parameter);
            double lower=spec.range[0].Value,upper=spec.range[1].Value;
            const int grid=49,replicates=400;
            double step=(upper-lower)/(grid-1);var losses=new double[grid,trainingDays];
            var trainSeries=new ObservationSeries{Signal=data.Signal,Options=data.Options};trainSeries.Points.AddRange(data.Points.Take(split));
            var totals=new double[grid];double original=scenario.House.ContainsKey(parameter)?scenario.House[parameter]:scenario.Bio[parameter];
            for(int j=0;j<grid;j++){
                var prediction=Predict(Change(scenario,parameter,lower+j*step),trainSeries,token);
                for(int i=0;i<split;i++){double e=prediction[i]-data.Points[i].Value;losses[j,dayForPoint[i]]+=e*e;totals[j]+=e*e;}
            }
            if((totals.Max()-totals.Min())/split<.0001)throw new InvalidDataException("Veride bu katsayıyı ayırt edecek ölçüm değişimi yok.");
            double estimate=Minimum(losses,Enumerable.Repeat(1,trainingDays).ToArray(),lower,step);
            var distribution=new double[replicates];var random=new Random(61);
            for(int r=0;r<replicates;r++){
                token.ThrowIfCancellationRequested();var counts=new int[trainingDays];
                for(int j=0;j<trainingDays;j++)counts[random.Next(trainingDays)]++;
                distribution[r]=Minimum(losses,counts,lower,step);
            }
            Array.Sort(distribution);
            var best=Compare(Change(scenario,parameter,estimate),data,token);
            var before=Predict(scenario,data,token);
            best.Record=new CalibrationRecord{Parameter=parameter,Signal=data.Signal,Unit=spec.unit,Original=original,Estimate=estimate,
                Lower=Math.Min(estimate,distribution[(int)(.025*(replicates-1))]),Upper=Math.Max(estimate,distribution[(int)Math.Ceiling(.975*(replicates-1))]),
                AtBoundary=estimate<=lower+step*.01||estimate>=upper-step*.01,TrainDays=trainingDays,BootstrapReplicates=replicates,
                Before=FitStatistics.Compare(data,before,split,before.Length),Training=FitStatistics.Compare(data,best.Predictions,0,split),
                Holdout=FitStatistics.Compare(data,best.Predictions,split,best.Predictions.Length),
                FirstDate=dates[0].ToString("yyyy-MM-dd"),HoldoutStart=dates[trainingDays].ToString("yyyy-MM-dd"),LastDate=dates.Last().ToString("yyyy-MM-dd"),
                FileHash=data.FileHash,ModelVersion=scenario.ModelRevision==8?Catalog.Data.modelVersion:"7.0",DataVersion=Catalog.Data.dataVersion,
                InputZone=data.Options.InputIsTurkey?"Europe/Istanbul":"UTC dakika "+data.Options.UtcOffsetMinutes.ToString(CultureInfo.InvariantCulture),
                ReferenceDate=data.Options.ReferenceDate.ToString("yyyy-MM-dd"),DelayMinutes=data.Options.SensorDelayMinutes,SampleMinutes=data.Options.SampleMinutes};
            best.Record.Check();return best;
        }
    }
}
