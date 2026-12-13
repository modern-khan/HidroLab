using System;
using System.Collections.Generic;
using System.Linq;

namespace HidroLab {
    public sealed class BioClimate {
        const int Steps=96;
        const double Dt=24.0/Steps;
        sealed class Slot {public double Solar,SunFraction,Outside,Phase,Vent,Power,EquipmentHeat,LampOn,MistUnits,MistPower,MistHeat;public double[] MistKw;}
        readonly Dictionary<string,double> light;
        readonly Slot[][] timetable=new Slot[12][];
        readonly StudioCase s;readonly LayoutResult layout;readonly BioCrop crop;readonly CityClimate city;
        readonly List<LoadLine> loads;
        readonly double volume,capacity,cover,ground,groundT,target,heatCap,coolCap,copH,copC,targetRh,exteriorRh,exteriorCo2,
            mistRate,dryRate,dryKwh,pressure,ppmToG,openSurface,shift;
        double temperature,vapor,co2;
        readonly int zones;readonly double[] zoneT,zoneV,zoneC;
        readonly double exchange,solarBias;readonly bool dynamicCarbon;
        readonly NutrientLedger nutrients;
        public HarvestResult Harvest {get{return crop.Harvest;}}
        public BioClimate(StudioCase scenario,LayoutResult a):this(scenario,a,scenario.House["start"]){}
        public BioClimate(StudioCase scenario,LayoutResult a,double initialTemperature){
            s=scenario;light=s.LightParameters();layout=a;city=ClimateCatalog.For(s.City);crop=new BioCrop(s,a);loads=Energy.Equipment(s,a);
            var h=s.House;volume=a.Volume;capacity=(PhysicsConstants.AirDensity*PhysicsConstants.AirCp*volume+PhysicsConstants.WaterCp*h["mass"])/3600000;
            cover=h["u"]*a.Envelope/1000;ground=h["groundU"]*a.Area/1000;groundT=h["groundT"];target=s.Target();
            heatCap=h["heat"];coolCap=h["cool"];copH=h["heatCOP"];copC=h["coolCOP"];shift=h["shift"];
            targetRh=s.Mushroom?s.Fungus.Values["humidity"]:s.Plant.Values["humidity"];
            exteriorRh=s.Bio["outRh"];exteriorCo2=s.Bio["outCo2"];mistRate=s.Bio["mistRate"];dryRate=s.Bio["dryRate"];dryKwh=s.Bio["dryKwh"];openSurface=s.Bio["openWater"];
            pressure=Catalog.Number("bio.referencePressure")*Math.Pow(1-.0000225577*(s.City=="ankara"?952.5:s.City=="konya"?1030.5:s.City=="izmir"?125.6:50),5.25588);
            ppmToG=pressure*44.01/(8.31446*(BioPhysics.Kelvin+20))/1000;
            temperature=initialTemperature;vapor=BioPhysics.Vapor(temperature,targetRh);co2=s.Mushroom?s.Fungus.Values["co2"]:exteriorCo2;
            zones=Math.Max(1,Math.Min((int)s.Bio["zones"],Math.Max(1,a.Tiers)));
            zoneT=Enumerable.Repeat(temperature,zones).ToArray();zoneV=Enumerable.Repeat(vapor,zones).ToArray();zoneC=Enumerable.Repeat(co2,zones).ToArray();
            exchange=s.Bio["zoneExchange"];solarBias=s.Bio["zoneSolarBias"];dynamicCarbon=!s.Mushroom&&s.Bio["dynamicCarbon"]==1;
            if(!s.Mushroom&&s.Bio["reservoirEnabled"]==1)nutrients=new NutrientLedger(s);
            for(int m=0;m<12;m++)timetable[m]=BuildMonth(m);
        }
        Slot[] BuildMonth(int m){
            var day=new Slot[Steps];double sunlight=city.Daylight(m),sunrise=city.SolarNoon(m)-sunlight/2;
            for(int i=0;i<Steps;i++){
                double hour=i*Dt,tm=hour+Dt/2;
                double p=BioPhysics.Clip((hour-sunrise)/sunlight,0,1),q=BioPhysics.Clip((hour+Dt-sunrise)/sunlight,0,1);
                double share=(Math.Cos(Math.PI*p)-Math.Cos(Math.PI*q))/2;
                var slot=new Slot{Outside=city.Outside(m,tm),Phase=Math.Cos((tm-Ankara.OutdoorPeakHour)*Math.PI/12),SunFraction=share,
                    Solar=city.Radiation[m]/3.6*share*layout.Area*s.House["solar"]/100/Dt,Vent=volume*s.House["ach"]};
                double lampKw=0,onLamp=0;
                for(int n=0;n<loads.Count;n++){var load=loads[n];
                    if(load.Units==0)continue;
                    var dev=load.Device;double on=BioPhysics.Timer(hour,dev.Start,load.Hours,Dt),kw=on*load.Kw,heat=kw*dev.HeatPercent/100;
                    if(dev.Role=="mist"||dev.Role=="humidify"){
                        if(load.Kw>0)slot.MistUnits+=on*load.Units;slot.MistPower+=kw;slot.MistHeat+=heat;
                        if(kw>0){if(slot.MistKw==null)slot.MistKw=new double[loads.Count];slot.MistKw[n]=kw;}continue;
                    }
                    slot.Power+=kw;slot.EquipmentHeat+=heat;
                    if(dev.Role=="vent")slot.Vent+=on*load.Units*s.House["ventFlow"];
                    if(dev.Role=="lamp"){lampKw+=load.Kw;onLamp+=kw;}
                }
                if(s.Mushroom&&s.Bio["measuredFae"]==1)slot.Vent=volume*s.Fungus.Values["fae"];
                slot.LampOn=lampKw>0?onLamp/lampKw:0;day[i]=slot;
            }
            return day;
        }
        public BioDay Advance(DateTime date,ObservedWeather weather,bool trace){
            crop.Begin();var day=new BioDay{Date=date,Operating=true,ZoneTemperature=new double[zones],ZoneHumidity=new double[zones],ZoneCo2=new double[zones]};
            if(nutrients!=null)nutrients.BeginDay(day);
            if(s.Mushroom&&crop.Active){day.Rewatered=crop.Dry*s.Bio["blockWater"];crop.Water+=day.Rewatered;}
            var en=trace?new EnergyResult{Humidity=new double[97],Carbon=new double[97],Meter=new double[97]}:null;day.Trace=en;
            double heatElectric=0,coolElectric=0,devices=0,respired=0,metabolicHeat=0;var mistKwh=trace?new double[loads.Count]:null;
            if(trace){en.Indoor[0]=temperature;en.Humidity[0]=BioPhysics.Rh(temperature,vapor);en.Carbon[0]=co2;
                en.Outdoor[0]=(weather==null?city.Outside(date.Month-1,0):weather.Outside(Math.Cos(-Ankara.OutdoorPeakHour*Math.PI/12)))+shift;
                en.MinIndoor=en.MaxIndoor=temperature;en.StoredDifference=capacity*(target-temperature);if(Math.Abs(temperature-target)<1e-8)en.ReachHour=0;}
            var slots=timetable[date.Month-1];double interception=crop.Active&&!s.Mushroom?1-Math.Exp(-BioPhysics.Extinction*crop.Lai):0;
            double lampPpfd=s.Mushroom?0:crop.Response.Optics.PPFD,solarDli=s.Mushroom?0:s.Plant.Lamp=="day"?crop.Response.Optics.DLI:s.Plant.Values["solar"];
            double monthly=city.Radiation[date.Month-1]/3.6;
            double ratio=weather!=null&&weather.SolarKwh.HasValue&&monthly>0?weather.SolarKwh.Value/monthly:1;
            if(!s.Mushroom)crop.Response.SetDli(Math.Max(0,crop.Response.Optics.DLI+solarDli*(ratio-1)));
            solarDli*=ratio;
            double efficiency=light["early"]+(light["late"]-light["early"])*(crop.Stage=="Yerleşme"?0:crop.Stage=="Vejetatif gelişim"?.5:1);
            for(int i=0;i<Steps;i++){
                var x=slots[i];double prior=temperature;double stepHeat=0,stepCool=0,stepPeakH=0,stepPeakC=0,stepRequiredH=0,stepRequiredC=0,stepTransp=0,stepEvap=0,stepDry=0,stepReach=-1,stepToReach=0;
                if(zones>1){ZoneExchange.Relax(zoneT,exchange,Dt);ZoneExchange.Relax(zoneV,exchange,Dt);ZoneExchange.Relax(zoneC,exchange,Dt);}
                double nutrientStress=nutrients==null?1:nutrients.Stress,initialDry=crop.Dry,initialWater=crop.Water;
                if(nutrients!=null)crop.Response.UpdateTankFit(nutrients,day);
                double responseBefore=day.Response;
                for(int z=0;z<zones;z++){
                double before=zoneT[z],vaporLocal=zoneV[z],co2Local=zoneC[z];
                double vZone=volume/zones,cZone=capacity/zones,area=crop.Area/zones;
                double sunWeight=zones==1?1:1+solarBias*(2.0*z/(zones-1)-1);
                double solarWeight=sunWeight/zones;
                double outside=(weather==null?x.Outside:weather.Outside(x.Phase))+shift;
                double outsideVapor=weather==null?BioPhysics.Vapor(outside,exteriorRh):
                    Math.Min(BioPhysics.Vapor(outside,100),BioPhysics.Sat(weather.Dew)*1000/(BioPhysics.Rv*(BioPhysics.Kelvin+outside)));
                double ach=x.Vent/volume,vpd=BioPhysics.Vpd(before,vaporLocal);
                double leafFlux=lampPpfd*x.LampOn+solarDli*sunWeight*1000000*x.SunFraction/(Dt*3600);
                if(!s.Mushroom&&s.Plant.Lamp=="day")leafFlux=solarDli*sunWeight*1000000*x.SunFraction/(Dt*3600);
                double transp=0,evap=openSurface/zones*BioPhysics.SurfaceFlux*vpd,sourceCo2=0,metabolic=0,netAssim=0;
                if(crop.Active&&!s.Mushroom){
                    double radiation=leafFlux/BioPhysics.PhotonConversion*interception;
                    double stomata=crop.Rs*(1+(BioPhysics.DarkRs-1)/(1+leafFlux/40));
                    if(dynamicCarbon)stomata*=1+vpd/s.Bio["photoVpdHalf"];
                    transp=BioPhysics.Transpiration(before,vpd,radiation,crop.Lai,stomata,BioPhysics.Ra,pressure)*area;
                    double assimilation=dynamicCarbon?CarbonKinetics.Net(leafFlux,co2Local,before,vpd,s.Bio["photoAmax"],s.Bio["photoVpdHalf"],crop.Plant.Reference):
                        BioPhysics.Assim*leafFlux/(leafFlux+180)*Math.Max(0,co2Local-50)/(co2Local+BioPhysics.CO2Half)-BioPhysics.DarkResp;
                    sourceCo2=-assimilation*area*interception*44.01*3600/1000000;
                    sourceCo2=Math.Max(-Math.Max(0,co2Local-40)*ppmToG*vZone/Dt,sourceCo2);
                    netAssim=-sourceCo2*Dt/44.01; // mol net carbon fixation in this zone
                }else if(crop.Active){
                    double factor=crop.RespFactor(before)*s.RespirationScale,dry=Math.Min(crop.Dry,initialDry/zones);
                    double coefficient=crop.Incubating?crop.Fungus.Co2IncubationGKgH:crop.Fungus.Co2FruitingGKgH;
                    sourceCo2=Math.Min(dry*factor*coefficient,dry*1000*44/30/Dt);
                    double wetMass=dry+initialWater/zones;
                    if(crop.Incubating&&crop.Pair!=null&&crop.Pair.IncCO2Wet.HasValue)
                        sourceCo2=Math.Min(wetMass*crop.Pair.IncCO2Wet.Value*factor/Math.Pow(BioPhysics.Q10,.1),dry*1000*44/30/Dt);
                    double oxidized=sourceCo2*Dt/1000*30/44;
                    crop.Dry-=oxidized;crop.Water+=sourceCo2*Dt/1000*18/44;day.SubRespired+=oxidized;
                    metabolic=dry*factor*(crop.Incubating?crop.Fungus.RespIncubationWKg:crop.Fungus.RespFruitingWKg)/1000;
                    if(crop.Incubating&&crop.Pair!=null&&crop.Pair.IncHeatWet.HasValue)
                        metabolic=wetMass*crop.Pair.IncHeatWet.Value*factor/Math.Pow(BioPhysics.Q10,.1)/1000;
                    double subEvap=Math.Min(Math.Min(crop.Water,initialWater/zones)/Dt,dry*BioPhysics.FungusEvap*vpd*Math.Min(1,crop.Moisture/BioPhysics.DryHalf));
                    crop.Water-=subEvap*Dt;day.SubEvaporated+=subEvap*Dt;evap+=subEvap;
                    respired+=sourceCo2*Dt;metabolicHeat+=metabolic*Dt;
                }
                double nextV=BioPhysics.Mix(vaporLocal,outsideVapor,ach,(transp+evap)/vZone,Dt);
                double retention=ach<1e-8?Dt:(1-Math.Exp(-ach*Dt))/ach;
                double desired=BioPhysics.Vapor(before,targetRh);
                double mist=Math.Min(x.MistUnits*mistRate/zones,Math.Max(0,(desired-nextV)*vZone/retention));
                double remove=Math.Min(dryRate/zones,Math.Max(0,(nextV-desired)*vZone/retention));
                nextV=Math.Max(0,nextV+(mist-remove)*retention/vZone);
                double duty=x.MistUnits*mistRate>0?mist*zones/(x.MistUnits*mistRate):0;
                double appliance=(x.Power+x.MistPower*duty)/zones+remove*dryKwh;
                double exterior=(cover+PhysicsConstants.AirDensity*PhysicsConstants.AirCp*x.Vent/3600000)/zones;
                double groundZone=z==0?ground:0,h=exterior+groundZone;
                double gain=exterior*outside+groundZone*groundT+x.Solar*ratio*solarWeight+(x.EquipmentHeat+x.MistHeat*duty)/zones+metabolic
                    -(transp+evap+mist-remove)*BioPhysics.Lambda+remove*dryKwh;
                var thermal=BioPhysics.HeatStep(before,target,h,gain,cZone,heatCap/zones,coolCap/zones,Dt);
                // Condensate releases its latent heat indoors. Solve saturation and the thermostat together.
                double condensed=0,excess=(nextV-BioPhysics.Vapor(thermal.End,100))*vZone;
                if(excess>1e-9){
                    double lo=0,hi=excess;
                    for(int k=0;k<15;k++){
                        double mid=(lo+hi)/2;
                        var trial=BioPhysics.HeatStep(before,target,h,gain+mid*BioPhysics.Lambda/Dt,cZone,heatCap/zones,coolCap/zones,Dt);
                        if(nextV-mid/vZone>BioPhysics.Vapor(trial.End,100))lo=mid;else hi=mid;
                    }
                    condensed=hi;nextV-=condensed/vZone;gain+=condensed*BioPhysics.Lambda/Dt;
                    thermal=BioPhysics.HeatStep(before,target,h,gain,cZone,heatCap/zones,coolCap/zones,Dt);
                }
                double injection=0;
                if(dynamicCarbon&&crop.Active&&leafFlux>0){
                    double baseCo2=BioPhysics.Mix(co2Local,exteriorCo2,ach,sourceCo2/(ppmToG*vZone),Dt);
                    injection=Math.Min(s.Bio["co2Injection"]/zones,Math.Max(0,(s.Bio["co2Target"]-baseCo2)*ppmToG*vZone/retention));
                }
                co2Local=Math.Max(0,BioPhysics.Mix(co2Local,exteriorCo2,ach,(sourceCo2+injection)/(ppmToG*vZone),Dt));
                day.Co2InjectedG+=injection*Dt;day.NetCarbonMol+=netAssim;
                zoneT[z]=thermal.End;zoneV[z]=nextV;zoneC[z]=co2Local;
                double t=(before+thermal.End)/2,rh=BioPhysics.Rh(thermal.End,nextV),scale=1.0/(Steps*zones);
                day.ZoneTemperature[z]+=t/Steps;day.ZoneHumidity[z]+=rh/Steps;day.ZoneCo2[z]+=co2Local/Steps;
                day.MeanT+=t*scale;day.Rh+=rh*scale;day.Co2+=co2Local*scale;day.Vpd+=BioPhysics.Vpd(thermal.End,nextV)*scale;
                if(!s.Mushroom){double units=BioPhysics.DegreeDay(t,crop.BaseTemperature,crop.Plant.Cap)*scale;day.ThermalUnits+=units;if(crop.Active)day.Gdd+=units;
                    double factor=!dynamicCarbon?1:netAssim<=0?0:CarbonKinetics.Relative(leafFlux,co2Local,before,vpd,s.Bio["photoAmax"],s.Bio["photoVpdHalf"],crop.Plant.Reference);
                    day.Response+=crop.Response.Growth(t,rh,co2Local,true,!dynamicCarbon)*factor*nutrientStress*scale;
                    if(crop.Active&&(s.LightYield||dynamicCarbon||nutrients!=null)){
                        double mol=leafFlux*interception*area*Dt*.0036;
                        double dry=dynamicCarbon?netAssim*CarbonKinetics.KgPerMol:mol*efficiency/1000;
                        // Limit new biomass, never discount night respiration or return it to the tank.
                        if(dry>0)dry*=nutrientStress*crop.Response.Growth(t,rh,co2Local,false,!dynamicCarbon);
                        stepDry+=Math.Max(0,dry);
                        if(s.LightYield||dynamicCarbon){day.AbsorbedMol+=mol;day.LightDryKg+=dry;}
                    }
                    day.Fit+=crop.Response.Fit(t,rh)*scale;}
                else{
                    if(crop.Active)day.FungusDays+=crop.FungusDevelopment(t)*scale;
                    day.Response+=crop.FungusFit(t,rh,co2Local,true)*Math.Min(1,crop.Moisture/BioPhysics.DryHalf)*scale;
                    day.Fit+=crop.FungusFit(t,rh,co2Local,false)*scale;
                }
                if(crop.AirMeets(t))day.AirHours+=Dt/zones;
                day.Transpired+=transp*Dt;day.Evaporated+=evap*Dt;day.Misted+=mist*Dt;day.Drained+=remove*Dt;day.Condensed+=condensed;
                day.DehumKwh+=remove*dryKwh*Dt;
                heatElectric+=thermal.Heat/copH;coolElectric+=thermal.Cool/copC;devices+=appliance*Dt;
                stepTransp+=transp*Dt;stepEvap+=evap*Dt;
                stepHeat+=thermal.Heat;stepCool+=thermal.Cool;stepPeakH+=thermal.PeakHeat;stepPeakC+=thermal.PeakCool;double required=h*target-gain;stepRequiredH+=Math.Max(0,required);stepRequiredC+=Math.Max(0,-required);
                stepToReach+=Math.Max(0,thermal.ToReach)/copH+Math.Max(0,-thermal.ToReach)/copC;
                if(thermal.Reach>=0)stepReach=Math.Max(stepReach,thermal.Reach);
                if(trace&&x.MistKw!=null)for(int n=0;n<loads.Count;n++)mistKwh[n]+=x.MistKw[n]*duty*Dt/zones;
                }
                temperature=zones==1?zoneT[0]:zoneT.Average();vapor=zones==1?zoneV[0]:zoneV.Average();co2=zones==1?zoneC[0]:zoneC.Average();
                if(nutrients!=null){
                    double fraction=nutrients.Advance(day,stepTransp+stepEvap,stepDry,Dt);
                    day.Response=responseBefore+(day.Response-responseBefore)*fraction;
                    if(s.LightYield||dynamicCarbon)day.LightDryKg-=stepDry*(1-fraction);
                }
                if(!trace)continue;
                en.Indoor[i+1]=temperature;en.Outdoor[i+1]=(weather==null?city.Outside(date.Month-1,(i+1)*Dt):weather.Outside(Math.Cos(((i+1)*Dt-Ankara.OutdoorPeakHour)*Math.PI/12)))+shift;
                en.Humidity[i+1]=BioPhysics.Rh(temperature,vapor);en.Carbon[i+1]=co2;
                en.MinIndoor=Math.Min(en.MinIndoor,temperature);en.MaxIndoor=Math.Max(en.MaxIndoor,temperature);en.FullDaySolar+=x.Solar*ratio*Dt;en.Meter[i+1]=heatElectric+coolElectric+devices;
                if(en.ReachHour<0){en.ToReach+=stepToReach;if(stepReach>=0&&(zones==1||Math.Abs(temperature-target)<.5))en.ReachHour=i*Dt+stepReach;}
                en.Heat+=stepHeat;en.Cool+=stepCool;en.PeakHeat=Math.Max(en.PeakHeat,stepPeakH);en.PeakCool=Math.Max(en.PeakCool,stepPeakC);
                en.HoldHeat+=stepRequiredH*Dt;en.HoldCool+=stepRequiredC*Dt;
                en.PeakRequiredHeat=Math.Max(en.PeakRequiredHeat,stepRequiredH);en.PeakRequiredCool=Math.Max(en.PeakRequiredCool,stepRequiredC);
                if(Math.Abs((prior+temperature)/2-target)>.5)en.HoursOff+=Dt;
            }
            day.Use=new ElectricityUse(new KilowattHour(heatElectric),new KilowattHour(coolElectric),new KilowattHour(devices));
            crop.End(day);
            if(nutrients!=null)nutrients.EndDay(day);
            if(trace){
                en.BioSample=day;
                en.FinalTemperature=new Celsius(temperature);en.End=temperature;en.HeatElectric=heatElectric;en.CoolElectric=coolElectric;en.DeviceElectric=devices;
                en.TranspirationLitersPerDay=day.Transpired;en.LatentCool=(day.Transpired+day.Evaporated+day.Misted)*BioPhysics.Lambda;en.IndoorVpdKpa=day.Vpd;
                en.MetabolicHeat=metabolicHeat;en.MetabolicCo2GramsPerHour=respired/24;en.Monthly=day.Use.Total.Value;
                for(int n=0;n<loads.Count;n++){var l=loads[n];double kwh=l.Device.Role=="mist"||l.Device.Role=="humidify"?mistKwh[n]:l.Kwh;
                    en.Loads.Add(new LoadLine{Device=l.Device,Units=l.Units,UnitWatts=l.UnitWatts,Kw=l.Kw,Kwh=kwh,Hours=l.Kw>0?kwh/l.Kw:l.Hours});}
                if(dryRate>0)en.Loads.Add(new LoadLine{Device=new Device("other","Nem alıcı",1,dryRate*dryKwh*1000,24,0,100),Units=1,UnitWatts=dryRate*dryKwh*1000,Kw=dryRate*dryKwh,Hours=day.DehumKwh/(dryRate*dryKwh),Kwh=day.DehumKwh});
            }
            return day;
        }
    }
}
