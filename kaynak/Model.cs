using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Web.Script.Serialization;

namespace HidroLab {
    public class Plant {
        public string name, latin, stage, group;
        public string dliNote, visual;
        public bool dliMinimum;
        public Dictionary<string,string> refs;
        public double[] ph, ec, water, air, humidity, dli, N, P, K, Ca, Mg, Fe, oxygen;
        public double[] Range(string key) {
            return (double[])typeof(Plant).GetField(key).GetValue(this);
        }
    }
    public class Salt { public string name; public Dictionary<string,double> parts; }
    public class Data {
        public Dictionary<string,Plant> plants;
        public Dictionary<string,string> systems;
        public Dictionary<string,object[]> lamps, fields;
        public Dictionary<string,Salt> salts;
        public Dictionary<string,string[]> sources;
        public Dictionary<string,object> initial;
    }
    public class Scenario {
        public int Version = 2;
        public string LightMode = "map";
        public string Plant, System, Lamp;
        public Dictionary<string,double> Values = new Dictionary<string,double>();
    }
    public class Variable {
        public string Key, Name, Unit, Group, Source;
        public double Value, Low, High, Score;
        public string Target { get { return (double.IsPositiveInfinity(High)?"≥ "+Model.F(Low):Model.F(Low) + (Low == High ? "" : " – " + Model.F(High))) + " " + Unit; } }
    }
    public class Result {
        public double PPFD, DLI;
        public string Error;
        public int Total;
        public List<Variable> Items = new List<Variable>();
        public double[] Groups = new double[3];
        public Variable Worst { get { return Items.OrderBy(i=>i.Score).First(); } }
    }
    public static class Model {
        public static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("tr-TR");
        public static readonly string[] Groups = {"Su ve besin","İklim","Aydınlatma"};
        public static readonly string[] Minerals = {"N","P","K","Ca","Mg","Fe"};
        static readonly double[] Weights={Catalog.Number("constant.weightWater"),Catalog.Number("constant.weightClimate"),Catalog.Number("constant.weightLight")};
        public static readonly Data Data;
        static Model() {
            Data=Catalog.View<Data>("plant");
            Data.fields=Catalog.Data.groups["plantInput"].ToDictionary(k=>k,k=>Catalog.Field("plantInput",k));
            Data.sources=Catalog.Bibliography;
        }
        public static Stream Resource(string name) { return Assembly.GetExecutingAssembly().GetManifestResourceStream(name); }
        public static string F(double value) { return value.ToString("0.##",Culture); }
        public static Scenario Initial() {
            var d=Data.initial;
            var s=new Scenario {Plant=(string)d["plant"], System=(string)d["system"], Lamp=(string)d["lamp"]};
            foreach (var key in Data.fields.Keys.Concat(new[]{"volume"})) s.Values[key]=Convert.ToDouble(d[key],CultureInfo.InvariantCulture);
            foreach (var key in Data.salts.Keys) s.Values[key]=Catalog.Number("plantExtra."+key);
            return s;
        }
        public static double Number(object value) {return Convert.ToDouble(value,CultureInfo.InvariantCulture);}
        public static Dictionary<string,string> LightModes(string lamp) {
            var modes=new Dictionary<string,string>();
            modes["sensor"]="Yaprak hizasında PPFD";
            if(Number(Data.lamps[lamp][1])>0)modes["lux"]="Yaprak hizasında lüks";
            if(lamp!="day"){
                modes["map"]="İki yükseklikte PPFD ölçümü";
                if(lamp=="cmh"||lamp=="hps"||lamp=="mh"||lamp=="inc"||lamp=="cobspot")
                    modes["point"]="Noktasal kaynak yaklaşımı";
            }
            return modes;
        }
        static void CalculateLight(Scenario s, Result r) {
            var v=s.Values;
            double ppfd=v["ppfd"];
            if(s.LightMode=="lux")ppfd=v["lux"]*Number(Data.lamps[s.Lamp][1]);
            if(s.LightMode=="point")ppfd*=Math.Pow(v["reference"]/v["distance"],2)*v["dimmer"]/100;
            if(s.LightMode=="map"){
                double a=v["reference"], b=v["farDistance"], h=v["distance"];
                if(b<=a || h<a || h>b){
                    r.Error="İkinci ölçüm mesafesi ilkinden büyük olmalı. Lamba–bitki mesafesini iki ölçüm arasına getirin.";
                    return;
                }
                ppfd=(ppfd+(v["farPPFD"]-ppfd)*(h-a)/(b-a))*v["dimmer"]/100;
            }
            var canopyLight=new PhotonFluxDensity(ppfd);
            r.PPFD=canopyLight.MicromolesPerSquareMetreSecond;
            r.DLI=canopyLight.Over(new Hours(v["hours"])).MolesPerSquareMetre+(s.Lamp=="day"?0:v["solar"]);
        }
        public static object[] Field(string key) {
            if(key=="volume"||Data.salts.ContainsKey(key))return Catalog.Field("plantExtra",key);
            return Data.fields[key];
        }
        public static void Validate(Scenario s) {
            if(s==null || s.Version!=2 || s.Values==null || s.Plant==null || s.System==null || s.Lamp==null ||
               !Data.plants.ContainsKey(s.Plant) || !Data.systems.ContainsKey(s.System) || !Data.lamps.ContainsKey(s.Lamp))
                throw new InvalidDataException("Senaryo biçimi veya seçili profil geçersiz.");
            if(s.LightMode==null || !LightModes(s.Lamp).ContainsKey(s.LightMode))
                throw new InvalidDataException("Bu armatür için ölçüm yöntemi geçersiz.");
            foreach(var key in Initial().Values.Keys) {
                double val; var f=Field(key);
                if(!s.Values.TryGetValue(key,out val) || double.IsNaN(val) || double.IsInfinity(val) || val<Number(f[2]) || val>Number(f[3]))
                    throw new InvalidDataException("Geçersiz veya eksik değer: "+f[0]);
            }
        }
        public static void Save(string path,Scenario s) {
            Validate(s);
            var tmp=Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path)),Guid.NewGuid().ToString("N")+".tmp");
            try {
                File.WriteAllText(tmp,new JavaScriptSerializer().Serialize(s),Encoding.UTF8);
                if(File.Exists(path)) File.Replace(tmp,path,null); else File.Move(tmp,path);
            } finally { if(File.Exists(tmp)) File.Delete(tmp); }
        }
        public static Scenario Load(string path) {
            if(new FileInfo(path).Length>100000) throw new InvalidDataException("Senaryo dosyası çok büyük.");
            var s=new JavaScriptSerializer().Deserialize<Scenario>(File.ReadAllText(path,Encoding.UTF8));
            if(s!=null && s.Version==1 && s.Values!=null){
                var defaults=Initial();
                foreach(var key in new[]{"ppfd","distance","reference","farDistance","farPPFD","dimmer","solar","alk","drain","mkp","iron"})
                    s.Values[key]=defaults.Values[key];
                s.LightMode=s.Lamp=="led"?"sensor":"lux";
                if(s.Lamp=="led" && s.Values.ContainsKey("lux"))s.Values["ppfd"]=s.Values["lux"]*Catalog.Number("constant.legacyLuxFactor");
                s.Version=2;
            }
            Validate(s); return s;
        }
        public static double Nutrient(Scenario s,string key) {
            double total=s.Values[key];
            foreach(var salt in Data.salts) {
                double fraction;
                if(salt.Value.parts.TryGetValue(key,out fraction))
                    total+=fraction*s.Values[salt.Key]*1000/s.Values["volume"];
            }
            return total;
        }
        internal static double RangeScore(double value,double low,double high,double tolerance){
            double distance=Math.Max(0,Math.Max(low-value,value-high));
            return distance<=0?1:tolerance<=0?0:Math.Max(0,1-distance/tolerance);
        }
        public static Result Evaluate(Scenario s,string plantId=null) {
            var p=Data.plants[plantId??s.Plant]; var v=s.Values;
            var r=new Result();CalculateLight(s,r);
            if(r.Error!=null)return r;
            Action<int,string,double,double[],double> add=(group,key,value,range,tolerance)=>{
                if(range==null)return;
                var name=key=="dli"?"Günlük ışık integrali":(string)Field(key)[0];
                var unit=key=="dli"?"mol/m²/gün":(string)Field(key)[1];
                string source;
                if(!p.refs.TryGetValue(key,out source))source=key=="flow"?"nft":key=="drain"?"tomato":"muwater";
                if(key=="oxygen" && s.System!="nft")source="muwater";
                r.Items.Add(new Variable {Key=key,Name=name,Unit=unit,Group=Groups[group],Value=value,Source=source,
                    Low=range[0],High=range[1],Score=RangeScore(value,range[0],range[1],tolerance)});
            };
            foreach(var k in new[]{"ph","ec","water"}) add(0,k,v[k],p.Range(k),Number(Field(k)[5]));
            add(0,"oxygen",v["oxygen"],s.System=="nft"&&p.oxygen!=null?p.oxygen:new[]{Catalog.Number("constant.oxygenFloor"),double.PositiveInfinity},Number(Field("oxygen")[5]));
            add(0,"alk",v["alk"],Catalog.Band("constant.alkalinity"),Catalog.Number("constant.alkTol"));
            if(s.System=="nft") add(0,"flow",v["flow"],Catalog.Band("constant.nftFlow"),Catalog.Number("constant.nftFlowTol"));
            if(s.System=="drip" && (plantId??s.Plant)=="tomato") add(0,"drain",v["drain"],Catalog.Band("constant.tomatoDrain"),Catalog.Number("constant.drainTol"));
            foreach(var k in Minerals){var band=p.Range(k);if(band!=null)add(0,k,Nutrient(s,k),band,band[0]);}
            foreach(var k in new[]{"air","humidity"}) add(1,k,v[k],p.Range(k),Number(Field(k)[5]));
            add(2,"dli",r.DLI,p.dliMinimum?new[]{p.dli[0],double.PositiveInfinity}:p.dli,p.dli[0]);
            for(int i=0;i<3;i++) {
                var scores=r.Items.Where(x=>x.Group==Groups[i]).Select(x=>x.Score);
                r.Groups[i]=(scores.Average()+scores.Min())/2;
            }
            r.Total=(int)Math.Round(100*(r.Groups[0]*Weights[0]+r.Groups[1]*Weights[1]+r.Groups[2]*Weights[2])*Math.Sqrt(r.Worst.Score),MidpointRounding.AwayFromZero);
            return r;
        }
        public sealed class WeightSensitivity {
            public int MinScore, MaxScore;
            public double MeanScore;
            public string WeakestGroup;
        }
        public static WeightSensitivity AnalyzeWeightSensitivity(Scenario s, int trials = 200) {
            var ev = Evaluate(s);
            if (ev.Error != null) return new WeightSensitivity { WeakestGroup = "Geçersiz ölçüm" };
            var rng = new Random(42);
            double[] gScores = ev.Groups;
            double worstSqrt = Math.Sqrt(ev.Items.Min(x => x.Score));
            int minS = 100, maxS = 0; double sum = 0;
            double variation=Catalog.Number("constant.weightVariation");
            for (int t = 0; t < trials; t++) {
                double w0 = Weights[0] * (1-variation+2*variation*rng.NextDouble());
                double w1 = Weights[1] * (1-variation+2*variation*rng.NextDouble());
                double w2 = Weights[2] * (1-variation+2*variation*rng.NextDouble());
                double wSum = w0 + w1 + w2;
                int sc = (int)Math.Round(100.0 * ((w0/wSum)*gScores[0] + (w1/wSum)*gScores[1] + (w2/wSum)*gScores[2]) * worstSqrt, MidpointRounding.AwayFromZero);
                if (sc < minS) minS = sc;
                if (sc > maxS) maxS = sc;
                sum += sc;
            }
            string[] gNames = { "Su ve besin", "İklim", "Aydınlatma" }; int wi = 0; for (int i = 1; i < gScores.Length; i++) if (gScores[i] < gScores[wi]) wi = i;
            return new WeightSensitivity { MinScore = minS, MaxScore = maxS, MeanScore = sum / trials, WeakestGroup = gNames[wi] };
        }
    }
}

