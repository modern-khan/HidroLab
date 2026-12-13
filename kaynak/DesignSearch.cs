using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Web.Script.Serialization;

namespace HidroLab {
    public sealed class DesignOption {
        public StudioCase Scenario;public double Capital,Floor,Npv10,Npv50,Loss,AnnualKg,Lamp,AnnualElectric,AnnualWater;public int Racks,Tiers;public bool Pareto;
        public double MinAnnualKg;
        public bool HasOutput {get{return !double.IsInfinity(AnnualKg)&&Harvest.Reportable(AnnualKg);}}
        public bool Feasible {get{return HasOutput&&AnnualKg>=MinAnnualKg;}}
        public string Status {get{return !HasOutput?"Medyan ürün yok":!Feasible?"Hedefin altında":Pareto?"Pareto":"Baskılanan";}}
    }
    public sealed class DesignBounds {
        public double MinAnnualKg;
        public double LengthFactor=1.25,WidthFactor=1.15,LampFactor=1.2,HvacFactor=1.25;public int ExtraRows=1,ExtraTiers=1,Population=8,Generations=2;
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
        sealed class Candidate {
            public double[] Genes;public DesignOption Option;public int Rank;public double Crowd;
        }
        // Independent continuous strata per variable; the unchanged design is added separately.
        public static double[][] LatinHypercube(int count,int dimensions,int seed){
            if(count<1||dimensions<1)throw new ArgumentOutOfRangeException();
            var rng=new Random(seed);var points=Enumerable.Range(0,count).Select(i=>new double[dimensions]).ToArray();
            for(int j=0;j<dimensions;j++){
                var strata=Enumerable.Range(0,count).ToArray();
                for(int i=count-1;i>0;i--){int k=rng.Next(i+1),tmp=strata[i];strata[i]=strata[k];strata[k]=tmp;}
                for(int i=0;i<count;i++)points[i][j]=(strata[i]+rng.NextDouble())/count;
            }
            return points;
        }
        static double[] Objective(DesignOption x){return new[]{x.Capital,-x.Npv10,-x.Npv50,x.Loss,x.AnnualElectric,x.AnnualWater};}
        static bool Dominates(DesignOption a,DesignOption b){
            // The production constraint comes before the six objectives, also during selection.
            if(a.Feasible!=b.Feasible)return a.Feasible;
            if(!a.Feasible)return a.AnnualKg>b.AnnualKg;
            var x=Objective(a);var y=Objective(b);bool strict=false;
            for(int j=0;j<x.Length;j++){if(x[j]>y[j])return false;if(x[j]<y[j])strict=true;}
            return strict;
        }
        static List<List<Candidate>> Rank(List<Candidate> all){
            var remaining=new List<Candidate>(all);var fronts=new List<List<Candidate>>();
            while(remaining.Count>0){
                var front=remaining.Where(a=>!remaining.Any(b=>Dominates(b.Option,a.Option))).ToList();
                foreach(var a in front){a.Rank=fronts.Count;a.Crowd=0;remaining.Remove(a);}
                for(int k=0;k<6;k++){
                    int objective=k;var ordered=front.OrderBy(a=>Objective(a.Option)[objective]).ToArray();
                    if(ordered.Length==0)continue;
                    double lo=Objective(ordered[0].Option)[k],hi=Objective(ordered[ordered.Length-1].Option)[k];
                    if(hi<=lo)continue;
                    ordered[0].Crowd=ordered[ordered.Length-1].Crowd=double.PositiveInfinity;
                    for(int i=1;i<ordered.Length-1;i++)ordered[i].Crowd+=(Objective(ordered[i+1].Option)[k]-Objective(ordered[i-1].Option)[k])/(hi-lo);
                }
                fronts.Add(front);
            }
            return fronts;
        }
        static Candidate Tournament(List<Candidate> population,Random rng){
            var a=population[rng.Next(population.Count)];var b=population[rng.Next(population.Count)];
            return a.Rank<b.Rank||a.Rank==b.Rank&&a.Crowd>=b.Crowd?a:b;
        }
        public static List<DesignOption> Run(StudioCase s,DesignBounds b,int draws,int seed,CancellationToken token,Action<int> progress=null){
            if(b.Population<4||b.Population>64||b.Generations<1||b.Generations>20)throw new ArgumentOutOfRangeException("bounds");
            if(double.IsNaN(b.MinAnnualKg)||double.IsInfinity(b.MinAnnualKg)||b.MinAnnualKg<0)throw new ArgumentOutOfRangeException("MinAnnualKg");
            var archive=new List<Candidate>();var ids=new HashSet<string>();var rng=new Random(seed^7741);int attempted=0;
            Func<double[],Candidate> evaluate=genes=>{
                token.ThrowIfCancellationRequested();var t=s.Snapshot();var h=t.House;
                h["width"]=Limit("geometry.width",h["width"]*(1+genes[0]*(b.WidthFactor-1)));
                h["length"]=Limit("geometry.length",h["length"]*(1+genes[1]*(b.LengthFactor-1)));
                h["rows"]=Limit("geometry.rows",h["rows"]+Math.Round(genes[2]*b.ExtraRows,MidpointRounding.AwayFromZero));
                h["tiers"]=Limit("geometry.tiers",h["tiers"]+Math.Round(genes[3]*b.ExtraTiers,MidpointRounding.AwayFromZero));
                AdjustLight(t,1+genes[4]*(b.LampFactor-1));
                foreach(var k in new[]{"heat","cool"})h[k]=Limit("climate."+k,h[k]*(1+genes[5]*(b.HvacFactor-1)));
                var l=LayoutResult.Solve(t);
                double watts=Energy.Equipment(t,l).Where(x=>x.Device.Role=="lamp").Sum(x=>1000*x.Kw);
                string id=string.Join("|",new[]{h["width"],h["length"],l.Rows,l.Bays,l.Tiers,watts,h["heat"],h["cool"],s.Mushroom?t.Fungus.Values["lux"]:t.Plant.Values["ppfd"],s.Mushroom?0:t.Plant.Values["farPPFD"],s.Mushroom?0:t.Plant.Values["lux"]}.Select(x=>x.ToString("R",System.Globalization.CultureInfo.InvariantCulture)));
                Candidate item=null;
                if(l.Sites>0&&ids.Add(id)){
                    var risk=FinanceRisk.Calculate(t,draws,seed,token);
                    var option=new DesignOption{Scenario=t,Capital=Investment.For(t,l).Total,Floor=l.Area,Racks=l.Racks,Tiers=l.Tiers,
                        Lamp=watts,Npv10=risk.Npv[0],Npv50=risk.Npv[1],Loss=100-risk.Probability,AnnualKg=risk.YearKg[1],
                        AnnualElectric=risk.AnnualElectric[1],AnnualWater=risk.AnnualWater[1],MinAnnualKg=b.MinAnnualKg};
                    item=new Candidate{Genes=genes,Option=option};archive.Add(item);
                }
                if(progress!=null)progress(++attempted);return item;
            };
            var population=new List<Candidate>();var initial=new[]{new double[6]}.Concat(LatinHypercube(b.Population-1,6,seed));
            foreach(var genes in initial){var item=evaluate(genes);if(item!=null)population.Add(item);}
            if(population.Count==0)return new List<DesignOption>();
            bool fixedBounds=b.WidthFactor==1&&b.LengthFactor==1&&b.LampFactor==1&&b.HvacFactor==1&&b.ExtraRows==0&&b.ExtraTiers==0;
            for(int generation=0;generation<b.Generations&&!fixedBounds;generation++){
                Rank(population);var offspring=new List<Candidate>();
                for(int i=0;i<b.Population;i++){
                    var a=Tournament(population,rng);var c=Tournament(population,rng);var genes=new double[6];
                    for(int j=0;j<genes.Length;j++){
                        // Blend crossover + bounded mutation; separate mixed-integer decode above.
                        double w=rng.NextDouble();genes[j]=w*a.Genes[j]+(1-w)*c.Genes[j];
                        if(rng.NextDouble()<1.0/genes.Length)genes[j]+=(rng.NextDouble()-.5)*.6;
                        genes[j]=BioPhysics.Clip(genes[j],0,1);
                    }
                    var item=evaluate(genes);if(item!=null)offspring.Add(item);
                }
                var combined=population.Concat(offspring).ToList();var fronts=Rank(combined);
                population=fronts.SelectMany(front=>front.OrderByDescending(x=>x.Crowd)).Take(b.Population).ToList();
            }
            var results=archive.Select(x=>x.Option).ToList();MarkPareto(results);
            return results.OrderByDescending(r=>r.Feasible).ThenByDescending(r=>r.Pareto).ThenBy(r=>r.Capital).ToList();
        }
        public static void MarkPareto(List<DesignOption> rows){
            foreach(var a in rows)a.Pareto=a.Feasible&&!rows.Any(b=>Dominates(b,a));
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
            if(a.LightYield!=b.LightYield&&!a.Mushroom&&!b.Mushroom)
                add("Verim yöntemi",a.YieldMethodName(a.LightYield),b.YieldMethodName(b.LightYield),t=>t.LightYield=b.LightYield);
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
            structure("Türe özel ışık ve biyokütle ayarları",a.LightByPlant,b.LightByPlant,t=>t.LightByPlant=b.LightByPlant);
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
