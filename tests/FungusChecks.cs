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
    public static void Run(Action<string,bool,string> check){
        Action<string,bool> source=(k,v)=>check("KAYNAK · "+k,v,"");
        Action<string,bool> test=(k,v)=>check("SENTETİK · "+k,v,"");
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
            empty.Harvest.MissingFungusBE&&!empty.Harvest.NoGrowth&&empty.Fit!=null&&empty.Harvest.YieldText(0,0)=="BE verisi gerekli"&&
            double.IsNaN(money.Npv)&&double.IsNaN(money.AnnualOutput)&&money.Months.All(m=>double.IsNaN(m.Revenue))&&money.Months.Sum(m=>m.Power)>0&&!risk.YieldKnown&&risk.SeasonYield==null);
        var pending=compost.Harvest.Edit(compost);pending.MeasuredBE=true;
        test("Kullanıcı kaydetmeden örnek parti kütleleri ölçüm sayılmaz",Year(compost).Harvest.MissingFungusBE);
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
            test("Reçeteye özgü iki tartım dosyadan geri gelir",loaded.Format==7&&record.RecordedDry==10&&record.RecordedFresh==2.5);
            var old=Case("lions_mane","wood");old.Format=6;old.Harvest.Edit(old.Fungus.Species).MeasuredBE=true;old.Fungus.Values["dryWeight"]=15;old.Fungus.Values["freshYield"]=3;
            File.WriteAllText(file,new JavaScriptSerializer().Serialize(old));loaded=StudioCase.Load(file);var active=loaded.Harvest.For(loaded);loaded.Fungus.Substrate="mixed";
            test("Eski dosyada etkin mantarın tartımı özgün substratıyla aktarılır",active.RecordedDry==15&&active.RecordedFresh==3&&!loaded.Harvest.For(loaded).MeasuredBE);
        }finally{if(File.Exists(file))File.Delete(file);}
    }
    static bool FromSpawn(StudioCase s,double days){s.Fungus.Stage="incubation";bool yes=Close(First(s),days);s.Fungus.Stage="fruiting";return yes;}
}
