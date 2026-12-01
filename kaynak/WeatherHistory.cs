using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;

namespace HidroLab {
    public sealed class ObservedWeather {
        public DateTime Date;public double Low,High,Dew,Mean;public double? SolarKwh;
        public double Outside(double phase){
            // Mean at the station and daily extremes need not describe a sinusoid. Bound the hourly interpolation.
            double mid=(High+Low)/2;
            return BioPhysics.Clip(mid+(High-mid)*phase+(Mean-mid)*(1-phase*phase)*2,Low,High);
        }
    }
    public sealed class WeatherHistory {
        public string Station,Name;
        public readonly Dictionary<DateTime,ObservedWeather> Days=new Dictionary<DateTime,ObservedWeather>();
        readonly Dictionary<int,List<DateTime>> blocks=new Dictionary<int,List<DateTime>>();
        static readonly Lazy<Dictionary<string,WeatherHistory>> archive=new Lazy<Dictionary<string,WeatherHistory>>(Read);
        public static WeatherHistory For(string city){WeatherHistory w;return archive.Value.TryGetValue(city,out w)?w:null;}
        static Dictionary<string,WeatherHistory> Read(){
            var records=new Dictionary<string,WeatherHistory>();
            using(var gz=new GZipStream(Model.Resource("daily-weather.gz"),CompressionMode.Decompress))
            using(var reader=new StreamReader(gz)){
                string line;
                while((line=reader.ReadLine())!=null){
                    var v=line.Split('|');WeatherHistory station;
                    if(!records.TryGetValue(v[0],out station))records[v[0]]=station=new WeatherHistory{Station=v[1],Name=v[2]};
                    DateTime day=DateTime.ParseExact(v[3],"yyyy-MM-dd",CultureInfo.InvariantCulture);
                    station.Days.Add(day,new ObservedWeather{Date=day,Low=int.Parse(v[4])/10.0,High=int.Parse(v[5])/10.0,Dew=int.Parse(v[6])/10.0,Mean=int.Parse(v[7])/10.0,SolarKwh=int.Parse(v[8])/10000.0});
                }
            }
            foreach(var station in records.Values)foreach(var day in station.Days.Keys.OrderBy(d=>d)){
                bool complete=true;
                for(int i=1;i<7;i++)if(!station.Days.ContainsKey(day.AddDays(i))){complete=false;break;}
                if(!complete)continue;
                int key=day.Month*100+day.Day;List<DateTime> candidates;
                if(!station.blocks.TryGetValue(key,out candidates))station.blocks[key]=candidates=new List<DateTime>();
                candidates.Add(day);
            }
            return records;
        }
        public string Description {get{return Name+" · "+Station+" · "+Days.Keys.Min().Year+"–"+Days.Keys.Max().Year+" · "+Days.Keys.Select(d=>d.Year).Distinct().Count()+" gözlem yılı · "+Days.Count.ToString("N0",Model.Culture)+" gün";}}
        public ObservedWeather[] Bootstrap(DateTime start,int count,Random rng){
            var output=new ObservedWeather[count];DateTime cursor=DateTime.MinValue;int remaining=0;
            for(int i=0;i<count;i++){
                var date=start.AddDays(i);
                if(remaining==0||cursor.Month!=date.Month||cursor.Day!=date.Day){
                    var candidates=blocks[date.Month*100+date.Day];cursor=candidates[rng.Next(candidates.Count)];remaining=7;
                }
                output[i]=Days[cursor];cursor=cursor.AddDays(1);remaining--;
            }
            return output;
        }
    }
}
