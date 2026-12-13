using System;
using System.Collections.Generic;
using System.Linq;

namespace HidroLab {
    public sealed class ThermalProfile {
        public double Base,Cap,First,LightShape,Reference,LateLai;
        public double[] Lai,Rs,Stage;
        public string Source,LightSource,EcSource,Note,Evidence;public double[] FirstSamples;
        public Dictionary<string,double> Impact;public double[] EcNodes;public double EcRatio;
    }
    public sealed class ThermalOverride {public double Base,First;public double[] Samples;public string Provenance,FirstDate,LastDate;}
    public sealed class SubstrateProfile {
        public double[] BE,Shares,Recipe;public int? Picks,Interval;
        public double? First,Incubation,Cycle,FruitDry,IncCO2Wet,IncHeatWet;
        public string Source,Note,RecipeName,Clock,DrySource,RoomKey,Transfer;public bool NoGrowth;
        public bool Matches(FungusCase f){return Recipe!=null&&Math.Abs(Recipe[0]-f.Values["recipeBase"])<.005&&Math.Abs(Recipe[1]-f.Values["recipeBran"])<.005&&Math.Abs(Recipe[2]-f.Values["recipeMin"])<.005;}
    }
    public sealed class MushroomRoom {
        public string Source,Note;public List<Band> Incubation,Fruiting;
        public List<Band> Targets(string stage){return stage=="incubation"?Incubation:Fruiting;}
    }
    public sealed class BioCatalog {
        public Dictionary<string,ThermalProfile> Plants;
        public Dictionary<string,SubstrateProfile> Pairs;
        public Dictionary<string,string> ReferencePairs;
        public Dictionary<string,MushroomRoom> Rooms;
        public static readonly BioCatalog Data=Read();
        static BioCatalog Read(){
            var c=Catalog.View<BioCatalog>("biophysics");
            if(!new HashSet<string>(c.Plants.Keys).SetEquals(Model.Data.plants.Keys)||c.Plants.Values.Any(p=>
                p.First<=0||p.Base>=p.Cap||p.Stage.Length!=2||p.Stage[0]<=0||p.Stage[0]>=p.Stage[1]||p.Stage[1]>=1||
                !new[]{"ölçülmüş","grup profili","planlama varsayımı"}.Contains(p.Evidence)||
                p.FirstSamples!=null&&(p.FirstSamples.Length==0||p.FirstSamples.Any(n=>!Catalog.Allows("bioTune.first",n)))||
                p.Lai.Length!=3||p.Rs.Length!=3||p.Lai.Any(n=>n<=0)||p.Rs.Any(n=>n<=0)||p.Impact.Values.Any(n=>n<=0)||
                !Catalog.Bibliography.ContainsKey(p.Source)||!Catalog.Bibliography.ContainsKey(p.LightSource)||!Catalog.Bibliography.ContainsKey(p.EcSource)))
                throw new System.IO.InvalidDataException("Bitki biyofizik kataloğunda eksik veya geçersiz kayıt.");
            foreach(var entry in c.Pairs){
                var names=entry.Key.Split('.');var p=entry.Value;
                if(names.Length<2||names.Length>3||!Mycology.Profiles.ContainsKey(names[0])||!Mycology.Substrates.ContainsKey(names[1])||
                    !Catalog.Bibliography.ContainsKey(p.Source)||p.RoomKey!=null&&!c.Rooms.ContainsKey(p.RoomKey)||p.BE.Length!=2||p.BE[0]<0||p.BE[1]<p.BE[0]||p.Picks<=0||p.Interval<=0||p.First<=0||p.Cycle<p.First||
                    p.Incubation<0||p.Incubation>p.First||p.FruitDry<=0||p.FruitDry>=1||p.FruitDry.HasValue&&!Catalog.Bibliography.ContainsKey(p.DrySource)||
                    p.NoGrowth&&(p.First.HasValue||p.BE[1]!=0)||p.Clock!=null&&(p.Clock!="ready"&&p.Clock!="filled"||!p.First.HasValue)||
                    p.Clock=="filled"&&(!p.Incubation.HasValue||p.Incubation>=p.First)||p.Cycle.HasValue&&!p.First.HasValue||
                    p.Recipe!=null&&(p.Recipe.Length!=3||p.Recipe.Any(x=>x<0)||Math.Abs(p.Recipe.Sum()-100)>.01||string.IsNullOrEmpty(p.RecipeName))||
                    p.Shares!=null&&(p.Shares.Length!=p.Picks||p.Shares.Any(x=>x<0)||Math.Abs(1-p.Shares.Sum())>1e-8))
                    throw new System.IO.InvalidDataException("Mantar–substrat kaydı geçersiz: "+entry.Key);
            }
            if(c.ReferencePairs==null||!new HashSet<string>(Mycology.Profiles.Keys).SetEquals(c.ReferencePairs.Keys)||
                c.ReferencePairs.Any(x=>!x.Value.StartsWith(x.Key+".",StringComparison.Ordinal)||!c.Pairs.ContainsKey(x.Value)||c.Pairs[x.Value].BE[0]<=0))
                throw new System.IO.InvalidDataException("Tür için başvuru deneyi eksik veya geçersiz.");
            if(!Mycology.Profiles.Keys.All(c.Rooms.ContainsKey)||c.Rooms.Values.Any(room=>!Catalog.Bibliography.ContainsKey(room.Source)||
               new[]{room.Incubation,room.Fruiting}.Any(rows=>rows==null||rows.Count(x=>x.Key=="air")!=1||rows.All(x=>x.ReferenceOnly)||
               rows.Select(x=>x.Key).Distinct().Count()!=rows.Count||rows.Any(x=>x.Low>x.High||x.Ceiling&&x.Floor||!Catalog.Bibliography.ContainsKey(x.Source)||!Settings.Fungi.Any(input=>input.Key==x.Key)))))
                throw new System.IO.InvalidDataException("Mantar odası deney koşulları eksik veya geçersiz.");
            return c;
        }
        public static MushroomRoom Room(FungusCase f){
            if(f.Species=="enoki"&&f.System=="bottle")return Data.Rooms["enoki.bottle"];
            if(f.Species=="enoki"){
                var p=Pair(f);if(p!=null&&p.RoomKey!=null)return Data.Rooms[p.RoomKey];
            }
            MushroomRoom room;return Data.Rooms.TryGetValue(f.Species+"."+f.Substrate,out room)?room:Data.Rooms[f.Species];
        }
        public static List<SubstrateProfile> Trials(FungusCase f){
            return Trials(f.Species,f.Substrate);
        }
        public static List<SubstrateProfile> Trials(string species,string substrate){
            string key=species+"."+substrate;
            return Data.Pairs.Where(x=>x.Key==key||x.Key.StartsWith(key+".",StringComparison.Ordinal)).Select(x=>x.Value).ToList();
        }
        public static SubstrateProfile Pair(StudioCase s){return Pair(s.Fungus);}
        static SubstrateProfile Pair(FungusCase f){
            var trials=Trials(f);
            var exact=trials.FirstOrDefault(p=>p.Matches(f));
            if(exact!=null){
                // The failed EN141 control was observed in bags. Other systems have no matching failure observation.
                if(exact.NoGrowth&&f.System!="bag")return null;
                return exact;
            }
            // EN141 treatments on the same base include both crop failure and positive yields.
            return f.Species=="enoki"?null:trials.FirstOrDefault();
        }
        public static string SuggestedTrial(FungusCase f){
            string prefix=f.Species+"."+f.Substrate;
            var match=Pair(f);
            if(match!=null)return Data.Pairs.First(x=>x.Value==match).Key;
            var other=Data.Pairs.Where(x=>(x.Key==prefix||x.Key.StartsWith(prefix+".",StringComparison.Ordinal))&&!x.Value.NoGrowth)
                .OrderBy(x=>x.Key,StringComparer.Ordinal).FirstOrDefault();
            return other.Key??Data.ReferencePairs[f.Species];
        }
        public static void ApplyTrial(FungusCase f,string key){
            var study=Data.Pairs[key];var parts=key.Split('.');
            if(parts[0]!=f.Species)throw new ArgumentException("Başvuru deneyi seçili türe ait olmalı.");
            f.Substrate=parts[1];
            if(study.Recipe!=null){
                f.Values["recipeBase"]=study.Recipe[0];f.Values["recipeBran"]=study.Recipe[1];f.Values["recipeMin"]=study.Recipe[2];
            }
        }
        public static void SelectSpecies(StudioCase s,string species){
            if(s.Fungus.Species==species)return;
            s.Fungus.Species=species;
            if(s.ModelRevision!=8||HasLocalYield(s)||s.Harvest.For(s).MeasuredBE||s.Harvest.Overrides.ContainsKey(HarvestPlan.Scope(s)))return;
            var trial=Pair(s);
            if(trial==null||trial.Recipe!=null&&!trial.Matches(s.Fungus))
                ApplyTrial(s.Fungus,SuggestedTrial(s.Fungus));
        }
        public static void UsePublished(StudioCase s){
            ApplyTrial(s.Fungus,SuggestedTrial(s.Fungus));
            var v=s.Harvest.For(s);
            if(v.MeasuredBE||HasLocalYield(s)){
                var change=s.Harvest.Edit(s);var baseline=HarvestCatalog.Data.Profiles[s.Fungus.Species].Values;
                change.MeasuredBE=change.CustomYield=false;change.Low=baseline.Low;change.High=baseline.High;
            }
        }
        public static bool HasLocalYield(StudioCase s){
            var v=s.Harvest.For(s);var baseValues=HarvestCatalog.Data.Profiles[s.Fungus.Species].Values;
            return v.MeasuredBE?v.RecordedDry.HasValue:v.CustomYield||v.Low!=baseValues.Low||v.High!=baseValues.High;
        }
        public static HarvestValues Values(StudioCase s){
            string key=HarvestPlan.Key(s);var v=s.Harvest.For(s);
            if(!s.Mushroom||s.ModelRevision!=8)return v;
            var p=Pair(s);if(p==null)return v;
            var copy=v.Copy();var original=HarvestCatalog.Data.Profiles[key].Values;
            if(!v.CustomYield&&!v.MeasuredBE&&v.Low==original.Low&&v.High==original.High){copy.Low=p.BE[0];copy.High=p.BE[1];}
            if(!v.CustomPicks&&v.Picks==original.Picks&&p.Picks.HasValue)copy.Picks=p.Picks.Value;
            if(!v.CustomInterval&&v.Interval==original.Interval&&p.Interval.HasValue)copy.Interval=p.Interval.Value;
            return copy;
        }
        public static double FirstFungus(StudioCase s,out double incubation){
            var values=s.Harvest.For(s);var pair=Pair(s);
            var baseline=HarvestCatalog.Data.Profiles[s.Fungus.Species].Values;
            bool fresh=s.Fungus.Stage=="incubation";
            if(values.CustomFirst||values.FirstDays!=baseline.FirstDays){incubation=.6*values.FirstDays;return values.FirstDays;}
            double first=pair==null||!pair.First.HasValue?baseline.FirstDays:pair.First.Value;
            if(pair!=null&&(pair.Clock=="ready"||pair.Clock=="filled")){
                double maturation=pair.Clock=="filled"?pair.Incubation.Value:0;
                double unknownSpawn=.6*baseline.FirstDays;
                incubation=fresh?unknownSpawn+maturation:0;
                return fresh?first+unknownSpawn:first-maturation;
            }
            incubation=pair!=null&&pair.Incubation.HasValue?pair.Incubation.Value:.6*first;
            return fresh?first:Math.Max(1,first-incubation);
        }
        public static int MinimumCycle(StudioCase s){
            var p=Pair(s);var v=s.Harvest.For(s);var baseline=HarvestCatalog.Data.Profiles[s.Fungus.Species].Values;
            if(p==null||!p.Cycle.HasValue||v.CustomFirst||v.CustomPicks||v.CustomInterval||v.FirstDays!=baseline.FirstDays||v.Picks!=baseline.Picks||v.Interval!=baseline.Interval)return 0;
            double inc,activeFirst=FirstFungus(s,out inc);
            return (int)Math.Ceiling(p.Cycle.Value+activeFirst-p.First.Value);
        }
    }
    public static class BioPhysics {
        internal static readonly double Lambda=PhysicsConstants.LatentHeatKwhPerL,Ra=Catalog.Number("bio.ra"),
            Extinction=Catalog.Number("bio.extinction"),SurfaceFlux=Catalog.Number("bio.surfaceFlux"),FungusEvap=Catalog.Number("bio.fungusEvap"),
            Q10=Catalog.Number("bio.q10"),FruitDry=Catalog.Number("bio.fruitDry"),Assim=Catalog.Number("bio.assim"),DarkResp=Catalog.Number("bio.darkResp"),
            DryHalf=Catalog.Number("bio.dryHalf"),CO2Half=Catalog.Number("bio.co2Half"),DarkRs=Catalog.Number("bio.darkRs"),
            PhotonConversion=Catalog.Number("bio.parConversion"),Kelvin=Catalog.Number("bio.kelvin"),Rv=Catalog.Number("bio.vapourGas");
        public static double Clip(double x,double lo,double hi){return Math.Min(hi,Math.Max(lo,x));}
        public static double Sat(double t){return PhysicsConstants.SaturationKpa(new Celsius(t));}
        public static double Vapor(double t,double rh){return 1000*Sat(t)*Clip(rh,0,100)/100/(Rv*(Kelvin+t));}
        public static double Rh(double t,double vapor){return Clip(100*vapor/Vapor(t,100),0,100);}
        public static double Vpd(double t,double vapor){return Math.Max(0,Sat(t)-vapor*Rv*(Kelvin+t)/1000);}
        // Exact well-mixed volume with a constant air-change rate and internal concentration source per hour.
        public static double Mix(double inside,double outside,double ach,double source,double hours){
            if(ach<1e-8)return inside+source*hours;
            double exchange=1-Math.Exp(-ach*hours);
            return inside+(outside-inside)*exchange+source*exchange/ach;
        }
        // General Penman–Monteith, Pa/K and W/m² in the numerator, output kg/m²/hour.
        public static double Transpiration(double t,double vpd,double netRadiation,double lai,double leafResistance,double ra,double pressure){
            if(lai<=0)return 0;
            double slope=4098*Sat(t)*1000/Math.Pow(t+237.3,2),gamma=.665*pressure;
            double surfaceResistance=leafResistance/Math.Max(.001,.5*lai);
            double numerator=slope*netRadiation+PhysicsConstants.AirDensity*PhysicsConstants.AirCp*vpd*1000/ra;
            return Math.Max(0,numerator/(slope+gamma*(1+surfaceResistance/ra)))/(Lambda*1000);
        }
        public static double DegreeDay(double t,double floor,double cap){return Math.Max(0,Math.Min(t,cap)-floor);}
        public static double BandResponse(double value,double low,double high,double width){
            if(value>=low&&value<=high)return 1;
            double gap=value<low?low-value:value-high;
            return Math.Max(0,1-gap*gap/(width*width));
        }
        internal static double Timer(double hour,double start,double duration,double dt){
            double age=(hour-start+24)%24;
            double first=Math.Min(dt,Math.Max(0,duration-age));
            double next=Math.Min(duration,Math.Max(0,age+dt-24));
            return Math.Min(1,(first+next)/dt);
        }
        internal struct ThermalStep {public double End,Heat,Cool,PeakHeat,PeakCool,Reach,ToReach;}
        internal static ThermalStep HeatStep(double initial,double target,double h,double gain,double capacity,double heating,double cooling,double dt){
            // Integrate the linear heat balance up to thermostat crossing and then hold to capacity.
            double required=h*target-gain,hold=Clip(required,-cooling,heating);
            double delta=target-initial,power=Math.Abs(delta)<1e-9?hold:delta>0?heating:-cooling;
            double response=h<1e-9?dt/capacity:(1-Math.Exp(-h*dt/capacity))/h;
            double end=initial+(gain+power-h*initial)*response,first=dt,reach=-1;
            if(Math.Abs(delta)<1e-9)reach=0;
            else if(delta>0?end>=target:end<=target){
                first=h<1e-9?delta*capacity/(gain+power):-capacity/h*Math.Log(1-h*delta/(gain+power-h*initial));
                first=Clip(first,0,dt);reach=first;
                double tail=h<1e-9?(dt-first)/capacity:(1-Math.Exp(-h*(dt-first)/capacity))/h;
                end=target+(gain+hold-h*target)*tail;
            }
            double rest=dt-first;
            return new ThermalStep{End=end,Reach=reach,ToReach=power*first,Heat=Math.Max(0,power)*first+Math.Max(0,hold)*rest,
                Cool=Math.Max(0,-power)*first+Math.Max(0,-hold)*rest,PeakHeat=Math.Max(0,Math.Max(power,rest>0?hold:0)),PeakCool=Math.Max(0,Math.Max(-power,rest>0?-hold:0))};
        }
    }

