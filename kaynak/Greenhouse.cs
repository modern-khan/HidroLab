using System;
using System.Collections.Generic;
using System.Linq;

namespace HidroLab {
    public sealed class LayoutResult {
        public int Rows,Bays,Tiers,Lanes,Positions,Racks,Levels,Lines;
        public long Sites;
        public double Area,Envelope,Volume,Surface,TotalLength,FirstX,FirstZ,Clearance;
        public List<string> Notes=new List<string>();
        // Only offer a complete, usable fit. Never erase the user's plan to fit zero racks.
        public Dictionary<string,int> FittedCounts(StudioCase s){
            var changes=new Dictionary<string,int>();
            if(Sites==0)return changes;
            var counts=new Dictionary<string,int>{{"rows",Rows},{"bays",Bays},{"tiers",Tiers},{"lanes",Lanes}};
            foreach(var pair in counts){
                if(!Catalog.Allows("geometry."+pair.Key,pair.Value))return new Dictionary<string,int>();
                if(s.House[pair.Key]>pair.Value)changes.Add(pair.Key,pair.Value);
            }
            return changes;
        }
        public static LayoutResult Solve(StudioCase s){
            var h=s.House;var a=new LayoutResult();double w=h["width"],l=h["length"],e=h["eave"],r=h["rise"],pass=h["aisle"],edge=h["margin"];
            a.Area=w*l;a.Envelope=2*e*(w+l)+w*r+2*l*Math.Sqrt(w*w/4+r*r);a.Volume=w*l*(e+r/2);
            a.Rows=Math.Min((int)h["rows"],Fit(w-2*edge+pass,h["rackW"]+pass));a.Bays=Math.Min((int)h["bays"],Fit(l-2*edge+pass,h["rackL"]+pass));
            bool electric=s.Mushroom?(s.Fungus.Lamp!="dark" && s.Fungus.Lamp!="indirect"):s.Plant.Lamp!="day";
            double distance=s.Mushroom?s.Fungus.Values["distance"]:s.Plant.Values["distance"];
            a.Clearance=h["plantH"]+(electric?distance/100:0);
            double head=e-h["base"]-a.Clearance;
            a.Tiers=head<-.0000001?0:Math.Min((int)h["tiers"],1+Fit(Math.Max(0,head),h["pitch"]));
            if(h["pitch"]+.0000001<a.Clearance && a.Tiers>1){a.Tiers=1;a.Notes.Add("Kat aralığı, ürün yüksekliği ile armatür boşluğunun toplamından küçük.");}
            a.Lanes=Math.Min((int)h["lanes"],Fit(h["rackW"],h["lanePitch"]));a.Positions=Fit(h["rackL"],h["spacing"]);
            a.Racks=a.Rows*a.Bays;a.Levels=a.Racks*a.Tiers;a.Lines=a.Levels*a.Lanes;a.Sites=(long)a.Lines*a.Positions;
            a.Surface=a.Levels*h["rackW"]*h["rackL"];a.TotalLength=a.Lines*h["rackL"];
            a.FirstX=(w-(a.Rows*h["rackW"]+Math.Max(0,a.Rows-1)*pass))/2;
            a.FirstZ=(l-(a.Bays*h["rackL"]+Math.Max(0,a.Bays-1)*pass))/2;
            if(a.Rows<h["rows"])a.Notes.Add("Enine "+Model.F(h["rows"])+" sıradan "+a.Rows+" tanesi sığıyor.");
            if(a.Bays<h["bays"])a.Notes.Add("Boyuna "+Model.F(h["bays"])+" modülden "+a.Bays+" tanesi sığıyor.");
            if(a.Tiers<h["tiers"])a.Notes.Add("Yükseklik ve açıklıkla kullanılabilir kat sayısı "+a.Tiers+".");
            if(a.Lanes<h["lanes"])a.Notes.Add("Raf enine "+a.Lanes+" hat sığıyor.");
            if(a.Positions==0)a.Notes.Add("Raf boyu seçilen ürün aralığından küçük.");
            return a;
        }
        static int Fit(double space,double pitch){return Math.Max(0,(int)Math.Floor(space/pitch+1e-8));}
    }
    public static class PhysicsConstants {
        public static readonly double AirDensity=Catalog.Number("constant.airDensity");
        public static readonly double AirCp=Catalog.Number("constant.airCp");
        public static readonly double WaterCp=Catalog.Number("constant.waterCp");
        public static readonly double LatentHeatKwhPerL=Catalog.Number("constant.latent");
        public static readonly double CanopyMaxFrac=Catalog.Number("constant.canopyMax");
        public static readonly double RadiativeTranspirationShare=Catalog.Number("constant.transpirationShare");
        public static readonly double VpdTranspirationCoeff=Catalog.Number("constant.vpdCoeff");
        static readonly double VapourBase=Catalog.Number("constant.vapourBase"),VapourExponent=Catalog.Number("constant.vapourExponent"),VapourOffset=Catalog.Number("constant.vapourOffset");
        public static double SaturationKpa(Celsius temperature){
            return VapourBase*Math.Exp(VapourExponent*temperature.Value/(temperature.Value+VapourOffset));
        }
    }
    public sealed class CityClimate {
        public string Key, Name, TempSource, RadiationSource;
        public string Source { get { return TempSource + " · Işınım: " + RadiationSource; } }
        public double Lat, Lon;
        public double[] Mean, High, Low, Radiation;
        public double Outside(int m, double hour) {
            double mid = (High[m] + Low[m]) / 2, phase = (hour - Ankara.OutdoorPeakHour) * Math.PI / 12;
            return mid + (High[m] - mid) * Math.Cos(phase) + (Mean[m] - mid) * (1 - Math.Cos(2 * phase));
        }
        public double Daylight(int m) {
            int day = Ankara.RepresentativeDay + Ankara.Days.Take(m).Sum();
            double dec = Catalog.Number("constant.declinationAmplitude")*Math.Sin(2*Math.PI*day/365-Catalog.Number("constant.declinationPhase"));
            return 24 / Math.PI * Math.Acos(-Math.Tan(Lat * Math.PI / 180) * Math.Tan(dec));
        }
        public double SolarNoon(int m) {
            return 12.0 + (Ankara.StandardMeridian - Lon) * 4.0 / 60.0 - Ankara.EquationOfTime(m) / 60.0;
        }
    }
    public static class ClimateCatalog {
        public static readonly Dictionary<string,CityClimate> Cities=Catalog.View<Dictionary<string,CityClimate>>("cities");
        static ClimateCatalog(){
            foreach(var p in Cities){
                var c=p.Value;
                if(c.Key!=p.Key||new[]{c.Mean,c.High,c.Low,c.Radiation}.Any(a=>a==null||a.Length!=12)||
                    Enumerable.Range(0,12).Any(i=>c.Low[i]>c.Mean[i]||c.Mean[i]>c.High[i]||c.Radiation[i]<0))
                    throw new System.IO.InvalidDataException("Aylık iklim serisi geçersiz: "+p.Key);
            }
        }
        public static CityClimate For(string key) {
            CityClimate c;
            return (!string.IsNullOrEmpty(key) && Cities.TryGetValue(key, out c)) ? c : Cities["ankara"];
        }
    }
    public sealed class CalibrationResult {
        public int Points;
        public double RmseC, MaeC, BiasC;
        public List<Tuple<double, double, double>> Rows = new List<Tuple<double, double, double>>();
        public List<string> SkippedRows = new List<string>();

