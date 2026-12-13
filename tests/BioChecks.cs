using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using HidroLab;

static class BioChecks {
    static readonly DateTime Start=new DateTime(2026,1,1);
    static StudioCase Case(){var s=new StudioCase();s.Harvest.StartDate="2026-01-01";return s;}
    static bool Close(double a,double b,double epsilon=1e-7){return Math.Abs(a-b)<epsilon;}
    static BioYear Year(StudioCase s){return BioYear.Calculate(s,LayoutResult.Solve(s));}
    public static void Run(Action<string,bool,string> check,Action<string> log){
        Action<string,bool> ok=(k,v)=>check(k,v,"");
        var zoneValues=new[]{10.0,20,30};ZoneExchange.Relax(zoneValues,2,.25);
        ok("Bölge karışımı toplamı korur, farkı azaltır",Close(zoneValues.Sum(),60)&&zoneValues[2]-zoneValues[0]<20);
        ok("Karbon kinetiği CO₂ ve ışığa yanıt verir, karanlıkta solunum olur",
            CarbonKinetics.Net(500,800,20,1,12,1.5,20)>CarbonKinetics.Net(500,400,20,1,12,1.5,20)&&CarbonKinetics.Net(0,800,20,1,12,1.5,20)<0);
        var extended=Case();extended.House["tiers"]=2;extended.Bio["zones"]=2;extended.Bio["dynamicCarbon"]=1;extended.Bio["reservoirEnabled"]=1;
        var recordExtended=new BioClimate(extended,LayoutResult.Solve(extended)).Advance(Start,null,true);
        ok("Çok bölgeli model ve tank bilançosu sonlu; element kütlesi kapanır",recordExtended.ZoneTemperature.Length==2&&recordExtended.ZoneTemperature.All(x=>!double.IsNaN(x))&&recordExtended.NutrientMgL.All(x=>x>=0)&&Close(recordExtended.NutrientAddedG,recordExtended.NutrientMassG+recordExtended.NutrientUptakeG+recordExtended.NutrientDischargedG,.001));
        extended.Bio["nutrientPurge"]=.2;extended.Bio["nutrientDoseRate"]=0;
        var tank=new NutrientLedger(extended);var tankFirst=new BioDay();tank.BeginDay(tankFirst);var fraction=tank.Advance(tankFirst,4,100,24);tank.EndDay(tankFirst);
        ok("Tank altı elementte stok sınırı ve tahliye; su hacmi sabit",fraction<1&&tankFirst.ReservoirPurgeL>0&&Close(tankFirst.ReservoirWaterL,tankFirst.ReservoirVolumeL+4+tankFirst.ReservoirPurgeL)&&Enumerable.Range(0,6).All(j=>Close(tankFirst.NutrientAddedByElementG[j],tankFirst.NutrientMassByElementG[j]+tankFirst.NutrientUptakeByElementG[j]+tankFirst.NutrientDischargedByElementG[j],.001)));
        var s=Case();ok("B varsayılanı ve 25 türün katalog bağlantısı",s.ModelRevision==8&&BioCatalog.Data.Plants.Keys.OrderBy(k=>k).SequenceEqual(Model.Data.plants.Keys.OrderBy(k=>k))&&BioCatalog.Data.Plants.Values.All(p=>p.First>0&&p.Cap>p.Base&&p.Lai.Length==3&&p.Rs.Length==3&&p.Impact.ContainsKey("ec")));
        ok("B1 kapalı hacimde su/CO₂ ve saf hava değişiminin analitik çözümü",Close(BioPhysics.Mix(10,4,0,2,3),16)&&Close(BioPhysics.Mix(800,400,2,0,1),400+400*Math.Exp(-2)));
        ok("B1 doygunluk, bağıl nem ve VPD dönüşümleri",Close(BioPhysics.Rh(21,BioPhysics.Vapor(21,67)),67)&&Close(BioPhysics.Vpd(21,BioPhysics.Vapor(21,100)),0));
        double pm=BioPhysics.Transpiration(20,1,100,2,150,100,100);
        double expected=(144.74*100+1.10*1005*1000/100)/(144.74+66.5*2.5)/(PhysicsConstants.LatentHeatKwhPerL*1000);
        ok("B2 genel Penman–Monteith bağımsız sayı, LAI=0 ve direnç yönü",Math.Abs(pm-expected)<.0005&&BioPhysics.Transpiration(20,1,100,0,150,100,100)==0&&BioPhysics.Transpiration(20,1,100,2,260,100,100)<pm);
        ok("B3 derece-gün tabanı ve üst sıcaklık sınırı",BioPhysics.DegreeDay(2,4,28)==0&&BioPhysics.DegreeDay(19,4,28)==15&&BioPhysics.DegreeDay(31,4,28)==24);
        ok("B4 ölçüt eğrisi, plato ve ikinci dereceden sapma",Close(BioPhysics.BandResponse(3,4,6,2),.75)&&BioPhysics.BandResponse(5,4,6,2)==1&&BioPhysics.BandResponse(9,4,6,2)==0);
        var y=Year(s);var e=y.Display;var d=y.Selected;
        ok("B1 takvim ve 15 dakikalık sensör dizileri",e.Humidity.Length==97&&e.Carbon.Length==97&&e.Humidity.All(v=>v>=0&&v<=100)&&e.Carbon.All(v=>v>=0)&&e.Humidity.Max()-e.Humidity.Min()>1&&d.Transpired>0);
        ok("B1 kayıtlı cihaz elektriği ve sezondaki günlerin toplamı",Close(e.Loads.Sum(l=>l.Kwh),e.DeviceElectric)&&Close(e.Total,d.Use.Total.Value)&&Close(y.Electricity.Season.Total.Value,y.Days.Take(180).Sum(v=>v.Use.Total.Value)));
        ok("B3 termostatlı marulun ilk hasadı eşiğe geldiği gün",y.Harvest.Year.Events.Count>0&&y.Days.Where(v=>v.Date<y.Harvest.Year.Events[0].Date).Sum(v=>v.Gdd)<686&&y.Days.Where(v=>v.Date<=y.Harvest.Year.Events[0].Date).Sum(v=>v.Gdd)>=686);
        var cold=Case();cold.Plant.Values["air"]=14;cold.House["cool"]=cold.House["heat"]=100;
        var warm=Case();warm.Plant.Values["air"]=22;warm.House["cool"]=warm.House["heat"]=100;
        ok("B3 aynı türde sıcaklık hasat tarihini değiştirir",Year(cold).Harvest.Year.Events.First().Date>Year(warm).Harvest.Year.Events.First().Date);
        var countOnly=Case();countOnly.Harvest.Loss=100;var countYear=Year(countOnly);
        ok("B4 tam kayıpta biyolojik tur korunur, satılabilir tur ve gelir sıfırdır",countYear.Harvest.Year.Low==0&&countYear.Harvest.Year.BiologicalTours==y.Harvest.Year.Events.Count&&countYear.Harvest.Year.Events.Count==0&&FinanceResult.Calculate(countOnly,countYear).Months.All(m=>m.Revenue==0));
        ok("Gram hassasiyeti yuvarlama sınırında tutarlıdır",!Harvest.Reportable(.0004999)&&Harvest.Reportable(.0005)&&Harvest.Reportable(.001));
        var depleted=Case();depleted.Bio["reservoirEnabled"]=1;depleted.Bio["nutrientDoseRate"]=0;
        var emptyYear=Year(depleted);var sold=emptyYear.Harvest.Year;
        ok("100 L tankta doz yoksa sayısal kalıntılar ek hasat oluşturmaz",sold.ScheduledTours==9&&sold.Events.Count==1&&sold.Complete==1&&emptyYear.Harvest.Season.Events.Count==1&&
            emptyYear.Harvest.Months.Sum(m=>m.Year.Events.Count)==1&&Close(sold.High,sold.Events[0].High)&&sold.High>0);
        var fed=Case();fed.Bio["reservoirEnabled"]=1;fed.Bio["nutrientDoseRate"]=24;
        var fedYear=Year(fed);
        ok("Tank azotu tükenince günlük ve yıllık uyum azalır, başlangıç ayarı sabit kalır",
            emptyYear.Days.Last().NutrientMgL[0]<.001&&emptyYear.Days.Last().NutrientShortfall&&emptyYear.Days.Last().Fit<1&&
            emptyYear.Fit.AnnualMeanScore<fedYear.Fit.AnnualMeanScore&&Model.Evaluate(depleted.Plant).Total==Model.Evaluate(fed.Plant).Total);
        foreach(bool byLight in new[]{false,true}){
            var carbon=Case();carbon.LightYield=byLight;carbon.Bio["dynamicCarbon"]=1;carbon.Bio["reservoirEnabled"]=1;
            carbon.Bio["photoAmax"]=0;carbon.Check();
            var zero=Year(carbon);
            ok("Sıfır fotosentezde ürün, element alımı ve satış geliri yok · "+(byLight?"karbon":"sade"),
                zero.Days.Sum(q=>q.NetCarbonMol)<0&&zero.Days.All(q=>q.NutrientUptakeG==0)&&zero.Harvest.Year.Events.Count==0&&
                zero.Harvest.Year.High==0&&FinanceResult.Calculate(carbon,zero).Months.All(q=>q.Revenue==0));
            carbon.Bio["photoAmax"]=12;var positive=Year(carbon);var lightPlan=carbon.LightParameters();
            var first=positive.Harvest.Year.Events.First();
            double potential=positive.Days.Where(q=>q.Date<=first.Date).Sum(q=>q.NetCarbonMol)*.030*lightPlan["edible"]/lightPlan["dryFraction"]*(1-carbon.Harvest.Loss/100);
            ok("İlk hasat döneminin net karbon sınırı · "+(byLight?"karbon":"sade"),first.High>0&&first.High<=potential+1e-8);
        }
        var dark=Case();dark.Plant.Values["solar"]=0;dark.Devices.RemoveAll(v=>v.Role=="lamp");
        ok("B4 kapalı armatür ve sıfır günışığında satılabilir hasat sıfır",Year(dark).Harvest.Year.High==0);
        var unknown=Case();unknown.Plant.Values["distance"]=unknown.Plant.Values["farDistance"]+1;var invalid=Year(unknown);
        ok("B4 geçersiz ışıkta sayısal ürün ve uyum bastırılır",invalid.Harvest.SuitabilityMissing&&invalid.Fit==null&&invalid.Harvest.YieldText(0,0)=="Ölçüm gerekli");
        s.Harvest.Occupancy=0;var empty=Year(s);
        ok("Boş raflarda terleme ve verim sıfır",empty.Harvest.Year.High==0&&empty.Days.All(v=>v.Transpired==0));
        var fungi=Case();fungi.Mushroom=true;fungi.Harvest.LimitSubstrate=true;fungi.Fungus.Values["batchKg"]=10;fungi.House["heat"]=fungi.House["cool"]=100;fungi.Bio["outRh"]=98;fungi.Bio["mistRate"]=30;fungi.Bio["blockWater"]=.025;fungi.Bio["rewater"]=.2;
        var engine=new BioClimate(fungi,LayoutResult.Solve(fungi));double prevDry=engine.Harvest.DryKg,prevWater=prevDry*.68/.32;
        var fd=engine.Advance(Start,null,true);double dryFraction=Catalog.Number("bio.fruitDry");
        ok("B5 kuru madde ve su kütlesi ayrı ayrı kapanır",Close(fd.DryKg,prevDry-fd.SubRespired-dryFraction*fd.Harvested)&&Close(fd.WaterKg,prevWater+fd.SubRespired*18/30+fd.Rewatered-fd.SubEvaporated-(1-dryFraction)*fd.Harvested));
        ok("B5 istiridye–saman deney aralığı ve yaş baz CO₂",Close(engine.Harvest.BatchLow,4.065)&&fd.Trace.MetabolicCo2GramsPerHour>0&&fd.Moisture>0&&fd.Moisture<100);
        var fyear=Year(fungi);ok("B5 flaş arası temizleme gününde solunum ve substrat yok",fyear.Days.Any(v=>v.Stage=="Boş dönem"&&v.SubRespired==0&&v.DryKg==0));
        fungi.Harvest.Occupancy=0;ok("B5 boş mantar odası metabolik ısı üretmez",Year(fungi).Display.MetabolicHeat==0);
        var shi=Case();shi.Mushroom=true;shi.Fungus.Species="shiitake";shi.Fungus.Substrate="wood";shi.Fungus.Stage="incubation";
        var wood=Year(shi);shi.Fungus.Substrate="straw";var straw=Year(shi);
        ok("B5 tür aynıyken substrat BE ve solunumu değiştirir",wood.Harvest.BatchLow>straw.Harvest.BatchLow&&!Close(wood.Display.MetabolicCo2GramsPerHour,straw.Display.MetabolicCo2GramsPerHour));
        var wet=Case();wet.Plant.Values["humidity"]=35;wet.Bio["openWater"]=20;wet.Bio["outRh"]=95;wet.Bio["dryRate"]=5;
        var dryer=Year(wet);var humidDay=dryer.Days.First(v=>v.Drained>.1);ok("B1 nem alma litre ile elektrik ilişkisi",Close(humidDay.DehumKwh,humidDay.Drained*wet.Bio["dryKwh"])&&Close(dryer.Display.DeviceElectric,dryer.Display.Loads.Sum(l=>l.Kwh)));
        var seasonal=Case();seasonal.Harvest.StartDate="2023-07-28";seasonal.Harvest.YearRound=false;seasonal.Harvest.SeasonDays=17;seasonal.Month=1;var shortYear=Year(seasonal);
        ok("B1 artık yıl, ay geçişi ve kapalı ayda elektrik",shortYear.Days.Count==366&&shortYear.Electricity.OperatingDays==17&&!shortYear.Selected.Operating&&shortYear.Display.Monthly==0&&Close(shortYear.Electricity.Year.Total.Value,shortYear.Electricity.Season.Total.Value));
        var archive=WeatherHistory.For("ankara");var sample=archive.Bootstrap(new DateTime(2024,2,26),35,new Random(13));
        ok("B5 sekiz mantar türünde en az bir doğrudan substrat kaydı",Mycology.Profiles.Keys.All(k=>BioCatalog.Data.Pairs.Keys.Any(pair=>pair.StartsWith(k+"."))));
        var picked=Case();picked.Mushroom=true;var defaults=BioCatalog.Values(picked);var userValues=picked.Harvest.Edit("oyster");userValues.CustomPicks=true;userValues.Picks=3;userValues.CustomYield=true;userValues.Low=82;userValues.High=93;
        ok("B5 tek flaşın kapsamı ve kullanıcının açık parti girdisi",defaults.Picks==1&&BioCatalog.Values(picked).Picks==3&&BioCatalog.Values(picked).Low==82);
        var variants=Case();bool valid=true;
        foreach(string name in Model.Data.plants.Keys){variants.Plant.Plant=name;var record=new BioClimate(variants,LayoutResult.Solve(variants)).Advance(Start,null,true);valid&=record.Use.Total.Value>=0&&record.Rh>=0&&record.Rh<=100&&record.Transpired>=0;}
        variants.Mushroom=true;foreach(string species in Mycology.Profiles.Keys)foreach(string sub in Mycology.Substrates.Keys){
            variants.Fungus.Species=species;variants.Fungus.Substrate=sub;var series1=new BioClimate(variants,LayoutResult.Solve(variants));var record=series1.Advance(Start,null,false);
            valid&=record.DryKg>=0&&record.WaterKg>=0&&series1.Harvest.BatchHigh>=series1.Harvest.BatchLow;
        }
        ok("B normal girişten "+Model.Data.plants.Count+" bitki ve "+(Mycology.Profiles.Count*Mycology.Substrates.Count)+" mantar–substrat seçimi",valid);
        var revise=Case();var firstRun=Year(revise);revise.Harvest.Occupancy=0;
        ok("B4 eski uygunluk sonucu yeni bir hasat planını gölgeleyemez",Harvest.Estimate(revise,LayoutResult.Solve(revise),firstRun.Fit).Planted==0);
        var humidified=Case();humidified.Harvest.Occupancy=0;humidified.Bio["mistRate"]=5;humidified.Devices.Add(new Device("humidify","Sisleme",1,200,24,0,20));var mistDay=Year(humidified).Selected;
        ok("B1 bitki odasında talebe göre ücretlenen sisleme",mistDay.Misted>0&&Close(mistDay.Trace.Loads.Last().Kwh,mistDay.Misted/5*.2));
        var ranged=Case();var band=Energy.Run(ranged,LayoutResult.Solve(ranged));ok("B7 çift yönlü fiziksel parametre duyarlılığı",band.MonthlyLow<band.Monthly&&band.MonthlyHigh>band.Monthly);
        ranged.House["uUncertainty"]=ranged.House["tempUncertainty"]=0;band=Energy.Run(ranged,LayoutResult.Solve(ranged));ok("B7 sıfır parametre belirsizliğinde tek sonuç",band.MonthlyLow==band.Monthly&&band.MonthlyHigh==band.Monthly);
        ok("B6 beş ayrı NOAA istasyonu ve gerçek günlük kaynak kayıtları",ClimateCatalog.Cities.Keys.All(k=>WeatherHistory.For(k).Days.Count>9000)&&archive.Days.Count==10591&&sample.All(v=>archive.Days.ContainsKey(v.Date))&&sample[3].Date.Month==2&&sample[3].Date.Day==29);
        var contiguous=archive.Bootstrap(new DateTime(2026,1,10),7,new Random(30));ok("B6 ardışık günlerde istasyon blok bütünlüğü",Enumerable.Range(0,7).All(i=>contiguous[i].Date==contiguous[0].Date.AddDays(i)));
        var risk=ClimateRisk.Calculate(Case(),20,42,CancellationToken.None);var repeat=ClimateRisk.Calculate(Case(),20,42,CancellationToken.None);
        ok("B6 tekrarlanabilir yüzdelikler, tamsayı tur ve gerçek enerji dağılımı",risk.Electric.SequenceEqual(repeat.Electric)&&risk.Electric[0]<risk.Electric[1]&&risk.Electric[1]<risk.Electric[2]&&risk.Tours.All(n=>n==Math.Truncate(n))&&Close(ClimateRisk.Quantile(new[]{2.0,5,9},.25),3.5));
        var trial=Case();trial.ThermalOverrides["lettuce"]=new ThermalOverride{Base=5,First=500};
        string file=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".sera");
        try{StudioCase.Save(file,trial);var saved=StudioCase.Load(file);ok("B ayarları ve yerel eşik dosyadan geri yüklenir",saved.ModelRevision==8&&saved.ThermalSettings().First==500&&saved.ThermalSettings().Base==5);}
        finally{if(File.Exists(file))File.Delete(file);}
        var csv=new StringBuilder("zaman;sicaklik_C\n");var pilotCase=Case();var simulation=new BioClimate(pilotCase,LayoutResult.Solve(pilotCase));
        for(int i=0;i<4;i++){var date=Start.AddDays(i);var step=simulation.Advance(date,null,true);for(int h=0;h<24;h+=3)csv.AppendLine(date.AddHours(h).ToString("yyyy-MM-dd HH:mm",CultureInfo.InvariantCulture)+";"+step.Trace.Indoor[h*4].ToString("R",CultureInfo.InvariantCulture));}
        var series=ObservationSeries.Parse(csv.ToString(),new CalibrationOptions());var paired=CalibrationEngine.CompareVersions(pilotCase,series,CancellationToken.None);
        ok("B7 eş zamanlı sentetik pilotta iki sürüm, işaretli sapma ve RMSE",paired[0].Count==32&&paired[0].Rmse>0&&paired[1].Rmse<1e-9&&Math.Abs(paired[1].Bias)<1e-9);
        var changes=ModelAudit.Compare(pilotCase,CancellationToken.None);ok("B7 sürüm farkı ve U, ACH, biyoloji duyarlılığı",changes.Count>=10&&changes[1][1]!=changes[1][2]);
        log("Ankara marul · Ölçüt | Model 7 | Model 8 | fark. Duyarlılık satırlarında model 8 başlangıç ve değiştirilen senaryo karşılaştırılır.");
        foreach(var row in changes){string line="KIYAS  "+string.Join(" | ",row);log(line);Console.WriteLine(line);}
        check("B Ankara marul sabit senaryo regresyonu",Close(y.Electricity.Season.Total.Value,30928.4408171,.01)&&y.Harvest.Year.Events.Count==9&&Close(y.Harvest.Season.Low,789.293125,.02),"Sezon "+y.Electricity.Season.Total.Value.ToString("F2",Model.Culture)+" kWh · "+y.Harvest.Season.Low.ToString("F2",Model.Culture)+" kg alt tahmin");
    }
}
