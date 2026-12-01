using System;
using System.Collections.Generic;
using System.Linq;

namespace HidroLab {
    public sealed class BioDay {
        public DateTime Date;
        public string Stage;
        public bool Operating;
        public double MeanT,Rh,Co2,Vpd,Gdd,Progress,Lai,LeafResistance,DryKg,WaterKg,Moisture,Response,Fit,AirHours,
            Transpired,Evaporated,Misted,Drained,Condensed,DehumKwh,SubRespired,SubEvaporated,Harvested,Rewatered,AbsorbedMol,LightDryKg,ThermalUnits;public bool NewBatch;
        public ElectricityUse Use;
        public EnergyResult Trace;
    }
    internal sealed class BioCrop {
        readonly StudioCase s;
        readonly HarvestValues values;
        readonly HarvestProfile baseline;
        public readonly SubstrateProfile Pair;
        public readonly double BaseTemperature;
        readonly List<Band> incubation,fruiting;
        readonly double initialWater,incubationDays,firstUnits,gapUnits;
        readonly double[] shares;
        readonly double[] leafArea=Catalog.Band("bio.lettuce.areaBounds"),gs=Catalog.Band("bio.lettuce.gs");
        public readonly ThermalProfile Plant;
        public readonly PlantResponse Response;
        public readonly MushroomProfile Fungus;
        public readonly HarvestResult Harvest;
        public readonly double Area;
        public double Water,Dry,Lai,Rs,Progress,Threshold;
        public string Stage;
        public bool Active,Incubating,NewBatch;
        int pick,batch,restDays;
        bool completed,perennialEnded;
        double responseSum,photonDry;
        int exposureDays;
        public double Moisture {get{return Water+Dry>0?Water/(Water+Dry):0;}}
        public BioCrop(StudioCase scenario,LayoutResult layout){
            s=scenario;string key=HarvestPlan.Key(s);baseline=HarvestCatalog.Data.Profiles[key];values=BioCatalog.Values(s);
            if(!s.Mushroom){Plant=BioCatalog.Data.Plants[key];Response=new PlantResponse(s,Plant,layout.Levels>0&&s.Devices.Any(d=>d.Role=="lamp"&&d.Count>0&&d.Watts>0));}
            Harvest=HidroLab.Harvest.Capacity(s,layout,!s.Mushroom&&Response.Optics.Error!=null);
            long full=values.Density>0?Math.Min(layout.Sites,(long)Math.Floor(layout.Surface*values.Density+1e-8)):layout.Sites;
            Area=full<=0?0:layout.Surface*Harvest.Planted/full;
            Pair=s.Mushroom?BioCatalog.Pair(s):null;
            var allocation=Pair!=null&&Pair.Shares!=null?Pair.Shares:baseline.Shares;
            shares=allocation!=null&&allocation.Length==values.Picks?allocation:Enumerable.Repeat(1.0/values.Picks,values.Picks).ToArray();
            if(s.Mushroom){
                Fungus=Mycology.Profiles[key];incubation=Fungus.Incubation;fruiting=Fungus.Fruiting;
                double m=s.Fungus.Values["subMoisture"]/100;
                // A pure-water block has zero solids and cannot be allocated dry kg.
                if(m>=1){Harvest.Planted=0;Harvest.DryKg=Harvest.BatchLow=Harvest.BatchHigh=0;}
                initialWater=m>=1?0:Harvest.DryKg*m/(1-m);
                firstUnits=BioCatalog.FirstFungus(s,out incubationDays);
                gapUnits=values.Interval;
            }else{
                var tuning=s.ThermalSettings();BaseTemperature=tuning.Base;
                firstUnits=s.ThermalOverrides.ContainsKey(key)?tuning.First:Plant.First*values.FirstDays/baseline.Values.FirstDays;
                gapUnits=Math.Max(1,values.Interval*BioPhysics.DegreeDay(Plant.Reference,BaseTemperature,Plant.Cap));
            }
        }
        public void Begin(){
            if(completed){completed=false;restDays=s.Harvest.Turnaround;if(baseline.Perennial)perennialEnded=true;batch= -Math.Abs(batch);}
            NewBatch=false;Active=Harvest.Planted>0&&!perennialEnded&&restDays==0;
            if(!Active){if(restDays>0)restDays--;Stage=perennialEnded?"Üretim tamamlandı":"Boş dönem";Lai=0;return;}
            NewBatch=batch<=0;
            if(batch<=0){batch=1-batch;pick=0;Progress=0;Dry=Harvest.DryKg;Water=initialWater;responseSum=0;exposureDays=0;}
            Threshold=pick==0?firstUnits:gapUnits;
            double fraction=BioPhysics.Clip(Progress/Threshold,0,1);
            if(s.Mushroom){
                Incubating=s.Fungus.Stage=="incubation"&&pick==0&&Progress<incubationDays;
                Stage=Incubating?"Misel gelişimi":pick==0?"İlk flaş":"Flaş "+(pick+1);
                return;
            }
            int stage=pick>0||fraction>=Plant.Stage[1]?2:fraction<Plant.Stage[0]?0:1;
            Stage=stage==0?"Yerleşme":stage==1?"Vejetatif gelişim":"Hasat olgunluğu";
            Lai=(Plant.LateLai>0&&pick>values.Picks/2?Plant.LateLai:Plant.Lai[stage])*s.Bio["laiScale"];Rs=Plant.Rs[stage]*s.Bio["rsScale"];
            if(s.Plant.Plant=="lettuce"){
                double grown=stage==0?.18:stage==1?.62:1;
                // LAI per occupied growing area and resistance from measured molar conductance at 25 °C.
                double occupiedDensity=Harvest.Planted/Math.Max(.001,Area);
                Lai=(leafArea[0]+leafArea[1])*.5*occupiedDensity*grown*s.Bio["laiScale"];
                double conductance=gs[0]+(gs[1]-gs[0])*(stage==0?.22:stage==1?.5:.65);
                Rs=1/(conductance*.02447)*s.Bio["rsScale"];
            }
        }
        public double RespFactor(double temp){
            if(!Active||Dry<=0)return 0;
            return BioPhysics.Clip(Math.Pow(BioPhysics.Q10,(temp-20)/10),.1,4)*Math.Min(1,Moisture/BioPhysics.DryHalf);
        }
        public double FungusFit(double t,double rh,double co2,bool growth){
            var bands=Incubating?incubation:fruiting;double sum=0,limiting=1;
            foreach(var b in bands){
                double x=b.Key=="air"?t:b.Key=="co2"?co2:b.Key=="humidity"?rh:s.Fungus.Effective(b.Key);
                double low=b.Ceiling?0:b.Low;
                double width=b.Key=="air"?10:b.Key=="humidity"?30:Math.Max(1,b.High);
                limiting=Math.Min(limiting,BioPhysics.BandResponse(x,low,b.High,width));
                if(b.Meets(x))sum++;
            }
            return growth?limiting:100*sum/Math.Max(1,bands.Count);
        }
        public bool AirMeets(double t){
            if(!s.Mushroom){var p=Model.Data.plants[s.Plant.Plant].air;return t>=p[0]&&t<=p[1];}
            var b=(Incubating?incubation:fruiting).FirstOrDefault(x=>x.Key=="air");return b==null||b.Meets(t);
        }
        public void End(BioDay day){
            day.NewBatch=NewBatch;day.Stage=Stage;day.Lai=Lai;day.LeafResistance=Rs;
            if(!Active)day.Response=0;
            if(Active){
                double development=day.Gdd;
                if(s.Mushroom){
                    var b=(Incubating?incubation:fruiting).First(x=>x.Key=="air");
                    development=BioPhysics.BandResponse(day.MeanT,b.Low,b.High,12)*Math.Min(1,Moisture/BioPhysics.DryHalf);
                }
                Progress+=development;responseSum+=day.Response;photonDry+=day.LightDryKg;exposureDays++;
                if(Progress+1e-8>=Threshold||(!s.Mushroom&&baseline.Perennial&&values.Established&&pick==0)){
                    double response=responseSum/exposureDays,share=shares[pick],low=Harvest.GrossBatchLow*share*response,high=Harvest.GrossBatchHigh*share*response;
                    if(!s.Mushroom&&s.LightYield){
                        low=high=photonDry*s.LightParameters()["edible"]/s.LightParameters()["dryFraction"];
                    }
                    if(s.Mushroom){
                        double available=Math.Min(Dry/BioPhysics.FruitDry,Water/(1-BioPhysics.FruitDry));
                        low=Math.Min(low,available);high=Math.Min(high,available);
                        // Physical stock is tracked at the midpoint; both endpoints respect available dry matter and water.
                        day.Harvested=(low+high)/2;Dry-=day.Harvested*BioPhysics.FruitDry;Water-=day.Harvested*(1-BioPhysics.FruitDry);
                    }
                    pick++;bool last=pick==values.Picks;
                    if(high>0||Harvest.SuitabilityMissing){
                        double market=1-s.Harvest.Loss/100;low*=market;high*=market;
                        var ev=new HarvestEvent{Date=day.Date,Batch=batch,Pick=pick,Low=Harvest.SuitabilityMissing?double.NaN:low,High=Harvest.SuitabilityMissing?double.NaN:high};
                        int mi=(day.Date.Year-Harvest.Start.Year)*12+day.Date.Month-Harvest.Start.Month;
                        if(mi>=0&&mi<Harvest.Months.Count){
                            Harvest.Year.Add(ev,last);Harvest.Months[mi].Year.Add(ev,last);
                            if(day.Date<=Harvest.SeasonEnd){Harvest.Season.Add(ev,last);Harvest.Months[mi].Season.Add(ev,last);}
                        }
                    }
                    if(s.Mushroom&&!last){double refill=Dry*s.Bio["rewater"];day.Rewatered+=refill;Water+=refill;}
                    completed=last;photonDry=0;responseSum=0;exposureDays=0;day.Progress=Progress;Progress=0;
                }else day.Progress=Progress;
            }
            day.DryKg=Active?Math.Max(0,Dry):0;day.WaterKg=Active?Math.Max(0,Water):0;day.Moisture=Active?Moisture*100:0;
        }
    }
}
