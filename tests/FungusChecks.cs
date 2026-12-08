using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Web.Script.Serialization;
using HidroLab;

static class FungusChecks {
    static StudioCase Case(string species,string substrate,double bran=0){
        var s=new StudioCase{Mushroom=true};s.Harvest.StartDate="2026-01-01";
        s.Fungus.Species=species;s.Fungus.Substrate=substrate;
        s.Fungus.Values["recipeBase"]=100-bran;s.Fungus.Values["recipeBran"]=bran;s.Fungus.Values["recipeMin"]=0;
        return s;
    }
    static BioYear Year(StudioCase s){return BioYear.Calculate(s,LayoutResult.Solve(s),null,false);}
    static bool Close(double x,double y){return Math.Abs(x-y)<1e-7;}
    static double First(StudioCase s){double inc;return BioCatalog.FirstFungus(s,out inc);}
    static HarvestResult Capacity(StudioCase s){return new BioClimate(s,LayoutResult.Solve(s)).Harvest;}
    public static void Run(Action<string,bool,string> check){
        Action<string,bool> source=(k,v)=>check("KAYNAK · "+k,v,"");
        Action<string,bool> test=(k,v)=>check("SENTETİK · "+k,v,"");
        Selection(source,test);
        var cotton=Case("enoki","cotton");var compost=Case("enoki","compost",20);
        source("EN141 Tablo 4 · pamuk, kavak ve kompostun ayrı işlem ortalamaları",
            new[]{"cotton","wood","compost"}.SelectMany(sub=>new[]{0,20}.Select(bran=>BioCatalog.Pair(Case("enoki",sub,bran)).BE[0])).SequenceEqual(new[]{69.27,58.20,6.84,20.18,0,49.42}));
        source("EN141 Tablo 3 · S-1 ve S-8 için aşılamadan ve hazır bloktan hasada süre",
            Close(First(cotton),35)&&Close(First(compost),27)&&FromSpawn(cotton,61)&&FromSpawn(compost,58.66));
        var king=Case("king_oyster","wood");var button=Case("button","compost");
        source("Kral istiridyede tek flaş; Faz III torf kontrolünde iki flaş, 29 ve 52. gün",
            Close(BioCatalog.Pair(king).BE[1],73.5)&&BioCatalog.Values(king).Picks==1&&
            Close(BioCatalog.Pair(button).BE[0],163.97)&&BioCatalog.Values(button).Picks==2&&First(button)==29&&BioCatalog.Values(button).Interval==23);
        var custom=button.Harvest.Edit(button);custom.Interval=8;custom.CustomInterval=true;
        test("Özel flaş aralığı eski tür varsayılanıyla aynı olsa da korunur",BioCatalog.Values(button).Interval==8);
        var lion=Case("lions_mane","wood");var stages=BioCatalog.Room(lion.Fungus);
        foreach(var band in stages.Fruiting)lion.Fungus.Values[band.Key]=band.Reference(lion.Fungus.Values[band.Key]);
        int baseScore=lion.Fungus.Score(8);lion.Fungus.Values["lux"]=1;lion.Fungus.Values["hours"]=3;
        bool noPenalty=lion.Fungus.Score(8)==baseScore;lion.Fungus.Values["co2"]=1200;
        test("Tek deney ayarı skoru etkilemez, bildirilen CO₂ üst sınırı değerlendirilir",baseScore==100&&noPenalty&&lion.Fungus.Score(8)<100);
        var roomBag=BioCatalog.Room(cotton.Fungus);cotton.Fungus.System="bottle";var roomBottle=BioCatalog.Room(cotton.Fungus);
        source("Enokide torba ile soğuk şişe yetiştiriciliğinin ayrı oda sıcaklıkları",
            roomBag.Fruiting.First(x=>x.Key=="air").Low==13&&roomBottle.Fruiting.First(x=>x.Key=="air").Low==7);
        var fail=Case("enoki","compost");var fy=Year(fail);var fm=FinanceResult.Calculate(fail,fy);
        test("Gelişmeyen kontrol bir başlangıç partisi kullanır, hasat ve solunum sıfırdır",
            !fy.Harvest.YieldMissing&&fy.Harvest.NoGrowth&&fy.Harvest.Year.Events.Count==0&&fy.Days.All(d=>d.SubRespired==0)&&fy.Days.Count(d=>d.NewBatch)==1&&
            Close(fm.Months.Sum(m=>m.Substrate),fy.Harvest.DryKg/(1-fail.Fungus.Values["subMoisture"]/100)*fail.Finance.Rates["substrate"]));
        fail.Fungus.System="bottle";
        test("Saf kompost torbasındaki başarısızlık şişe için sıfır verime dönüştürülmez",Year(fail).Harvest.MissingFungusBE&&BioCatalog.Pair(fail)==null);
        test("Reçetesi tam eşleştirilemeyen substrat verimi grup profili olarak gösterilir",StudioForm.EvidenceLabel(king).StartsWith("grup profili")&&StudioForm.EvidenceLabel(compost).StartsWith("ölçülmüş"));
        var unknown=Case("enoki","compost",12);unknown.Finance.Quotes["enoki"]=new MarketQuote{Unit="kg",UnitKg=1,Low=50,High=70};
        var empty=Year(unknown);var money=FinanceResult.Calculate(unknown,empty);var risk=ClimateRisk.Calculate(unknown,3,42,CancellationToken.None);
        test("Bilinmeyen reçete eksik kg ve gelir gösterir; iklim, enerji ve giderler hesaplanır",
            empty.Harvest.MissingFungusBE&&!empty.Harvest.NoGrowth&&empty.Fit!=null&&empty.Harvest.YieldText(0,0)=="Deney reçetesi seçin"&&
            double.IsNaN(money.Npv)&&double.IsNaN(money.AnnualOutput)&&money.Months.All(m=>double.IsNaN(m.Revenue))&&money.Months.Sum(m=>m.Power)>0&&!risk.YieldKnown&&risk.SeasonYield==null);
        var pending=compost.Harvest.Edit(compost);pending.MeasuredBE=true;
        var waiting=Year(compost).Harvest;
        test("Kullanıcı kaydetmeden örnek parti kütleleri ölçüm sayılmaz",waiting.MissingFungusBE&&waiting.AwaitingWeighing&&waiting.YieldText(0,0)=="Parti tartımı bekleniyor");
        pending.RecordedDry=10;pending.RecordedFresh=2.5;var local=Year(compost);
        var legacy=Case("enoki","compost",20);legacy.ModelRevision=7;legacy.Harvest.Overrides["enoki"]=pending.Copy();
        var area=LayoutResult.Solve(legacy);var previous=Harvest.Estimate(legacy,area,DayFit.EvaluateYear(legacy,area,Energy.Run(legacy,area)));
        var comparison=ModelAudit.Compare(compost,CancellationToken.None).Single(row=>row[0].StartsWith("Sezon ürünü"));
        test("Model 7 ve 8 kıyasında aynı tartılmış parti kullanılır",comparison[1]==((previous.Season.Low+previous.Season.High)/2).ToString("N2",Model.Culture)&&!compost.Harvest.Overrides.ContainsKey("enoki"));
        compost.Fungus.Values["recipeBran"]=0;compost.Fungus.Values["recipeBase"]=100;
        test("Yerel %25 BE başka reçeteye taşınmaz",Close(local.Harvest.GrossBatchLow,local.Harvest.DryKg*.25)&&Year(compost).Harvest.NoGrowth);
        var shii=Case("shiitake","wood");var ready=First(shii);int minDays=BioCatalog.MinimumCycle(shii);shii.Fungus.Stage="incubation";
        test("Şiitake hazır blok, oda olgunlaştırması ve önceki kolonizasyon saatleri ayrıdır",ready==10&&minDays==62&&First(shii)==82&&BioCatalog.MinimumCycle(shii)==134);
        shii.Fungus.Stage="fruiting";shii.Fungus.Values["air"]=15.5;shii.Fungus.Values["humidity"]=90;
        shii.Bio["blockWater"]=.08;shii.House["heat"]=shii.House["cool"]=100;shii.Harvest.Turnaround=0;
        var blocks=Year(shii);var starts=blocks.Days.Where(d=>d.NewBatch).Select(d=>d.Date).ToArray();
        test("Oda çevrimi bitmeden yeni blok yerleştirilmez",starts.Length>=2&&starts.Zip(starts.Skip(1),(a,b)=>(b-a).Days).All(n=>n>=62)&&blocks.Days.Any(d=>d.Stage=="Çevrim sonuna kadar odada"));
        var reishi=Case("reishi","wood");reishi.Fungus.Values["air"]=28;reishi.Fungus.Values["humidity"]=92;reishi.Bio["outRh"]=95;reishi.Bio["blockWater"]=.03;
        var reishiYear=Year(reishi);var harvest=reishiYear.Days.FirstOrDefault(d=>d.Harvested>0);
        bool massClosed=false;if(harvest!=null){int i=reishiYear.Days.IndexOf(harvest);var prior=reishiYear.Days[i-1];massClosed=Close(prior.DryKg-harvest.SubRespired-harvest.Harvested*.226,harvest.DryKg)&&Close(prior.WaterKg+harvest.SubRespired*18/30+harvest.Rewatered-harvest.SubEvaporated-harvest.Harvested*.774,harvest.WaterKg);}
        test("Reishi hasadında aktarılan %22,6 kuru pay ile su ve kuru madde dengesi kapanır",massClosed);
        var file=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".sera");
        try{
            StudioCase.Save(file,compost);var loaded=StudioCase.Load(file);loaded.Fungus.Values["recipeBran"]=20;loaded.Fungus.Values["recipeBase"]=80;
            var record=loaded.Harvest.For(loaded);
            test("Reçeteye özgü iki tartım dosyadan geri gelir",loaded.Format==StudioCase.CurrentFormat&&record.RecordedDry==10&&record.RecordedFresh==2.5);
            var old=Case("lions_mane","wood");old.Format=6;old.Harvest.Edit(old.Fungus.Species).MeasuredBE=true;old.Fungus.Values["dryWeight"]=15;old.Fungus.Values["freshYield"]=3;
            File.WriteAllText(file,new JavaScriptSerializer().Serialize(old));loaded=StudioCase.Load(file);var active=loaded.Harvest.For(loaded);loaded.Fungus.Substrate="mixed";
            test("Eski dosyada etkin mantarın tartımı özgün substratıyla aktarılır",active.RecordedDry==15&&active.RecordedFresh==3&&!loaded.Harvest.For(loaded).MeasuredBE);
            var before=Case("oyster","straw");before.Format=7;
            var serializer=new JavaScriptSerializer();
            File.WriteAllText(file,serializer.Serialize(before));var migrated=StudioCase.Load(file);
            before.Fungus.Values["batchKg"]=26;File.WriteAllText(file,serializer.Serialize(before));var manual=StudioCase.Load(file);
            test("Eski varsayılan 10 kg raf kapasitesine geçer, özel 26 kg stok korunur",!migrated.Harvest.LimitSubstrate&&Capacity(migrated).DryKg>10&&manual.Harvest.LimitSubstrate&&Close(Capacity(manual).DryKg,26));
            manual.Fungus.Values["batchKg"]=10;StudioCase.Save(file,manual);var ten=StudioCase.Load(file);
            manual.Fungus.Values["batchKg"]=26;manual.Harvest.LimitSubstrate=false;StudioCase.Save(file,manual);var racks=StudioCase.Load(file);
            test("Yeni dosyada elle seçilen 10 kg stok ile raf seçimi yeniden açılır",ten.Harvest.LimitSubstrate&&Close(Capacity(ten).DryKg,10)&&!racks.Harvest.LimitSubstrate&&Capacity(racks).DryKg>26);
        }finally{if(File.Exists(file))File.Delete(file);}
        RackCapacity(test);
    }
    static void Selection(Action<string,bool> source,Action<string,bool> test){
        var s=Case("enoki","mixed");BioCatalog.UsePublished(s);
        test("Tanımsız karışım için sunulan deney kaynağı tek seçimde etkinleşir",s.Fungus.Substrate=="cotton"&&BioCatalog.Pair(s).Matches(s.Fungus)&&!Capacity(s).YieldMissing);
        bool all=true;
        foreach(string species in Mycology.Profiles.Keys){
            s.Fungus.Substrate="mixed";s.Fungus.Species=species=="enoki"?"button":"enoki";
            BioCatalog.SelectSpecies(s,species);var selected=BioCatalog.Pair(s);
            all&=selected!=null&&selected.BE[0]>0&&!Capacity(s).YieldMissing;
        }
        test("Sekiz tür de başka türün verisiz substratından kaynaklı BE tahminine geçer",all);
        s=Case("enoki","straw",15);s.Fungus.Stage="incubation";BioCatalog.UsePublished(s);var straw=BioCatalog.Pair(s);
        var rooms=BioCatalog.Room(s.Fungus);s.Fungus.Substrate="wood";var wood=BioCatalog.Pair(s);
        source("Enoki Tablo 4 · %78/20/2 samanda 129,3 ve talaşta 32,6 BE",straw.Matches(s.Fungus)&&Close(straw.BE[0],129.3)&&Close(wood.BE[0],32.6)&&straw.Source==wood.Source);
        source("Enoki deneyinin sıcaklıkları ve tek noktalı nem ile havalandırma ayarı",rooms.Source==straw.Source&&rooms.Incubation.First(x=>x.Key=="air").Low==26&&rooms.Fruiting.First(x=>x.Key=="air").High==15&&rooms.Fruiting.Where(x=>x.Key!="air").All(x=>x.ReferenceOnly)&&s.Fungus.Stage=="incubation");
        var maitake=Case("maitake","cornrice");BioCatalog.ApplyTrial(maitake.Fungus,"maitake.cornrice");
        source("Maitake Tablo 8 · koçan-pirinç karışımının ilk flaş BE ortalaması ±1 SS",Close(BioCatalog.Values(maitake).Low,43.5)&&Close(BioCatalog.Values(maitake).High,46.32)&&BioCatalog.Values(maitake).Picks==1&&Close(BioCatalog.Pair(maitake).First.Value,68.68));
        source("Kral istiridye ve aslan yelesi saman deneylerinin ayrı kapsamı",Close(BioCatalog.Pair(Case("king_oyster","straw")).BE[0],76.7)&&BioCatalog.Pair(Case("lions_mane","straw")).BE.SequenceEqual(new[]{39.4,43.5}));
        source("İstiridye P69 kavak talaşı ve üç flaş pamuk çırçır atığı",Close(BioCatalog.Pair(Case("oyster","wood")).BE[0],33.37)&&Close(BioCatalog.Pair(Case("oyster","cotton")).BE[0],59.96)&&BioCatalog.Pair(Case("oyster","cotton")).Picks==3);
        var local=Case("enoki","mixed");var v=local.Harvest.Edit(local);v.MeasuredBE=true;v.RecordedDry=10;v.RecordedFresh=3;
        local.Fungus.Species="oyster";BioCatalog.SelectSpecies(local,"enoki");
        test("Tür değişimi yerel tartımı ve özgün karışımı korur",local.Fungus.Substrate=="mixed"&&Close(Capacity(local).GrossBatchLow,.3*Capacity(local).DryKg));
        var fail=Case("enoki","compost");BioCatalog.UsePublished(fail);
        test("Yayımlanmış sıfır BE pozitif reçeteyle otomatik değiştirilmez",BioCatalog.Pair(fail).NoGrowth&&Capacity(fail).NoGrowth);
    }
    static void RackCapacity(Action<string,bool> test){
        var s=Case("oyster","straw");
        s.House["rows"]=s.House["bays"]=1;s.House["tiers"]=2;
        var one=Year(s);s.House["rows"]=2;var two=Year(s);s.House["rows"]=3;var three=Year(s);
        test("Bir, iki ve üç adet iki katlı raf 192, 384, 576 kap ve 96, 192, 288 kg kuru substrat kullanır",
            one.Harvest.Planted==192&&two.Harvest.Planted==384&&three.Harvest.Planted==576&&Close(one.Harvest.DryKg,96)&&Close(two.Harvest.DryKg,192)&&Close(three.Harvest.DryKg,288));
        test("Raf sayısı referans parti kütlesini ölçekler ve Ankara senaryosunda sezon ve yıl verimi artar",
            Close(two.Harvest.GrossBatchLow,2*one.Harvest.GrossBatchLow)&&Close(three.Harvest.GrossBatchHigh,3*one.Harvest.GrossBatchHigh)&&
            one.Harvest.Season.Low>0&&one.Harvest.Season.High<two.Harvest.Season.Low&&two.Harvest.Season.High<three.Harvest.Season.Low&&
            one.Harvest.Year.High<two.Harvest.Year.Low&&two.Harvest.Year.High<three.Harvest.Year.Low);
        var finance=FinanceResult.Calculate(s,three);
        double wetCost=three.Harvest.DryKg/(1-s.Fungus.Values["subMoisture"]/100)*s.Finance.Rates["substrate"];
        test("Substrat gideri yüklenen kapların yaş substrat kütlesi ve gerçek parti sayısıyla uyuşur",
            Close(finance.Months.Sum(m=>m.Substrate),three.Days.Count(d=>d.NewBatch)*wetCost));
        s.House["rows"]=30;test("Seraya sığmayan raflar ürün eklemez",Capacity(s).Planted==three.Harvest.Planted);
        s.House["rows"]=1;s.House["tiers"]=1;
        var lower=Capacity(s);s.House["bays"]=2;var longer=Capacity(s);
        test("Kat ve boyuna modül sayıları fiziksel kapasiteye ayrı ayrı girer",lower.Planted*2==one.Harvest.Planted&&longer.Planted==one.Harvest.Planted);
        s.House["bays"]=1;s.Harvest.Edit(s).Density=2;s.Harvest.Occupancy=50;
        var sparse=Capacity(s);
        test("7,2 m² rafta 2 kap/m² ve yüzde 50 doluluk 7 kap verir",sparse.Batch.SitesAtDensity==14&&sparse.Planted==7&&Close(sparse.DryKg,3.5));
        s.Harvest.Occupancy=100;s.Harvest.Edit(s).Density=0;s.Harvest.DryPerUnit=.6;s.Harvest.LimitSubstrate=true;s.Fungus.Values["batchKg"]=10.1;
        var capped=Capacity(s);s.House["rows"]=3;var cappedMore=Capacity(s);
        test("Sabit stok seçilirse 10,1 kg ile 0,6 kg'lık 16 tam kap doldurulur",capped.Batch.StockLimited&&capped.Planted==16&&Close(capped.DryKg,9.6)&&cappedMore.Planted==16&&cappedMore.Batch.Planned>capped.Batch.Planned);
        s.Fungus.Values["batchKg"]=0;var empty=Year(s);
        test("Sıfır stokta hasat, solunum ve substrat alımı sıfırdır",empty.Harvest.Planted==0&&empty.Harvest.Year.High==0&&empty.Days.All(d=>d.SubRespired==0&&!d.NewBatch)&&FinanceResult.Calculate(s,empty).Months.Sum(m=>m.Substrate)==0);
        s.Harvest.LimitSubstrate=false;s.House["rows"]=0;var none=Year(s);
        test("Rafsız serada ürün ve hasat turu sıfırdır",none.Harvest.Planted==0&&none.Harvest.DryKg==0&&none.Harvest.Year.Events.Count==0&&none.Harvest.Season.High==0);
        s.House["rows"]=1;s.Mushroom=false;var plantOne=Year(s);s.House["rows"]=2;var plantTwo=Year(s);
        test("Bitkide ikinci rafla dikim yeri, sezonluk ve yıllık verim artar",plantOne.Harvest.Planted>0&&plantTwo.Harvest.Planted==plantOne.Harvest.Planted*2&&plantTwo.Harvest.Season.Low>plantOne.Harvest.Season.Low&&plantTwo.Harvest.Year.Low>plantOne.Harvest.Year.Low);
    }
    static bool FromSpawn(StudioCase s,double days){s.Fungus.Stage="incubation";bool yes=Close(First(s),days);s.Fungus.Stage="fruiting";return yes;}
}
