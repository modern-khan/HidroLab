using System;
using System.Collections.Generic;

namespace HidroLab {
    public struct ElectricityUse {
        public readonly KilowattHour Heating,Cooling,Devices;
        public KilowattHour Total {get{return Heating+Cooling+Devices;}}
        public ElectricityUse(KilowattHour heating,KilowattHour cooling,KilowattHour devices){Heating=heating;Cooling=cooling;Devices=devices;}
        public static ElectricityUse operator +(ElectricityUse a,ElectricityUse b){return new ElectricityUse(a.Heating+b.Heating,a.Cooling+b.Cooling,a.Devices+b.Devices);}
    }
    public sealed class ElectricityDay {
        public DateTime Date;
        public bool InSeason,Operating;
        public ElectricityUse Use;
    }
    public sealed class ElectricityCalendar {
        public readonly List<ElectricityDay> Days=new List<ElectricityDay>();
        public ElectricityUse Season,Year;
        public DateTime Start,SeasonEnd,YearEnd;
        public int OperatingDays;
        bool yearRound;
        public KilowattHour AverageOperatingDay {get{return new KilowattHour(OperatingDays==0?0:Year.Total.Value/OperatingDays);}}
        public bool Matches(HarvestPlan plan){return Start==plan.Start()&&SeasonEnd==Start.AddDays(plan.SeasonDays-1)&&yearRound==plan.YearRound;}
        internal static ElectricityCalendar Empty(HarvestPlan plan){
            var start=plan.Start();return new ElectricityCalendar{Start=start,SeasonEnd=start.AddDays(plan.SeasonDays-1),YearEnd=start.AddYears(1).AddDays(-1),yearRound=plan.YearRound};
        }
        public static ElectricityCalendar Calculate(StudioCase scenario,LayoutResult layout){
            if(scenario.ModelRevision==8)return BioYear.Calculate(scenario,layout,null,false).Electricity;
            var plan=scenario.Harvest;
            var result=new ElectricityCalendar{Start=plan.Start(),yearRound=plan.YearRound};
            result.SeasonEnd=result.Start.AddDays(plan.SeasonDays-1);
            result.YearEnd=result.Start.AddYears(1).AddDays(-1);
            DateTime activeEnd=plan.YearRound?result.YearEnd:result.SeasonEnd;
            var temperature=new Celsius(scenario.House["start"]);
            DateTime date=result.Start;
            while(date<=activeEnd){
                int count=Math.Min(DateTime.DaysInMonth(date.Year,date.Month)-date.Day+1,(activeEnd-date).Days+1);
                temperature=Energy.OperatingDays(scenario,layout,date.Month,count,temperature,delegate(ElectricityUse use){
                    bool season=date<=result.SeasonEnd;
                    result.Days.Add(new ElectricityDay{Date=date,InSeason=season,Operating=true,Use=use});
                    result.Year+=use;if(season)result.Season+=use;
                    result.OperatingDays++;date=date.AddDays(1);
                });
            }
            for(;date<=result.YearEnd;date=date.AddDays(1))result.Days.Add(new ElectricityDay{Date=date});
            return result;
        }
    }
}
