using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace HidroLab {
    public sealed class BioYear {
        public readonly List<BioDay> Days=new List<BioDay>();
        public EnergyResult Display;public BioDay Selected;
        public HarvestResult Harvest;public ElectricityCalendar Electricity;public DayFit Fit;
        public static EnergyResult EnergyWithSensitivity(StudioCase s,LayoutResult layout){
            var baseline=Calculate(s,layout);var output=baseline.Display;
            double du=s.House["uUncertainty"]/100,dt=s.House["tempUncertainty"];
            double dr=s.Mushroom?Mycology.Profiles[s.Fungus.Species].RespUncertaintyPct/100:0;
            if(!baseline.Selected.Operating||(du==0&&dt==0&&dr==0))return output;
            var date=baseline.Selected.Date;var end=new DateTime(date.Year,date.Month,DateTime.DaysInMonth(date.Year,date.Month));
            if(end>baseline.Electricity.YearEnd)end=baseline.Electricity.YearEnd;
            if(!s.Harvest.YearRound&&end>baseline.Harvest.SeasonEnd)end=baseline.Harvest.SeasonEnd;
            foreach(double u in (du==0?new[]{1.0}:new[]{1-du,1+du}))
            foreach(double offset in (dt==0?new[]{0.0}:new[]{-dt,dt}))
            foreach(double respiration in (dr==0?new[]{1.0}:new[]{1-dr,1+dr})){
                var test=s.WithHouseValue("u",Math.Max(.01,s.House["u"]*u));test.House["shift"]+=offset;test.RespirationScale=Math.Max(0,respiration);
                var model=new BioClimate(test,layout);double sum=0;
                for(var day=baseline.Harvest.Start;day<=end;day=day.AddDays(1)){
                    var use=model.Advance(day,null,false).Use;if(day>=date)sum+=use.Total.Value;
                }
                output.MonthlyLow=Math.Min(output.MonthlyLow,sum);output.MonthlyHigh=Math.Max(output.MonthlyHigh,sum);
            }
            return output;
        }
        public static BioYear Calculate(StudioCase s,LayoutResult layout,ObservedWeather[] weather=null,bool capture=true,CancellationToken cancel=default(CancellationToken)){
            var engine=new BioClimate(s,layout);var result=new BioYear{Harvest=engine.Harvest,Electricity=ElectricityCalendar.Empty(s.Harvest)};
            var end=result.Harvest.YearEnd;DateTime start=result.Harvest.Start;
            if(weather!=null&&weather.Length!=(end-start).Days+1)throw new ArgumentException("Günlük iklim dizisinin uzunluğu takvimle uyuşmuyor.");
            var scores=new double[12];var counts=new int[12];double scoreSum=0;
            double selectedMonthUse=0;int selectedDays=0;
            for(DateTime date=start;date<=end;date=date.AddDays(1)){
                cancel.ThrowIfCancellationRequested();bool season=date<=result.Harvest.SeasonEnd,open=season||s.Harvest.YearRound;
                BioDay d;
                if(open){
                    bool select=capture&&result.Selected==null&&date.Month==s.Month;
                    d=engine.Advance(date,weather==null?null:weather[(date-start).Days],select);
                    if(select){result.Selected=d;result.Display=d.Trace;}
                    if(result.Selected!=null&&date.Month==result.Selected.Date.Month&&date.Year==result.Selected.Date.Year){selectedMonthUse+=d.Use.Total.Value;selectedDays++;}
                    result.Electricity.Year+=d.Use;if(season)result.Electricity.Season+=d.Use;result.Electricity.OperatingDays++;
                    scores[date.Month-1]+=d.Fit;counts[date.Month-1]++;scoreSum+=d.Fit;
                }else d=new BioDay{Date=date,Stage="İşletme kapalı"};
                result.Days.Add(d);result.Electricity.Days.Add(new ElectricityDay{Date=date,InSeason=season,Operating=open,Use=d.Use});
            }
            if(capture){
                if(result.Selected==null){
                    result.Selected=result.Days.First(x=>x.Date.Month==s.Month);
                    result.Display=new EnergyResult{Humidity=new double[97],Carbon=new double[97]};
                }
                result.Display.BioYear=result;result.Display.Monthly=result.Display.MonthlyLow=result.Display.MonthlyHigh=selectedMonthUse;result.Display.OperatingDays=selectedDays;
            }
            if(!result.Harvest.SuitabilityMissing){
                result.Fit=new DayFit{BioYear=result,MeanScore=result.Selected==null?0:(int)Math.Round(result.Selected.Fit),AirHours=result.Selected==null?0:result.Selected.AirHours,
                    AnnualMeanScore=(int)Math.Round(scoreSum/Math.Max(1,result.Electricity.OperatingDays))};
                for(int m=0;m<12;m++)result.Fit.MonthlyScores[m]=(int)Math.Round(scores[m]/Math.Max(1,counts[m]));
            }
            return result;
        }
    }
    public sealed class ClimateRisk {
        public int Years,Seed;public string Station;public bool YieldKnown;
        public double[] SeasonElectric,Electric,SeasonYield,YearYield,Tours,Threshold,FirstDays;public int YearsWithHarvest;
        public static double Quantile(double[] sorted,double p){
            if(sorted.Length==0||p<0||p>1)throw new ArgumentOutOfRangeException();
            double pos=p*(sorted.Length-1);int low=(int)pos,high=Math.Min(sorted.Length-1,low+1);
            return sorted[low]+(sorted[high]-sorted[low])*(pos-low);
        }
        public static double[] Percentiles(double[] values){Array.Sort(values);return new[]{Quantile(values,.1),Quantile(values,.5),Quantile(values,.9)};}
        public static ClimateRisk Calculate(StudioCase s,int years,int seed,CancellationToken cancel,Action<int> progress=null){
            if(years<2||years>500)throw new ArgumentOutOfRangeException("years");
            var archive=WeatherHistory.For(s.City);if(archive==null)throw new ArgumentException("İl için istasyon verisi yok.");
            var layout=LayoutResult.Solve(s);var rng=new Random(seed);var start=s.Harvest.Start();int days=(start.AddYears(1)-start).Days;
            var seasonE=new double[years];var yearE=new double[years];var seasonY=new double[years];var yearY=new double[years];var counts=new double[years];
            var thresholds=new List<double>();var firstDays=new List<double>();var bioRng=new Random(seed^1207953);
            bool known=true;
            for(int i=0;i<years;i++){
                double value;var draw=HarvestCalibration.Draw(s,bioRng,out value);if(!double.IsNaN(value))thresholds.Add(value);
                var year=BioYear.Calculate(draw,layout,archive.Bootstrap(start,days,rng),false,cancel);
                if(year.Harvest.Year.Events.Count>0)firstDays.Add(1+(year.Harvest.Year.Events[0].Date-start).Days);
                seasonE[i]=year.Electricity.Season.Total.Value;yearE[i]=year.Electricity.Year.Total.Value;
                seasonY[i]=(year.Harvest.Season.Low+year.Harvest.Season.High)/2;yearY[i]=(year.Harvest.Year.Low+year.Harvest.Year.High)/2;
                counts[i]=year.Harvest.Year.Events.Count;known=!year.Harvest.YieldMissing;if(progress!=null)progress(i+1);
            }
            Array.Sort(counts);
            return new ClimateRisk{Years=years,Seed=seed,Threshold=thresholds.Count==0?null:Percentiles(thresholds.ToArray()),FirstDays=firstDays.Count==0?null:Percentiles(firstDays.ToArray()),YearsWithHarvest=firstDays.Count,Station=archive.Description,YieldKnown=known,SeasonElectric=Percentiles(seasonE),Electric=Percentiles(yearE),
                SeasonYield=known?Percentiles(seasonY):null,YearYield=known?Percentiles(yearY):null,Tours=known?new[]{.1,.5,.9}.Select(q=>counts[(int)Math.Ceiling(q*years)-1]).ToArray():null};
        }
    }
}
