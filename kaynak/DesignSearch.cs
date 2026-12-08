using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Web.Script.Serialization;

namespace HidroLab {
    public sealed class DesignOption {
        public StudioCase Scenario;public double Capital,Floor,Npv10,Npv50,Loss,AnnualKg,Lamp;public int Racks,Tiers;public bool Pareto;
    }
    public sealed class DesignBounds {
        public double LengthFactor=1.25,WidthFactor=1.15,LampFactor=1.2,HvacFactor=1.25;public int ExtraRows=1,ExtraTiers=1;
    }
    public static class DesignSearch {
        static double Limit(string key,double v){var spec=Catalog.Data.parameters[key];return BioPhysics.Clip(v,spec.range[0].Value,spec.range[1].Value);}
        static void AdjustLight(StudioCase s,double factor){
            foreach(var d in s.Devices.Where(d=>d.Role=="lamp"))d.Watts=Limit("deviceInput.Watts",d.Watts*factor);
            if(s.Mushroom){if(s.Fungus.Lamp!="dark")s.Fungus.Values["lux"]=Limit("fungus.lux",s.Fungus.Values["lux"]*factor);return;}
            if(s.Plant.Lamp=="day")return;
            foreach(var k in new[]{"ppfd","farPPFD","lux"}){
                var f=Model.Field(k);s.Plant.Values[k]=BioPhysics.Clip(s.Plant.Values[k]*factor,Model.Number(f[2]),Model.Number(f[3]));
            }
        }
        public static List<DesignOption> Run(StudioCase s,DesignBounds b,int draws,int seed,CancellationToken token,Action<int> progress=null){
            var results=new List<DesignOption>();var ids=new HashSet<string>();
            for(int mask=0;mask<16;mask++){
                token.ThrowIfCancellationRequested();var t=s.Snapshot();var h=t.House;
                if((mask&1)!=0){h["width"]=Limit("geometry.width",h["width"]*b.WidthFactor);h["length"]=Limit("geometry.length",h["length"]*b.LengthFactor);}
                if((mask&2)!=0){h["tiers"]=Limit("geometry.tiers",h["tiers"]+b.ExtraTiers);h["rows"]=Limit("geometry.rows",h["rows"]+b.ExtraRows);}
                if((mask&4)!=0)AdjustLight(t,b.LampFactor);
                if((mask&8)!=0)foreach(var k in new[]{"heat","cool"})h[k]=Limit("climate."+k,h[k]*b.HvacFactor);
                var l=LayoutResult.Solve(t);double watts=Energy.Equipment(t,l).Where(x=>x.Device.Role=="lamp").Sum(x=>1000*x.Kw);
                string id=string.Join("|",new[]{h["width"],h["length"],l.Racks,l.Tiers,watts,h["heat"],h["cool"]}.Select(x=>x.ToString("R",System.Globalization.CultureInfo.InvariantCulture)));
                if(l.Sites>0&&ids.Add(id)){
                    var risk=FinanceRisk.Calculate(t,draws,seed,token);
                    results.Add(new DesignOption{Scenario=t,Capital=Investment.For(t,l).Total,Floor=l.Area,Racks=l.Racks,Tiers=l.Tiers,
                        Lamp=watts,Npv10=risk.Npv[0],Npv50=risk.Npv[1],Loss=100-risk.Probability,AnnualKg=risk.YearKg[1]});
                }
                if(progress!=null)progress(mask+1);
            }
            MarkPareto(results);return results.OrderByDescending(r=>r.Pareto).ThenBy(r=>r.Capital).ToList();
        }
        public static void MarkPareto(List<DesignOption> rows){
            foreach(var a in rows)a.Pareto=!rows.Any(b=>b.Capital<=a.Capital&&b.Npv10>=a.Npv10&&b.Npv50>=a.Npv50&&(b.Capital<a.Capital||b.Npv10>a.Npv10||b.Npv50>a.Npv50));
        }
    }
    public sealed class ScenarioEffect {public string Title,Before,After;public double Impact;}
    public sealed class DecisionComparison {
        public FinanceResult A,B;public List<ScenarioEffect> Changes=new List<ScenarioEffect>();
        static FinanceResult Calc(StudioCase s,CancellationToken token){return FinanceResult.Calculate(s,BioYear.Calculate(s,LayoutResult.Solve(s),null,false,token));}
        public static DecisionComparison Compare(StudioCase a,StudioCase b,CancellationToken token){
            if(a.ModelRevision!=8||b.ModelRevision!=8)throw new ArgumentException("Ekonomik kıyas için iki senaryoda da Model 8 seçin.");
            var r=new DecisionComparison{A=Calc(a,token),B=Calc(b,token)};var js=new JavaScriptSerializer();
            Action<string,string,string,Action<StudioCase>> add=(label,x,y,set)=>{
                if(x==y)return;token.ThrowIfCancellationRequested();var copy=a.Snapshot();set(copy);var f=Calc(copy,token);
                r.Changes.Add(new ScenarioEffect{Title=label,Before=x,After=y,Impact=f.Npv-r.A.Npv});
            };
            foreach(var i in Settings.Geometry.Concat(Settings.Climate)) {var k=i.Key;add(i.Name,Model.F(a.House[k]),Model.F(b.House[k]),t=>t.House[k]=b.House[k]);}
            foreach(var i in Catalog.Inputs("bioInput")){var k=i.Key;add(i.Name,Model.F(a.Bio[k]),Model.F(b.Bio[k]),t=>t.Bio[k]=b.Bio[k]);}
            add("Sera yapısı fiyat yöntemi",a.Finance.ItemizedShell?"Metraj":"Taban teklifi",b.Finance.ItemizedShell?"Metraj":"Taban teklifi",t=>t.Finance.ItemizedShell=b.Finance.ItemizedShell);
            foreach(var i in Catalog.Inputs("finance")){var k=i.Key;add(i.Name,a.Finance.Rates[k].ToString("G9",Model.Culture),b.Finance.Rates[k].ToString("G9",Model.Culture),t=>t.Finance.Rates[k]=b.Finance.Rates[k]);}
            add("İl",a.City,b.City,t=>t.City=b.City);add("Satış kanalı",a.Finance.Channel,b.Finance.Channel,t=>t.Finance.Channel=b.Finance.Channel);
            add("Hidrolik pompa hesabı",a.PumpHydraulic.ToString(),b.PumpHydraulic.ToString(),t=>t.PumpHydraulic=b.PumpHydraulic);
            add("Verim yöntemi",a.LightYield?"Işık":"Sade",b.LightYield?"Işık":"Sade",t=>t.LightYield=b.LightYield);
            add("Üretim modu",a.Mushroom?"Mantar":"Bitki",b.Mushroom?"Mantar":"Bitki",t=>t.Mushroom=b.Mushroom);
            add("Bitki türü",a.Plant.Plant,b.Plant.Plant,t=>t.Plant.Plant=b.Plant.Plant);
            add("Yetiştirme sistemi",a.Plant.System,b.Plant.System,t=>t.Plant.System=b.Plant.System);
            add("Işık türü",a.Plant.Lamp,b.Plant.Lamp,t=>t.Plant.Lamp=b.Plant.Lamp);
            add("Işık ölçüm yöntemi",a.Plant.LightMode,b.Plant.LightMode,t=>t.Plant.LightMode=b.Plant.LightMode);
            foreach(var k in a.Plant.Values.Keys){var key=k;add(k,a.Plant.Values[k].ToString("G9"),b.Plant.Values[k].ToString("G9"),t=>t.Plant.Values[key]=b.Plant.Values[key]);}
            add("Mantar türü",a.Fungus.Species,b.Fungus.Species,t=>t.Fungus.Species=b.Fungus.Species);
            add("Substrat",a.Fungus.Substrate,b.Fungus.Substrate,t=>t.Fungus.Substrate=b.Fungus.Substrate);
            add("Mantar evresi",a.Fungus.Stage,b.Fungus.Stage,t=>t.Fungus.Stage=b.Fungus.Stage);
            add("Mantar aydınlatması",a.Fungus.Lamp,b.Fungus.Lamp,t=>t.Fungus.Lamp=b.Fungus.Lamp);
            add("Mantar sistemi",a.Fungus.System,b.Fungus.System,t=>t.Fungus.System=b.Fungus.System);
            foreach(var k in a.Fungus.Values.Keys){var key=k;add(k,Model.F(a.Fungus.Values[k]),Model.F(b.Fungus.Values[k]),t=>t.Fungus.Values[key]=b.Fungus.Values[key]);}
            Action<string,object,object,Action<StudioCase>> structure=(label,x,y,set)=>{if(js.Serialize(x)!=js.Serialize(y))add(label,"A ayarı","B ayarı",set);};
            bool sameDevices=a.Devices.Count==b.Devices.Count&&a.Devices.Select(d=>d.Role+"|"+d.Name).SequenceEqual(b.Devices.Select(d=>d.Role+"|"+d.Name));
            if(sameDevices){
                for(int n=0;n<a.Devices.Count;n++){
                    int index=n;var left=a.Devices[n];var right=b.Devices[n];string name=left.Name+" · ";
                    add(name+"adet",left.Count.ToString(),right.Count.ToString(),t=>t.Devices[index].Count=right.Count);
                    add(name+"W",Model.F(left.Watts),Model.F(right.Watts),t=>t.Devices[index].Watts=right.Watts);
                    add(name+"saat/gün",Model.F(left.Hours),Model.F(right.Hours),t=>t.Devices[index].Hours=right.Hours);
                    add(name+"başlangıç saati",Model.F(left.Start),Model.F(right.Start),t=>t.Devices[index].Start=right.Start);
                    add(name+"iç ısı payı (%)",Model.F(left.HeatPercent),Model.F(right.HeatPercent),t=>t.Devices[index].HeatPercent=right.HeatPercent);
                }
            }else{
                Func<StudioCase,string> equipment=t=>string.Join(", ",t.Devices.Select(d=>d.Name+" ("+d.Role+") "+d.Count+" × "+Model.F(d.Watts)+" W, "+Model.F(d.Hours)+" sa @ "+Model.F(d.Start)+", %"+Model.F(d.HeatPercent)));
                add("Cihaz listesi",equipment(a),equipment(b),t=>t.Devices=b.Devices);
            }
            structure("Türe özel LUE katsayıları",a.LightByPlant,b.LightByPlant,t=>t.LightByPlant=b.LightByPlant);
            structure("Yerel hasat eşikleri",a.ThermalOverrides,b.ThermalOverrides,t=>t.ThermalOverrides=b.ThermalOverrides);
            var qa=a.Finance.Quote(a);var qb=b.Finance.Quote(b);
            if(HarvestPlan.Key(a)==HarvestPlan.Key(b)&&qa!=null&&qb!=null){
                Func<MarketQuote,string> range=q=>Model.F(q.Low)+"–"+Model.F(q.High)+" TL";
                add("Satış fiyat aralığı / satış birimi",range(qa),range(qb),t=>{var q=t.Finance.Quote(t);q.Low=qb.Low;q.High=qb.High;t.Finance.Quotes[HarvestPlan.Key(t)]=q;});
                add("Satış birimi ve kütlesi",qa.Unit+" · "+qa.UnitKg.ToString("G9")+" kg",qb.Unit+" · "+qb.UnitKg.ToString("G9")+" kg",t=>{var q=t.Finance.Quote(t);q.Unit=qb.Unit;q.UnitKg=qb.UnitKg;t.Finance.Quotes[HarvestPlan.Key(t)]=q;});
            }else structure("Ürün için yerel fiyatlar",a.Finance.Quotes,b.Finance.Quotes,t=>t.Finance.Quotes=b.Finance.Quotes);
            add("Başlangıç günü",a.Harvest.StartDate,b.Harvest.StartDate,t=>t.Harvest.StartDate=b.Harvest.StartDate);
            add("Sezon günleri",a.Harvest.SeasonDays.ToString(),b.Harvest.SeasonDays.ToString(),t=>t.Harvest.SeasonDays=b.Harvest.SeasonDays);
            add("Yıl boyu işletme",a.Harvest.YearRound.ToString(),b.Harvest.YearRound.ToString(),t=>t.Harvest.YearRound=b.Harvest.YearRound);
            add("Partiler arası gün",a.Harvest.Turnaround.ToString(),b.Harvest.Turnaround.ToString(),t=>t.Harvest.Turnaround=b.Harvest.Turnaround);
            add("Doluluk",Model.F(a.Harvest.Occupancy),Model.F(b.Harvest.Occupancy),t=>t.Harvest.Occupancy=b.Harvest.Occupancy);
            add("Hasat firesi",Model.F(a.Harvest.Loss),Model.F(b.Harvest.Loss),t=>t.Harvest.Loss=b.Harvest.Loss);
            add("Blok kuru kütlesi",Model.F(a.Harvest.DryPerUnit),Model.F(b.Harvest.DryPerUnit),t=>t.Harvest.DryPerUnit=b.Harvest.DryPerUnit);
            add("Mantar parti kapasitesi",a.Harvest.LimitSubstrate?"Stokla sınırla":"Rafları doldur",b.Harvest.LimitSubstrate?"Stokla sınırla":"Rafları doldur",t=>t.Harvest.LimitSubstrate=b.Harvest.LimitSubstrate);
            structure("Tür hasat profilleri",a.Harvest.Overrides,b.Harvest.Overrides,t=>t.Harvest.Overrides=b.Harvest.Overrides);
            r.Changes=r.Changes.OrderByDescending(z=>Math.Abs(z.Impact)).ToList();return r;
        }
    }
}
