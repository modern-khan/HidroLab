using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using HidroLab;

static class DecisionChecks {
    static readonly CancellationToken Token=CancellationToken.None;
    static StudioCase Case(){var s=new StudioCase();s.Harvest.StartDate="2026-01-01";return s;}
    static BioYear Year(StudioCase s){return BioYear.Calculate(s,LayoutResult.Solve(s),null,false,Token);}
    static bool Close(double a,double b,double tolerance=1e-7){return Math.Abs(a-b)<=tolerance;}
    static bool Fails(Action test){try{test();return false;}catch(FormatException){return true;}catch(InvalidDataException){return true;}}
    public static void Run(Action<string,bool,string> check){
        Action<string,bool> ok=(text,value)=>check("SENTETİK · "+text,value,"");
        var s=Case();var a=LayoutResult.Solve(s);var day=s.Harvest.Start();
        var historic=WeatherHistory.For("ankara");var date=new DateTime(1991,1,1);
        var obs=historic.Days[date];check("VERİ · NASA günlük UTC kaynağı ve tam gün eşleşmesi",Close(obs.SolarKwh.Value,2.0489)&&new[]{"ankara","izmir","antalya","konya","istanbul"}.All(c=>WeatherHistory.For(c).Days.Values.All(w=>w.SolarKwh>=0&&w.SolarKwh<=15)),"NOAA ve uydu arşivleri");
        var dark=new ObservedWeather{Dew=1,Mean=6,High=10,Low=2,SolarKwh=0};var sunny=new ObservedWeather{Dew=1,Mean=6,High=10,Low=2,SolarKwh=5};
        var z=new BioClimate(s,a).Advance(day,dark,true);var sun=new BioClimate(s,a).Advance(day,sunny,true);
        ok("Işınımın tam ısıl integrali ve neme bağlı yük farkı",z.Trace.FullDaySolar==0&&Close(sun.Trace.FullDaySolar,5*a.Area*s.House["solar"]/100)&&sun.Use.Total.Value!=z.Use.Total.Value);
        s.LightYield=true;var light=Year(s);var simple=Case();var normal=Year(simple);
        ok("Sade ile LUE aynı takvimde farklı ürün, aynı elektrik",normal.Harvest.Year.Events.Select(x=>x.Date).SequenceEqual(light.Harvest.Year.Events.Select(x=>x.Date))&&normal.Harvest.Year.Low!=light.Harvest.Year.Low&&Close(normal.Electricity.Year.Total.Value,light.Electricity.Year.Total.Value));
        var values=s.LightParameters();values["early"]*=2;values["late"]*=2;s.LightByPlant.Add("lettuce",values);
        ok("LUE iki kat olduğunda taze ürün iki kat",Close(Year(s).Harvest.Year.Low,2*light.Harvest.Year.Low,.001));
        var fixedThreshold=Case();fixedThreshold.SampleThreshold=false;var risk=ClimateRisk.Calculate(simple,18,42,Token);var fixedRisk=ClimateRisk.Calculate(fixedThreshold,18,42,Token);
        ok("Hasat eşiği örneklemesi P10–P90 ve ilk hasat dağılımına girer",risk.Threshold[0]<risk.Threshold[2]&&fixedRisk.Threshold.All(x=>x==686)&&risk.FirstDays[0]<risk.FirstDays[2]&&!risk.SeasonYield.SequenceEqual(fixedRisk.SeasonYield));
        var local=HarvestCalibration.Fit(simple,"dikim;ilk_hasat;ort_ic_C\n2026-01-01;2026-01-30;20\n2026-02-01;2026-03-12;20",Token);
        ok("Gerçek tarihten bilinen analitik eşik ve medyan",local.Samples.SequenceEqual(new[]{480.0,640.0})&&local.First==560&&local.FirstDate=="2026-01-01");
        simple.ThermalOverrides["lettuce"]=local;
        ok("Yerel eşikler ve çakışan doğrulama dönemi",HarvestCalibration.Evidence(simple).SequenceEqual(local.Samples)&&!ModelAudit.Independent(simple,ObservationSeries.Parse("zaman;sicaklik_C\n2026-01-04 12:00;20\n2026-01-05 12:00;20",new CalibrationOptions())));
        ok("Bozuk ve yinelenen parti tarihleri reddedilir",Fails(()=>HarvestCalibration.Fit(simple,"dikim;ilk_hasat\n2026-03-01;2026-02-01",Token))&&Fails(()=>HarvestCalibration.Fit(simple,"dikim;ilk_hasat;ort_ic_C\n2026-03-01;2026-04-03;20\n2026-03-01;2026-04-03;20",Token)));
        var dated=HarvestCalibration.Fit(Case(),"dikim;ilk_hasat\n2010-03-01;2010-03-10",Token);
        ok("Ölçümsüz parti tarihli dış havayı kullanır",dated.First>0&&dated.Provenance.Contains("10 gün tarihli dış hava"));
        ok("Her tür için dayanak ve her mantar için substrat etiketi",BioCatalog.Data.Plants.Values.All(p=>new[]{"ölçülmüş","grup profili","planlama varsayımı"}.Contains(p.Evidence))&&Mycology.Profiles.Keys.All(k=>{var sh=Case();sh.Mushroom=true;sh.Fungus.Species=k;return StudioForm.EvidenceLabel(sh).Length>5;}));
        Sensors(ok);Finance(ok);Capital(ok);Comparison(ok);
        var file=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".sera");
        try{s.Finance.Rates["loan"]=37;s.Finance.Quotes["lettuce"]=new MarketQuote{Unit="adet",UnitKg=.19,Low=9,High=11,Source="user"};s.ThermalOverrides["lettuce"]=local;
            StudioCase.Save(file,s);var got=StudioCase.Load(file);ok("Güncel biçim yerel GDD, LUE ve finansmanı geri yükler",got.Format==StudioCase.CurrentFormat&&got.LightYield&&got.LightByPlant["lettuce"]["late"]==1.6&&got.ThermalOverrides["lettuce"].Samples.Length==2&&got.Finance.Rates["loan"]==37&&got.Finance.Quote(got).UnitKg==.19);
            var js=new System.Web.Script.Serialization.JavaScriptSerializer();
            foreach(int version in new[]{9,10}){
                var saved=Case();saved.Format=version;saved.Bio["outRh"]=48;saved.Finance.Rates["electric"]=8;
                var raw=js.Deserialize<Dictionary<string,object>>(js.Serialize(saved));
                ((IDictionary<string,object>)raw["Finance"]).Remove("Rates");
                File.WriteAllText(file,js.Serialize(raw));
                ok("Biçim "+version+" eksik fiyat tablosunu reddeder",Fails(()=>StudioCase.Load(file)));
                saved.Bio.Remove("outRh");File.WriteAllText(file,js.Serialize(saved));
                ok("Biçim "+version+" eksik dış nemi varsayılanla doldurmaz",Fails(()=>StudioCase.Load(file)));
                saved.Bio["outRh"]=48;saved.Finance.Rates.Remove("electric");File.WriteAllText(file,js.Serialize(saved));
                ok("Biçim "+version+" eksik elektrik fiyatını reddeder",Fails(()=>StudioCase.Load(file)));
            }
            var v9=Case();v9.Format=9;v9.Bio.Remove("zones");v9.Bio.Remove("dynamicCarbon");v9.Bio.Remove("reservoirEnabled");v9.Finance.Rates.Remove("inflation");
            v9.Bio["outRh"]=48;v9.Finance.Rates["electric"]=8;
            File.WriteAllText(file,js.Serialize(v9));var migrated=StudioCase.Load(file);
            StudioCase.Save(file,migrated);var reread=StudioCase.Load(file);
            ok("Biçim 9 yükseltilip tekrar açıldığında kullanıcı fiyatı ve nemi korunur",reread.Format==10&&reread.Finance.Rates["electric"]==8&&reread.Bio["outRh"]==48);
            ok("Biçim 9 yükseltilir; deneysel seçenekler kapalı, fiyat artışı sıfır",migrated.Format==10&&migrated.Bio["zones"]==1&&migrated.Bio["dynamicCarbon"]==0&&migrated.Bio["reservoirEnabled"]==0&&migrated.Finance.Rates["inflation"]==0);
            migrated.Bio.Remove("zones");File.WriteAllText(file,js.Serialize(migrated));
            ok("Eksik yeni biçim varsayılanla sessizce onarılmaz",Fails(()=>StudioCase.Load(file)));
            migrated.Format=11;File.WriteAllText(file,js.Serialize(migrated));
            ok("Gelecekteki senaryo biçimi reddedilir",Fails(()=>StudioCase.Load(file)));
            StudioCase.Save(file,s);
            var old=js.Deserialize<Dictionary<string,object>>(File.ReadAllText(file));old["Format"]=5;old.Remove("Finance");old.Remove("LightByPlant");old.Remove("LightYield");File.WriteAllText(file,js.Serialize(old));
            var previous=StudioCase.Load(file);ok("Sürüm 5'e mali varsayılanlar eklenir",previous.Format==StudioCase.CurrentFormat&&previous.ModelRevision==8&&!previous.LightYield&&previous.Finance.Rates.Count>20);
        }finally{if(File.Exists(file))File.Delete(file);}
    }
    static void Sensors(Action<string,bool> ok){
        var s=Case();s.Devices.Clear();s.House["heat"]=s.House["cool"]=s.Bio["dryRate"]=0;s.Devices.Add(new Device("base","Referans",1,1000,24,0,0));
        var series=ObservationSeries.Parse("zaman;sayac_kwh\n2026-01-01 23:30;503\n2026-01-02 01:00;504,5\n2026-01-02 03:00;0\n2026-01-02 04:00;1",new CalibrationOptions{Signal="energy"});
        var e=CalibrationEngine.Compare(s,series,Token);
        ok("Gece yarısını geçen düzensiz kümülatif sayaç, sıfırlama ve kWh RMSE",series.Points.Count==2&&series.Rejected.Count==1&&e.Statistics.Unit=="kWh"&&e.Statistics.Rmse<1e-7);
        ok("Tek dosyada sıcaklık, nem ve sayaç sütunlarını bulma",ObservationSeries.SignalsIn("zaman;nem_pct;sayac_kwh;sicaklik_C").SequenceEqual(new[]{"temp","rh","energy"}));
        var overlap=Case();overlap.ThermalOverrides["lettuce"]=new ThermalOverride{Base=4,First=680,FirstDate="2026-01-01",LastDate="2026-01-01"};
        ok("Sayaç aralığı kalibrasyon gününe değiyorsa pilot bağımsız sayılamaz",!ModelAudit.Independent(overlap,series));
        var interval=ObservationSeries.Parse("zaman;aralik_kwh\n2026-01-02 00:00;0,25",new CalibrationOptions{Signal="energy",SampleMinutes=15});
        ok("Aralık sonu zaman damgasıyla 15 dakikanın integrali",CalibrationEngine.Compare(s,interval,Token).Statistics.Rmse<1e-8);
        var truth=Case();truth.House["heatCOP"]=3;var wrong=Case();wrong.House["heatCOP"]=1.8;
        var engine=new BioClimate(truth,LayoutResult.Solve(truth));var meter=new StringBuilder("zaman;aralik_kwh\n");var humidity=new StringBuilder("zaman;nem_pct\n");
        for(int i=0;i<5;i++){var date=truth.Harvest.Start().AddDays(i);var trace=engine.Advance(date,null,true).Trace;
            foreach(int j in new[]{8,40,60,80}){var ts=date.AddMinutes(15*j).ToString("yyyy-MM-dd HH:mm");meter.AppendLine(ts+";"+(trace.Meter[j]-trace.Meter[j-4]).ToString("R",CultureInfo.InvariantCulture));humidity.AppendLine(ts+";"+trace.Humidity[j].ToString("R",CultureInfo.InvariantCulture));}}
        var power=ObservationSeries.Parse(meter.ToString(),new CalibrationOptions{Signal="energy"});var fitted=CalibrationEngine.Estimate(wrong,power,"heatCOP",Token);
        ok("Sayaçtan ısıtma COP’u ve ayrılmış gün hatası",Close(fitted.Record.Estimate,3,.12)&&fitted.Record.Holdout.Rmse<fitted.Record.Before.Rmse&&fitted.Record.Signal=="energy");
        wrong.ApplyCalibration(fitted.Record);wrong.Check();
        var rh=ObservationSeries.Parse(humidity.ToString(),new CalibrationOptions{Signal="rh"});var rhCompare=CalibrationEngine.Compare(truth,rh,Token);
        ok("Nem ölçümünde doğru birim ve fiziksel sınır",rhCompare.Statistics.Rmse<1e-8&&rhCompare.Statistics.Unit=="% BN"&&ObservationSeries.Parse("zaman;nem_pct\n2026-01-01 00:00;120",new CalibrationOptions{Signal="rh"}).Points.Count==0);
        var probe=Case();probe.Bio["outRh"]=15;var moisture=CalibrationEngine.Estimate(probe,rh,"outRh",Token);
        ok("Nemden tahmin biyofizik sözlüğüne yazılır",moisture.Record.Holdout.Rmse<moisture.Record.Before.Rmse);probe.ApplyCalibration(moisture.Record);probe.Check();
        ok("Tanımlanabilirlik veride etkisiz COP’u açıklar",CalibrationEngine.Identifiability(s,series,Token).Contains("heatCOP · bu ölçümde etkisiz"));
    }
    static void Capital(Action<string,bool> ok){
        var room=Case();room.House["rows"]=4;room.House["bays"]=2;room.House["tiers"]=2;
        var before=LayoutResult.Solve(room);var changes=before.FittedCounts(room);
        ok("8 raf istendiğinde 6 raf sığar, yalnızca enine sıra düzeltilir",before.Racks==6&&before.Tiers==2&&before.Levels==12&&changes.Count==1&&changes["rows"]==3&&room.House["rows"]==4);
        var amountBefore=Investment.For(room,before).Total;
        foreach(var pair in changes)room.House[pair.Key]=pair.Value;
        var after=LayoutResult.Solve(room);
        ok("Sığan planı uygulamak yer sayısını veya yatırımı tekrar değiştirmez",after.FittedCounts(room).Count==0&&after.Sites==before.Sites&&Close(Investment.For(room,after).Total,amountBefore));
        room.House["rows"]=4;room.House["bays"]=0;
        ok("Yer yoksa otomatik düzeltme istenen planı silmez",LayoutResult.Solve(room).FittedCounts(room).Count==0);
        var s=Case();s.House["rows"]=s.House["bays"]=s.House["tiers"]=1;s.Plant.System="nft";
        Func<Investment> cost=()=>Investment.For(s,LayoutResult.Solve(s));
        Func<Investment,string,double> amount=(investment,key)=>investment.Lines.Single(x=>x.Key==key).Amount;
        var one=cost();s.House["rows"]=2;var two=cost();
        ok("İkinci rafta raf, NFT ve aydınlatma iki katına çıkar",Close(amount(two,"rack"),2*amount(one,"rack"))&&amount(one,"rack")>0&&
            Close(amount(two,"nftChannel"),2*amount(one,"nftChannel"))&&amount(one,"nftChannel")>0&&Close(amount(two,"lamp"),2*amount(one,"lamp"))&&two.Total>one.Total&&Close(two.Shell,one.Shell));
        s.House["tiers"]=2;var levels=cost();ok("Ek kat gerçek raf alanı ve kanal metresiyle fiyatlanır",Close(amount(levels,"rack"),2*amount(two,"rack"))&&Close(amount(levels,"nftChannel"),s.Finance.Rates["nftChannel"]*LayoutResult.Solve(s).TotalLength));
        s.House["length"]+=4;var longer=cost();var p=s.Finance.Rates;
        ok("Dört metre ek uzunluk taban ve örtü maliyetini artırır, nakliye bir kez yazılır",Close(amount(longer,"structure")-amount(levels,"structure"),4*s.House["width"]*p["structure"])&&amount(longer,"cover")>amount(levels,"cover")&&Close(amount(longer,"delivery"),p["delivery"])&&Close(amount(longer,"rack"),amount(levels,"rack")));
        s.House["eave"]+=1;var taller=cost();s.House["rise"]+=1;var roof=cost();
        ok("Saçak yükselince duvarlar, çatı eğimi artınca örtü ayrıca fiyatlanır",Close(taller.Total-longer.Total,2*(s.House["width"]+s.House["length"])*p["cover"],.001)&&roof.Total>taller.Total&&Close(amount(roof,"structure"),amount(taller,"structure")));
        s.House["rows"]=30;var limited=cost();s.House["rows"]=LayoutResult.Solve(s).Rows;
        ok("Sığmayan raflar metraja ve yatırıma eklenmez",s.House["rows"]<30&&Close(cost().Total,limited.Total));
        s.House["rows"]=0;var empty=cost();
        ok("Rafsız serada raf, kanal ve raf armatürü sıfır, sera bedeli pozitif",amount(empty,"rack")==0&&amount(empty,"nftChannel")==0&&amount(empty,"lamp")==0&&empty.Shell>0);
        s.House["rows"]=2;s.Plant.System="dwc";var dwc=cost();s.Mushroom=true;var fungal=cost();
        ok("DWC ve mantarda NFT bedeli yok; mantar rafı ve iklimlendirme fiyatlanır",!dwc.Lines.Any(x=>x.Key=="nftChannel")&&!fungal.Lines.Any(x=>x.Key=="nftChannel")&&amount(fungal,"rack")>0&&amount(fungal,"hvac")>0);
        s.Harvest.LimitSubstrate=true;s.Fungus.Values["batchKg"]=0;s.Harvest.Occupancy=0;
        ok("Üretim doluluğu ve stok kurulu yatırımı değiştirmez",Close(fungal.Total,cost().Total));
        s.Finance.ItemizedShell=false;p["shell"]=1234;var quoted=cost();
        ok("Toplu taban teklifi örtü, iskelet ve nakliyeyi tek kalemde karşılar",quoted.Lines.Count(x=>new[]{"structure","cover","delivery","shell"}.Contains(x.Key))==1&&Close(quoted.Shell,1234*LayoutResult.Solve(s).Area));
        var path=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".sera");
        try{
            s.Format=8;foreach(string key in new[]{"structure","cover","delivery","nftChannel"})p.Remove(key);
            var js=new System.Web.Script.Serialization.JavaScriptSerializer();
            File.WriteAllText(path,js.Serialize(s));var imported=StudioCase.Load(path);
            p["shell"]=Catalog.Number("finance.shell");File.WriteAllText(path,js.Serialize(s));var standard=StudioCase.Load(path);
            ok("Biçim 8 özel taban teklifini korur, standart teklif yeni metraja geçer",!imported.Finance.ItemizedShell&&imported.Finance.Rates["shell"]==1234&&standard.Finance.ItemizedShell&&standard.Finance.Rates["nftChannel"]==315);
            imported.Finance.Rates["cover"]=428;StudioCase.Save(path,imported);var reload=StudioCase.Load(path);
            ok("Yeni senaryonun fiyatları ve yöntemi yeniden açılır",!reload.Finance.ItemizedShell&&reload.Finance.Rates["cover"]==428);
        }finally{if(File.Exists(path))File.Delete(path);}
    }
    static void Finance(Action<string,bool> ok){
        var seasonal=Case();seasonal.Harvest.YearRound=false;seasonal.Harvest.SeasonDays=45;
        var run=Year(seasonal);var open=run.Days.Where(d=>d.Operating).ToArray();
        ok("Yıllık uyum yalnızca açık 45 günün ortalamasıdır",open.Length==45&&run.Electricity.OperatingDays==45&&run.Fit.AnnualMeanScore==(int)Math.Round(open.Average(d=>d.Fit)));
        var s=Case();var y=Year(s);var f=FinanceResult.Calculate(s,y);var p=s.Finance.Rates;var quote=s.Finance.Quote(s);var ms=f.Months;var a=LayoutResult.Solve(s);
        ok("Elektrik gideri sayaç integraliyle aynı, tohum parti başında",Close(ms.Sum(m=>m.Power),y.Electricity.Year.Total.Value*p["electric"],.001)&&Close(ms.Sum(m=>m.Seed),y.Days.Count(d=>d.NewBatch)*p["seed"]*y.Harvest.Planted));
        ok("Adet fiyatından kg; kalite, satış ve girdi kaybı tek uygulanır",Close(ms.Sum(m=>m.Revenue),ms.Sum(m=>m.QualityKg)*(quote.Low+quote.High)/2/quote.UnitKg,.001)&&Close(ms.Sum(m=>m.Kg),(y.Harvest.Year.Low+y.Harvest.Year.High)/2,.001));
        ok("Amortisman ile nakit ayrımı",Close(f.OperatingProfit-f.AccountingProfit,f.Investment.Total/p["life"],.001)&&Close(ms.Sum(m=>m.Net),f.OperatingProfit,.001)&&Close(f.Investment.Shell,a.Area*p["structure"]+a.Envelope*p["cover"]+p["delivery"]));
        ok("Özetteki faaliyet nakdi, ilk yıl geliri eksi ilk yıl gideridir",Close(f.OperatingProfit,ms.Sum(m=>m.Revenue)-ms.Sum(m=>m.Operating),.001));
        p["horizon"]=1;p["loanYears"]=4;p["loan"]=50;p["interest"]=0;p["discount"]=0;
        var credit=FinanceResult.Calculate(s,y);ok("Sıfır faiz ve kısa ufukta borcun kapanışı, özkaynak NPV",Close(credit.Months.Sum(m=>m.Debt),credit.Loan,.001)&&Close(credit.Npv,credit.OperatingProfit-credit.Investment.Total,.001));
        p["horizon"]=2;p["life"]=1;var renewal=FinanceResult.Calculate(s,y);
        ok("İki yıllık aylık defter, yenileme ve NPV uzlaşır",renewal.Projection.Length==24&&renewal.Months[11].Renewal==renewal.Investment.Total&&renewal.Projection[23].Renewal==0&&Close(renewal.Npv,renewal.Projection.Sum(m=>m.Net)-(renewal.Investment.Total-renewal.Loan),.001));
        p["inflation"]=10;p["energyGrowth"]=20;p["productGrowth"]=30;
        var growing=FinanceResult.Calculate(s,y);
        ok("Yıllık fiyat artışları ikinci yıl gider ve gelirine ayrı uygulanır",
            Close(growing.Projection[12].Power,1.2*growing.Months[0].Power)&&Close(growing.Projection[12].Revenue,1.3*growing.Months[0].Revenue)&&Close(growing.Projection[12].Labour,1.1*growing.Months[0].Labour));
        int calls=0;var second=FinanceResult.Calculate(s,y,null,i=>{calls++;return y;});
        ok("Projeksiyon sonraki yıllar için ayrı işletme yılı ister",calls==1&&Close(second.Npv,growing.Npv));
        double expectedDose=y.Days.Where(d=>d.Operating).Sum(d=>d.Transpired+Math.Max(0,d.Evaporated-d.SubEvaporated))*p["dose"]/1000*p["fert"];
        ok("Sisleme suyuna gübre yazılmaz",Close(f.Months.Sum(m=>m.Fertilizer),expectedDose,.001));
        p["inflation"]=p["energyGrowth"]=p["productGrowth"]=0;
        p["demand"]=0;var empty=FinanceResult.Calculate(s,y);ok("Sıfır talepte satış sıfır, geri ödeme ve başa baş tanımsız",empty.Months.Sum(m=>m.Revenue)==0&&double.IsNaN(empty.Payback)&&double.IsNaN(empty.BreakEven));
        var fungus=Case();fungus.Mushroom=true;var fy=Year(fungus);var fm=FinanceResult.Calculate(fungus,fy);ok("Fiyatı bulunmayan türde kâr bastırılır, blok gideri hesaplanır",!fm.HasPrice&&double.IsNaN(fm.Npv)&&fm.Months.Sum(m=>m.Substrate)>0&&fm.Months.Sum(m=>m.Seed)==0);
        var baseCase=Case();var risk=FinanceRisk.Calculate(baseCase,5,14,Token);var repeat=FinanceRisk.Calculate(baseCase,5,14,Token);
        ok("Pazar ve hava birlikte örneklenir; aylık ve finansal yüzdelikler tekrar üretilebilir",risk.Npv.SequenceEqual(repeat.Npv)&&risk.Npv[0]<risk.Npv[2]&&risk.Monthly.Length==12*baseCase.Finance.Rates["horizon"]&&risk.Probability>=0&&risk.Probability<=100);
        var horizon=Case();horizon.Finance.Rates["horizon"]=1;horizon.Finance.Rates["loan"]=0;
        var oneYear=FinanceRisk.Calculate(horizon,8,42,Token);horizon.Finance.Rates["horizon"]=3;
        var threeYears=FinanceRisk.Calculate(horizon,8,42,Token);
        ok("Analiz süresi değişse de ilk yıl hava ve pazar örnekleri aynı kalır",
            oneYear.YearKg.SequenceEqual(threeYears.YearKg)&&oneYear.AnnualElectric.SequenceEqual(threeYears.AnnualElectric)&&
            oneYear.AnnualWater.SequenceEqual(threeYears.AnnualWater)&&Enumerable.Range(0,12).All(i=>oneYear.Monthly[i].SequenceEqual(threeYears.Monthly[i]))&&
            !threeYears.Monthly[0].SequenceEqual(threeYears.Monthly[12]));
        var profitable=Case();profitable.Finance.Quotes["lettuce"]=new MarketQuote{Low=5000,High=5000,Unit="kg",UnitKg=1};var positive=FinanceResult.Calculate(profitable,Year(profitable));
        ok("Pozitif projede sonlu yıllık IRR ve geri ödeme",positive.Npv>0&&positive.Irr>0&&positive.Payback>0);
    }
    static void Comparison(Action<string,bool> ok){
        var a=Case();var b=Case();b.Finance.Rates["electric"]+=1;
        var cmp=DecisionComparison.Compare(a,b,Token);
        ok("Tek fiyat farkında tornado ile toplam NPV farkı eşit",cmp.Changes.Count==1&&Close(cmp.Changes[0].Impact,cmp.B.Npv-cmp.A.Npv)&&cmp.Changes[0].Impact<0);
        var priced=Case();var updated=priced.Finance.Quote(priced);updated.High+=20;priced.Finance.Quotes["lettuce"]=updated;
        priced.Devices.First(d=>d.Role=="lamp").Watts+=20;var details=DecisionComparison.Compare(a,priced,Token);
        ok("Tornadoda değişen lamba gücü ve satış aralığı ayrı görünür",details.Changes.Count==2&&details.Changes.Any(x=>x.Title.EndsWith("W"))&&details.Changes.Any(x=>x.Title.Contains("fiyat aralığı")&&x.After.Contains("50")));
        var opt=DesignSearch.Run(a,new DesignBounds{WidthFactor=1,LengthFactor=1,LampFactor=1,HvacFactor=1,ExtraRows=0,ExtraTiers=0},2,42,Token);
        ok("Arama yinelenen fiziki tasarımı eler",opt.Count==1&&opt[0].Pareto&&opt[0].Racks==LayoutResult.Solve(a).Racks);
        var lhs=DesignSearch.LatinHypercube(8,6,42);
        ok("Latin hiperküp her değişkende sekiz ayrı tabakayı kapsar",Enumerable.Range(0,6).All(j=>lhs.Select(x=>(int)(x[j]*8)).Distinct().Count()==8));
        var energyTrade=new List<DesignOption>{new DesignOption{AnnualKg=50,Capital=10,Npv10=5,Npv50=6,AnnualElectric=20},new DesignOption{AnnualKg=50,Capital=10,Npv10=5,Npv50=6,AnnualElectric=10}};
        DesignSearch.MarkPareto(energyTrade);ok("Enerji hedefi Pareto baskınlığını etkiler",!energyTrade[0].Pareto&&energyTrade[1].Pareto);
        var known=new List<DesignOption>{new DesignOption{AnnualKg=1,Capital=10,Npv10=1,Npv50=8},new DesignOption{AnnualKg=1,Capital=9,Npv10=3,Npv50=10},new DesignOption{AnnualKg=1,Capital=7,Npv10=0,Npv50=6}};DesignSearch.MarkPareto(known);
        ok("Pareto baskınlığı üç hedefte matematiksel olarak doğru",!known[0].Pareto&&known[1].Pareto&&known[2].Pareto);
        var invalid=new DesignOption{AnnualKg=0,Capital=0,Npv10=100,Npv50=100};
        var below=new DesignOption{AnnualKg=49.99,MinAnnualKg=50,Capital=1,Npv10=100,Npv50=100};
        var exact=new DesignOption{AnnualKg=50,MinAnnualKg=50,Capital=5,Npv10=1,Npv50=2};
        DesignSearch.MarkPareto(new List<DesignOption>{invalid,below,exact});
        ok("Ürünsüz veya hedefin altındaki seçenek, uygun tasarımı bastıramaz",!invalid.Feasible&&!invalid.Pareto&&!below.Feasible&&!below.Pareto&&exact.Feasible&&exact.Pareto);
        var shortPlan=Case();shortPlan.Harvest.YearRound=false;shortPlan.Harvest.SeasonDays=14;shortPlan.Finance.Rates["horizon"]=1;
        var none=DesignSearch.Run(shortPlan,new DesignBounds{Population=4,Generations=1},5,42,Token);
        ok("14 günlük marul senaryosunda hiçbir tasarım uygulamaya önerilmez",none.Count>0&&none.All(x=>!x.Pareto&&!x.Feasible&&x.AnnualKg==0));
    }
}