    // Chemistry outside the tank stays fixed. The tank is shared by all air zones.
    internal sealed class PlantResponse {
        readonly Plant profile;readonly ThermalProfile traits;readonly string species;
        readonly double solution,airWidth,rhWidth;
        readonly Variable[] mineralBands=new Variable[Model.Minerals.Length];
        readonly int waterCount;
        readonly double fixedSum,fixedMin=1;
        double waterScore,waterMin;
        double dailyDli,fixedLight,lightScore;
        readonly double[] weights={Catalog.Number("constant.weightWater"),Catalog.Number("constant.weightClimate"),Catalog.Number("constant.weightLight")};
        static readonly double[] BasilT=Catalog.Band("bio.basil.tempNodes"),BasilD=Catalog.Band("bio.basil.lightNodes"),BasilMass=Catalog.Band("bio.basil.massResponse"),SageD=Catalog.Band("bio.sage.lightNodes");
        static readonly double SageLow=Catalog.Number("bio.sage.lightRatio");
        public readonly Result Optics;
        public PlantResponse(StudioCase s,ThermalProfile p,bool hasLamp){
            species=s.Plant.Plant;traits=p;profile=Model.Data.plants[species];var input=s.Plant;
            if(!hasLamp&&input.Lamp!="day"){
                input=new Scenario{Plant=input.Plant,Lamp=input.Lamp,System=input.System,LightMode=input.LightMode,Values=new Dictionary<string,double>(input.Values)};
                input.Values["ppfd"]=input.Values["farPPFD"]=input.Values["lux"]=0;
            }
            Optics=Model.Evaluate(input);
            if(Optics.Error!=null)return;
            var water=Optics.Items.Where(x=>x.Group==Model.Groups[0]).ToList();
            waterScore=Optics.Groups[0];waterMin=water.Min(x=>x.Score);
            waterCount=water.Count;
            foreach(var x in water){
                int index=Array.IndexOf(Model.Minerals,x.Key);
                if(index>=0)mineralBands[index]=x;
                else {fixedSum+=x.Score;fixedMin=Math.Min(fixedMin,x.Score);}
            }
            // The limiting chemical response prevents simultaneous salinity and nutrient evidence being counted twice.
            solution=water.Min(x=>{double width=Model.Minerals.Contains(x.Key)?Math.Max(.01,x.Low):
                x.Key=="alk"?Catalog.Number("constant.alkTol"):x.Key=="flow"?Catalog.Number("constant.nftFlowTol"):x.Key=="drain"?Catalog.Number("constant.drainTol"):Model.Number(Model.Field(x.Key)[5]);
                double response=BioPhysics.BandResponse(x.Value,x.Low,x.High,width);
                if(x.Key=="ec"&&p.EcNodes!=null&&x.Value>=p.EcNodes[0]){
                    double fraction=(x.Value-p.EcNodes[0])/(p.EcNodes[1]-p.EcNodes[0]);
                    if(x.Value<=p.EcNodes[1]||p.EcRatio<1)response=Math.Max(0,1-fraction*(1-p.EcRatio));
                }
                return Math.Pow(response,p.Impact[x.Key]);});
            airWidth=Model.Number(Model.Field("air")[5]);rhWidth=Model.Number(Model.Field("humidity")[5]);
            SetDli(Optics.DLI);
        }
        public void UpdateTankFit(NutrientLedger tank,BioDay day){
            if(Optics.Error!=null)return;
            double sum=fixedSum,minimum=fixedMin;
            for(int j=0;j<mineralBands.Length;j++){
                var band=mineralBands[j];if(band==null)continue;
                double value=tank.Concentration(j);
                if(value<band.Low-1e-9)day.NutrientShortfall=true;
                double score=Model.RangeScore(value,band.Low,band.High,band.Low);
                sum+=score;minimum=Math.Min(minimum,score);
            }
            waterMin=minimum;waterScore=(sum/waterCount+minimum)/2;
        }
        public void SetDli(double value){
            double gap=Math.Max(0,profile.dli[0]-value);
            if(!profile.dliMinimum)gap=Math.Max(gap,value-profile.dli[1]);
            lightScore=1-Math.Min(1,gap/Math.Max(.01,profile.dli[0]));
            dailyDli=value;fixedLight=Math.Pow(BioPhysics.Clip(value/Math.Max(.01,profile.dli[0]),0,1),traits.LightShape);
            if(species=="sage"){
                double x=Blend(value,SageD);
                fixedLight=(SageLow+(1-SageLow)*x)*Math.Min(1,value/SageD[0]);
            }
        }
        static double Blend(double value,double[] nodes){return BioPhysics.Clip((value-nodes[0])/(nodes[1]-nodes[0]),0,1);}
        public double Growth(double t,double rh,double co2,bool includeLight=true,bool includeCarbon=true){
            if(Optics.Error!=null)return 0;
            double thermal=BioPhysics.BandResponse(t,profile.air[0],profile.air[1],airWidth),light=fixedLight;
            if(species=="basil"){
                double a=Blend(t,BasilT),b=Blend(dailyDli,BasilD);
                double low=BasilMass[0]*(1-b)+BasilMass[1]*b,high=BasilMass[2]*(1-b)+BasilMass[3]*b;
                light=(low*(1-a)+high*a)*Math.Min(1,dailyDli/BasilD[0]);
                thermal=BioPhysics.BandResponse(t,BasilT[0],BasilT[1],airWidth);
            }
            double humidity=BioPhysics.BandResponse(rh,profile.humidity[0],profile.humidity[1],rhWidth);
            double carbon=!includeCarbon?1:BioPhysics.Clip((co2-50)/(co2+BioPhysics.CO2Half)*675/375,0,1);
            return Math.Min(solution,Math.Min(Math.Pow(humidity,traits.Impact["humidity"]),Math.Pow(carbon,traits.Impact["co2"])))*(includeLight?light:1)*Math.Pow(thermal,traits.Impact["air"]);
        }
        public double Fit(double t,double rh){
            if(Optics.Error!=null)return 0;
            double a=1-Math.Min(1,Math.Max(0,Math.Max(profile.air[0]-t,t-profile.air[1]))/airWidth);
            double b=1-Math.Min(1,Math.Max(0,Math.Max(profile.humidity[0]-rh,rh-profile.humidity[1]))/rhWidth);
            double climate=((a+b)/2+Math.Min(a,b))/2;
            return 100*(weights[0]*waterScore+weights[1]*climate+weights[2]*lightScore)*Math.Sqrt(Math.Min(Math.Min(a,b),Math.Min(waterMin,lightScore)));
        }
    }
}
