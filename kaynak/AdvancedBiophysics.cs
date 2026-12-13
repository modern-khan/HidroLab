using System;
using System.Linq;

namespace HidroLab {
    // Equal-volume nodes: conservative exact relaxation to the common mean.
    public static class ZoneExchange {
        public static void Relax(double[] values,double rate,double hours){
            if(values.Length<2||rate<=0||hours<=0)return;
            double mean=values.Average(),remaining=Math.Exp(-rate*hours);
            for(int i=0;i<values.Length;i++)values[i]=mean+(values[i]-mean)*remaining;
        }
    }
    // Reduced-order C3-like response, not a calibrated Farquhar parameterization.
    public static class CarbonKinetics {
        public const double KgPerMol=.030; // CH2O equivalent, not fresh product
        static double Gross(double light,double co2,double temp,double vpd,double amax,double vpdHalf,double optimum){
            double alpha=.05,theta=.7,capacity=amax*Math.Exp(-Math.Pow((temp-optimum)/12,2));
            double incident=alpha*Math.Max(0,light),sum=incident+capacity;
            double discriminant=Math.Max(0,sum*sum-4*theta*incident*capacity);
            double gross=sum==0?0:2*incident*capacity/(sum+Math.Sqrt(discriminant));
            return gross*Math.Max(0,co2-50)/(Math.Max(0,co2)+250)/(1+Math.Max(0,vpd)/vpdHalf);
        }
        public static double Net(double light,double co2,double temp,double vpd,double amax,double vpdHalf,double optimum){
            return Gross(light,co2,temp,vpd,amax,vpdHalf,optimum)-.6*Math.Pow(2,BioPhysics.Clip((temp-20)/10,-3,3));
        }
        public static double Relative(double light,double co2,double temp,double vpd,double amax,double vpdHalf,double optimum){
            double reference=Gross(light,800,optimum,0,amax,vpdHalf,optimum);
            return reference<=0?0:BioPhysics.Clip(Gross(light,co2,temp,vpd,amax,vpdHalf,optimum)/reference,0,1);
        }
    }
    // Tracked elemental mass in a well-mixed constant-volume hydroponic reservoir.
    public sealed class NutrientLedger {
        readonly double volume,purge,dose;readonly double[] target,mass;
        // g element / kg dry biomass; generic planning coefficients, not species measurements.
        readonly double[] uptake;
        bool filled;
        public NutrientLedger(StudioCase s){
            volume=s.Bio["reservoirLitres"];purge=s.Bio["nutrientPurge"];dose=s.Bio["nutrientDoseRate"];
            target=Model.Minerals.Select(k=>Math.Max(0,Model.Nutrient(s.Plant,k))*volume/1000).ToArray();
            mass=new double[target.Length];uptake=Model.Minerals.Select(k=>s.Bio["nutrientUptake"+k]).ToArray();
        }
        internal double Concentration(int index){return mass[index]*1000/volume;}
        public double Stress {
            get{
                double limit=1;
                for(int j=0;j<mass.Length;j++)limit=Math.Min(limit,target[j]<=0?0:BioPhysics.Clip(mass[j]/target[j],0,1));
                return limit;
            }
        }
        public void BeginDay(BioDay day){
            day.NutrientAddedByElementG=new double[mass.Length];day.NutrientUptakeByElementG=new double[mass.Length];day.NutrientDischargedByElementG=new double[mass.Length];
            if(filled)return;filled=true;Array.Copy(target,mass,target.Length);
            Array.Copy(mass,day.NutrientAddedByElementG,mass.Length);
            day.ReservoirWaterL+=volume;day.NutrientAddedG+=mass.Sum();
        }
        public double Advance(BioDay day,double lostLitres,double dryKg,double hours){
            double fraction=1-Math.Exp(-purge*hours/24);
            day.ReservoirPurgeL+=volume*fraction;day.ReservoirWaterL+=Math.Max(0,lostLitres)+volume*fraction;
            double attainable=Math.Max(0,dryKg);
            for(int i=0;i<mass.Length;i++)attainable=Math.Min(attainable,mass[i]/uptake[i]);
            double refill=1-Math.Exp(-dose*hours/24);
            for(int i=0;i<mass.Length;i++){
                double used=Math.Min(mass[i],attainable*uptake[i]);mass[i]-=used;day.NutrientUptakeG+=used;day.NutrientUptakeByElementG[i]+=used;
                double removed=mass[i]*fraction;mass[i]-=removed;day.NutrientDischargedG+=removed;day.NutrientDischargedByElementG[i]+=removed;
                double added=Math.Max(0,target[i]-mass[i])*refill;mass[i]+=added;day.NutrientAddedG+=added;day.NutrientAddedByElementG[i]+=added;
            }
            return dryKg<=0?1:BioPhysics.Clip(attainable/dryKg,0,1);
        }
        public void EndDay(BioDay day){day.NutrientMgL=mass.Select(m=>m*1000/volume).ToArray();day.NutrientMassG=mass.Sum();day.NutrientMassByElementG=(double[])mass.Clone();day.ReservoirVolumeL=volume;}
    }
}
