using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;

namespace HidroLab {
    // All geometric lengths use metres; device ratings are electrical input watts.
    public sealed class Input {
        public readonly string Key, Name, Unit;
        public readonly double Min, Max, Step, Default;
        public Input(string key,string name,string unit,double min,double max,double step,double value) {
            Key=key; Name=name; Unit=unit; Min=min; Max=max; Step=step; Default=value;
        }
        public static Dictionary<string,double> Defaults(IEnumerable<Input> inputs) {return inputs.ToDictionary(x=>x.Key,x=>x.Default);}
        public static void Check(Dictionary<string,double> data,IEnumerable<Input> inputs) {
            foreach(var i in inputs) {
                double v;
                if(data==null||!data.TryGetValue(i.Key,out v)||double.IsNaN(v)||double.IsInfinity(v)||v<i.Min||v>i.Max||
                    (i.Step>=1 && Math.Truncate(v)!=v && i.Unit=="adet"))throw new InvalidDataException("Geçersiz veya eksik değer: "+i.Name);
            }
        }
    }
    public static class Settings {
        public static readonly Input[] Geometry=Catalog.Inputs("geometry");
        public static readonly Input[] Climate=Catalog.Inputs("climate");
        public static readonly Input[] Fungi=Catalog.Inputs("fungus");
    }
    public sealed class Band {
        public string Key,Source;
        public double Low,High;
        public bool Ceiling,Floor,ReferenceOnly;
        public Band(){}
        public Band(string key,double low,double high,string source,bool ceiling=false){Key=key;Low=low;High=high;Source=source;Ceiling=ceiling;}
        public bool Meets(double v){return Ceiling?v<High:Floor?v>=Low:v>=Low-1e-8 && v<=High+1e-8;}
        public double Reference(double current){return Ceiling?Math.Min(current,High-1):Floor?Math.Max(current,Low):(Low+High)/2;}
        public double Response(double value,double width){return BioPhysics.BandResponse(value,Ceiling?double.NegativeInfinity:Low,Floor?double.PositiveInfinity:High,width);}
        public string Display {get{return Ceiling?"< "+Model.F(High):Floor?"≥ "+Model.F(Low):Low==High?Model.F(Low):Model.F(Low)+" – "+Model.F(High);}}
    }
    public sealed class MushroomProfile {
        public string Name,Latin,Note,MetabolicSource;
        public double RespFruitingWKg,RespIncubationWKg,Co2FruitingGKgH,Co2IncubationGKgH,RespUncertaintyPct;
        public List<Band> Incubation,Fruiting;
        public List<Band> Targets(string stage){return stage=="incubation"?Incubation:Fruiting;}
    }
    public static class Mycology {
        static readonly Dictionary<string,Dictionary<string,string>> Modes=Catalog.View<Dictionary<string,Dictionary<string,string>>>("fungusModes");
        public static readonly Dictionary<string,string> Stages=Modes["Stages"], Systems=Modes["Systems"], Lamps=Modes["Lamps"], Substrates=Modes["Substrates"];
        public static readonly Dictionary<string,string[]> Sources=Catalog.Bibliography;
        public static readonly Dictionary<string,MushroomProfile> Profiles=Catalog.View<Dictionary<string,MushroomProfile>>("mushrooms");
    }
    public sealed class FungusCase {
        public string Species="oyster",Stage="fruiting",System="bag",Lamp="led5000",Substrate="straw";
        public Dictionary<string,double> Values=Input.Defaults(Settings.Fungi);
        public List<Band> Bands(int revision=8){
            var result=new List<Band>(revision==8?BioCatalog.Room(this).Targets(Stage):Mycology.Profiles[Species].Targets(Stage));
            if(Species=="oyster" && Substrate=="straw"){var range=Catalog.Band("constant.strawMoisture");result.Add(new Band("subMoisture",range[0],range[1],"straw"));}
            return result;
        }
        public double Effective(string k){return (k=="lux"&&(Lamp=="dark"||Values["hours"]==0))||(k=="hours"&&Lamp=="dark")?0:Values[k];}
        public int Score(int revision=8){var b=Bands(revision).Where(x=>!x.ReferenceOnly).ToList();return (int)Math.Round(100.0*b.Count(x=>x.Meets(Effective(x.Key)))/b.Count,MidpointRounding.AwayFromZero);}
        public double BiologicalEfficiency(){return 100*Values["freshYield"]/Values["dryWeight"];}
    }
    public sealed class Device {
        public static readonly Dictionary<string,string> Roles=new Dictionary<string,string>{{"other","Ek cihaz"},{"lamp","Raf aydınlatması"},{"pump","Besin pompası"},{"air","DWC hava pompası"},
            {"fan","İç dolaşım fanı"},{"vent","Egzoz fanı"},{"mist","Mantar nemlendiricisi"},{"humidify","Bağıl nem kontrollü sisleme"},{"base","Otomasyon"}};
        public string Role,Name;
        public int Count;
        public double Watts,Hours,Start,HeatPercent;
        public Device(){}
        public Device(string role,string name,int count,double watts,double hours,double start,double heat) {Role=role;Name=name;Count=count;Watts=watts;Hours=hours;Start=start;HeatPercent=heat;}
        public static List<Device> Defaults(){return Catalog.View<List<Device>>("devices");}
    }
    public sealed class StudioCase {
        public const int CurrentFormat=10;
        public int Format=CurrentFormat,Month=1,ModelRevision=8;
        public bool LightYield=false,SampleThreshold=true;
        internal string YieldMethodName(bool useLight){
            if(Mushroom)return "Mantar biyolojik etkinlik modeli";
            if(ModelRevision==8&&Bio["dynamicCarbon"]==1)
                return useLight?"Net karbon eşdeğeri":"Sade tepki · net karbon sınırı";
            return useLight?"Işık yakalama ve LUE":"Sade çevresel tepki";
        }
        public Dictionary<string,Dictionary<string,double>> LightByPlant=new Dictionary<string,Dictionary<string,double>>();
        public Dictionary<string,double> LightParameters(){
            Dictionary<string,double> values;if(LightByPlant.TryGetValue(Plant.Plant,out values))return values;
            return Input.Defaults(Catalog.Inputs("lightYield"));
        }
        public FinancePlan Finance=new FinancePlan();
        internal double RespirationScale=1;
        public Dictionary<string,double> Bio=Input.Defaults(Catalog.Inputs("bioInput"));
        public Dictionary<string,ThermalOverride> ThermalOverrides=new Dictionary<string,ThermalOverride>();
        public ThermalOverride ThermalSettings(){
            ThermalOverride value;if(ThermalOverrides.TryGetValue(Plant.Plant,out value))return value;
            var p=BioCatalog.Data.Plants[Plant.Plant];return new ThermalOverride{Base=p.Base,First=p.First};
        }
        internal StudioCase AsRevision(int revision){
            var copy=(StudioCase)MemberwiseClone();
            if(revision==7&&ModelRevision==8&&Mushroom&&Harvest.Overrides.ContainsKey(HarvestPlan.Scope(this))){
                copy=Snapshot();
                var active=copy.Harvest.For(copy);
                if(active.MeasuredBE&&!active.RecordedDry.HasValue)active.MeasuredBE=false;
                copy.Harvest.Overrides[Fungus.Species]=active;
            }
            copy.ModelRevision=revision;return copy;
        }
        internal StudioCase Snapshot(){var serializer=new JavaScriptSerializer();return serializer.Deserialize<StudioCase>(serializer.Serialize(this));}
        public string City="ankara";
        public bool Mushroom=false,PumpHydraulic=false;
        public Scenario Plant=Model.Initial();
        public FungusCase Fungus=new FungusCase();
        public Dictionary<string,double> House=Input.Defaults(Settings.Geometry.Concat(Settings.Climate));
        public List<Device> Devices=Device.Defaults();
        public HarvestPlan Harvest=new HarvestPlan();
        public List<CalibrationRecord> Calibrations=new List<CalibrationRecord>();
        internal StudioCase WithHouseValue(string key,double value){
            var copy=(StudioCase)MemberwiseClone();copy.House=new Dictionary<string,double>(House);copy.House[key]=value;return copy;
        }
        public void ApplyCalibration(CalibrationRecord record){
            record.Check();if(House.ContainsKey(record.Parameter))House[record.Parameter]=record.Estimate;else Bio[record.Parameter]=record.Estimate;Calibrations.Add(record);
        }
        public double Target(){return Mushroom?Fungus.Values["air"]:Plant.Values["air"];}
        public void Check(){
            Model.Validate(Plant);
            if(Format!=CurrentFormat||(ModelRevision!=7&&ModelRevision!=8)||Month<1||Month>12||Harvest==null||Fungus==null||!Mycology.Profiles.ContainsKey(Fungus.Species)||!Mycology.Stages.ContainsKey(Fungus.Stage)||
                !Mycology.Systems.ContainsKey(Fungus.System)||!Mycology.Lamps.ContainsKey(Fungus.Lamp)||!Mycology.Substrates.ContainsKey(Fungus.Substrate))
                throw new InvalidDataException("Sera senaryosunun türü, evresi veya sürümü geçersiz.");
            Harvest.Check();Input.Check(House,Settings.Geometry.Concat(Settings.Climate));Input.Check(Fungus.Values,Settings.Fungi);Input.Check(Bio,Catalog.Inputs("bioInput"));
            if(Bio["zones"]%1!=0||Bio["dynamicCarbon"]%1!=0||Bio["reservoirEnabled"]%1!=0)throw new InvalidDataException("Bölge sayısı veya model seçimi geçersiz.");
            if(Bio["measuredFae"]!=0&&Bio["measuredFae"]!=1)throw new InvalidDataException("Havalandırma yöntemi geçersiz.");
            if(ThermalOverrides==null||ThermalOverrides.Any(x=>!BioCatalog.Data.Plants.ContainsKey(x.Key)||x.Value==null||
                !Catalog.Allows("bioTune.base",x.Value.Base)||x.Value.Base>=BioCatalog.Data.Plants[x.Key].Cap||!Catalog.Allows("bioTune.first",x.Value.First)))
                throw new InvalidDataException("Türe ait ısıl gelişim ayarları geçersiz.");
            if(LightByPlant==null||LightByPlant.Any(x=>!BioCatalog.Data.Plants.ContainsKey(x.Key)))throw new InvalidDataException("Işık verim profili geçersiz.");
            foreach(var v in LightByPlant.Values)Input.Check(v,Catalog.Inputs("lightYield"));
            foreach(var t in ThermalOverrides.Values)if(t.Samples!=null&&(t.Samples.Length<1||t.Samples.Length>1000||t.Samples.Any(n=>!Catalog.Allows("bioTune.first",n))))throw new InvalidDataException("Hasat eşik gözlemleri geçersiz.");
            if(Finance==null)throw new InvalidDataException("Ekonomi ayarları eksik.");Finance.Check();
            if(Calibrations==null)throw new InvalidDataException("Kalibrasyon listesi eksik.");
            foreach(var record in Calibrations){if(record==null)throw new InvalidDataException("Boş kalibrasyon kaydı.");record.Check();}
            if(Devices==null||Devices.Count>80)throw new InvalidDataException("Cihaz listesi geçersiz.");
            foreach(var d in Devices)if(d==null||d.Role==null||!Device.Roles.ContainsKey(d.Role)||string.IsNullOrWhiteSpace(d.Name)||d.Name.Length>100||!Catalog.Allows("deviceInput.Count",d.Count)||
                !Catalog.Allows("deviceInput.Watts",d.Watts)||!Catalog.Allows("deviceInput.Hours",d.Hours)||!Catalog.Allows("deviceInput.Start",d.Start)||!Catalog.Allows("deviceInput.HeatPercent",d.HeatPercent))
                throw new InvalidDataException("Cihaz adı, gücü veya çalışma programı geçersiz.");
        }
        public static void Save(string path,StudioCase s){
            s.Check();var tmp=Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path)),Guid.NewGuid().ToString("N")+".tmp");
            try{File.WriteAllText(tmp,new JavaScriptSerializer().Serialize(s),Encoding.UTF8);if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);}
            finally{if(File.Exists(tmp))File.Delete(tmp);}
        }
        // A migration can only introduce fields that did not exist in the saved version.
        static readonly string[] BioAddedIn10={
            "zones","zoneExchange","zoneSolarBias","dynamicCarbon","photoAmax","photoVpdHalf","co2Target","co2Injection",
            "reservoirEnabled","reservoirLitres","nutrientPurge","nutrientDoseRate","nutrientProductFactor",
            "nutrientUptakeN","nutrientUptakeP","nutrientUptakeK","nutrientUptakeCa","nutrientUptakeMg","nutrientUptakeFe"
        };
        static void CheckSavedSections(Dictionary<string,object> raw){
            object format=raw["Format"];
            if(!(format is int)||(int)format<3||(int)format>CurrentFormat)
                throw new InvalidDataException("Senaryo biçimi bu sürüm tarafından desteklenmiyor.");
            int version=(int)format;
            if(version>=5&&(!raw.ContainsKey("Bio")||!(raw["Bio"] is IDictionary<string,object>)))
                throw new InvalidDataException("Biyofizik ayarları eksik veya geçersiz (Bio).");
            if(version<6)return;
            object value;
            var finance=raw.TryGetValue("Finance",out value)?value as IDictionary<string,object>:null;
            if(finance==null||!finance.TryGetValue("Rates",out value)||!(value is IDictionary<string,object>))
                throw new InvalidDataException("Senaryo fiyat tablosu eksik veya geçersiz (Finance.Rates). Sağlam bir dosya kopyası açın.");
        }
        public static StudioCase Load(string path){
            if(new FileInfo(path).Length>500000)throw new InvalidDataException("Dosya boyutu senaryo sınırını aşıyor.");
            var json=File.ReadAllText(path,Encoding.UTF8);var js=new JavaScriptSerializer();
            var keys=js.Deserialize<Dictionary<string,object>>(json);
            if(keys==null)throw new InvalidDataException("Senaryo boş.");
            StudioCase s;
            if(keys.ContainsKey("Format")){
                foreach(var k in new[]{"Month","Mushroom","Plant","Fungus","House","Devices"})if(!keys.ContainsKey(k))throw new InvalidDataException("Eksik sera bölümü: "+k);
                CheckSavedSections(keys);
                s=js.Deserialize<StudioCase>(json);
                if(s.Format==3){s.Format=4;s.Harvest=new HarvestPlan();}
                else if(!keys.ContainsKey("Harvest"))throw new InvalidDataException("Hasat planı eksik.");
                if(s.Format>=5&&(!keys.ContainsKey("Bio")||!keys.ContainsKey("ModelRevision")))throw new InvalidDataException("Biyofizik model ayarları eksik.");
                if(s.Format==4&&s.House!=null){
                    s.Format=5;s.ModelRevision=7;
                    foreach(var input in Settings.Climate.Where(i=>i.Key=="uUncertainty"||i.Key=="tempUncertainty"))
                        if(!s.House.ContainsKey(input.Key))s.House.Add(input.Key,input.Default);
                }
                if(s.Format>=6&&(!keys.ContainsKey("Finance")||!keys.ContainsKey("LightByPlant")))throw new InvalidDataException("Ekonomi veya ışık verim ayarları eksik.");
                if(s.Format==5)s.Format=6;
                if(s.Format==6){
                    s.Format=7;
                    if(s.ModelRevision==8&&s.Fungus!=null&&s.Harvest!=null&&s.Harvest.Overrides!=null){
                        // Only the saved mushroom context has known recipe, stage, and sample masses.
                        HarvestValues previous;
                        if(s.Harvest.Overrides.TryGetValue(s.Fungus.Species,out previous)){
                            s.Harvest.Overrides.Remove(s.Fungus.Species);s.Harvest.Overrides[HarvestPlan.Scope(s.Fungus)]=previous;
                            if(previous.MeasuredBE){previous.RecordedDry=s.Fungus.Values["dryWeight"];previous.RecordedFresh=s.Fungus.Values["freshYield"];}
                        }
                    }
                }
                if(s.Format==7){s.UseLegacyStockSetting();s.Format=8;}
                if(s.Format==8){
                    if(s.Finance!=null&&s.Finance.Rates!=null){
                        double quote;
                        s.Finance.ItemizedShell=s.Finance.Rates.TryGetValue("shell",out quote)&&quote==Catalog.Number("finance.shell");
                        foreach(var key in new[]{"structure","cover","delivery","nftChannel"})
                            if(!s.Finance.Rates.ContainsKey(key))s.Finance.Rates.Add(key,Catalog.Number("finance."+key));
                    }
                    s.Format=9;
                }
                if(s.Format==9){
                    // Only migration adds the new fields. A damaged v10 scenario must fail validation.
                    if(s.Finance!=null&&s.Finance.Rates!=null)foreach(var key in new[]{"inflation","energyGrowth","productGrowth","co2Price"})
                        if(!s.Finance.Rates.ContainsKey(key))s.Finance.Rates.Add(key,Catalog.Number("finance."+key));
                    if(s.Bio!=null)foreach(var key in BioAddedIn10)if(!s.Bio.ContainsKey(key))s.Bio.Add(key,Catalog.Number("bioInput."+key));
                    s.Format=CurrentFormat;
                }
            }else if(keys.ContainsKey("PlantVals"))s=ImportAttached(keys,js);
            else {s=new StudioCase();s.Plant=Model.Load(path);}
            s.Check();return s;
        }
        void UseLegacyStockSetting(){
            // Earlier files always stored 10 kg, even if the user never opened the stock input.
            double stock;
            if(Harvest!=null&&Fungus!=null&&Fungus.Values!=null&&Fungus.Values.TryGetValue("batchKg",out stock))
                Harvest.LimitSubstrate=stock!=10;
        }
        static StudioCase ImportAttached(Dictionary<string,object> d,JavaScriptSerializer js){
            var s=new StudioCase();var p=s.Plant;var f=s.Fungus;
            Func<string,string> str=k=>d.ContainsKey(k)?d[k] as string:null;
            p.Plant=str("PlantKey")??p.Plant;p.System=str("SystemKey")??p.System;p.Lamp=str("LampKey")??p.Lamp;p.LightMode=str("LightMethod")??p.LightMode;
            if(p.LightMode=="twoheight")p.LightMode="map";else if(p.LightMode=="ppfd")p.LightMode="sensor";
            foreach(var k in new[]{"PlantVals","Doses","MushroomVals"}){
                if(!d.ContainsKey(k)||d[k]==null)continue;
                var target=k=="MushroomVals"?f.Values:p.Values;
                foreach(var item in js.ConvertToType<Dictionary<string,double>>(d[k]))if(target.ContainsKey(item.Key))target[item.Key]=item.Value;
            }
            f.Species=str("MushroomKey")??f.Species;f.Stage=str("MushroomStageKey")??f.Stage;f.System=str("MushroomSystemKey")??f.System;f.Lamp=str("MushroomLampKey")??f.Lamp;
            s.Mushroom=string.Equals(str("Mode"),"mushroom",StringComparison.OrdinalIgnoreCase);
            s.UseLegacyStockSetting();
            return s;
        }
    }
}