        static bool TryParseHour(string token, char decSep, out double hr) {
            hr = 0;
            token = token.Trim();
            if (token.Contains(":")) {
                var hm = token.Split(':');
                int h, m;
                if (hm.Length >= 2 && int.TryParse(hm[0].Trim(), out h) && int.TryParse(hm[1].Trim(), out m) && h >= 0 && h <= 24 && m >= 0 && m < 60) {
                    hr = h + m / 60.0;
                    return hr <= 24.0;
                }
                return false;
            }
            string norm = decSep == ',' ? token.Replace(',', '.') : token;
            if (decSep == '.' && token.Contains(",")) return false;
            return double.TryParse(norm, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out hr) && hr >= 0 && hr <= 24;
        }

        static bool TryParseTemp(string token, char decSep, out double val) {
            val = 0;
            token = token.Trim();
            string norm = decSep == ',' ? token.Replace(',', '.') : token;
            if (decSep == '.' && token.Contains(",")) return false;
            return double.TryParse(norm, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out val) && val >= -60 && val <= 80;
        }

        public static CalibrationResult CompareCsv(string csvText, EnergyResult energy) {
            var res = new CalibrationResult();
            double sq = 0, ab = 0, bi = 0;
            var lines = (csvText ?? "").Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int li = 0; li < lines.Length; li++) {
                string raw = lines[li].Trim();
                if (string.IsNullOrEmpty(raw) || raw.StartsWith("#")) continue;
                bool semi = raw.Contains(";");
                char delim = semi ? ';' : ',';
                char decSep = semi ? ',' : '.';
                var parts = raw.Split(delim);
                if (parts.Length < 2) {
                    if (li > 0 || parts[0].Any(char.IsDigit)) res.SkippedRows.Add("Satır " + (li + 1) + ": eksik sütun");
                    continue;
                }
                double hr, meas;
                bool okH = TryParseHour(parts[0], decSep, out hr);
                bool okT = TryParseTemp(parts[1], decSep, out meas);
                if (!okH || !okT) {
                    // Skip text header on first line silently; report all other invalid lines
                    if (li == 0 && !parts[0].Any(char.IsDigit) && !parts[1].Any(char.IsDigit)) continue;
                    res.SkippedRows.Add("Satır " + (li + 1) + ": " + (!okH ? "geçersiz saat (" + parts[0].Trim() + ")" : "geçersiz sıcaklık (" + parts[1].Trim() + ")"));
                    continue;
                }
                int idx = Math.Max(0, Math.Min(energy.Indoor.Length - 1, (int)Math.Round(hr * 4.0)));
                double mod = energy.Indoor[idx];
                double diff = mod - meas;
                sq += diff * diff; ab += Math.Abs(diff); bi += diff;
                res.Rows.Add(Tuple.Create(hr, meas, mod));
            }
            res.Points = res.Rows.Count;
            if (res.Points > 0) {
                res.RmseC = Math.Sqrt(sq / res.Points);
                res.MaeC = ab / res.Points;
                res.BiasC = bi / res.Points;
            }
            return res;
        }
    }
    public static class Ankara {
        // Site: Ankara city centre, Turkey time (UTC+3, standard meridian 45°E).
        public static readonly double Latitude=ClimateCatalog.For("ankara").Lat,Longitude=ClimateCatalog.For("ankara").Lon,StandardMeridian=Catalog.Number("constant.standardMeridian");
        public static readonly int RepresentativeDay=(int)Catalog.Number("constant.representativeDay");
        public static readonly double OutdoorPeakHour=Catalog.Number("constant.outdoorPeakHour");
        public static readonly string[] Months={"Ocak","Şubat","Mart","Nisan","Mayıs","Haziran","Temmuz","Ağustos","Eylül","Ekim","Kasım","Aralık"};
        public static readonly int[] Days={31,28,31,30,31,30,31,31,30,31,30,31};
        public static readonly double[] Mean=ClimateCatalog.For("ankara").Mean,High=ClimateCatalog.For("ankara").High,Low=ClimateCatalog.For("ankara").Low,Radiation=ClimateCatalog.For("ankara").Radiation;
        public static double Outside(int m,double hour){
            return ClimateCatalog.For("ankara").Outside(m,hour);
        }
        public static double Daylight(int m){
            return ClimateCatalog.For("ankara").Daylight(m);
        }
        // Spencer/Duffett-Smith equation of time (minutes, apparent minus mean solar time) for the representative day.
        public static double EquationOfTime(int m){
            int day=RepresentativeDay+Days.Take(m).Sum();
            double b=2*Math.PI*(day-Catalog.Number("constant.equationReferenceDay"))/Catalog.Number("constant.equationCycle");
            return Catalog.Number("constant.equationSin2")*Math.Sin(2*b)-Catalog.Number("constant.equationCos")*Math.Cos(b)-Catalog.Number("constant.equationSin")*Math.Sin(b);
        }
        // Local clock hour of solar noon: longitude offset from the standard meridian plus equation of time.
        public static double SolarNoon(int m){
            return 12+(StandardMeridian-Longitude)*4/60.0-EquationOfTime(m)/60;
        }
        public static string Clock(double hour){
            int minutes=(int)Math.Round(hour*60);return (minutes/60).ToString("00")+":"+(minutes%60).ToString("00");
        }
    }
    public sealed class LoadLine {
        public Device Device;public int Units;public double Hours,UnitWatts,Kw,Kwh;
    }
    public sealed class EnergyResult {
        public BioYear BioYear;public BioDay BioSample;public double[] Humidity,Carbon,Meter;public int OperatingDays;
        public Celsius FinalTemperature;
        public double Heat,Cool,HeatElectric,CoolElectric,DeviceElectric,Monthly,PeakHeat,PeakCool,MinIndoor,MaxIndoor,HoursOff,End,ReachHour=-1,ToReach,FullDaySolar;
        public double HoldHeat,HoldCool,PeakRequiredHeat,PeakRequiredCool,StoredDifference,LatentCool,TranspirationLitersPerDay,IndoorVpdKpa,MetabolicHeat,MetabolicCo2GramsPerHour,MonthlyLow,MonthlyHigh;
        public double Total {get{return HeatElectric+CoolElectric+DeviceElectric;}}
        public List<LoadLine> Loads=new List<LoadLine>();
        public double[] Indoor=new double[97],Outdoor=new double[97];
    }
    public static class Energy {
        const int Steps=288;const double Dt=24.0/Steps;

        sealed class Interval {public double H,Gain,Outdoor,Solar;}
        public static double FlowRequired(StudioCase s,LayoutResult a){return !s.Mushroom&&s.Plant.System=="nft"?a.Lines*s.Plant.Values["flow"]:0;}
        public static double PumpWatts(StudioCase s,LayoutResult a){return Catalog.Number("constant.waterDensity")*Catalog.Number("constant.gravity")*(FlowRequired(s,a)/60000)*s.House["pumpHead"]/(s.House["pumpEfficiency"]/100);}
        public static List<LoadLine> Equipment(StudioCase s,LayoutResult a){
            var loads=new List<LoadLine>();int pumps=s.Devices.Where(x=>x.Role=="pump").Sum(x=>x.Count);
            foreach(var d in s.Devices){
                int n=d.Count;double hours=d.Hours,watts=d.Watts;
                switch(d.Role){
                    case "lamp":
                        n*=a.Levels;hours=s.Mushroom?s.Fungus.Values["hours"]:s.Plant.Values["hours"];
                        if(s.Mushroom?(s.Fungus.Lamp=="dark"||s.Fungus.Lamp=="indirect"):s.Plant.Lamp=="day")n=0;
                        break;
                    case "pump":
                        if(s.Mushroom)n=0;
                        else if(s.PumpHydraulic && s.Plant.System=="nft" && pumps>0)watts=PumpWatts(s,a)/pumps;
                        break;
                    case "air":if(s.Mushroom||s.Plant.System!="dwc")n=0;break;
                    case "mist":if(!s.Mushroom)n=0;break;
                }
                var power=Kilowatt.FromWatts(n*watts);
                loads.Add(new LoadLine{Device=d,Units=n,Hours=hours,UnitWatts=watts,Kw=power.Value,Kwh=power.Over(new Hours(hours)).Value});
            }
            return loads;
        }
        // Integral of a daily timer over a sample, including a timer crossing midnight.
        static double OnFraction(double t,double start,double duration){
            double total=0;
            for(int day=-1;day<=0;day++){
                double from=start+24*day;total+=Math.Max(0,Math.Min(t+Dt,from+duration)-Math.Max(t,from));
            }
            return Math.Min(1,total/Dt);
        }
        public static EnergyResult Run(StudioCase s,LayoutResult a){
            if(s.ModelRevision==8)return BioYear.EnergyWithSensitivity(s,a);
            var baseRes=RunCore(s,a,1.0,0.0,1.0,-1,0,false);
            double du=(s.House.ContainsKey("uUncertainty")?s.House["uUncertainty"]:Catalog.Number("climate.uUncertainty"))/100.0;
            double dt=s.House.ContainsKey("tempUncertainty")?s.House["tempUncertainty"]:Catalog.Number("climate.tempUncertainty");
            double dr=s.Mushroom?(Mycology.Profiles[s.Fungus.Species].RespUncertaintyPct/100.0):0.0;
            if(du<=0 && dt<=0 && dr<=0){
                baseRes.MonthlyLow=baseRes.MonthlyHigh=baseRes.Monthly;
                return baseRes;
            }
            double uLo=Math.Max(0.1,1.0-du),uHi=1.0+du;
            double rLo=Math.Max(0.1,1.0-dr),rHi=1.0+dr;
            var samples=new List<double>{
                baseRes.Monthly,
                RunCore(s,a,uLo,dt,rHi,-1,0,false).Monthly,
                RunCore(s,a,uHi,-dt,rLo,-1,0,false).Monthly,
                RunCore(s,a,uLo,-dt,rLo,-1,0,false).Monthly,
                RunCore(s,a,uHi,dt,rHi,-1,0,false).Monthly
            };
            if(dr>0){
                samples.Add(RunCore(s,a,1.0,0.0,rLo,-1,0,false).Monthly);
                samples.Add(RunCore(s,a,1.0,0.0,rHi,-1,0,false).Monthly);
            }
            baseRes.MonthlyLow=samples.Min();
            baseRes.MonthlyHigh=samples.Max();
            return baseRes;
        }
        // Periodic spin-up (max 60 days until |T_end - T_start| < 0.05 C); only the converged final day is recorded.
        public static EnergyResult RunRepresentativeDay(StudioCase s,LayoutResult a,int monthIndex){
            if(s.ModelRevision==8){var selected=s.AsRevision(8);selected.Month=monthIndex+1;return BioYear.Calculate(selected,a).Display;}
            return RunCore(s,a,1.0,0.0,1.0,monthIndex,60,true);
        }
        public static Celsius OperatingDays(StudioCase s,LayoutResult layout,int month,int count,Celsius start,Action<ElectricityUse> record){
            if(month<1||month>12||count<1||count>31)throw new ArgumentOutOfRangeException("count");
            if(s.ModelRevision==8){
                var engine=new BioClimate(s,layout,start.Value);var date=new DateTime(s.Harvest.Start().Year,month,1);BioDay last=null;
                for(int i=0;i<count;i++){last=engine.Advance(date.AddDays(i),null,i==count-1);if(record!=null)record(last.Use);}
                return last.Trace.FinalTemperature;
            }
            return RunCore(s,layout,1,0,1,month-1,count,false,start,record).FinalTemperature;
        }
        public static EnergyResult RunDay(StudioCase s,LayoutResult layout,int month,Celsius start){
            if(month<1||month>12)throw new ArgumentOutOfRangeException("month");
            if(s.ModelRevision==8)return new BioClimate(s,layout,start.Value).Advance(new DateTime(s.Harvest.Start().Year,month,1),null,true).Trace;
            return RunCore(s,layout,1,0,1,month-1,1,false,start);
        }
        static EnergyResult RunCore(StudioCase s,LayoutResult a,double uScale,double shiftDelta,double respScale,int monthOverride=-1,int daysOverride=0,bool spinUp=false,Celsius? initial=null,Action<ElectricityUse> record=null){
            int m=monthOverride>=0?monthOverride:(s.Month-1);var h=s.House;var outp=new EnergyResult();outp.Loads=Equipment(s,a);
            outp.DeviceElectric=outp.Loads.Sum(x=>x.Kwh);
            double c=(PhysicsConstants.AirDensity*PhysicsConstants.AirCp*a.Volume+PhysicsConstants.WaterCp*h["mass"])/3600000;
            var city=ClimateCatalog.For(s.City);
            double hg=h["groundU"]*a.Area/1000,ho=(h["u"]*uScale)*a.Envelope/1000,airK=PhysicsConstants.AirDensity*PhysicsConstants.AirCp/3600000;
            double canopyFrac=s.Mushroom?0:Math.Min(PhysicsConstants.CanopyMaxFrac,a.Surface/Math.Max(1.0,a.Area));
            double targetT=s.Target();
            double rhPct=s.Mushroom?s.Fungus.Values["humidity"]:s.Plant.Values["humidity"];
            double esKpa=PhysicsConstants.SaturationKpa(new Celsius(targetT));
            outp.IndoorVpdKpa=Math.Max(0,esKpa*(1.0-Math.Max(0,Math.Min(100,rhPct))/100.0));
            double mushDryKg=s.Mushroom?new BatchCapacity(s,a,s.Harvest.For(s).Density).DryKg:0;
            var mProf=s.Mushroom?Mycology.Profiles[s.Fungus.Species]:null;
            bool isFruiting=s.Mushroom && s.Fungus.Stage!="incubation";
            double metabolicKw=s.Mushroom?(mushDryKg*(isFruiting?mProf.RespFruitingWKg:mProf.RespIncubationWKg)*respScale/1000.0):0;
            outp.MetabolicCo2GramsPerHour=s.Mushroom?(mushDryKg*(isFruiting?mProf.Co2FruitingGKgH:mProf.Co2IncubationGKgH)):0;
            var day=new Interval[Steps];double sunlight=city.Daylight(m),sunrise=city.SolarNoon(m)-sunlight/2;
            for(int i=0;i<Steps;i++){
                double t=i*Dt,ext=city.Outside(m,t+Dt/2)+h["shift"]+shiftDelta;
                double phase1=Math.Max(0,Math.Min(1,(t-sunrise)/sunlight)),phase2=Math.Max(0,Math.Min(1,(t+Dt-sunrise)/sunlight));
                double share=(Math.Cos(Math.PI*phase1)-Math.Cos(Math.PI*phase2))/2;
                double solar=city.Radiation[m]/3.6*share*a.Area*h["solar"]/100/Dt;
                double vent=a.Volume*h["ach"],deviceHeat=0;
                foreach(var load in outp.Loads){
                    if(load.Units==0)continue;double on=OnFraction(t,load.Device.Start,load.Hours);
                    deviceHeat+=on*load.Kw*load.Device.HeatPercent/100;
                    if(load.Device.Role=="vent")vent+=on*load.Units*h["ventFlow"];
                }
                double exterior=ho+airK*vent;
                double transpLPerHr=s.Mushroom?0:((solar*PhysicsConstants.RadiativeTranspirationShare*canopyFrac)/PhysicsConstants.LatentHeatKwhPerL + (a.Surface*PhysicsConstants.VpdTranspirationCoeff*outp.IndoorVpdKpa)/24.0);
                double latentKw=transpLPerHr*PhysicsConstants.LatentHeatKwhPerL;
                outp.TranspirationLitersPerDay+=transpLPerHr*Dt;
                outp.LatentCool+=latentKw*Dt;
                outp.MetabolicHeat+=metabolicKw*Dt;
                day[i]=new Interval{H=exterior+hg,Gain=exterior*ext+hg*h["groundT"]+solar-latentKw+metabolicKw+deviceHeat,Outdoor=ext,Solar=solar};
                double required=day[i].H*s.Target()-day[i].Gain;
                outp.HoldHeat+=Math.Max(0,required)*Dt;outp.HoldCool+=Math.Max(0,-required)*Dt;
                outp.PeakRequiredHeat=Math.Max(outp.PeakRequiredHeat,required);outp.PeakRequiredCool=Math.Max(outp.PeakRequiredCool,-required);
                outp.FullDaySolar+=solar*Dt;
            }
            double temp=initial.HasValue?initial.Value.Value:h["start"],target=s.Target(),heatCap=h["heat"],coolCap=h["cool"],copH=h["heatCOP"],copC=h["coolCOP"];
            outp.StoredDifference=c*(target-temp);
            outp.Indoor[0]=temp;outp.Outdoor[0]=city.Outside(m,0)+h["shift"];outp.MinIndoor=outp.MaxIndoor=temp;
            if(Math.Abs(temp-target)<1e-8)outp.ReachHour=0;
            int totalDays=daysOverride>0?daysOverride:Ankara.Days[m];
            if(spinUp)temp=s.Target();
            for(int d=0;d<totalDays;d++){
                double dayStartTemp=temp;
                double heatingElectric=0,coolingElectric=0;
                bool recordDay=spinUp || d==0;
                if(spinUp){
                    outp.Heat=0;outp.Cool=0;outp.PeakHeat=0;outp.PeakCool=0;outp.HoursOff=0;outp.Monthly=0;
                    outp.ReachHour=-1;outp.ToReach=0;outp.MinIndoor=temp;outp.MaxIndoor=temp;
                    outp.Indoor[0]=temp;outp.Outdoor[0]=city.Outside(m,0)+h["shift"]+shiftDelta;
                }
                for(int i=0;i<Steps;i++){
                    var q=day[i];double before=temp,delta=target-before;
                    double hold=Math.Min(heatCap,Math.Max(-coolCap,q.H*target-q.Gain));
                    double power=Math.Abs(delta)<1e-8?hold:(delta>0?heatCap:-coolCap);
                    double asymptote=(q.Gain+power)/q.H;
                    double end=asymptote+(before-asymptote)*Math.Exp(-q.H*Dt/c);
                    double first=Dt,after=0;
                    bool reaches=Math.Abs(delta)>=1e-8 && (delta>0?end>=target:end<=target);
                    if(reaches){
                        first=Math.Max(0,Math.Min(Dt,-c/q.H*Math.Log((target-asymptote)/(before-asymptote))));
                        after=Dt-first;double tail=(q.Gain+hold)/q.H;
                        end=tail+(target-tail)*Math.Exp(-q.H*after/c);
                    }
                    double heat=Math.Max(0,power)*first+Math.Max(0,hold)*after;
                    double cool=Math.Max(0,-power)*first+Math.Max(0,-hold)*after;
                    if(recordDay){
                        if(outp.ReachHour<0){
                            outp.ToReach+=Math.Max(0,power)*first/copH+Math.Max(0,-power)*first/copC;
                            if(reaches)outp.ReachHour=i*Dt+first;
                        }
                        outp.Heat+=heat;outp.Cool+=cool;
                        outp.PeakHeat=Math.Max(outp.PeakHeat,Math.Max(Math.Max(0,power),after>0?hold:0));
                        outp.PeakCool=Math.Max(outp.PeakCool,Math.Max(Math.Max(0,-power),after>0?-hold:0));
                        outp.MaxIndoor=Math.Max(outp.MaxIndoor,end);outp.MinIndoor=Math.Min(outp.MinIndoor,end);
                        if(Math.Abs((before+end)/2-target)>.5)outp.HoursOff+=Dt;
                        if(i%3==2){int j=(i+1)/3;outp.Indoor[j]=end;outp.Outdoor[j]=city.Outside(m,(i+1)*Dt)+h["shift"];}
                    }
                    temp=end;heatingElectric+=heat/copH;coolingElectric+=cool/copC;
                }
                if(recordDay)outp.End=temp;
                var dayUse=new ElectricityUse(new KilowattHour(heatingElectric),new KilowattHour(coolingElectric),new KilowattHour(outp.DeviceElectric));
                outp.Monthly+=dayUse.Total.Value;
                if(record!=null)record(dayUse);
                if(spinUp && d>=1 && Math.Abs(temp-dayStartTemp)<0.05)break;
            }
            outp.FinalTemperature=new Celsius(temp);
            double vpdSum=0;
            for(int vi=0;vi<outp.Indoor.Length;vi++){
                double ti=outp.Indoor[vi];
                double esi=PhysicsConstants.SaturationKpa(new Celsius(ti));
                vpdSum+=Math.Max(0,esi*(1.0-Math.Max(0,Math.Min(100,rhPct))/100.0));
            }
            outp.IndoorVpdKpa=vpdSum/outp.Indoor.Length;
            outp.HeatElectric=outp.Heat/copH;outp.CoolElectric=outp.Cool/copC;return outp;
        }
    }
    public sealed class DayFit {
        public BioYear BioYear;
        public int MeanScore,AnnualMeanScore;public double AirHours;public int[] MonthlyScores=new int[12];
        public static DayFit EvaluateYear(StudioCase s,LayoutResult layout,EnergyResult selectedMonthEnergy){
            if(s.ModelRevision==8)return (selectedMonthEnergy.BioYear??BioYear.Calculate(s,layout)).Fit;
            if(!s.Mushroom&&Model.Evaluate(s.Plant).Error!=null)return null;
            var current=Evaluate(s,selectedMonthEnergy);
            double weightedSum=0;int totalDays=0;
            for(int m=0;m<12;m++){
                var en=Energy.RunRepresentativeDay(s,layout,m);
                var df=Evaluate(s,en);
                current.MonthlyScores[m]=df.MeanScore;
                weightedSum+=df.MeanScore*Ankara.Days[m];
                totalDays+=Ankara.Days[m];
            }
            current.AnnualMeanScore=(int)Math.Round(weightedSum/Math.Max(1,totalDays),MidpointRounding.AwayFromZero);
            return current;
        }
        public static DayFit Evaluate(StudioCase s,EnergyResult energy){
            if(s.ModelRevision==8&&energy.BioSample!=null)return new DayFit{MeanScore=(int)Math.Round(energy.BioSample.Fit),AirHours=energy.BioSample.AirHours,BioYear=energy.BioYear};
            var result=new DayFit();double accumulated=0;
            var p=s.Plant;var sample=new Scenario{Plant=p.Plant,Lamp=p.Lamp,System=p.System,LightMode=p.LightMode,Values=new Dictionary<string,double>(p.Values)};
            var f=s.Fungus;var targets=s.Mushroom?f.Bands(s.ModelRevision):null;var tempBand=s.Mushroom?targets.First(b=>b.Key=="air"):null;
            var plantRange=Model.Data.plants[p.Plant].air;
            int otherGood=s.Mushroom?targets.Count(b=>b.Key!="air"&&b.Meets(f.Effective(b.Key))):0;
            for(int i=1;i<energy.Indoor.Length;i++){
                double t=(energy.Indoor[i-1]+energy.Indoor[i])/2;bool within;
                if(s.Mushroom){within=tempBand.Meets(t);accumulated+=100.0*(otherGood+(within?1:0))/targets.Count;}
                else{within=t>=plantRange[0]-1e-8&&t<=plantRange[1]+1e-8;sample.Values["air"]=t;accumulated+=Model.Evaluate(sample).Total;}
                if(within)result.AirHours+=.25;
            }
            result.MeanScore=(int)Math.Round(accumulated/(energy.Indoor.Length-1),MidpointRounding.AwayFromZero);return result;
        }
    }
}
