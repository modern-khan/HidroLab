using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;

namespace HidroLab {
    public sealed class MarketQuote {
        public double Low,High,UnitKg=1;
        public string Unit="kg",Source;
        public MarketQuote Copy(){return (MarketQuote)MemberwiseClone();}
        public void Check(){
            if(!(Low>=0&&High>=Low&&High<=1e7&&UnitKg>=.0001&&UnitKg<=1000)||!new[]{"kg","adet","bağ","paket"}.Contains(Unit)||Unit=="kg"&&UnitKg!=1)
                throw new InvalidDataException("Fiyat, satış birimi veya birim başına kütle geçersiz.");
        }
    }
    public sealed class FinancePlan {
        public Dictionary<string,double> Rates=Input.Defaults(Catalog.Inputs("finance"));
        public bool ItemizedShell=true;
        public string Channel="wholesale";
        public Dictionary<string,MarketQuote> Quotes=new Dictionary<string,MarketQuote>();
        static readonly Dictionary<string,MarketQuote> market=Catalog.View<Dictionary<string,MarketQuote>>("markets");
        public MarketQuote Quote(StudioCase s){
            string key=HarvestPlan.Key(s);MarketQuote q;
            if(Quotes.TryGetValue(key,out q)||market.TryGetValue(key,out q))return q.Copy();
            return null;
        }
        public void Check(){
            Input.Check(Rates,Catalog.Inputs("finance"));
            if(!new[]{"wholesale","direct","contract"}.Contains(Channel)||Quotes==null||Rates["life"]%1!=0||Rates["loanYears"]%1!=0||Rates["horizon"]%1!=0)
                throw new InvalidDataException("Ekonomi ayarları geçersiz.");
            foreach(var kv in Quotes){
                if(!HarvestCatalog.Data.Profiles.ContainsKey(kv.Key)||kv.Value==null)throw new InvalidDataException("Ürüne ait fiyat geçersiz.");
                kv.Value.Check();
            }
        }
    }
    public sealed class CashMonth {
        public DateTime Start;public double Kg,Sold,QualityKg,Revenue,Power,Water,Fertilizer,Carbon,Seed,Substrate,Labour,Maintenance,Other,Depreciation,Debt,Renewal;
        internal CashMonth Repeat(DateTime start){var copy=(CashMonth)MemberwiseClone();copy.Start=start;copy.Debt=copy.Renewal=0;return copy;}
        public double Operating{get{return Power+Water+Fertilizer+Carbon+Seed+Substrate+Labour+Maintenance+Other;}}
        public double Net{get{return Revenue-Operating-Debt-Renewal;}}
    }
    public sealed class InvestmentLine {
        public string Key,Name,Unit;
        public double Quantity,UnitPrice;
        public double Amount {get{return Quantity*UnitPrice;}}
    }
    public sealed class Investment {
        public readonly List<InvestmentLine> Lines=new List<InvestmentLine>();
        public double Total {get{return Lines.Sum(x=>x.Amount);}}
        public double Shell {get{return Lines.Where(x=>x.Key=="structure"||x.Key=="cover"||x.Key=="delivery"||x.Key=="shell").Sum(x=>x.Amount);}}
        double Amount(string key){return Lines.Where(x=>x.Key==key).Sum(x=>x.Amount);}
        public double Racks {get{return Amount("rack");}}
        public double Lights {get{return Amount("lamp");}}
        public double Pumps {get{return Amount("pump");}}
        public double Climate {get{return Amount("hvac");}}
        public double Extra {get{return Amount("extra");}}
        public static Investment For(StudioCase s,LayoutResult layout){
            var p=s.Finance.Rates;var equipment=Energy.Equipment(s,layout);
            var result=new Investment();
            Action<string,string,double,string> add=(key,name,quantity,unit)=>result.Lines.Add(new InvestmentLine{Key=key,Name=name,Quantity=quantity,Unit=unit,UnitPrice=p[key]});
            if(s.Finance.ItemizedShell){
                add("structure","Sera iskeleti, bağlantılar ve montaj",layout.Area,"m² taban");
                add("cover","Örtü (duvarlar ve çatı)",layout.Envelope,"m² örtü");
                add("delivery","Sera nakliyesi",1,"sera");
            }else add("shell","Sera yapısı ve montaj · toplu teklif",layout.Area,"m² taban");
            add("rack","Raflar ("+layout.Racks+" raf × "+layout.Tiers+" kat)",layout.Surface,"m² raf");
            if(!s.Mushroom&&s.Plant.System=="nft")add("nftChannel","NFT kanalı",layout.TotalLength,"m");
            add("lamp","Kurulu aydınlatma",equipment.Where(d=>d.Device.Role=="lamp").Sum(d=>1000*d.Kw),"W");
            add("pump","Su ve hava pompaları",equipment.Where(d=>d.Device.Role=="pump"||d.Device.Role=="air").Sum(d=>d.Units),"adet");
            add("hvac","Isıtma / soğutma kapasitesi",Math.Max(s.House["heat"],s.House["cool"]),"kW");
            add("extra","Diğer yatırım",1,"proje");
            return result;
        }
    }
    public sealed class FinanceResult {
        public Investment Investment;public CashMonth[] Months,Projection;
        public double Npv,Irr,Payback,BreakEven,AnnualOutput,Loan,OperatingProfit,AccountingProfit,TerminalDebtPayment,AnnualElectric,AnnualWater;
        public bool HasPrice;
        internal static double NpvAt(double[] cash,double monthly){
            double v=0;for(int m=cash.Length-1;m>=0;m--)v=cash[m]+v/(1+monthly);return v;
        }
        static double IrrOf(double[] cash){
            // Locate simple roots on an annual log-rate grid, using the same monthly cash dates as NPV.
            if(cash[0]>=0||!cash.Skip(1).Any(x=>x>0))return double.NaN;
            const int count=360;double lo=-9,hi=14,prior=lo,fp=NpvAt(cash,Math.Exp(lo/12)-1);
            var roots=new List<double>();
            for(int j=1;j<=count;j++){
                double x=lo+(hi-lo)*j/count,f=NpvAt(cash,Math.Exp(x/12)-1);
                if(f==0)roots.Add(x);
                else if(fp!=0&&Math.Sign(f)!=Math.Sign(fp)){
                    double l=prior,h=x,fl=fp;
                    for(int k=0;k<58;k++){double mid=(l+h)/2,fm=NpvAt(cash,Math.Exp(mid/12)-1);if(Math.Sign(fm)==Math.Sign(fl))l=mid;else h=mid;}
                    roots.Add((l+h)/2);
                }
                prior=x;fp=f;
            }
            return roots.Count==1?100*(Math.Exp(roots[0])-1):double.NaN;
        }
        static CashMonth[] OperatingMonths(StudioCase s,BioYear year,Random marketRandom){
            var p=s.Finance.Rates;var quote=s.Finance.Quote(s);var inv=Investment.For(s,LayoutResult.Solve(s));
            var start=year.Harvest.Start;var months=Enumerable.Range(0,12).Select(m=>new CashMonth{Start=start.AddMonths(m)}).ToArray();
            Func<DateTime,int> period=date=>{int m=(date.Year-start.Year)*12+date.Month-start.Month;if(date<start.AddMonths(m))m--;return Math.Min(11,Math.Max(0,m));};
            foreach(var e in year.Harvest.Year.Events)months[period(e.Date)].Kg+=(e.Low+e.High)/2;
            foreach(var d in year.Days.Where(x=>x.Operating)){
                var m=months[period(d.Date)];m.Power+=d.Use.Total.Value*p["electric"];
                // Humidification uses plain water; nutrient dosing applies only to solution replacement.
                double solution=d.Transpired+Math.Max(0,d.Evaporated-d.SubEvaporated);
                double makeup=solution+d.Misted+d.Rewatered;
                if(!s.Mushroom&&d.NutrientMgL!=null){m.Water+=(d.ReservoirWaterL+d.Misted)/1000*p["water"];m.Fertilizer+=d.NutrientAddedG*s.Bio["nutrientProductFactor"]/1000*p["fert"];}
                else {m.Water+=makeup/1000*p["water"];if(!s.Mushroom)m.Fertilizer+=solution*p["dose"]/1000*p["fert"];}
                m.Carbon+=d.Co2InjectedG/1000*p["co2Price"];
                if(d.NewBatch){
                    if(!s.Mushroom)m.Seed+=year.Harvest.Planted*p["seed"];
                    else if(s.Fungus.Values["subMoisture"]<100)m.Substrate+=year.Harvest.DryKg/(1-s.Fungus.Values["subMoisture"]/100)*p["substrate"];
                }
            }
            bool hasPrice=quote!=null&&!year.Harvest.YieldMissing;
            double factor=p[s.Finance.Channel],grade=p["quality"]/100+(1-p["quality"]/100)*p["second"]/100;
            foreach(var m in months){
                double pv=marketRandom==null?.5:marketRandom.NextDouble(),dv=marketRandom==null?.5:marketRandom.NextDouble();
                double demand=p["demand"]*(1+(2*dv-1)*p["demandSpread"]/100);
                if(year.Harvest.YieldMissing)m.Kg=double.NaN;
                m.Sold=Math.Min(m.Kg,demand);m.QualityKg=m.Sold*grade;
                m.Revenue=!hasPrice?double.NaN:m.QualityKg*(quote.Low+(quote.High-quote.Low)*pv)/quote.UnitKg*factor;
                m.Labour=p["salary"]*p["staff"];m.Maintenance=p["maintenance"]/12;m.Other=p["other"];m.Depreciation=inv.Total/(12*p["life"]);
            }
            return months;
        }
        static void Escalate(CashMonth m,Dictionary<string,double> p,int year){
            double general=Math.Pow(1+p["inflation"]/100,year);
            m.Revenue*=Math.Pow(1+p["productGrowth"]/100,year);
            m.Power*=Math.Pow(1+p["energyGrowth"]/100,year);
            m.Water*=general;m.Fertilizer*=general;m.Carbon*=general;m.Seed*=general;m.Substrate*=general;
            m.Labour*=general;m.Maintenance*=general;m.Other*=general;
        }
        // futureYear supplies a distinct operating year per projection year; baseline is a repeated normal year.
        public static FinanceResult Calculate(StudioCase s,BioYear year,Random marketRandom=null,Func<int,BioYear> futureYear=null,Func<int,Random> marketForYear=null){
            var p=s.Finance.Rates;var inv=Investment.For(s,LayoutResult.Solve(s));var start=year.Harvest.Start;
            var months=OperatingMonths(s,year,marketForYear==null?marketRandom:marketForYear(0));var operating=months;
            double debt=inv.Total*p["loan"]/100,opening=inv.Total-debt;
            var result=new FinanceResult{Investment=inv,Months=months,HasPrice=s.Finance.Quote(s)!=null&&!year.Harvest.YieldMissing,Loan=debt};
            result.AnnualOutput=months.Sum(m=>m.Kg);
            result.AnnualElectric=year.Electricity.Year.Total.Value;
            result.AnnualWater=year.Days.Where(d=>d.Operating).Sum(d=>d.NutrientMgL!=null?d.ReservoirWaterL+d.Misted:d.Transpired+d.Misted+Math.Max(0,d.Evaporated-d.SubEvaporated)+d.Rewatered);
            double equivalent=months.Sum(m=>m.QualityKg);
            result.BreakEven=equivalent>0?months.Sum(m=>m.Operating)/equivalent:double.NaN;
            int horizon=12*(int)p["horizon"],term=12*(int)p["loanYears"];
            double rate=Math.Pow(1+p["interest"]/100,1.0/12)-1;
            double installment=rate==0?debt/term:debt*rate/(1-Math.Pow(1+rate,-term));
            double balance=debt,cumulative= -opening;result.Payback=double.NaN;
            result.Projection=new CashMonth[horizon];double[] cash=new double[horizon+1];cash[0]= -opening;double firstInterest=0;
            for(int i=1;i<=horizon;i++){
                int yearIndex=(i-1)/12;
                if(i>12&&(i-1)%12==0&&futureYear!=null){
                    var next=futureYear(yearIndex);
                    if(next.Harvest.YieldMissing)throw new InvalidDataException(next.Harvest.MissingReason);
                    operating=OperatingMonths(s,next,marketForYear==null?marketRandom:marketForYear(yearIndex));
                }
                var m=i<=12?months[i-1]:operating[(i-1)%12].Repeat(start.AddMonths(i-1));
                Escalate(m,p,yearIndex);result.Projection[i-1]=m;
                double interest=balance*rate;
                double service=i<=term?Math.Min(installment,balance+interest):0;
                balance=Math.Max(0,balance+interest-service);
                m.Debt=service+(i==horizon?balance:0);if(i<=12)firstInterest+=interest;
                // The horizon settles residual debt. No salvage value or terminal business value is assumed.
                m.Renewal=i<horizon&&i%(12*(int)p["life"])==0?inv.Total*Math.Pow(1+p["inflation"]/100,i/12):0;
                cash[i]=m.Net;
                if(opening>0&&double.IsNaN(result.Payback)&&cumulative<0&&cumulative+cash[i]>=0)
                    result.Payback=(i-1-cumulative/cash[i])/12;
                cumulative+=cash[i];
            }
            result.TerminalDebtPayment=balance;
            result.OperatingProfit=months.Sum(m=>m.Revenue-m.Operating);
            result.AccountingProfit=result.OperatingProfit-months.Sum(m=>m.Depreciation)-firstInterest;
            result.Npv=NpvAt(cash,Math.Pow(1+p["discount"]/100,1.0/12)-1);result.Irr=result.HasPrice?IrrOf(cash):double.NaN;
            if(!result.HasPrice){result.Payback=result.Npv=result.Irr=result.OperatingProfit=result.AccountingProfit=double.NaN;}
            return result;
        }
    }
    public sealed class FinanceRisk {
        // Independent, reproducible substreams indexed by trial, operating year and process.
        // Reserving 64 year slots covers the full 1–40 year catalog range.
        static Random Stream(int seed,int sample,int year,int process){
            unchecked{
                uint x=(uint)seed+0x9e3779b9u*(uint)(1+(sample*64+year)*3+process);
                x=(x^(x>>16))*0x85ebca6bu;
                x=(x^(x>>13))*0xc2b2ae35u;
                return new Random((int)((x^(x>>16))&0x7fffffffu));
            }
        }
        public double[] Npv,Irr,Payback,BreakEven,YearKg,AnnualCash,AnnualElectric,AnnualWater;public double[][] Monthly;
        public double Probability,PaybackProbability;public int Years,IrrCount,PaybackCount;
        public static FinanceRisk Calculate(StudioCase s,int count,int seed,CancellationToken token,Action<int> progress=null){
            if(s.ModelRevision!=8||s.Finance.Quote(s)==null)throw new InvalidDataException("Ekonomik risk için Model 8 ve ürüne ait satış fiyatı gerekir.");
            if(count<2||count>500)throw new ArgumentOutOfRangeException("count");
            var a=LayoutResult.Solve(s);var w=WeatherHistory.For(s.City);var start=s.Harvest.Start();
            var rows=new List<FinanceResult>();
            for(int i=0;i<count;i++){
                token.ThrowIfCancellationRequested();double threshold;
                int sample=i;
                var trial=HarvestCalibration.Draw(s,Stream(seed,sample,0,0),out threshold);
                var y=BioYear.Calculate(trial,a,w.Bootstrap(start,(start.AddYears(1)-start).Days,Stream(seed,sample,0,1)),false,token);
                var f=FinanceResult.Calculate(trial,y,null,yearIndex=>{
                    token.ThrowIfCancellationRequested();
                    var next=trial.Snapshot();var date=start.AddYears(yearIndex);
                    next.Harvest.StartDate=date.ToString("yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture);
                    return BioYear.Calculate(next,a,w.Bootstrap(date,(date.AddYears(1)-date).Days,Stream(seed,sample,yearIndex,1)),false,token);
                },yearIndex=>Stream(seed,sample,yearIndex,2));
                if(!f.HasPrice)throw new InvalidDataException(y.Harvest.YieldMissing?y.Harvest.MissingReason:"Ekonomik risk için satış fiyatı girin.");
                rows.Add(f);if(progress!=null)progress(i+1);
            }
            Func<IEnumerable<double>,double[]> band=xs=>{var arr=xs.Where(x=>!double.IsNaN(x)&&!double.IsInfinity(x)).ToArray();return arr.Length==0?null:ClimateRisk.Percentiles(arr);};
            return new FinanceRisk{Years=count,Probability=100.0*rows.Count(r=>r.Npv>0)/count,PaybackProbability=100.0*rows.Count(r=>!double.IsNaN(r.Payback))/count,
                IrrCount=rows.Count(r=>!double.IsNaN(r.Irr)),PaybackCount=rows.Count(r=>!double.IsNaN(r.Payback)),Npv=band(rows.Select(r=>r.Npv)),Irr=band(rows.Select(r=>r.Irr)),
                Payback=band(rows.Select(r=>r.Payback)),BreakEven=band(rows.Select(r=>r.BreakEven)),YearKg=band(rows.Select(r=>r.AnnualOutput)),AnnualElectric=band(rows.Select(r=>r.AnnualElectric)),AnnualWater=band(rows.Select(r=>r.AnnualWater)),AnnualCash=band(rows.Select(r=>r.Months.Sum(m=>m.Net))),
                Monthly=Enumerable.Range(0,rows[0].Projection.Length).Select(i=>band(rows.Select(r=>r.Projection[i].Net))).ToArray()};
        }
    }
}
