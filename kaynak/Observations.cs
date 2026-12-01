using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace HidroLab {
    public sealed class CalibrationOptions {
        public DateTime ReferenceDate=DateTime.Today;
        public bool InputIsTurkey=true;
        public string Signal="temp";
        public int UtcOffsetMinutes=180,SensorDelayMinutes=0,SampleMinutes=60;
    }
    public sealed class Observation {
        public DateTime LocalTime; public DateTime? From;public double Value;
        public Celsius Temperature {get{return new Celsius(Value);}set{Value=value.Value;}}
    }
    public sealed class ObservationSeries {
        public readonly List<Observation> Points=new List<Observation>();
        public readonly List<string> Rejected=new List<string>();
        public int Missing,Duplicates;
        public long GapSlots;
        public bool Dated;
        public string Signal="temp";
        public string Unit {get{return Signal=="temp"?"°C":Signal=="rh"?"% BN":"kWh";}}
        public string FileHash;
        public CalibrationOptions Options;
        static readonly TimeZoneInfo Turkey=TimeZoneInfo.FindSystemTimeZoneById("Turkey Standard Time");
        static readonly string[] LocalFormats={"yyyy-MM-dd HH:mm","yyyy-MM-dd HH:mm:ss","yyyy-MM-ddTHH:mm","yyyy-MM-ddTHH:mm:ss","yyyy-MM-ddTHH:mm:ss.FFFFFFF","dd.MM.yyyy HH:mm","dd.MM.yyyy HH:mm:ss"};
        static readonly Regex OffsetEnding=new Regex(@"(Z|[+-]\d{2}:?\d{2})$",RegexOptions.IgnoreCase);
        static string[] Columns(string line,char delimiter){
            var cells=new List<string>();var cell=new StringBuilder();bool quoted=false;
            for(int i=0;i<line.Length;i++){
                char c=line[i];
                if(c=='"'){if(quoted&&i+1<line.Length&&line[i+1]=='"'){cell.Append(c);i++;}else quoted=!quoted;}
                else if(c==delimiter&&!quoted){cells.Add(cell.ToString().Trim());cell.Clear();}
                else cell.Append(c);
            }
            if(quoted)return new string[0];cells.Add(cell.ToString().Trim());return cells.ToArray();
        }
        static string Token(string s){return s.Trim().TrimStart('\ufeff').ToLowerInvariant().Replace("ı","i").Replace("ç","c").Replace(" ","_");}
        static bool Time(string value,char delimiter,CalibrationOptions opt,out DateTime time,out bool dated){
            time=default(DateTime);dated=false;DateTime local;
            if(OffsetEnding.IsMatch(value)){
                DateTimeOffset offset;
                if(!Regex.IsMatch(value,@"^\d{4}-\d{2}-\d{2}[T ]")||!DateTimeOffset.TryParse(value,CultureInfo.InvariantCulture,DateTimeStyles.AllowWhiteSpaces,out offset))return false;
                dated=true;time=TimeZoneInfo.ConvertTime(offset.AddMinutes(-opt.SensorDelayMinutes),Turkey).DateTime;return true;
            }
            if(DateTime.TryParseExact(value,LocalFormats,CultureInfo.InvariantCulture,DateTimeStyles.AllowWhiteSpaces,out local))dated=true;
            else{
                double hour;
                if(value.Contains(":")){
                    var parts=value.Split(':');int h,m,sec=0;
                    if((parts.Length!=2&&parts.Length!=3)||!int.TryParse(parts[0],out h)||!int.TryParse(parts[1],out m)||(parts.Length==3&&!int.TryParse(parts[2],out sec))||h<0||h>24||m<0||m>=60||sec<0||sec>=60)return false;
                    hour=h+m/60.0+sec/3600.0;
                }else if(!double.TryParse(delimiter==';'?value.Replace(',','.'):value,NumberStyles.Float,CultureInfo.InvariantCulture,out hour))return false;
                if(!(hour>=0&&hour<=24))return false;
                local=opt.ReferenceDate.Date.AddHours(hour);
            }
            local=DateTime.SpecifyKind(local,DateTimeKind.Unspecified);
            if(opt.InputIsTurkey&&(Turkey.IsInvalidTime(local)||Turkey.IsAmbiguousTime(local)))return false;
            var stamp=new DateTimeOffset(local,opt.InputIsTurkey?Turkey.GetUtcOffset(local):TimeSpan.FromMinutes(opt.UtcOffsetMinutes));
            time=TimeZoneInfo.ConvertTime(stamp.AddMinutes(-opt.SensorDelayMinutes),Turkey).DateTime;
            return true;
        }
        static string[] Headers(string signal){
            if(signal=="rh")return new[]{"nem_pct","rh_pct","humidity_pct","nem"};
            if(signal=="energy")return new[]{"aralik_kwh","interval_kwh","sayac_kwh","meter_kwh"};
            return new[]{"sicaklik","sicaklik_c","indoor_c","temperature_c","temp_c","ic_sicaklik"};
        }
        public static string[] SignalsIn(string content){
            var first=(content??"").TrimStart('\ufeff').Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries).Select(x=>x.Trim()).FirstOrDefault(x=>x.Length>0&&!x.StartsWith("#"));
            if(first==null)return new string[0];
            var cols=Columns(first,first.Contains(";")?';':',').Select(Token).ToArray();
            var found=new[]{"temp","rh","energy"}.Where(signal=>Headers(signal).Any(cols.Contains)).ToArray();
            return found.Length==0?new[]{"temp"}:found;
        }
        public static ObservationSeries Parse(string content,CalibrationOptions options){
            if(options==null||options.SampleMinutes<1||options.UtcOffsetMinutes< -840||options.UtcOffsetMinutes>840||Math.Abs((long)options.SensorDelayMinutes)>1440)
                throw new ArgumentException("Zaman hizalama ayarları geçersiz.");
            if(!new[]{"temp","rh","energy"}.Contains(options.Signal))throw new ArgumentException("Ölçüm türü geçersiz.");
            bool meter=false;var series=new ObservationSeries{Options=options,Signal=options.Signal};content=(content??"").TrimStart('\ufeff');
            using(var sha=SHA256.Create())series.FileHash=BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(content))).Replace("-","");
            var map=new SortedDictionary<DateTime,double>();var conflict=new HashSet<DateTime>();
            bool first=true,allDated=true;int tc=0,yc=1;char delimiter=',';
            var lines=Regex.Split(content,"\r\n|\n|\r");
            for(int i=0;i<lines.Length;i++){
                string line=lines[i].Trim();if(line.Length==0||line.StartsWith("#"))continue;
                if(first)delimiter=line.Contains(";")?';':',';
                var cols=Columns(line,delimiter);
                if(first){
                    first=false;var keys=cols.Select(Token).ToArray();
                    int t=Array.FindIndex(keys,k=>new[]{"timestamp","time","datetime","zaman","tarih_saat","saat"}.Contains(k));
                    var targets=Headers(options.Signal);
                    int y=Array.FindIndex(keys,k=>targets.Contains(k));if(y>=0)meter=keys[y]=="sayac_kwh"||keys[y]=="meter_kwh";
                    if(options.Signal!="temp"&&y<0)throw new FormatException("Başlıkta seçili büyüklük gerekli · "+string.Join(" / ",targets));
                    if(t>=0||y>=0){if(t<0||y<0)throw new FormatException("Başlıkta zaman ve seçili ölçüm sütunu gereklidir.");tc=t;yc=y;continue;}
                }
                if(cols.Length<=Math.Max(tc,yc)){series.Rejected.Add("Satır "+(i+1)+" · sütun eksik");continue;}
                string value=cols[yc];
                if(value.Length==0||new[]{"na","nan","null","-"}.Contains(Token(value))){series.Missing++;continue;}
                DateTime stamp;bool dated;double temp;
                if(!Time(cols[tc],delimiter,options,out stamp,out dated)||stamp.Year<1900||stamp.Year>9899
                    ||!double.TryParse(delimiter==';'?value.Replace(',','.'):value,NumberStyles.Float,CultureInfo.InvariantCulture,out temp)||!(options.Signal=="temp"?temp>=-60&&temp<=80:options.Signal=="rh"?temp>=0&&temp<=100:temp>=0&&temp<=1e12)){
                    series.Rejected.Add("Satır "+(i+1)+" · zaman veya ölçüm değeri geçersiz");continue;
                }
                allDated&=dated;
                double previous;
                if(map.TryGetValue(stamp,out previous)){
                    series.Duplicates++;if(Math.Abs(previous-temp)>1e-8){conflict.Add(stamp);series.Rejected.Add("Satır "+(i+1)+" · aynı anda çelişkili ölçümler");}
                }else map.Add(stamp,temp);
            }
            DateTime? previousTime=null;double previousValue=0;
            foreach(var kv in map.Where(p=>!conflict.Contains(p.Key))){
                if(series.Points.Count>0){
                    var gap=kv.Key-series.Points[series.Points.Count-1].LocalTime;
                    series.GapSlots+=Math.Max(0,(long)Math.Round(gap.TotalMinutes/options.SampleMinutes)-1);
                }
                double actual=kv.Value;DateTime? from=null;
                if(options.Signal=="energy"){
                    if(meter){
                        if(!previousTime.HasValue||actual<previousValue){if(previousTime.HasValue)series.Rejected.Add("Sayaç sıfırlandı · "+kv.Key);previousTime=kv.Key;previousValue=actual;continue;}
                        from=previousTime;actual-=previousValue;previousTime=kv.Key;previousValue=kv.Value;
                    }else from=kv.Key.AddMinutes(-options.SampleMinutes);
                }
                series.Points.Add(new Observation{LocalTime=kv.Key,From=from,Value=actual});
            }
            series.Dated=allDated&&series.Points.Count>0;return series;
        }
        public string Diagnosis(){return Points.Count+" eşleşen ölçüm · "+Missing+" boş değer · "+GapSlots+" beklenen zaman adımı eksik · "+Duplicates+" tekrar · "+Rejected.Count+" reddedilen satır";}
    }
}
