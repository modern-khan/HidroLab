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
    static bool MarkedSynthetic(string content){
        foreach(string row in content.TrimStart('\ufeff').Split(new[]{'\n','\r'})){
            string comment=row.TrimStart();
            if(!comment.StartsWith("#"))continue;
            comment=comment.Normalize().Replace('İ','I');
            if(comment.IndexOf("sentetik",StringComparison.OrdinalIgnoreCase)>=0||comment.IndexOf("synthetic",StringComparison.OrdinalIgnoreCase)>=0)return true;
        }
        return false;
    }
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
            free.Harvest.LimitSubstrate=true;free.Fungus.Values["batchKg"]=10;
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
            // The v6 reference scenarios used a fixed budget of dry substrate per batch.
            var s=v.scenario;s.Format=StudioCase.CurrentFormat;s.ModelRevision=7;s.Harvest.LimitSubstrate=true;s.Check();
            var a=LayoutResult.Solve(s);var en=Energy.Run(s,a);var fit=DayFit.EvaluateYear(s,a,en);var h=Harvest.Estimate(s,a,fit);
            double[] expected={v.sites,v.electricDay,v.electricMonth,v.noonC,v.annualScore,v.yearTours,v.seasonLow,v.seasonHigh};
            double[] measured={a.Sites,en.Total,en.Monthly,en.Indoor[48],fit.AnnualMeanScore,h.Year.Events.Count,h.Season.Low,h.Season.High};
            string[] names={"yer","günlük kWh","aylık kWh","öğle °C","uyum puanı","yıllık tur","sezon alt kg","sezon üst kg"};
            for(int i=0;i<expected.Length;i++)Check(v.key+" · "+names[i],Close(measured[i],expected[i],reference.absoluteTolerance),
                "sapma "+(measured[i]-expected[i]).ToString("G4",CultureInfo.InvariantCulture));
        }
    }
    [STAThread]
    public static int Main(string[] args){
        string pilotStatus="Ölçüm sağlanmadı. Saha doğruluğu henüz değerlendirilemedi.";
        var field=new List<string>();bool supplied=args[3]!= "-";bool fieldPass=false;bool mathDone=false;
        try{
            Analytic();Regressions(args[0]);Rows.Add("\nSENTETİK · kontrollü veri, sensör ve kalibrasyon deneyleri");CalibrationChecks.Run(Check);
            Check("SENTETİK · pilot üstbilgisindeki Türkçe ve İngilizce sentetik veri etiketi",new[]{"# SENTETİK","# SENTETIK","# sentetik","# Synthetic"}.All(MarkedSynthetic)&&!MarkedSynthetic("# Sera sayacı\nzaman;sayac_kwh"));
            Rows.Add("\nSENTETİK · biyofizik, gözlemlerden üretilen iklim yılları ve sabit senaryo kıyası");BioChecks.Run(Check,Rows.Add);DecisionChecks.Run(Check);
            Rows.Add("\nMantar verileri · yayın tablolarıyla karşılaştırma ve sentetik model kontrolleri");FungusChecks.Run(Check);
            Rows.Add("\nWindows masaüstü · örnek senaryolarla arayüz kontrolleri");DesktopChecks.Run(Check);mathDone=true;
            if(args[3]!="-"){
                var scenario=StudioCase.Load(args[4]);var config=new CalibrationOptions{ReferenceDate=scenario.Harvest.Start(),InputIsTurkey=args[7]=="Turkey",
                    UtcOffsetMinutes=args[7]=="Turkey"?180:int.Parse(args[7],CultureInfo.InvariantCulture),SensorDelayMinutes=int.Parse(args[8]),SampleMinutes=int.Parse(args[9])};
                var content=File.ReadAllText(args[3]);int used=0;bool tempPassed=true;
                if(MarkedSynthetic(content))
                    throw new InvalidDataException("Sentetik olarak işaretlenmiş dosya saha doğrulamasında kullanılamaz.");
                foreach(var signal in ObservationSeries.SignalsIn(content)){
                    config.Signal=signal;var series=ObservationSeries.Parse(content,config);
                    if(series.Points.Count==0){field.Add(signal+" · kullanılabilir ölçüm yok.");continue;}
                    if(!ModelAudit.Independent(scenario,series))throw new InvalidDataException("En az iki tarihli bağımsız gözlem gerekir. Pilot kalibrasyon dosyası veya tarihiyle örtüşemez.");
                    var token=System.Threading.CancellationToken.None;
                    if(signal=="temp"){
                        var v=CalibrationEngine.CompareVersions(scenario,series,token);
                        tempPassed=v[1].Rmse<=double.Parse(args[5],CultureInfo.InvariantCulture);
                        field.Add("İç sıcaklık · Model 7 "+v[0].Display()+" · Model 8 "+v[1].Display()+(tempPassed?" · eşik geçti":" · eşik aşıldı"));
                    }else{
                        var result=CalibrationEngine.Compare(scenario,series,token);
                        field.Add((signal=="rh"?"Bağıl nem":"Elektrik tüketimi")+" · "+result.Statistics.Display()+" · tanımlanmış kabul eşiği yok");
                        if(signal=="energy"){double actual=series.Points.Sum(x=>x.Value);if(actual>0)field.Add("Eşleşen aralıkların toplam enerji sapması %"+Model.F(100*(result.Predictions.Sum()-actual)/actual));}
                    }
                    used++;field.Add(series.Diagnosis()+" · "+series.Points.First().LocalTime.ToString("yyyy-MM-dd")+" / "+series.Points.Last().LocalTime.ToString("yyyy-MM-dd")+" · SHA256 "+series.FileHash);
                }
                if(used==0)throw new InvalidDataException("Pilot dosyasında tarihli kullanılabilir veri bulunamadı.");
                fieldPass=tempPassed;pilotStatus=used+" ölçüm kanalı değerlendirildi.";
            }
        }catch(Exception ex){if(mathDone&&supplied)pilotStatus="Tamamlanamadı · "+ex.GetBaseException().Message;else Check("Denetim çalıştırma",false,ex.ToString());}
        var text=new StringBuilder();
        text.AppendLine("HidroLab · Model kartı").AppendLine("Model "+Catalog.Data.modelVersion+" · Veri "+Catalog.Data.dataVersion+" · EXE "+Catalog.Version);
        text.AppendLine("Üretim zamanı (UTC) "+DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm")).AppendLine("Çalıştırılan EXE SHA256 "+args[6]);
        text.AppendLine().AppendLine("1. Matematiksel tutarlılık");
        text.AppendLine("Temel v6 kontrolleri "+args[2]).AppendLine("Ek kontroller "+passed+" geçti / "+failed+" başarısız");
        text.AppendLine("Analitik eşitlikler, yazılım regresyonları ve sentetik senaryolar sayısal davranışı sınar. NOAA / NASA iklim girdileri gözleme dayalıdır.");
        text.AppendLine("Kapsam · geriye uyum, ısı ve nem dengesi, hasat ve ışık modelleri, eşleşmiş hava blokları, sayaç integrali, nakit ve tasarım kıyası.");
        text.AppendLine().AppendLine("Model 7 → Model 8 · yöntem neden değişti?");
        text.AppendLine("Isı, nem, CO₂ · terleme ve solunumun ürettiği su ve gaz, sonraki adımın iklimini etkiler.");
        text.AppendLine("Terleme · ışınım, VPD, yaprak alanı ve yaprak direnci gizli ısı yükünü belirler.");
        text.AppendLine("Takvim · sıcak veya soğuk bir dönem aynı türün hasat tarihini değiştirebilir.");
        text.AppendLine("Bitkisel verim · su ve besin, ışık, sıcaklık ve CO₂ farklı şekillerde ürün kütlesini sınırlar.");
        text.AppendLine("Mantar · aynı türün iki substratta verdiği ürün ve su tüketimi farklı olabilir.");
        text.AppendLine("8.2 mantar düzeltmesi · BE yayımlanan reçete ve flaş kapsamına bağlandı. Deneydeki başlangıç evresi takvime, Reishi gövdesinin kuru payı su ve kütle dengesine işlendi. Ankara mantar odası ve tartılmış hasatlarıyla bağımsız doğrulama için saha verisi gerekir.");
        text.AppendLine("8.3 raf kapasitesi · Önceki 10 kg varsayımı değişen rafları çoğu senaryoda boş bırakıyordu. Parti kuru kütlesi dolu kap sayısından hesaplanır. Sabit substrat stoku için ayrı seçim vardır.");
        text.AppendLine("8.4 yatırım ve mantar BE · Çatı yüksekliği ve gerçek NFT uzunluğu maliyeti etkilediği için örtü alanı ile kanallar ayrı fiyatlanır. Tür değişiminde eksik kalan BE için deney reçetesi yüklenir. Özel reçete ile tartım kaydı ayrı tutulur.");
        text.AppendLine("8.5 sonuçların yorumu · Ayar ve simülasyon puanları farklı dönemleri anlattığı için ayrı gösterilir. Yerleşim özeti raf başına katı gösterir. İlk yıl faaliyet nakdi işletme giderleri düşülerek sunulur. Verim ve iklim denklemleri korunmuştur.");
        text.AppendLine("8.6 üretim · Satılabilir hasat, kayıplardan sonra gram hassasiyetinde ürün veren turları sayar. Tank açıkken mineral uyumu güncel derişimlerle hesaplanır. Dinamik karbon açıkken net karbon kazanımı iki verim yöntemini de sınırlar.");
        text.AppendLine("8.6 karar · Proje süresi değişince aynı tohumla ilk yıl örnekleri korunur. Medyan ürünü sıfır veya seçilen alt sınırın altında olan tasarımlar önerilmez. Bu kontroller sentetik senaryolara dayanır.");
        text.AppendLine("İklim riski · gözlenen hava blokları sıcaklık ve bulutluluğun birlikte değişimini korur. 8.1'de günlük ışınım ve belgelenmiş hasat eşikleri de örneklenir.");
        text.AppendLine("Doğrulama · aynı girişlerde sürüm farkı, tek-girdi duyarlılığı ve bağımsız ölçüm ayrı okunur.");
        foreach(string line in Rows)text.AppendLine(line);
        text.AppendLine().AppendLine(!supplied?"2. Saha doğrulaması (şu an: yok)":"2. Saha doğrulaması ("+(fieldPass?"bağımsız ölçüm":"kontrol başarısız")+")");
        text.AppendLine("Bağımsız pilot · "+pilotStatus).AppendLine("Pilot RMSE değerlendirme eşiği "+args[5]+" °C");
        foreach(string line in field)text.AppendLine(line);
        text.AppendLine("Tartılmış hasat ve gerçekleşen satışlar için bağımsız doğrulama raporlanmadı.");
        File.WriteAllText(args[1],text.ToString(),new UTF8Encoding(true));
        return failed>0||supplied&&!fieldPass?1:0;
    }
}
