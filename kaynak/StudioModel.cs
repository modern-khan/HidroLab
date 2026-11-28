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
        public static readonly Input[] Geometry={
            new Input("width","Sera eni","m",2,80,.5,8), new Input("length","Sera boyu","m",2,150,.5,16),
            new Input("eave","Saçak yüksekliği","m",1.5,12,.1,3.2),new Input("rise","Çatı yükselmesi","m",.1,8,.1,1.6),
            new Input("rows","Enine raf sırası","adet",1,30,1,3),new Input("bays","Boyuna raf modülü","adet",1,40,1,2),
            new Input("rackW","Raf eni","m",.25,5,.05,1.2),new Input("rackL","Raf boyu","m",.5,24,.1,6),
            new Input("aisle","Raflar arası geçiş","m",0,4,.05,.8),new Input("margin","Duvarla raf arası","m",0,4,.05,.6),
            new Input("tiers","Raf başına kat","adet",1,10,1,2),new Input("base","İlk raf kotu","m",0,2,.05,.45),
            new Input("pitch","Katlar arası yükseklik","m",.15,4,.05,1),new Input("plantH","Ürün ve kap yüksekliği","m",.05,3,.05,.30),
            new Input("lanes","Kat başına hat","adet",1,30,1,4),new Input("lanePitch","Hat merkez aralığı","m",.05,2,.05,.30),
            new Input("spacing","Hat boyunca merkez aralığı","m",.05,3,.05,.25)
        };
        public static readonly Input[] Climate={
            new Input("start","Gece yarısı iç sıcaklık","°C",-20,50,.5,10),new Input("shift","Dış sıcaklık düzeltmesi","°C",-20,20,.5,0),
            new Input("u","Örtü ısı geçiş katsayısı","W/m²K",.2,12,.1,4),new Input("ach","Sızıntı ile hava değişimi","1/sa",0,12,.1,.75),
            new Input("groundU","Etkin zemin katsayısı","W/m²K",0,8,.1,.6),new Input("groundT","Zemin sıcaklığı","°C",-10,35,.5,12),
            new Input("mass","Etkin ısıl kütle (su eşdeğeri)","kg",0,500000,10,800),
            new Input("solar","Net duyulur güneş kazancı","%",0,100,1,40),
            new Input("heat","Isıtma kapasitesi","kW ısıl",0,1000,.5,25),new Input("heatCOP","Isıtma COP","",.5,10,.1,3),
            new Input("cool","Soğutma kapasitesi","kW ısıl",0,1000,.5,20),new Input("coolCOP","Soğutma COP","",.5,10,.1,3.2),
            new Input("ventFlow","Egzoz fanı başına hava debisi","m³/sa",0,100000,50,480),
            new Input("pumpHead","Toplam dinamik basma yüksekliği","m",.1,100,.1,2),
            new Input("pumpEfficiency","Prizden suya pompa verimi","%",1,100,1,45),
            new Input("uUncertainty","Örtü U belirsizlik payı","%",0,50,1,15),
            new Input("tempUncertainty","Dış sıcaklık belirsizliği","°C",0,10,.5,1.5)
        };
        public static readonly Input[] Fungi={
            new Input("air","Oda hava sıcaklığı","°C",0,45,.5,19),new Input("humidity","Bağıl nem","%",0,100,1,88),
            new Input("co2","Oda CO₂ derişimi","ppm",0,50000,50,600),new Input("lux","Ürün hizasında aydınlık","lx",0,20000,10,600),
            new Input("hours","Günlük ışık süresi","sa",0,24,.5,12),new Input("distance","Armatür–ürün aralığı","cm",1,300,1,30),
            new Input("subMoisture","Başlangıç substrat nemi","% yaş baz",0,100,1,68),new Input("subPh","Substrat pH","",0,14,.1,6.5),
            new Input("subTemp","Substrat iç sıcaklığı","°C",0,50,.5,20),new Input("fae","Ölçülen taze hava değişimi","1/sa",0,100,.5,4),
            new Input("dryWeight","Partide kuru substrat","kg",.01,100000,.1,10),new Input("freshYield","Aynı partide taze hasat","kg",0,150000,.1,9.5),
            new Input("batchKg","Planlanan kuru karışım","kg",.01,100000,.1,10),new Input("recipeBase","Ana substrat","%",0,100,1,80),
            new Input("recipeBran","Kepek payı","%",0,100,1,18),new Input("recipeMin","Mineral katkı payı","%",0,100,1,2),
            new Input("spawnRate","Misel ilavesi (kuru baza)","%",0,100,.1,4)
        };
    }
    public sealed class Band {
        public string Key,Source;
        public double Low,High;
        public bool Ceiling;
        public Band(string key,double low,double high,string source,bool ceiling=false){Key=key;Low=low;High=high;Source=source;Ceiling=ceiling;}
        public bool Meets(double v){return Ceiling?v<High:v>=Low-1e-8 && v<=High+1e-8;}
        public string Display {get{return Ceiling?"< "+Model.F(High):Low==High?Model.F(Low):Model.F(Low)+" – "+Model.F(High);}}
    }
    public sealed class MushroomProfile {
        public string Name,Latin,Note,MetabolicSource;
        public double RespFruitingWKg=8.5,RespIncubationWKg=4.5,Co2FruitingGKgH=1.4,Co2IncubationGKgH=0.8,RespUncertaintyPct=25;
        public List<Band> Incubation,Fruiting;
        public List<Band> Targets(string stage){return stage=="incubation"?Incubation:Fruiting;}
    }
    public static class Mycology {
        public static readonly Dictionary<string,string> Stages=new Dictionary<string,string>{{"fruiting","Meyve gövdesi gelişimi"},{"incubation","Misel gelişimi"}};
        public static readonly Dictionary<string,string> Systems=new Dictionary<string,string>{{"bag","Torba / blok"},{"shelf","Tepsi / raf"},{"bottle","Şişe"}};
        public static readonly Dictionary<string,string> Lamps=new Dictionary<string,string>{{"led5000","Gün beyazı LED"},{"blue450","Mavi LED"},{"fluor","Floresan"},{"indirect","Dolaylı gün ışığı"},{"dark","Karanlık"}};
        public static readonly Dictionary<string,string> Substrates=new Dictionary<string,string>{{"straw","Buğday samanı peleti"},{"wood","Sert ağaç talaşı"},{"compost","Kompost / örtü toprağı"},{"mixed","Diğer karışım"}};
        public static readonly Dictionary<string,string[]> Sources=new Dictionary<string,string[]> {
            {"fungi",new[]{"Discover Applied Sciences (2025), Tablo 3 · Tür, evre ve meyvelendirme ortamı","https://doi.org/10.1007/s42452-025-07517-w"}},
            {"king",new[]{"Moonmoon ve ark., Saudi Journal of Biological Sciences (2010) · Kral istiridyede raf deneyi ve biyolojik etkinlik","https://doi.org/10.1016/j.sjbs.2010.05.004"}},
            {"enoki",new[]{"Mycobiology (2004), Şekil 1 · Enokide şişe kültürü, misel ve son büyüme evresi","https://doi.org/10.4489/MYCO.2004.32.1.011"}},
            {"straw",new[]{"Folia Horticulturae (2023) · İstiridye mantarında buğday samanı peletinin başlangıç su içeriği","https://doi.org/10.2478/fhort-2023-0002"}}
        };
        public static readonly Dictionary<string,MushroomProfile> Profiles=new Dictionary<string,MushroomProfile>();
        static Mycology(){
            Add("oyster","İstiridye mantarı","Pleurotus ostreatus",20,30,18,24,85,95,1000,500,1000);
            Add("shiitake","Şiitake","Lentinula edodes",23,25,12,18,85,95,800,300,700);
            Add("button","Beyaz kültür mantarı","Agaricus bisporus",24,27,16,18,85,90,1000);
            Add("lions_mane","Aslan yelesi","Hericium erinaceus",22,25,16,21,85,95,800);
            Add("reishi","Reishi","Ganoderma lucidum",28,30,24,28,85,90,1500,1000,1500);
            Add("maitake","Maitake","Grifola frondosa",22,24,16,18,85,95,1000);
            Profiles["king_oyster"]=new MushroomProfile{Name="Kral istiridye",Latin="Pleurotus eryngii",Note="Bangladeş raf deneyi, üç suş. Aralıklar çalışmada uygulanan koşullardır.",
                Incubation=new List<Band>{new Band("air",23,27,"king")},Fruiting=new List<Band>{new Band("air",13,22,"king"),new Band("humidity",70,85,"king"),new Band("lux",180,250,"king")}};
            Profiles["enoki"]=new MushroomProfile{Name="Enoki",Latin="Flammulina velutipes",Note="Şişe kültürü. Meyve gövdesi referansı soğuk uygulama sonrasındaki son büyüme evresine aittir.",
                Incubation=new List<Band>{new Band("air",18,20,"enoki")},Fruiting=new List<Band>{new Band("air",7,9,"enoki"),new Band("humidity",75,80,"enoki")}};
            SetMetabolic("oyster",9.5,5.0,1.6,0.9,"fungi");
            SetMetabolic("button",10.0,5.5,1.7,1.0,"fungi");
            SetMetabolic("king_oyster",7.5,4.0,1.2,0.7,"king");
            SetMetabolic("shiitake",6.0,3.5,1.0,0.6,"fungi");
            SetMetabolic("lions_mane",7.0,4.0,1.1,0.65,"fungi");
            SetMetabolic("reishi",5.0,3.0,0.8,0.5,"fungi");
            SetMetabolic("maitake",6.5,3.5,1.0,0.6,"fungi");
            SetMetabolic("enoki",6.0,3.5,1.1,0.6,"enoki");
        }
        static void Add(string key,string name,string latin,double i0,double i1,double f0,double f1,double h0,double h1,double co2,double l0=0,double l1=0){
            var p=new MushroomProfile{Name=name,Latin=latin,Note="Tablo 3'teki oda koşulları. Nem, CO₂ ve sayısal aydınlık değerleri meyve gövdesi evresinde kullanılır.",
                Incubation=new List<Band>{new Band("air",i0,i1,"fungi")},
                Fruiting=new List<Band>{new Band("air",f0,f1,"fungi"),new Band("humidity",h0,h1,"fungi"),new Band("co2",0,co2,"fungi",true)}};
            if(l1>0)p.Fruiting.Add(new Band("lux",l0,l1,"fungi"));
            Profiles[key]=p;
        }
        static void SetMetabolic(string k,double rf,double ri,double cf,double ci,string src){
            MushroomProfile p; if(!Profiles.TryGetValue(k,out p))return;
            p.RespFruitingWKg=rf;p.RespIncubationWKg=ri;p.Co2FruitingGKgH=cf;p.Co2IncubationGKgH=ci;p.MetabolicSource=src;
        }
    }
    public sealed class FungusCase {
        public string Species="oyster",Stage="fruiting",System="bag",Lamp="led5000",Substrate="straw";
        public Dictionary<string,double> Values=Input.Defaults(Settings.Fungi);
        public List<Band> Bands(){
            var result=new List<Band>(Mycology.Profiles[Species].Targets(Stage));
            if(Species=="oyster" && Substrate=="straw")result.Add(new Band("subMoisture",65,75,"straw"));
            return result;
        }
        public double Effective(string k){return k=="lux"&&(Lamp=="dark"||Values["hours"]==0)?0:Values[k];}
        public int Score(){var b=Bands();return (int)Math.Round(100.0*b.Count(x=>x.Meets(Effective(x.Key)))/b.Count,MidpointRounding.AwayFromZero);}
        public double BiologicalEfficiency(){return 100*Values["freshYield"]/Values["dryWeight"];}
    }
    public sealed class Device {
        public static readonly Dictionary<string,string> Roles=new Dictionary<string,string>{{"other","Ek cihaz"},{"lamp","Raf aydınlatması"},{"pump","Besin pompası"},{"air","DWC hava pompası"},
            {"fan","İç dolaşım fanı"},{"vent","Egzoz fanı"},{"mist","Mantar nemlendiricisi"},{"base","Otomasyon"}};
        public string Role,Name;
        public int Count;
        public double Watts,Hours,Start,HeatPercent;
        public Device(){}
        public Device(string role,string name,int count,double watts,double hours,double start,double heat) {Role=role;Name=name;Count=count;Watts=watts;Hours=hours;Start=start;HeatPercent=heat;}
        public static List<Device> Defaults(){return new List<Device>{
            new Device("lamp","Yetiştirme armatürü",2,90,16,6,75),new Device("pump","Besin çözeltisi pompası",1,80,24,0,30),
            new Device("air","DWC hava pompası",1,45,24,0,70),new Device("fan","İç dolaşım fanı",2,45,24,0,100),
            new Device("vent","Egzoz fanı",1,75,6,10,0),new Device("mist","Nemlendirici",1,120,8,6,0),
            new Device("base","Sensör ve kontrol ünitesi",1,12,24,0,100)};
        }
    }
    public sealed class StudioCase {
        public int Format=4,Month=1;
        public string City="ankara";
        public bool Mushroom=false,PumpHydraulic=false;
        public Scenario Plant=Model.Initial();
        public FungusCase Fungus=new FungusCase();
        public Dictionary<string,double> House=Input.Defaults(Settings.Geometry.Concat(Settings.Climate));
        public List<Device> Devices=Device.Defaults();
        public HarvestPlan Harvest=new HarvestPlan();
        public double Target(){return Mushroom?Fungus.Values["air"]:Plant.Values["air"];}
        public void Check(){
            Model.Validate(Plant);
            if(Format!=4||Month<1||Month>12||Harvest==null||Fungus==null||!Mycology.Profiles.ContainsKey(Fungus.Species)||!Mycology.Stages.ContainsKey(Fungus.Stage)||
                !Mycology.Systems.ContainsKey(Fungus.System)||!Mycology.Lamps.ContainsKey(Fungus.Lamp)||!Mycology.Substrates.ContainsKey(Fungus.Substrate))
                throw new InvalidDataException("Sera senaryosunun türü, evresi veya sürümü geçersiz.");
            Harvest.Check();Input.Check(House,Settings.Geometry.Concat(Settings.Climate));Input.Check(Fungus.Values,Settings.Fungi);
            if(Devices==null||Devices.Count>80)throw new InvalidDataException("Cihaz listesi geçersiz.");
            foreach(var d in Devices)if(d==null||d.Role==null||!Device.Roles.ContainsKey(d.Role)||string.IsNullOrWhiteSpace(d.Name)||d.Name.Length>100||d.Count<0||d.Count>500||
                !Within(d.Watts,0,100000)||!Within(d.Hours,0,24)||!Within(d.Start,0,23.99)||!Within(d.HeatPercent,0,100))
                throw new InvalidDataException("Cihaz adı, gücü veya çalışma programı geçersiz.");
        }
        static bool Within(double n,double low,double high){return n>=low&&n<=high;}
        public static void Save(string path,StudioCase s){
            s.Check();var tmp=Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path)),Guid.NewGuid().ToString("N")+".tmp");
            try{File.WriteAllText(tmp,new JavaScriptSerializer().Serialize(s),Encoding.UTF8);if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);}
            finally{if(File.Exists(tmp))File.Delete(tmp);}
        }
        public static StudioCase Load(string path){
            if(new FileInfo(path).Length>500000)throw new InvalidDataException("Dosya boyutu senaryo sınırını aşıyor.");
            var json=File.ReadAllText(path,Encoding.UTF8);var js=new JavaScriptSerializer();
            var keys=js.Deserialize<Dictionary<string,object>>(json);
            if(keys==null)throw new InvalidDataException("Senaryo boş.");
            StudioCase s;
            if(keys.ContainsKey("Format")){
                foreach(var k in new[]{"Month","Mushroom","Plant","Fungus","House","Devices"})if(!keys.ContainsKey(k))throw new InvalidDataException("Eksik sera bölümü: "+k);
                s=js.Deserialize<StudioCase>(json);
                if(s.Format==3){s.Format=4;s.Harvest=new HarvestPlan();}
                else if(!keys.ContainsKey("Harvest"))throw new InvalidDataException("Hasat planı eksik.");
                if(s.Format==4&&s.House!=null){
                    foreach(var input in Settings.Climate.Where(i=>i.Key=="uUncertainty"||i.Key=="tempUncertainty"))
                        if(!s.House.ContainsKey(input.Key))s.House.Add(input.Key,input.Default);
                }
            }else if(keys.ContainsKey("PlantVals"))s=ImportAttached(keys,js);
            else {s=new StudioCase();s.Plant=Model.Load(path);}
            s.Check();return s;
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
            return s;
        }
    }
}
