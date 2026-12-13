using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;

namespace HidroLab {
    public sealed class HarvestValues {
        public int FirstDays, Interval, Picks;
        public double Low, High, Density;
        public double? RecordedDry,RecordedFresh;
        public bool Established, MeasuredBE;
        public bool CustomPicks,CustomFirst,CustomYield,CustomInterval;
        public HarvestValues Copy(){return (HarvestValues)MemberwiseClone();}
        public void Check(bool fungus){
            string yieldKey=fungus?"harvestInput.fungusYield":"harvestInput.plantYield";
            if(!Catalog.Allows("harvestInput.first",FirstDays)||!Catalog.Allows("harvestInput.gap",Interval)||!Catalog.Allows("harvestInput.picks",Picks)||
                !Catalog.Allows(yieldKey,Low)||!Catalog.Allows(yieldKey,High)||Low>High||!Catalog.Allows("harvestInput.density",Density)||
                RecordedDry.HasValue!=RecordedFresh.HasValue||RecordedDry.HasValue&&(!Catalog.Allows("fungus.dryWeight",RecordedDry.Value)||!Catalog.Allows("fungus.freshYield",RecordedFresh.Value)))
                throw new InvalidDataException("Hasat süresi, sıklığı, yoğunluğu veya verim aralığı geçersiz.");
        }
    }
    public sealed class HarvestProfile {
        public string Method,Origin,Note;
        public string[] Sources;
        public HarvestValues Values;
        public double[] Shares;
        public bool Perennial;
    }
    public sealed class HarvestCatalog {
        public Dictionary<string,HarvestProfile> Profiles;
        public Dictionary<string,string[]> Sources;
        public static readonly HarvestCatalog Data=Read();
        static HarvestCatalog Read(){
            var catalog=Catalog.View<HarvestCatalog>("harvest");
            catalog.Sources=Catalog.Bibliography;
            var expected=Model.Data.plants.Keys.Concat(Mycology.Profiles.Keys);
            if(!new HashSet<string>(expected).SetEquals(catalog.Profiles.Keys))throw new InvalidDataException("Tür kataloğu ile hasat profilleri uyuşmuyor.");
            foreach(var pair in catalog.Profiles){
                var p=pair.Value;p.Values.Check(Mycology.Profiles.ContainsKey(pair.Key));
                if(p.Sources==null||p.Sources.Any(id=>!catalog.Sources.ContainsKey(id))||
                    p.Shares!=null&&(p.Shares.Length!=p.Values.Picks||p.Shares.Any(v=>v<0||v>1)||Math.Abs(p.Shares.Sum()-1)>1e-8))
                    throw new InvalidDataException("Hasat dağılımı veya kaynağı geçersiz: "+pair.Key);
            }
            return catalog;
        }
    }
    public sealed class HarvestPlan {
        public string StartDate=new DateTime(DateTime.Today.Year,1,1).ToString("yyyy-MM-dd",CultureInfo.InvariantCulture);
        public int SeasonDays=(int)Catalog.Number("harvestInput.season"),Turnaround=(int)Catalog.Number("harvestInput.turn");
        public bool YearRound=true,LimitSubstrate;
        public double Occupancy=Catalog.Number("harvestInput.occupied"),Loss=Catalog.Number("harvestInput.loss"),DryPerUnit=Catalog.Number("harvestInput.perunit");
        public Dictionary<string,HarvestValues> Overrides=new Dictionary<string,HarvestValues>();
        public DateTime Start(){return DateTime.ParseExact(StartDate,"yyyy-MM-dd",CultureInfo.InvariantCulture);}
        public static string Key(StudioCase s){return s.Mushroom?s.Fungus.Species:s.Plant.Plant;}
        public HarvestValues For(string k){HarvestValues v;return Overrides.TryGetValue(k,out v)?v:HarvestCatalog.Data.Profiles[k].Values;}
        public static string Scope(StudioCase s){
            if(!s.Mushroom||s.ModelRevision!=8)return Key(s);
            return Scope(s.Fungus);
        }
        public static string Scope(FungusCase f){
            return string.Join("#",new[]{f.Species,f.Substrate,f.System,f.Stage}.Concat(new[]{"recipeBase","recipeBran","recipeMin"}.Select(k=>f.Values[k].ToString("R",CultureInfo.InvariantCulture))));
        }
        public HarvestValues For(StudioCase s){HarvestValues v;return Overrides.TryGetValue(Scope(s),out v)?v:For(Key(s));}
        public HarvestValues Edit(StudioCase s){
            var k=Scope(s);HarvestValues v;if(!Overrides.TryGetValue(k,out v)){v=For(s).Copy();Overrides.Add(k,v);}return v;
        }
        public void RestoreDefaults(StudioCase s){
            string k=Scope(s);Overrides.Remove(k);
            if(k!=Key(s)&&Overrides.ContainsKey(Key(s)))Overrides[k]=HarvestCatalog.Data.Profiles[Key(s)].Values.Copy();
        }
        public HarvestValues Edit(string k){
            HarvestValues v;if(!Overrides.TryGetValue(k,out v)){v=HarvestCatalog.Data.Profiles[k].Values.Copy();Overrides.Add(k,v);}return v;
        }
        public void Check(){
            DateTime start;
            if(!DateTime.TryParseExact(StartDate,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out start)||start.Year<1900||start.Year>9900||
                !Catalog.Allows("harvestInput.season",SeasonDays)||!Catalog.Allows("harvestInput.turn",Turnaround)||!Catalog.Allows("harvestInput.occupied",Occupancy)||
                !Catalog.Allows("harvestInput.loss",Loss)||!Catalog.Allows("harvestInput.perunit",DryPerUnit)||Overrides==null)throw new InvalidDataException("Üretim takviminin tarihi veya kapasite ayarları geçersiz.");
            foreach(var p in Overrides){
                var parts=p.Key.Split('#');var species=parts[0];bool mushroom=Mycology.Profiles.ContainsKey(species);
                if(!HarvestCatalog.Data.Profiles.ContainsKey(species)||p.Value==null||parts.Length!=1&&
                   (parts.Length!=7||!mushroom||!Mycology.Substrates.ContainsKey(parts[1])||!Mycology.Systems.ContainsKey(parts[2])||!Mycology.Stages.ContainsKey(parts[3])||
                    parts.Skip(4).Any(x=>{double n;return !double.TryParse(x,NumberStyles.Float,CultureInfo.InvariantCulture,out n)||!(n>=0&&n<=100); })))throw new InvalidDataException("Hasat profili tanınmıyor.");
                p.Value.Check(mushroom);
            }
        }
    }
    public sealed class HarvestEvent {
        public DateTime Date;public int Batch,Pick;public double Low,High;
    }
    public sealed class HarvestPeriod {
        public readonly List<HarvestEvent> Events=new List<HarvestEvent>();public int Complete;
        public int ScheduledTours,BiologicalTours;
        public double Low,High;
        public void Add(HarvestEvent h,bool last,double grossHigh){
            ScheduledTours++;
            if(Harvest.Reportable(grossHigh))BiologicalTours++;
            // Keep unknown measurements on the reference calendar, never turn them into zero yields.
            if(!double.IsNaN(h.High)&&!Harvest.Reportable(h.High))return;
            Events.Add(h);if(last)Complete++;Low+=h.Low;High+=h.High;
        }
    }
    public sealed class HarvestMonth {
        public DateTime Month;public HarvestPeriod Season=new HarvestPeriod(),Year=new HarvestPeriod();
    }
    public sealed class BatchCapacity {
        public readonly long SitesAtDensity,Planned,Planted;
        public readonly double DryKg;
        public readonly bool StockLimited;
        internal BatchCapacity(StudioCase s,LayoutResult layout,double density){
            SitesAtDensity=density>0?Math.Min(layout.Sites,(long)Math.Floor(layout.Surface*density+1e-8)):layout.Sites;
            Planned=(long)Math.Floor(SitesAtDensity*s.Harvest.Occupancy/100+1e-8);
            Planted=Planned;
            if(!s.Mushroom)return;
            if(s.Fungus.Values["subMoisture"]>=100){Planted=0;return;}
            if(s.Harvest.LimitSubstrate){
                long available=(long)Math.Floor(s.Fungus.Values["batchKg"]/s.Harvest.DryPerUnit+1e-8);
                Planted=Math.Min(Planned,available);
                StockLimited=Planted<Planned;
            }
            DryKg=Planted*s.Harvest.DryPerUnit;
        }
    }
    public sealed class HarvestResult {
        public BatchCapacity Batch;
        public long Sites;
        public long Planted {get{return Batch.Planted;}}
        public double DryKg {get{return Batch.DryKg;}}
        public bool SuitabilityMissing,MissingFungusBE,AwaitingWeighing,NoGrowth;
        public bool YieldMissing {get{return SuitabilityMissing||MissingFungusBE;}}
        public string MissingLabel {get{return AwaitingWeighing?"Parti tartımı bekleniyor":"Deney reçetesi seçin";}}
        public string MissingReason {get{return !MissingFungusBE?"Verim tahmini için ışık ölçümünü düzeltin.":AwaitingWeighing?"Hasat planında aynı partinin kuru substrat ve taze ürün tartımını kaydedin veya yayımlanmış deneyi seçin.":"Bu reçete için eşleşen BE yok. Hasat planında yayımlanmış deneyi seçin veya kendi parti verinizi girin.";}}
        public double BatchLow,BatchHigh,GrossBatchLow,GrossBatchHigh;
        public DateTime Start,SeasonEnd,YearEnd;
        public HarvestPeriod Season=new HarvestPeriod(),Year=new HarvestPeriod();
        public List<HarvestMonth> Months=new List<HarvestMonth>();
        public string YieldText(double low,double high){
            return MissingFungusBE?MissingLabel:SuitabilityMissing?"Ölçüm gerekli":Harvest.Mass(low,high);
        }
    }
    public static class Harvest {
        // The smallest displayed unit is one gram. Retain unrounded masses for totals.
        public static bool Reportable(double kg){return Math.Round(kg,3,MidpointRounding.AwayFromZero)>0;}
        // Sowing/stocking is day one. A harvest on the last operating day belongs to that period.
        internal static HarvestResult Capacity(StudioCase s,LayoutResult layout,bool missing){
            var p=s.Harvest;string key=HarvestPlan.Key(s);var v=s.ModelRevision==8?BioCatalog.Values(s):p.For(key);
            var r=new HarvestResult{Sites=layout.Sites,Batch=new BatchCapacity(s,layout,v.Density),Start=p.Start(),SuitabilityMissing=missing};
            r.SeasonEnd=r.Start.AddDays(p.SeasonDays-1);r.YearEnd=r.Start.AddYears(1).AddDays(-1);
            var firstMonth=new DateTime(r.Start.Year,r.Start.Month,1);
            for(var m=firstMonth;m<=r.YearEnd;m=m.AddMonths(1))r.Months.Add(new HarvestMonth{Month=m});
            double low=v.Low,high=v.High,basis=r.Planted/1000.0;
            if(s.Mushroom){
                if(s.ModelRevision==8){
                    var trial=BioCatalog.Pair(s);
                    bool local=BioCatalog.HasLocalYield(s);
                    r.MissingFungusBE=r.Planted>0&&!local&&(trial==null||v.MeasuredBE);
                    r.AwaitingWeighing=r.MissingFungusBE&&v.MeasuredBE;
                    r.NoGrowth=r.Planted>0&&trial!=null&&trial.NoGrowth&&!local&&!v.MeasuredBE;
                    if(r.MissingFungusBE)low=high=0;
                }
                basis=r.DryKg/100;
                if(v.MeasuredBE&&!r.MissingFungusBE)low=high=v.RecordedDry.HasValue?100*v.RecordedFresh.Value/v.RecordedDry.Value:s.Fungus.BiologicalEfficiency();
            }
            r.GrossBatchLow=low*basis;r.GrossBatchHigh=high*basis;
            double factor=basis*(1-p.Loss/100);r.BatchLow=low*factor;r.BatchHigh=high*factor;
            return r;
        }
        public static HarvestResult Estimate(StudioCase s,LayoutResult layout,DayFit fit=null){
            if(s.ModelRevision==8)return BioYear.Calculate(s,layout,null,false).Harvest;
            var p=s.Harvest;string key=HarvestPlan.Key(s);var refData=HarvestCatalog.Data.Profiles[key];var v=p.For(key);
            var r=Capacity(s,layout,fit==null);var activeEnd=p.YearRound?r.YearEnd:r.SeasonEnd;var firstMonth=new DateTime(r.Start.Year,r.Start.Month,1);
            if(r.Planted==0)return r;
            // A caller may request a reference calendar without fitting a valid scenario.
            // An invalid light measurement cannot supply a numeric yield estimate.
            bool invalidLight=fit==null&&!s.Mushroom&&Model.Evaluate(s.Plant).Error!=null;
            double[] shares=refData.Shares;bool useShares=shares!=null&&shares.Length==v.Picks;
            int wait=refData.Perennial&&v.Established?1:v.FirstDays;
            var first=r.Start.AddDays(wait-1);
            for(int batch=1;first<=activeEnd;batch++){
                DateTime date=first;
                for(int pick=0;pick<v.Picks && date<=activeEnd;pick++,date=date.AddDays(v.Interval)){
                    double share=useShares?shares[pick]:1.0/v.Picks;
                    double suit=invalidLight?double.NaN:1.0;
                    if(fit!=null){
                        int ms=(fit.MonthlyScores!=null&&fit.MonthlyScores.Length==12)?fit.MonthlyScores[date.Month-1]:fit.AnnualMeanScore;
                        suit=Math.Max(0.0,Math.Min(1.0,ms/100.0));
                    }
                    var e=new HarvestEvent{Date=date,Batch=batch,Pick=pick+1,Low=r.BatchLow*share*suit,High=r.BatchHigh*share*suit};
                    bool last=pick+1==v.Picks;
                    int index=(date.Year-firstMonth.Year)*12+date.Month-firstMonth.Month;
                    double grossHigh=r.GrossBatchHigh*share*suit;
                    r.Year.Add(e,last,grossHigh);r.Months[index].Year.Add(e,last,grossHigh);
                    if(date<=r.SeasonEnd){r.Season.Add(e,last,grossHigh);r.Months[index].Season.Add(e,last,grossHigh);}
                }
                // Established asparagus crowns persist; a second establishment period would double count.
                if(refData.Perennial)break;
                long advance=(long)(v.Picks-1)*v.Interval+p.Turnaround+v.FirstDays;
                if(advance>(activeEnd-first).Days)break;
                first=first.AddDays(advance);
            }
            return r;
        }
        public static string Mass(double low,double high){
            string fmt=Math.Max(low,high)<1?"N3":Math.Max(low,high)<100?"N2":"N1";
            string a=low.ToString(fmt,Model.Culture),b=high.ToString(fmt,Model.Culture);
            return (a==b?a:a+"–"+b)+" kg";
        }
    }
}
