using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;

namespace HidroLab {
    public static class HarvestCalibration {
        public static double[] Evidence(StudioCase s){
            if(s.Mushroom)return new double[0];
            var profile=BioCatalog.Data.Plants[s.Plant.Plant];
            ThermalOverride local;
            if(s.ThermalOverrides.TryGetValue(s.Plant.Plant,out local)){
                if(local.Samples!=null&&local.Samples.Length>=2)return local.Samples;
                if(profile.FirstSamples==null||Math.Abs(local.Base-profile.Base)>1e-6)return new[]{local.First};
                return profile.FirstSamples.Select(x=>x*local.First/profile.First).ToArray();
            }
            if(profile.FirstSamples==null)return new double[0];
            double scale=s.Harvest.For(s.Plant.Plant).FirstDays/HarvestCatalog.Data.Profiles[s.Plant.Plant].Values.FirstDays;
            return profile.FirstSamples.Select(x=>x*scale).ToArray();
        }
        public static StudioCase Draw(StudioCase s,Random rng,out double threshold){
            var evidence=Evidence(s);var t=s.Mushroom?null:s.ThermalSettings();
            threshold=t==null?double.NaN:(s.ThermalOverrides.ContainsKey(s.Plant.Plant)?t.First:BioCatalog.Data.Plants[s.Plant.Plant].First*s.Harvest.For(s.Plant.Plant).FirstDays/HarvestCatalog.Data.Profiles[s.Plant.Plant].Values.FirstDays);
            if(!s.SampleThreshold||evidence.Length==0)return s;
            threshold=evidence[rng.Next(evidence.Length)];
            var branch=s.AsRevision(8);branch.ThermalOverrides=new Dictionary<string,ThermalOverride>(s.ThermalOverrides);
            branch.ThermalOverrides[s.Plant.Plant]=new ThermalOverride{Base=t.Base,First=threshold};
            return branch;
        }
        public static ThermalOverride Fit(StudioCase s,string csv,CancellationToken cancel){
            if(s.Mushroom||s.ModelRevision!=8)throw new InvalidDataException("Hasat eşiği için Model 8 ve bitki seçin.");
            var result=new List<double>();var periods=new HashSet<string>();var dates=new List<DateTime>();
            int historical=0,normal=0,measured=0;var source=s.ThermalSettings();var p=BioCatalog.Data.Plants[s.Plant.Plant];
            var archive=WeatherHistory.For(s.City);var layout=LayoutResult.Solve(s);
            var lines=csv.Trim().TrimStart('\ufeff').Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries);
            if(lines.Length<2||lines.Length>1001)throw new FormatException("Dikim ve ilk hasat tarihlerini içeren 1–1000 parti girin.");
            char sep=lines[0].Contains(";")?';':',';
            var heads=lines[0].ToLowerInvariant().Trim().Split(sep).Select(x=>x.Trim()).ToArray();
            int begin=Array.IndexOf(heads,"dikim"),end=Array.IndexOf(heads,"ilk_hasat"),temp=Array.IndexOf(heads,"ort_ic_c");
            if(begin<0||end<0)throw new FormatException("CSV başlığı dikim;ilk_hasat veya dikim;ilk_hasat;ort_ic_C olmalı.");
            for(int i=1;i<lines.Length;i++){
                cancel.ThrowIfCancellationRequested();
                var cells=lines[i].Split(sep);DateTime a,b;
                var format=new[]{"yyyy-MM-dd","dd.MM.yyyy"};
                if(cells.Length<=Math.Max(begin,end)||!DateTime.TryParseExact(cells[begin].Trim(),format,CultureInfo.InvariantCulture,DateTimeStyles.None,out a)||
                   !DateTime.TryParseExact(cells[end].Trim(),format,CultureInfo.InvariantCulture,DateTimeStyles.None,out b)||a>b||(b-a).Days>730||a.Year<1900||b.Year>9899)
                    throw new FormatException("Geçersiz parti tarihleri, satır "+(i+1));
                if(!periods.Add(a.Ticks+"-"+b.Ticks))throw new FormatException("Tekrarlanan parti aralığı, satır "+(i+1));
                double sum=0;
                if(temp>=0&&cells.Length>temp&&!string.IsNullOrWhiteSpace(cells[temp])){
                    double t;if(!double.TryParse(cells[temp].Trim().Replace(',','.'),NumberStyles.Float,CultureInfo.InvariantCulture,out t)||!(t>=-40&&t<=65))throw new FormatException("İç sıcaklık geçersiz, satır "+(i+1));
                    sum=(1+(b-a).Days)*BioPhysics.DegreeDay(t,source.Base,p.Cap);measured++;
                }else{
                    var engine=new BioClimate(s,layout);for(var d=a;d<=b;d=d.AddDays(1)){
                        cancel.ThrowIfCancellationRequested();ObservedWeather weather=null;
                        if(archive!=null&&archive.Days.TryGetValue(d,out weather))historical++;else normal++;
                        sum+=engine.Advance(d,weather,false).ThermalUnits;
                    }
                }
                if(!Catalog.Allows("bioTune.first",sum))throw new FormatException("Katalog dışında ısı toplamı, satır "+(i+1));
                result.Add(sum);dates.Add(a);dates.Add(b);
            }
            result.Sort();
            return new ThermalOverride{Base=source.Base,First=ClimateRisk.Quantile(result.ToArray(),.5),Samples=result.ToArray(),
                FirstDate=dates.Min().ToString("yyyy-MM-dd"),LastDate=dates.Max().ToString("yyyy-MM-dd"),
                Provenance=result.Count+" gerçek hasat aralığı · "+measured+" partide ölçülen dönem ortalaması · "+historical+" gün tarihli dış hava, "+normal+" gün aylık normal ile simüle edilmiş iç sıcaklık"};
        }
    }
}
