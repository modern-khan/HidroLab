using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;
using HidroLab;

static class FoundationChecks {
    sealed class ReferenceSet {public string baseline{get;set;} public double absoluteTolerance{get;set;} public List<ReferenceCase> cases{get;set;}}
    sealed class ReferenceCase {
        public StudioCase scenario{get;set;}
        public string key{get;set;} public long sites{get;set;} public int annualScore{get;set;} public int yearTours{get;set;}
        public double electricDay{get;set;} public double electricMonth{get;set;} public double noonC{get;set;} public double seasonLow{get;set;} public double seasonHigh{get;set;}
    }
    static readonly List<string> Rows=new List<string>();
    static int failed,passed;
    static void Check(string name,bool ok,string detail=""){
        if(ok)passed++;else failed++;
        string line=(ok?"OK    ":"FAIL  ")+name+(detail.Length>0?" · "+detail:"");Rows.Add(line);Console.WriteLine(line);
    }
    static bool Close(double actual,double expected,double tolerance){return Math.Abs(actual-expected)<=tolerance;}
    static void Analytic(){
        Rows.Add("\nBirim ve analitik çözüm kontrolleri");
        Check("250 W × 8 sa = 2 kWh",Kilowatt.FromWatts(250).Over(new Hours(8)).Value==2);
        Check("250 µmol/m²/s × 16 sa = 14,4 mol/m²",Close(new PhotonFluxDensity(250).Over(new Hours(16)).MolesPerSquareMetre,14.4,1e-11));
        var s=new StudioCase{ModelRevision=7};var l=LayoutResult.Solve(s);
        Check("Pompa gücü ρgQH/η",Close(Energy.PumpWatts(s,l),1000*9.80665*(48*1.3/60000)*2/.45,1e-8));
        Check("Güneş öğlesi boylam etkisi",Close(ClimateCatalog.For("ankara").SolarNoon(0)-ClimateCatalog.For("antalya").SolarNoon(0),(30.71-32.86)/15,1e-9));
        Check("Katalog ve EXE sürümleri",typeof(StudioCase).Assembly.GetName().Version.ToString()==Catalog.Version);
        Check("Katalog sayısal birim ve kaynak bütünlüğü",Catalog.Data.parameters.Values.All(p=>p.unit.Length>0&&Catalog.Data.sources.ContainsKey(p.source)));
        var jan=Energy.Run(s,l);
        Check("Yatay günlük ışınımın ısıl integrali",Close(jan.FullDaySolar,Ankara.Radiation[0]/3.6*l.Area*s.House["solar"]/100,1e-8));
        Check("Isıtma ve soğutma COP dönüşümü",Close(jan.Heat/s.House["heatCOP"]+jan.Cool/s.House["coolCOP"]+jan.Loads.Sum(x=>x.Kwh),jan.Total,1e-9));
        var uniform=Enumerable.Repeat(5.0,12).ToArray();
        ClimateCatalog.Cities.Add("analytic",new CityClimate{Lat=39.93,Lon=32.86,Mean=uniform,Low=uniform,High=uniform,Radiation=new double[12]});
        try{
            var free=new StudioCase{ModelRevision=7, Mushroom=true,City="analytic"};free.Devices.Clear();
            free.House["heat"]=free.House["cool"]=free.House["ach"]=free.House["groundU"]=0;free.House["mass"]=30000;
            var volume=LayoutResult.Solve(free);var trace=Energy.RunDay(free,volume,1,new Celsius(20));
            double conductance=free.House["u"]*volume.Envelope/1000,capacity=(1.10*1005*volume.Volume+4180*30000)/3600000;
            double equilibrium=5+9.5*10/1000/conductance;
            Func<double,double> solution=t=>equilibrium+(20-equilibrium)*Math.Exp(-conductance*t/capacity);
            Check("Serbest soğumada analitik sıcaklık (15 dakika ve 24 saat)",Close(trace.Indoor[1],solution(.25),1e-8)&&Close(trace.FinalTemperature.Value,solution(24),1e-8));
        }finally{ClimateCatalog.Cities.Remove("analytic");}
        s.Devices.Clear();s.Devices.Add(new Device("base","Sayaç",1,1000,24,0,0));s.House["heat"]=0;s.House["cool"]=0;
        s.Harvest.StartDate="2023-07-01";s.Harvest.SeasonDays=180;
        var year=ElectricityCalendar.Calculate(s,LayoutResult.Solve(s));
        Check("Artık günlü yılda sabit 1 kW yükün integrali",year.Days.Count==366&&year.Season.Total.Value==4320&&year.Year.Total.Value==8784&&year.AverageOperatingDay.Value==24);
        s.Harvest.YearRound=false;
        var season=ElectricityCalendar.Calculate(s,LayoutResult.Solve(s));
        Check("Sezon dışı kapalı günlerin tüketimi",season.OperatingDays==180&&season.Year.Total.Value==4320&&season.Days.Skip(180).All(d=>!d.Operating&&d.Use.Total.Value==0));
        var actual=new StudioCase{ModelRevision=7};actual.Harvest.StartDate="2026-01-01";
        var layout=LayoutResult.Solve(actual);var cal=ElectricityCalendar.Calculate(actual,layout);
        Check("Ocak tüketimi ile kesintisiz günlük integral",Close(cal.Days.Take(31).Sum(d=>d.Use.Total.Value),Energy.Run(actual,layout).Monthly,1e-6));
    }
    static void Regressions(string path){
        var reference=new JavaScriptSerializer().Deserialize<ReferenceSet>(File.ReadAllText(path));
        Rows.Add("\nKaydedilmiş regresyonlar · "+reference.baseline+" · mutlak tolerans "+reference.absoluteTolerance.ToString("G",CultureInfo.InvariantCulture));
        foreach(var v in reference.cases){
            var s=v.scenario;s.Format=5;s.ModelRevision=7;s.Check();
            var a=LayoutResult.Solve(s);var en=Energy.Run(s,a);var fit=DayFit.EvaluateYear(s,a,en);var h=Harvest.Estimate(s,a,fit);
            double[] expected={v.sites,v.electricDay,v.electricMonth,v.noonC,v.annualScore,v.yearTours,v.seasonLow,v.seasonHigh};
            double[] measured={a.Sites,en.Total,en.Monthly,en.Indoor[48],fit.AnnualMeanScore,h.Year.Events.Count,h.Season.Low,h.Season.High};
            string[] names={"yer","günlük kWh","aylık kWh","öğle °C","uyum puanı","yıllık tur","sezon alt kg","sezon üst kg"};
            for(int i=0;i<expected.Length;i++)Check(v.key+" · "+names[i],Close(measured[i],expected[i],reference.absoluteTolerance),
                "sapma "+(measured[i]-expected[i]).ToString("G4",CultureInfo.InvariantCulture));
        }
    }
    public static int Main(string[] args){
        string pilotStatus="Ölçüm sağlanmadı. Saha doğruluğu henüz değerlendirilemedi.";
        try{
            Analytic();Regressions(args[0]);CalibrationChecks.Run(Check);BioChecks.Run(Check,Rows.Add);
            if(args[3]!="-"){
                var scenario=StudioCase.Load(args[4]);var config=new CalibrationOptions{ReferenceDate=scenario.Harvest.Start(),InputIsTurkey=args[7]=="Turkey",
                    UtcOffsetMinutes=args[7]=="Turkey"?180:int.Parse(args[7],CultureInfo.InvariantCulture),SensorDelayMinutes=int.Parse(args[8]),SampleMinutes=int.Parse(args[9])};
                var series=ObservationSeries.Parse(File.ReadAllText(args[3]),config);
                if(!series.Dated||series.Points.Count<2)throw new InvalidDataException("Pilot doğrulaması için tarih damgalı gözlemler gerekli.");
                if(scenario.Calibrations.Any(c=>c.FileHash==series.FileHash))throw new InvalidDataException("Pilot dosyası katsayı tahminiyle aynı veri kümesini içeriyor.");
                foreach(var record in scenario.Calibrations){
                    var from=DateTime.ParseExact(record.FirstDate,"yyyy-MM-dd",CultureInfo.InvariantCulture);
                    var to=DateTime.ParseExact(record.LastDate,"yyyy-MM-dd",CultureInfo.InvariantCulture);
                    if(series.Points.Any(p=>p.LocalTime.Date>=from&&p.LocalTime.Date<=to))
                        throw new InvalidDataException("Pilot günleri bu senaryonun kalibrasyon dönemiyle çakışıyor. Ayrı dönemdeki ölçümleri kullanın.");
                }
                var versions=CalibrationEngine.CompareVersions(scenario,series,System.Threading.CancellationToken.None);
                var metrics=versions[1];Rows.Add("Bağımsız pilot · Model 7 "+versions[0].Display()+" · Model 8 "+versions[1].Display());
                pilotStatus=metrics.Display()+" · "+series.Diagnosis()+" · ölçüm metni SHA256 "+series.FileHash;
                Check("Bağımsız pilot sıcaklık RMSE eşiği",metrics.Rmse<=double.Parse(args[5],CultureInfo.InvariantCulture),pilotStatus);
            }
        }catch(Exception ex){if(args[3]!="-")pilotStatus="Tamamlanamadı · "+ex.GetBaseException().Message;Check("Denetim çalıştırma",false,ex.ToString());}
        var text=new StringBuilder();
        text.AppendLine("HidroLab · Model kartı").AppendLine("Model "+Catalog.Data.modelVersion+" · Veri "+Catalog.Data.dataVersion+" · EXE "+Catalog.Version);
        text.AppendLine("Üretim zamanı (UTC) "+DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm")).AppendLine("Çalıştırılan EXE SHA256 "+args[6]);
        text.AppendLine("Temel v6 kontrolleri "+args[2]).AppendLine("Ek kontroller "+passed+" geçti / "+failed+" başarısız");
        text.AppendLine("Pilot sıcaklık doğrulaması · "+pilotStatus).AppendLine("Pilot RMSE değerlendirme eşiği "+args[5]+" °C");
        text.AppendLine("Kapsam · Model 7 geriye uyum, Model 8 birleşik denge, beş istasyonda blok örneklemesi, sezon takvimi ve ortak senaryoda sürüm farkı. Saha doğruluğu için ayrı dönemde ölçüm gerekir.");
        foreach(string line in Rows)text.AppendLine(line);
        File.WriteAllText(args[1],text.ToString(),new UTF8Encoding(true));
        return failed>0?1:0;
    }
}
